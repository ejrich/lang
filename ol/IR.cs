using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ol;

public static class Program
{
    public static FunctionIR RuntimeInit { get; set; }
    public static List<FunctionIR> Functions { get; } = new();
    public static List<InstructionValue> Constants { get; } = new();
    public static List<GlobalVariable> GlobalVariables { get; } = new();
}

public class FunctionIR
{
    public int Writing;
    public volatile bool Written;
    public bool Executing { get; set; }
    public uint StackSize { get; set; }
    public int ValueCount { get; set; }
    public int PointerOffset { get; set; }
    public bool SaveStack { get; set; }
    public InstructionValue CompoundReturnAllocation { get; set; }
    public IFunction Source { get; set; }
    public List<Allocation> Allocations { get; set; }
    public List<InstructionValue> Pointers { get; set; }
    public List<Instruction> Instructions { get; set; }
    public List<BasicBlock> BasicBlocks { get; set; }
    public IntPtr FunctionPointer { get; set; }
    public CompiledFunction CompiledFunction;
    public int ExecutionCount;
    public byte JitState; // 0 = not compiled, 1 = compiled, 2 = bailout
    public bool HasLoop;
}

public class GlobalVariable
{
    public string Name { get; set; }
    public int? FileIndex { get; set; }
    public uint Line { get; set; }
    public uint Size { get; set; }
    public bool Array { get; set; }
    public uint ArrayLength { get; set; }
    public IType Type { get; set; }
    public InstructionValue InitialValue { get; set; }
    public InstructionValue Pointer { get; set; }
}

public class Allocation
{
    public int Index { get; set; }
    public uint Offset { get; set; }
    public uint Size { get; set; }
    public bool Array { get; set; }
    public uint ArrayLength { get; set; }
    public IType Type { get; set; }
}

public class BasicBlock
{
    public int Index { get; set; }
    public int Location { get; set; }
}

public struct Instruction
{
    public InstructionType Type;
    public bool Flag;
    public int ValueIndex;

    // Used for Call, GetPointer, GetStructPointer, and debug locations
    public int Index;
    public int Int;

    public IAst Source;
    public IScope Scope;
    public string String;
    public IType LoadType;

    public InstructionValue Value1;
    public InstructionValue Value2;
}

public class InstructionValue
{
    public InstructionValueType ValueType { get; set; }

    public int ValueIndex { get; set; }
    public IType Type { get; set; }
    public bool Global { get; set; }

    // For constant values
    public Constant ConstantValue { get; set; }
    public ConstantString ConstantString { get; set; }
    public bool UseRawString { get; set; }
    public bool HasCachedRegister;
    public Register CachedRegister;

    // For calls and constant structs/arrays
    public InstructionValue[] Values { get; set; }
    public uint ArrayLength { get; set; }

    // For Jumps
    public BasicBlock JumpBlock { get; set; }
}

public class ConstantString
{
    public string Value { get; set; }
    public IntPtr RawPointer { get; set; }
    public IntPtr Pointer { get; set; }
}

[StructLayout(LayoutKind.Explicit)]
public struct Constant
{
    [FieldOffset(0)] public bool Boolean;
    [FieldOffset(0)] public long Integer;
    [FieldOffset(0)] public ulong UnsignedInteger;
    [FieldOffset(0)] public double Double;
}

public enum InstructionType : byte
{
    None = 0,
    Jump,
    ConditionalJump,
    Return,
    ReturnVoid,
    Load,
    LoadPointer,
    Store,
    InitializeUnion,
    GetPointer,
    GetStructPointer,
    GetUnionPointer,
    Call,
    CallFunctionPointer,
    SystemCall,
    InlineAssembly,
    IntegerExtend,
    UnsignedIntegerToIntegerExtend,
    UnsignedIntegerExtend,
    IntegerToUnsignedIntegerExtend,
    IntegerTruncate,
    UnsignedIntegerToIntegerTruncate,
    UnsignedIntegerTruncate,
    IntegerToUnsignedIntegerTruncate,
    IntegerToFloatCast,
    UnsignedIntegerToFloatCast,
    FloatCast,
    FloatToIntegerCast,
    FloatToUnsignedIntegerCast,
    PointerCast,
    PointerToIntegerCast,
    IntegerToPointerCast,
    IntegerToEnumCast,
    AllocateArray,
    IsNull,
    IsNotNull,
    Not,
    IntegerNegate,
    FloatNegate,
    And,
    Or,
    BitwiseAnd,
    BitwiseOr,
    Xor,
    PointerEquals,
    IntegerEquals,
    FloatEquals,
    PointerNotEquals,
    IntegerNotEquals,
    FloatNotEquals,
    IntegerGreaterThan,
    UnsignedIntegerGreaterThan,
    FloatGreaterThan,
    IntegerGreaterThanOrEqual,
    UnsignedIntegerGreaterThanOrEqual,
    FloatGreaterThanOrEqual,
    IntegerLessThan,
    UnsignedIntegerLessThan,
    FloatLessThan,
    IntegerLessThanOrEqual,
    UnsignedIntegerLessThanOrEqual,
    FloatLessThanOrEqual,
    PointerAdd,
    IntegerAdd,
    FloatAdd,
    PointerSubtract,
    IntegerSubtract,
    FloatSubtract,
    IntegerMultiply,
    FloatMultiply,
    IntegerDivide,
    UnsignedIntegerDivide,
    FloatDivide,
    IntegerModulus,
    UnsignedIntegerModulus,
    ShiftRight,
    ShiftLeft,
    RotateRight,
    RotateLeft,
    DebugSetLocation,
    DebugDeclareParameter,
    DebugDeclareVariable
}

public enum InstructionValueType
{
    Value,
    Allocation,
    Argument,
    Constant,
    Null,
    Type,
    TypeIndex,
    TypeInfo,
    SizeOf,
    Function,
    BasicBlock,
    CallArguments,
    ConstantStruct,
    ConstantArray,
    ConstantUnion,
    FileName
}
