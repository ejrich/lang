using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;

namespace ol;

public unsafe delegate Register CompiledFunction(Register* args);

// Compiles a FunctionIR into a .NET DynamicMethod (CIL bytecode) with signature:
//   Register Jit_<name>(Register* args)
//
// Quick CIL primer for reading the emitted opcodes below:
//   CIL is a stack machine — instructions pop operands from the evaluation stack and push results back.
//   - Ldarg_0 / Ldloc / Ldloca / Stloc : load arg 0 (Register* args), load local, load address of local (&loc), store local
//   - Ldc_I4 / Ldc_I8 / Ldc_R4 / Ldc_R8: push int32 / int64 / float / double constant
//   - Conv_I1/I2/I4/I8 / Conv_U1/U2/U4/U8: sign-extend / zero-extend integer conversions
//   - Conv_I / Conv_U                  : convert to native signed / unsigned pointer-sized int (nint / nuint)
//   - Conv_R4 / Conv_R8 / Conv_R_Un    : convert to float / double / unsigned-int-to-float
//   - Ldind_* / Stind_*                : indirect memory load *(T*)ptr / store *(T*)ptr = val
//   - Cpblk / Initblk                  : memcpy(dst, src, len) / memset(dst, val, len)
//   - Ceq / Cgt / Clt (*_Un)           : push int32 (1 or 0) for ==, >, < (unsigned / unordered for floats)
//   - Br / Brtrue                      : unconditional jump / jump if top-of-stack != 0
//   - Localloc                         : stackalloc N bytes (zero-initialized by InitLocals)
//   - Call / Calli / Ret               : direct managed call / indirect Cdecl native call / return
//
// Representation:
//   Each SSA value (v0..ValueCount-1) is a typed CIL local: float (4B), double (8B), or ulong (everything else,
//   with sub-64-bit values zero-extended in the upper bits to match Register).
internal static unsafe class ProgramJit
{
    private enum ValueKind : byte
    {
        ULong = 0,
        Float = 1,
        Double = 2
    }

    private static readonly FieldInfo MemoryBlockCursorField =
        typeof(MemoryBlock).GetField(nameof(MemoryBlock.Cursor), BindingFlags.Public | BindingFlags.Instance);

    private static readonly MethodInfo JitStackAllocateMethod =
        typeof(ProgramRunner).GetMethod(nameof(ProgramRunner.JitStackAllocate), BindingFlags.NonPublic | BindingFlags.Static);

    private static readonly MethodInfo JitGetGlobalMethod =
        typeof(ProgramRunner).GetMethod(nameof(ProgramRunner.JitGetGlobal), BindingFlags.NonPublic | BindingFlags.Static);

    private static readonly MethodInfo JitCallMethod =
        typeof(ProgramRunner).GetMethod(nameof(ProgramRunner.JitCall), BindingFlags.NonPublic | BindingFlags.Static);

    private static readonly MethodInfo JitCallCompilerMethod =
        typeof(ProgramRunner).GetMethod(nameof(ProgramRunner.JitCallCompiler), BindingFlags.NonPublic | BindingFlags.Static);

    private static readonly MethodInfo JitCallFunctionPointerMethod =
        typeof(ProgramRunner).GetMethod(nameof(ProgramRunner.JitCallFunctionPointer), BindingFlags.NonPublic | BindingFlags.Static);

    public static CompiledFunction TryCompile(FunctionIR function)
    {
        var instructions = CollectionsMarshal.AsSpan(function.Instructions);
        if (instructions.Length == 0)
        {
            return null;
        }

        // Pre-scan: check for unsupported instructions, determine SSA local types, jump targets, max call args, and compiler calls
        var localKinds = new ValueKind[function.ValueCount];
        Dictionary<int, Label> jumpTargets = null;
        var maxCallArgs = 0;
        var hasCompilerCall = false;

        for (var i = 0; i < instructions.Length; i++)
        {
            ref readonly var instr = ref instructions[i];
            switch (instr.Type)
            {
                case InstructionType.AllocateArray:
                case InstructionType.SystemCall:
                case InstructionType.InlineAssembly:
                    // Fall back to the interpreter for these rarer instructions
                    return null;
                case InstructionType.Jump:
                    jumpTargets ??= new Dictionary<int, Label>();
                    jumpTargets.TryAdd(instr.Value1.JumpBlock.Location, default);
                    break;
                case InstructionType.ConditionalJump:
                    jumpTargets ??= new Dictionary<int, Label>();
                    jumpTargets.TryAdd(instr.Value2.JumpBlock.Location, default);
                    break;
                case InstructionType.Load:
                    if (instr.LoadType.TypeKind == TypeKind.Float)
                    {
                        localKinds[instr.ValueIndex] = instr.LoadType.Size == 4 ? ValueKind.Float : ValueKind.Double;
                    }
                    break;
                case InstructionType.FloatAdd:
                case InstructionType.FloatSubtract:
                case InstructionType.FloatMultiply:
                case InstructionType.FloatDivide:
                case InstructionType.FloatNegate:
                    localKinds[instr.ValueIndex] = instr.Value1.Type.Size == 4 ? ValueKind.Float : ValueKind.Double;
                    break;
                case InstructionType.IntegerToFloatCast:
                case InstructionType.UnsignedIntegerToFloatCast:
                case InstructionType.FloatCast:
                    localKinds[instr.ValueIndex] = instr.Value2.Type.Size == 4 ? ValueKind.Float : ValueKind.Double;
                    break;
                case InstructionType.Call:
                {
                    var callee = Program.Functions[instr.Index];
                    if (callee.Source?.ReturnType?.TypeKind == TypeKind.Float)
                    {
                        localKinds[instr.ValueIndex] = callee.Source.ReturnType.Size == 4 ? ValueKind.Float : ValueKind.Double;
                    }
                    var isExtern = callee.Source != null && (callee.Source.Flags & FunctionFlags.Extern) != 0;
                    if (!isExtern && instr.Value1.Values.Length > maxCallArgs)
                    {
                        maxCallArgs = instr.Value1.Values.Length;
                    }
                    if (callee.Source != null && (callee.Source.Flags & FunctionFlags.Compiler) != 0)
                    {
                        hasCompilerCall = true;
                    }
                    break;
                }
                case InstructionType.CallFunctionPointer:
                {
                    var iface = (InterfaceAst)instr.Value1.Type;
                    if (iface.ReturnType?.TypeKind == TypeKind.Float)
                    {
                        localKinds[instr.ValueIndex] = iface.ReturnType.Size == 4 ? ValueKind.Float : ValueKind.Double;
                    }
                    if (instr.Value2.Values.Length > maxCallArgs)
                    {
                        maxCallArgs = instr.Value2.Values.Length;
                    }
                    break;
                }
            }
        }

        var name = function.Source?.Name ?? "JitFunction";
        var method = new DynamicMethod($"Jit_{name}", typeof(Register), [typeof(Register*)], typeof(ProgramRunner), true);
        method.InitLocals = false; // Skip zeroing all SSA locals and callArgs localloc on every call
        var il = method.GetILGenerator();

        // Define IL labels for all jump target instruction indices
        if (jumpTargets != null)
        {
            var keys = new int[jumpTargets.Count];
            jumpTargets.Keys.CopyTo(keys, 0);
            foreach (var target in keys)
            {
                jumpTargets[target] = il.DefineLabel();
            }
        }

        // Declare typed CIL locals for SSA registers
        var valueLocals = new LocalBuilder[function.ValueCount];
        for (var i = 0; i < function.ValueCount; i++)
        {
            valueLocals[i] = localKinds[i] switch
            {
                ValueKind.Float => il.DeclareLocal(typeof(float)),
                ValueKind.Double => il.DeclareLocal(typeof(double)),
                _ => il.DeclareLocal(typeof(ulong))
            };
        }

        // Return Register local (zero-initialized by InitLocals)
        var returnLocal = il.DeclareLocal(typeof(Register));

        // Optional stack allocation locals: stackPointer = JitStackAllocate(StackSize, out stackCursor, out stackBlock)
        LocalBuilder stackPointerLocal = null;
        LocalBuilder stackCursorLocal = null;
        LocalBuilder stackBlockLocal = null;
        if (function.StackSize > 0)
        {
            stackPointerLocal = il.DeclareLocal(typeof(IntPtr));
            stackCursorLocal = il.DeclareLocal(typeof(int));
            stackBlockLocal = il.DeclareLocal(typeof(MemoryBlock));

            il.Emit(OpCodes.Ldc_I4, (int)function.StackSize);
            il.Emit(OpCodes.Ldloca, stackCursorLocal);  // out int stackCursor
            il.Emit(OpCodes.Ldloca, stackBlockLocal);   // out MemoryBlock stackBlock
            il.Emit(OpCodes.Call, JitStackAllocateMethod);
            il.Emit(OpCodes.Stloc, stackPointerLocal);
        }

        // Optional reusable stackalloc buffer for outgoing call arguments (allocated once outside loops):
        //   Register* callArgs = stackalloc Register[maxCallArgs];
        LocalBuilder callArgsLocal = null;
        if (maxCallArgs > 0)
        {
            callArgsLocal = il.DeclareLocal(typeof(Register*));
            il.Emit(OpCodes.Ldc_I4, maxCallArgs * sizeof(Register));
            il.Emit(OpCodes.Conv_U);    // localloc expects native unsigned int (nuint)
            il.Emit(OpCodes.Localloc);  // pushes Register* pointer
            il.Emit(OpCodes.Stloc, callArgsLocal);
        }

        // Optional debug location locals (only needed when calling compiler builtins)
        LocalBuilder fileIndexLocal = null;
        LocalBuilder lineLocal = null;
        LocalBuilder columnLocal = null;
        if (hasCompilerCall)
        {
            fileIndexLocal = il.DeclareLocal(typeof(int));
            lineLocal = il.DeclareLocal(typeof(uint));
            columnLocal = il.DeclareLocal(typeof(uint));
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Stloc, fileIndexLocal);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Stloc, lineLocal);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Stloc, columnLocal);
        }

        // Temp local for rotate / call return unpacking
        LocalBuilder tempRegLocal = null;
        LocalBuilder tempU64Local = null;
        LocalBuilder tempI32Local = null;

        var allocations = CollectionsMarshal.AsSpan(function.Allocations);

        for (var i = 0; i < instructions.Length; i++)
        {
            if (jumpTargets != null && jumpTargets.TryGetValue(i, out var label))
            {
                il.MarkLabel(label);
            }

            ref readonly var instr = ref instructions[i];
            switch (instr.Type)
            {
                case InstructionType.Jump:
                    // Unconditional branch to target instruction label
                    il.Emit(OpCodes.Br, jumpTargets[instr.Value1.JumpBlock.Location]);
                    break;

                case InstructionType.ConditionalJump:
                    // Branch if (byte)condition != 0
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_U1);
                    il.Emit(OpCodes.Brtrue, jumpTargets[instr.Value2.JumpBlock.Location]);
                    break;

                case InstructionType.Return:
                {
                    // Restore stack cursor, write return value into &returnLocal (offset 0 of Register), and return it
                    EmitRestoreStack(il, stackBlockLocal, stackCursorLocal);
                    var retKind = GetValueKind(instr.Value1, localKinds);
                    if (retKind == ValueKind.Float)
                    {
                        // Zero upper 4 bytes since InitLocals is false
                        il.Emit(OpCodes.Ldloca, returnLocal);
                        il.Emit(OpCodes.Initobj, typeof(Register));
                        il.Emit(OpCodes.Ldloca, returnLocal);
                        EmitLoadFloat(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                        il.Emit(OpCodes.Stind_R4);
                    }
                    else if (retKind == ValueKind.Double)
                    {
                        il.Emit(OpCodes.Ldloca, returnLocal);
                        EmitLoadDouble(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                        il.Emit(OpCodes.Stind_R8);
                    }
                    else
                    {
                        il.Emit(OpCodes.Ldloca, returnLocal);
                        EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                        il.Emit(OpCodes.Stind_I8);
                    }
                    il.Emit(OpCodes.Ldloc, returnLocal);
                    il.Emit(OpCodes.Ret);
                    break;
                }

                case InstructionType.ReturnVoid:
                    // Restore stack cursor, zero returnLocal via initobj, and return default(Register)
                    EmitRestoreStack(il, stackBlockLocal, stackCursorLocal);
                    il.Emit(OpCodes.Ldloca, returnLocal);
                    il.Emit(OpCodes.Initobj, typeof(Register));
                    il.Emit(OpCodes.Ldloc, returnLocal);
                    il.Emit(OpCodes.Ret);
                    break;

                case InstructionType.Load:
                {
                    // Load *(T*)ptr into SSA local (Conv_I converts ulong address to native pointer)
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    switch (instr.LoadType.TypeKind)
                    {
                        case TypeKind.Boolean:
                            // Normalize *(byte*)ptr != 0 to 1UL or 0UL via (val >u 0)
                            il.Emit(OpCodes.Conv_I);
                            il.Emit(OpCodes.Ldind_U1);
                            il.Emit(OpCodes.Ldc_I4_0);
                            il.Emit(OpCodes.Cgt_Un);
                            il.Emit(OpCodes.Conv_U8);
                            break;
                        case TypeKind.Integer:
                        case TypeKind.Enum:
                            il.Emit(OpCodes.Conv_I);
                            switch (instr.LoadType.Size)
                            {
                                case 1:
                                    il.Emit(OpCodes.Ldind_U1); // *(byte*)ptr -> zero-extend to ulong
                                    il.Emit(OpCodes.Conv_U8);
                                    break;
                                case 2:
                                    il.Emit(OpCodes.Ldind_U2); // *(ushort*)ptr -> zero-extend to ulong
                                    il.Emit(OpCodes.Conv_U8);
                                    break;
                                case 4:
                                    il.Emit(OpCodes.Ldind_U4); // *(uint*)ptr -> zero-extend to ulong
                                    il.Emit(OpCodes.Conv_U8);
                                    break;
                                default:
                                    il.Emit(OpCodes.Ldind_I8); // *(ulong*)ptr
                                    break;
                            }
                            break;
                        case TypeKind.Type:
                            il.Emit(OpCodes.Conv_I);
                            il.Emit(OpCodes.Ldind_U4); // TypeIndex is uint32
                            il.Emit(OpCodes.Conv_U8);
                            break;
                        case TypeKind.Float:
                            il.Emit(OpCodes.Conv_I);
                            il.Emit(instr.LoadType.Size == 4 ? OpCodes.Ldind_R4 : OpCodes.Ldind_R8);
                            break;
                        case TypeKind.Pointer:
                        case TypeKind.Interface:
                            il.Emit(OpCodes.Conv_I);
                            il.Emit(OpCodes.Ldind_I);  // *(IntPtr*)ptr -> ulong
                            il.Emit(OpCodes.Conv_U8);
                            break;
                        default:
                            // Struct/Array/String/Union/Any/Compound: keep pointer as-is
                            break;
                    }
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;
                }

                case InstructionType.LoadPointer:
                    // dst = (ulong)(*(IntPtr*)ptr)
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I);
                    il.Emit(OpCodes.Ldind_I);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.Store:
                {
                    // Push destination address (as native pointer), then value, then stind.* / cpblk
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I);
                    switch (instr.Value2.Type.TypeKind)
                    {
                        case TypeKind.Boolean:
                            EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                            il.Emit(OpCodes.Conv_U1);
                            il.Emit(OpCodes.Stind_I1); // *(byte*)dst = (byte)val
                            break;
                        case TypeKind.Integer:
                        case TypeKind.Enum:
                            EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                            switch (instr.Value2.Type.Size)
                            {
                                case 1:
                                    il.Emit(OpCodes.Conv_U1);
                                    il.Emit(OpCodes.Stind_I1); // *(byte*)dst = val
                                    break;
                                case 2:
                                    il.Emit(OpCodes.Conv_U2);
                                    il.Emit(OpCodes.Stind_I2); // *(ushort*)dst = val
                                    break;
                                case 4:
                                    il.Emit(OpCodes.Conv_U4);
                                    il.Emit(OpCodes.Stind_I4); // *(uint*)dst = val
                                    break;
                                default:
                                    il.Emit(OpCodes.Stind_I8); // *(ulong*)dst = val
                                    break;
                            }
                            break;
                        case TypeKind.Type:
                            EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                            il.Emit(OpCodes.Conv_U4);
                            il.Emit(OpCodes.Stind_I4);
                            break;
                        case TypeKind.Float:
                            if (instr.Value2.Type.Size == 4)
                            {
                                EmitLoadFloat(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                                il.Emit(OpCodes.Stind_R4);
                            }
                            else
                            {
                                EmitLoadDouble(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                                il.Emit(OpCodes.Stind_R8);
                            }
                            break;
                        case TypeKind.Pointer:
                        case TypeKind.Interface:
                        case TypeKind.Function:
                            EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                            il.Emit(OpCodes.Conv_I);
                            il.Emit(OpCodes.Stind_I); // *(IntPtr*)dst = ptr
                            break;
                        default:
                            // Aggregate copy: cpblk(dst, src, byteCount)
                            EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                            il.Emit(OpCodes.Conv_I);
                            il.Emit(OpCodes.Ldc_I4, (int)instr.Value2.Type.Size);
                            il.Emit(OpCodes.Cpblk);
                            break;
                    }
                    break;
                }

                case InstructionType.InitializeUnion:
                    // Zero-fill union memory: initblk(dst, 0, byteCount)
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Ldc_I4, instr.Int);
                    il.Emit(OpCodes.Initblk);
                    break;

                case InstructionType.GetPointer:
                    // dst = (ulong)((nint)basePtr + (nint)((int)index * elementSize))
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I4);
                    il.Emit(OpCodes.Ldc_I4, instr.Int);
                    il.Emit(OpCodes.Mul);
                    il.Emit(OpCodes.Conv_I);
                    il.Emit(OpCodes.Add);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.GetStructPointer:
                    // dst = (ulong)((nint)structPtr + fieldOffset)
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    if (instr.Int != 0)
                    {
                        il.Emit(OpCodes.Conv_I);
                        il.Emit(OpCodes.Ldc_I4, instr.Int);
                        il.Emit(OpCodes.Conv_I);
                        il.Emit(OpCodes.Add);
                        il.Emit(OpCodes.Conv_U8);
                    }
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.Call:
                {
                    var callValues = instr.Value1.Values;
                    var callee = Program.Functions[instr.Index];

                    if ((callee.Source.Flags & FunctionFlags.Extern) != 0)
                    {
                        // Emit direct inline calli with native typed arguments (no Register* packing or wrapper call)
                        var externPtr = ProgramRunner.GetOrResolveExternPointer(callee);
                        if (externPtr == IntPtr.Zero)
                        {
                            return null;
                        }

                        var returnKind = ProgramRunner.GetCallTypeKind(callee.Source.ReturnType);
                        var nativeReturnType = ProgramRunner.GetNativeType(returnKind);
                        var argumentTypes = callValues.Length == 0 ? Type.EmptyTypes : new Type[callValues.Length];

                        for (var j = 0; j < callValues.Length; j++)
                        {
                            var arg = callValues[j];
                            var argKind = ProgramRunner.GetCallTypeKind(arg.Type);
                            argumentTypes[j] = ProgramRunner.GetNativeType(argKind);

                            switch (argKind)
                            {
                                case ProgramRunner.CallTypeKind.Bool:
                                case ProgramRunner.CallTypeKind.Byte:
                                    EmitLoadULong(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                                    il.Emit(OpCodes.Conv_U1);
                                    break;
                                case ProgramRunner.CallTypeKind.UShort:
                                    EmitLoadULong(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                                    il.Emit(OpCodes.Conv_U2);
                                    break;
                                case ProgramRunner.CallTypeKind.UInt:
                                    EmitLoadULong(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                                    il.Emit(OpCodes.Conv_U4);
                                    break;
                                case ProgramRunner.CallTypeKind.ULong:
                                    EmitLoadULong(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                                    break;
                                case ProgramRunner.CallTypeKind.Float:
                                    EmitLoadFloat(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                                    break;
                                case ProgramRunner.CallTypeKind.Double:
                                    EmitLoadDouble(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                                    break;
                                default:
                                    EmitLoadULong(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                                    il.Emit(OpCodes.Conv_I);
                                    break;
                            }
                        }

                        il.Emit(OpCodes.Ldc_I8, externPtr.ToInt64());
                        il.Emit(OpCodes.Conv_I);
                        il.EmitCalli(OpCodes.Calli, CallingConvention.Cdecl, nativeReturnType, argumentTypes);

                        switch (returnKind)
                        {
                            case ProgramRunner.CallTypeKind.Void:
                                break;
                            case ProgramRunner.CallTypeKind.Bool:
                            case ProgramRunner.CallTypeKind.Byte:
                            case ProgramRunner.CallTypeKind.UShort:
                            case ProgramRunner.CallTypeKind.UInt:
                            case ProgramRunner.CallTypeKind.IntPtr:
                                il.Emit(OpCodes.Conv_U8);
                                il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                                break;
                            case ProgramRunner.CallTypeKind.ULong:
                            case ProgramRunner.CallTypeKind.Float:
                            case ProgramRunner.CallTypeKind.Double:
                                il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                                break;
                        }
                        break;
                    }

                    EmitPackCallArgs(il, callValues, callArgsLocal, localKinds, valueLocals, stackPointerLocal, allocations);

                    if ((callee.Source.Flags & FunctionFlags.Compiler) != 0)
                    {
                        il.Emit(OpCodes.Ldc_I4, instr.Index);
                        EmitPushCallArgsPtr(il, callValues.Length, callArgsLocal);
                        il.Emit(OpCodes.Ldc_I4, callValues.Length);
                        il.Emit(OpCodes.Ldloc, fileIndexLocal);
                        il.Emit(OpCodes.Ldloc, lineLocal);
                        il.Emit(OpCodes.Ldloc, columnLocal);
                        il.Emit(OpCodes.Call, JitCallCompilerMethod);
                    }
                    else
                    {
                        il.Emit(OpCodes.Ldc_I4, instr.Index);
                        EmitPushCallArgsPtr(il, callValues.Length, callArgsLocal);
                        il.Emit(OpCodes.Ldc_I4, callValues.Length);
                        il.Emit(OpCodes.Call, JitCallMethod);
                    }

                    if (callee.Source?.ReturnType?.TypeKind == TypeKind.Void)
                    {
                        il.Emit(OpCodes.Pop);
                    }
                    else
                    {
                        EmitUnpackRegisterToLocal(il, instr.ValueIndex, localKinds[instr.ValueIndex], valueLocals, ref tempRegLocal);
                    }
                    break;
                }

                case InstructionType.CallFunctionPointer:
                {
                    var callValues = instr.Value2.Values;
                    EmitPackCallArgs(il, callValues, callArgsLocal, localKinds, valueLocals, stackPointerLocal, allocations);

                    var iface = (InterfaceAst)instr.Value1.Type;
                    var thunkIndex = ProgramRunner.RegisterNativeCallThunk(iface.ReturnType, callValues);
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I);
                    il.Emit(OpCodes.Ldc_I4, thunkIndex);
                    EmitPushCallArgsPtr(il, callValues.Length, callArgsLocal);
                    il.Emit(OpCodes.Ldc_I4, callValues.Length);
                    il.Emit(OpCodes.Call, JitCallFunctionPointerMethod);

                    if (iface.ReturnType?.TypeKind == TypeKind.Void)
                    {
                        il.Emit(OpCodes.Pop);
                    }
                    else
                    {
                        EmitUnpackRegisterToLocal(il, instr.ValueIndex, localKinds[instr.ValueIndex], valueLocals, ref tempRegLocal);
                    }
                    break;
                }

                case InstructionType.IntegerExtend:
                case InstructionType.IntegerTruncate:
                case InstructionType.IntegerToUnsignedIntegerExtend:
                case InstructionType.IntegerToUnsignedIntegerTruncate:
                    // Sign-extend from source width, then mask/zero-extend to target width
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitSignExtendFromSize(il, instr.Value1.Type.Size);
                    EmitZeroMaskToSize(il, instr.Value2.Type.Size);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.UnsignedIntegerToIntegerExtend:
                case InstructionType.UnsignedIntegerToIntegerTruncate:
                case InstructionType.UnsignedIntegerExtend:
                case InstructionType.UnsignedIntegerTruncate:
                    // Zero-extend/truncate directly to target width
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitZeroMaskToSize(il, instr.Value2.Type.Size);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.IntegerToFloatCast:
                    // Sign-extend source int, then convert to float32 (Conv_R4) or float64 (Conv_R8)
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitSignExtendFromSize(il, instr.Value1.Type.Size);
                    il.Emit(instr.Value2.Type.Size == 4 ? OpCodes.Conv_R4 : OpCodes.Conv_R8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.UnsignedIntegerToFloatCast:
                    // Conv_R_Un interprets the ulong as unsigned before converting to float32/float64
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_R_Un);
                    il.Emit(instr.Value2.Type.Size == 4 ? OpCodes.Conv_R4 : OpCodes.Conv_R8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatCast:
                    // Narrow double -> float (Conv_R4) or widen float -> double (Conv_R8)
                    if (instr.Value2.Type.Size == 4)
                    {
                        EmitLoadDouble(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                        il.Emit(OpCodes.Conv_R4);
                    }
                    else
                    {
                        EmitLoadFloat(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                        il.Emit(OpCodes.Conv_R8);
                    }
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatToIntegerCast:
                    // Truncate float/double to signed integer of target width, then zero-extend into ulong local
                    if (instr.Value1.Type.Size == 4)
                    {
                        EmitLoadFloat(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    }
                    else
                    {
                        EmitLoadDouble(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    }
                    switch (instr.Value2.Type.Size)
                    {
                        case 1:
                            il.Emit(OpCodes.Conv_I1);
                            il.Emit(OpCodes.Conv_U1);
                            il.Emit(OpCodes.Conv_U8);
                            break;
                        case 2:
                            il.Emit(OpCodes.Conv_I2);
                            il.Emit(OpCodes.Conv_U2);
                            il.Emit(OpCodes.Conv_U8);
                            break;
                        case 8:
                            il.Emit(OpCodes.Conv_I8);
                            break;
                        default:
                            il.Emit(OpCodes.Conv_I4);
                            il.Emit(OpCodes.Conv_U4);
                            il.Emit(OpCodes.Conv_U8);
                            break;
                    }
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatToUnsignedIntegerCast:
                    if (instr.Value1.Type.Size == 4)
                    {
                        EmitLoadFloat(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    }
                    else
                    {
                        EmitLoadDouble(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    }
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.GetUnionPointer:
                case InstructionType.PointerCast:
                case InstructionType.PointerToIntegerCast:
                case InstructionType.IntegerToPointerCast:
                case InstructionType.IntegerToEnumCast:
                    // Bit-preserving copy (no-op cast at runtime)
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.IsNull:
                    // dst = (ptr == 0UL) ? 1UL : 0UL
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Ldc_I8, 0L);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.IsNotNull:
                    // dst = (ptr >u 0UL) ? 1UL : 0UL
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Ldc_I8, 0L);
                    il.Emit(OpCodes.Cgt_Un);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.Not:
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    if (instr.Value1.Type.TypeKind == TypeKind.Boolean)
                    {
                        // dst = ((byte)val == 0) ? 1UL : 0UL
                        il.Emit(OpCodes.Conv_U1);
                        il.Emit(OpCodes.Ldc_I4_0);
                        il.Emit(OpCodes.Ceq);
                        il.Emit(OpCodes.Conv_U8);
                    }
                    else
                    {
                        il.Emit(OpCodes.Not);
                        EmitZeroMaskToSize(il, instr.Value1.Type.Size);
                    }
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.IntegerNegate:
                    // Sign-extend, negate, and mask back to operand width
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitSignExtendFromSize(il, instr.Value1.Type.Size);
                    il.Emit(OpCodes.Neg);
                    EmitZeroMaskToSize(il, instr.Value1.Type.Size);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatNegate:
                    if (instr.Value1.Type.Size == 4)
                    {
                        EmitLoadFloat(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    }
                    else
                    {
                        EmitLoadDouble(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    }
                    il.Emit(OpCodes.Neg);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.And:
                    // Logical AND: (((byte)lhs >u 0) & ((byte)rhs >u 0))
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_U1);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Cgt_Un);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_U1);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Cgt_Un);
                    il.Emit(OpCodes.And);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.Or:
                    // Logical OR: (((byte)lhs >u 0) | ((byte)rhs >u 0))
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_U1);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Cgt_Un);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_U1);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Cgt_Un);
                    il.Emit(OpCodes.Or);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.BitwiseAnd:
                    EmitBinaryU64(il, OpCodes.And, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.BitwiseOr:
                    EmitBinaryU64(il, OpCodes.Or, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.Xor:
                    EmitBinaryU64(il, OpCodes.Xor, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.PointerEquals:
                case InstructionType.IntegerEquals:
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.PointerNotEquals:
                case InstructionType.IntegerNotEquals:
                    // CIL has no Cneq opcode: emit (lhs == rhs) == 0
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatEquals:
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatNotEquals:
                    // (lhs == rhs) == 0 (returns 1 for NaN != NaN, matching IEEE 754)
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.IntegerGreaterThan:
                    EmitSignedCompare(il, instr, OpCodes.Cgt, invert: false, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.IntegerGreaterThanOrEqual:
                    // CIL has no Cge opcode: emit !(lhs < rhs)
                    EmitSignedCompare(il, instr, OpCodes.Clt, invert: true, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.IntegerLessThan:
                    EmitSignedCompare(il, instr, OpCodes.Clt, invert: false, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.IntegerLessThanOrEqual:
                    // CIL has no Cle opcode: emit !(lhs > rhs)
                    EmitSignedCompare(il, instr, OpCodes.Cgt, invert: true, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.UnsignedIntegerGreaterThan:
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Cgt_Un);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.UnsignedIntegerGreaterThanOrEqual:
                    // !(lhs <u rhs)
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Clt_Un);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.UnsignedIntegerLessThan:
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Clt_Un);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.UnsignedIntegerLessThanOrEqual:
                    // !(lhs >u rhs)
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Cgt_Un);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatGreaterThan:
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Cgt);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatGreaterThanOrEqual:
                    // Clt_Un returns 1 if lhs < rhs OR either is NaN, so !(lhs <un rhs) returns 0 on NaN (IEEE >=)
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Clt_Un);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatLessThan:
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Clt);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatLessThanOrEqual:
                    // Cgt_Un returns 1 if lhs > rhs OR either is NaN, so !(lhs >un rhs) returns 0 on NaN (IEEE <=)
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Cgt_Un);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Ceq);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.PointerAdd:
                case InstructionType.PointerSubtract:
                {
                    // dst = (ulong)((nint)ptr +/- (nint)((int)index * pointedSize))
                    var pointedSize = (int)((PointerType)instr.Value1.Type).PointedType.Size;
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I4);
                    il.Emit(OpCodes.Ldc_I4, pointedSize);
                    il.Emit(OpCodes.Mul);
                    il.Emit(OpCodes.Conv_I);
                    il.Emit(instr.Type == InstructionType.PointerAdd ? OpCodes.Add : OpCodes.Sub);
                    il.Emit(OpCodes.Conv_U8);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;
                }

                case InstructionType.IntegerAdd:
                    EmitBinaryU64(il, OpCodes.Add, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.IntegerSubtract:
                    EmitBinaryU64(il, OpCodes.Sub, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.IntegerMultiply:
                    EmitBinaryU64(il, OpCodes.Mul, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.IntegerDivide:
                    EmitBinaryU64(il, OpCodes.Div, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.UnsignedIntegerDivide:
                    EmitBinaryU64(il, OpCodes.Div_Un, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.IntegerModulus:
                    EmitBinaryU64(il, OpCodes.Rem, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.UnsignedIntegerModulus:
                    EmitBinaryU64(il, OpCodes.Rem_Un, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    break;

                case InstructionType.FloatAdd:
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Add);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatSubtract:
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Sub);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatMultiply:
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Mul);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.FloatDivide:
                    EmitLoadFloatPair(il, instr, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Div);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.ShiftRight:
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I4);
                    il.Emit(OpCodes.Shr_Un);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.ShiftLeft:
                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I4);
                    il.Emit(OpCodes.Shl);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;

                case InstructionType.RotateRight:
                case InstructionType.RotateLeft:
                {
                    tempU64Local ??= il.DeclareLocal(typeof(ulong));
                    tempI32Local ??= il.DeclareLocal(typeof(int));
                    var maskSize = (int)instr.Value1.Type.Size * 8;
                    var isRight = instr.Type == InstructionType.RotateRight;

                    EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Stloc, tempU64Local);
                    EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
                    il.Emit(OpCodes.Conv_I4);
                    il.Emit(OpCodes.Stloc, tempI32Local);

                    // (lhs >> r) | (lhs << (maskSize - r))  (or swapped for RotateLeft)
                    il.Emit(OpCodes.Ldloc, tempU64Local);
                    il.Emit(OpCodes.Ldloc, tempI32Local);
                    il.Emit(isRight ? OpCodes.Shr_Un : OpCodes.Shl);

                    il.Emit(OpCodes.Ldloc, tempU64Local);
                    il.Emit(OpCodes.Ldc_I4, maskSize);
                    il.Emit(OpCodes.Ldloc, tempI32Local);
                    il.Emit(OpCodes.Sub);
                    il.Emit(isRight ? OpCodes.Shl : OpCodes.Shr_Un);

                    il.Emit(OpCodes.Or);
                    il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
                    break;
                }

                case InstructionType.DebugSetLocation:
                    if (hasCompilerCall)
                    {
                        var source = instr.Source;
                        il.Emit(OpCodes.Ldc_I4, source.FileIndex);
                        il.Emit(OpCodes.Stloc, fileIndexLocal);
                        il.Emit(OpCodes.Ldc_I4, (int)source.Line);
                        il.Emit(OpCodes.Stloc, lineLocal);
                        il.Emit(OpCodes.Ldc_I4, (int)source.Column);
                        il.Emit(OpCodes.Stloc, columnLocal);
                    }
                    break;

                case InstructionType.DebugDeclareParameter:
                case InstructionType.DebugDeclareVariable:
                case InstructionType.None:
                    break;

                default:
                    return null;
            }
        }

        return method.CreateDelegate<CompiledFunction>();
    }

    private static ValueKind GetValueKind(InstructionValue value, ValueKind[] localKinds)
    {
        if (value.ValueType == InstructionValueType.Value)
        {
            return localKinds[value.ValueIndex];
        }
        if (value.Type?.TypeKind == TypeKind.Float && (value.ValueType == InstructionValueType.Argument || value.ValueType == InstructionValueType.Constant))
        {
            return value.Type.Size == 4 ? ValueKind.Float : ValueKind.Double;
        }
        return ValueKind.ULong;
    }

    // Pushes an InstructionValue onto the evaluation stack as a 64-bit ulong
    private static void EmitLoadULong(ILGenerator il, InstructionValue value, ValueKind[] localKinds, LocalBuilder[] valueLocals, LocalBuilder stackPointerLocal, ReadOnlySpan<Allocation> allocations)
    {
        switch (value.ValueType)
        {
            case InstructionValueType.Value:
                il.Emit(OpCodes.Ldloc, valueLocals[value.ValueIndex]);
                break;

            case InstructionValueType.Allocation:
                if (value.Global)
                {
                    // Bake fixed global address directly as an immediate constant when safe; otherwise call JitGetGlobal (e.g. __type_table)
                    if (ProgramRunner.TryGetStaticGlobalPointer(value.ValueIndex, out var globalPtr))
                    {
                        il.Emit(OpCodes.Ldc_I8, globalPtr.ToInt64());
                    }
                    else
                    {
                        il.Emit(OpCodes.Ldc_I4, value.ValueIndex);
                        il.Emit(OpCodes.Call, JitGetGlobalMethod);
                        il.Emit(OpCodes.Conv_U8);
                    }
                }
                else
                {
                    // Local stack variable address: (ulong)(stackPointer + allocation.Offset)
                    var offset = (int)allocations[value.ValueIndex].Offset;
                    il.Emit(OpCodes.Ldloc, stackPointerLocal);
                    if (offset != 0)
                    {
                        il.Emit(OpCodes.Ldc_I4, offset);
                        il.Emit(OpCodes.Conv_I);
                        il.Emit(OpCodes.Add);
                    }
                    il.Emit(OpCodes.Conv_U8);
                }
                break;

            case InstructionValueType.Argument:
                // Read args[ValueIndex].ULong from arg0 (Register* args)
                il.Emit(OpCodes.Ldarg_0);
                if (value.ValueIndex > 0)
                {
                    il.Emit(OpCodes.Ldc_I4, value.ValueIndex * sizeof(Register));
                    il.Emit(OpCodes.Add);
                }
                il.Emit(OpCodes.Ldind_I8);
                break;

            case InstructionValueType.Constant:
            {
                // Pre-resolve constant at JIT time and bake it as an immediate int64
                var reg = ProgramRunner.GetConstant(value);
                il.Emit(OpCodes.Ldc_I8, (long)reg.ULong);
                break;
            }

            case InstructionValueType.Null:
                il.Emit(OpCodes.Ldc_I8, 0L);
                break;

            case InstructionValueType.TypeIndex:
                il.Emit(OpCodes.Ldc_I8, (long)value.ValueIndex);
                break;

            case InstructionValueType.TypeInfo:
                il.Emit(OpCodes.Ldc_I8, TypeTable.GetTypeInfo(value.ValueIndex).ToInt64());
                break;

            case InstructionValueType.SizeOf:
                il.Emit(OpCodes.Ldc_I8, (long)TypeTable.Types[value.ValueIndex].Size);
                break;

            case InstructionValueType.Function:
                il.Emit(OpCodes.Ldc_I8, ProgramRunner.CreateFunctionPointer(Program.Functions[value.ValueIndex]).ToInt64());
                break;

            case InstructionValueType.FileName:
                il.Emit(OpCodes.Ldc_I8, BuildSettings.FileNames[value.ValueIndex].ToInt64());
                break;

            default:
                il.Emit(OpCodes.Ldc_I8, 0L);
                break;
        }
    }

    private static void EmitLoadFloat(ILGenerator il, InstructionValue value, ValueKind[] localKinds, LocalBuilder[] valueLocals, LocalBuilder stackPointerLocal, ReadOnlySpan<Allocation> allocations)
    {
        switch (value.ValueType)
        {
            case InstructionValueType.Value:
                il.Emit(OpCodes.Ldloc, valueLocals[value.ValueIndex]);
                break;

            case InstructionValueType.Argument:
                il.Emit(OpCodes.Ldarg_0);
                if (value.ValueIndex > 0)
                {
                    il.Emit(OpCodes.Ldc_I4, value.ValueIndex * sizeof(Register));
                    il.Emit(OpCodes.Add);
                }
                il.Emit(OpCodes.Ldind_R4);
                break;

            case InstructionValueType.Constant:
                il.Emit(OpCodes.Ldc_R4, ProgramRunner.GetConstant(value).Float);
                break;

            default:
                il.Emit(OpCodes.Ldc_R4, 0.0f);
                break;
        }
    }

    private static void EmitLoadDouble(ILGenerator il, InstructionValue value, ValueKind[] localKinds, LocalBuilder[] valueLocals, LocalBuilder stackPointerLocal, ReadOnlySpan<Allocation> allocations)
    {
        switch (value.ValueType)
        {
            case InstructionValueType.Value:
                il.Emit(OpCodes.Ldloc, valueLocals[value.ValueIndex]);
                break;

            case InstructionValueType.Argument:
                il.Emit(OpCodes.Ldarg_0);
                if (value.ValueIndex > 0)
                {
                    il.Emit(OpCodes.Ldc_I4, value.ValueIndex * sizeof(Register));
                    il.Emit(OpCodes.Add);
                }
                il.Emit(OpCodes.Ldind_R8);
                break;

            case InstructionValueType.Constant:
                il.Emit(OpCodes.Ldc_R8, ProgramRunner.GetConstant(value).Double);
                break;

            default:
                il.Emit(OpCodes.Ldc_R8, 0.0);
                break;
        }
    }

    private static void EmitLoadFloatPair(ILGenerator il, in Instruction instr, ValueKind[] localKinds, LocalBuilder[] valueLocals, LocalBuilder stackPointerLocal, ReadOnlySpan<Allocation> allocations)
    {
        if (instr.Value1.Type.Size == 4)
        {
            EmitLoadFloat(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
            EmitLoadFloat(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
        }
        else
        {
            EmitLoadDouble(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
            EmitLoadDouble(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
        }
    }

    private static void EmitBinaryU64(ILGenerator il, OpCode op, in Instruction instr, ValueKind[] localKinds, LocalBuilder[] valueLocals, LocalBuilder stackPointerLocal, ReadOnlySpan<Allocation> allocations)
    {
        EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
        EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
        il.Emit(op);
        il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
    }

    private static void EmitSignedCompare(ILGenerator il, in Instruction instr, OpCode cmpOp, bool invert, ValueKind[] localKinds, LocalBuilder[] valueLocals, LocalBuilder stackPointerLocal, ReadOnlySpan<Allocation> allocations)
    {
        var size = instr.Value1.Type.Size;
        EmitLoadULong(il, instr.Value1, localKinds, valueLocals, stackPointerLocal, allocations);
        EmitSignExtendFromSize(il, size);
        EmitLoadULong(il, instr.Value2, localKinds, valueLocals, stackPointerLocal, allocations);
        EmitSignExtendFromSize(il, size);
        il.Emit(cmpOp);
        if (invert)
        {
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ceq);
        }
        il.Emit(OpCodes.Conv_U8);
        il.Emit(OpCodes.Stloc, valueLocals[instr.ValueIndex]);
    }

    // Sign-extends the low `size` bytes of a ulong on the stack to int32 (for size 1/2/4) or keeps int64 (for size 8)
    private static void EmitSignExtendFromSize(ILGenerator il, uint size)
    {
        switch (size)
        {
            case 1:
                il.Emit(OpCodes.Conv_I1);
                break;
            case 2:
                il.Emit(OpCodes.Conv_I2);
                break;
            case 4:
                il.Emit(OpCodes.Conv_I4);
                break;
            case 8:
                break;
            default:
                il.Emit(OpCodes.Conv_I4);
                break;
        }
    }

    // Zero-masks the top of stack to `size` bytes and widens back to ulong (matching Register's zeroed upper bytes)
    private static void EmitZeroMaskToSize(ILGenerator il, uint size)
    {
        switch (size)
        {
            case 1:
                il.Emit(OpCodes.Conv_U1);
                il.Emit(OpCodes.Conv_U8);
                break;
            case 2:
                il.Emit(OpCodes.Conv_U2);
                il.Emit(OpCodes.Conv_U8);
                break;
            case 4:
                il.Emit(OpCodes.Conv_U4);
                il.Emit(OpCodes.Conv_U8);
                break;
            case 8:
                il.Emit(OpCodes.Conv_I8);
                break;
            default:
                il.Emit(OpCodes.Conv_U4);
                il.Emit(OpCodes.Conv_U8);
                break;
        }
    }

    // Packs outgoing call arguments into the reusable stackalloc buffer: callArgs[j] = arg[j]
    private static void EmitPackCallArgs(ILGenerator il, InstructionValue[] callValues, LocalBuilder callArgsLocal, ValueKind[] localKinds, LocalBuilder[] valueLocals, LocalBuilder stackPointerLocal, ReadOnlySpan<Allocation> allocations)
    {
        for (var j = 0; j < callValues.Length; j++)
        {
            var arg = callValues[j];
            var kind = GetValueKind(arg, localKinds);

            il.Emit(OpCodes.Ldloc, callArgsLocal);
            if (j > 0)
            {
                il.Emit(OpCodes.Ldc_I4, j * sizeof(Register));
                il.Emit(OpCodes.Add);
            }

            if (kind == ValueKind.Float)
            {
                // Duplicate &callArgs[j], zero all 8 bytes first, then store 4-byte float at offset 0
                il.Emit(OpCodes.Dup);
                il.Emit(OpCodes.Ldc_I8, 0L);
                il.Emit(OpCodes.Stind_I8);
                EmitLoadFloat(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                il.Emit(OpCodes.Stind_R4);
            }
            else if (kind == ValueKind.Double)
            {
                EmitLoadDouble(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                il.Emit(OpCodes.Stind_R8);
            }
            else
            {
                EmitLoadULong(il, arg, localKinds, valueLocals, stackPointerLocal, allocations);
                il.Emit(OpCodes.Stind_I8);
            }
        }
    }

    // Pushes callArgsLocal if argCount > 0, or null pointer ((Register*)0) otherwise
    private static void EmitPushCallArgsPtr(ILGenerator il, int argCount, LocalBuilder callArgsLocal)
    {
        if (argCount > 0)
        {
            il.Emit(OpCodes.Ldloc, callArgsLocal);
        }
        else
        {
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Conv_I);
        }
    }

    // Pops a returned Register struct from the stack and extracts its ulong/float/double payload into valueLocals[valueIndex]
    private static void EmitUnpackRegisterToLocal(ILGenerator il, int valueIndex, ValueKind kind, LocalBuilder[] valueLocals, ref LocalBuilder tempRegLocal)
    {
        tempRegLocal ??= il.DeclareLocal(typeof(Register));
        il.Emit(OpCodes.Stloc, tempRegLocal);
        il.Emit(OpCodes.Ldloca, tempRegLocal);
        if (kind == ValueKind.Float)
        {
            il.Emit(OpCodes.Ldind_R4);
        }
        else if (kind == ValueKind.Double)
        {
            il.Emit(OpCodes.Ldind_R8);
        }
        else
        {
            il.Emit(OpCodes.Ldind_I8);
        }
        il.Emit(OpCodes.Stloc, valueLocals[valueIndex]);
    }

    // Emits: stackBlock.Cursor = stackCursor;
    private static void EmitRestoreStack(ILGenerator il, LocalBuilder stackBlockLocal, LocalBuilder stackCursorLocal)
    {
        if (stackBlockLocal != null)
        {
            il.Emit(OpCodes.Ldloc, stackBlockLocal);
            il.Emit(OpCodes.Ldloc, stackCursorLocal);
            il.Emit(OpCodes.Stfld, MemoryBlockCursorField);
        }
    }
}
