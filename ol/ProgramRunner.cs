using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace ol;

[StructLayout(LayoutKind.Explicit, Size=8)]
public struct Register
{
    [FieldOffset(0)] public bool Bool;
    [FieldOffset(0)] public sbyte SByte;
    [FieldOffset(0)] public byte Byte;
    [FieldOffset(0)] public short Short;
    [FieldOffset(0)] public ushort UShort;
    [FieldOffset(0)] public int Integer;
    [FieldOffset(0)] public uint UInteger;
    [FieldOffset(0)] public long Long;
    [FieldOffset(0)] public ulong ULong;
    [FieldOffset(0)] public float Float;
    [FieldOffset(0)] public double Double;
    [FieldOffset(0)] public IntPtr Pointer;
}

public static unsafe class ProgramRunner
{
    private static readonly ModuleBuilder ModuleBuilder;

    private static readonly Dictionary<string, IntPtr> LibraryPointers = new();
    private static readonly Dictionary<string, Dictionary<string, IntPtr>> LibraryFunctionPointers = new();
    private static readonly Dictionary<IntPtr, FunctionIR> ManagedFunctionPointers = new();
    private static readonly Dictionary<ulong, NativeCallThunk> NativeCallThunks = new();
    private static readonly Dictionary<string, NativeCallThunk> LargeNativeCallThunks = new();
    private static readonly List<NativeCallThunk> JitNativeThunks = new();
    private static readonly List<IntPtr> Globals = new();
    #if _LINUX
    private static readonly IntPtr EnvironmentVariablesPointer;
    #endif

    private static int _typeTableVersion;
    private static int _typeTableIndex = -1;
    private static IntPtr _typeTablePointer;

    private const int AssemblyPageSize = 65536;
    private static IntPtr _assemblyPagePointer;
    private static int _assemblyPageCursor;
    private static int _assemblyPageSize;


    static ProgramRunner()
    {
        var assemblyName = new AssemblyName("Runner");
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(assemblyName, AssemblyBuilderAccess.RunAndCollect);
        ModuleBuilder = assemblyBuilder.DefineDynamicModule("Runner");

        #if _LINUX
        var environmentVariables = Environment.GetEnvironmentVariables();
        var environmentVariablePointers = new IntPtr[environmentVariables.Count + 1];
        var i = 0;
        foreach (DictionaryEntry variable in environmentVariables)
        {
            var value = $"{variable.Key}={variable.Value}";
            environmentVariablePointers[i++] = Allocator.AllocateString(value);
        }
        environmentVariablePointers[^1] = IntPtr.Zero;

        var environmentVariablesArraySize = environmentVariablePointers.Length * sizeof(IntPtr);
        EnvironmentVariablesPointer = Allocator.Allocate(environmentVariablesArraySize);

        fixed (IntPtr* pointer = &environmentVariablePointers[0])
        {
            Buffer.MemoryCopy(pointer, EnvironmentVariablesPointer.ToPointer(), environmentVariablesArraySize, environmentVariablesArraySize);
        }
        #endif
    }

    private static void UpdateTypeTable()
    {
        if (_typeTablePointer != IntPtr.Zero && TypeTable.TryGetTypeTableSnapshot(ref _typeTableVersion, out var typeInfosArray))
        {
            var arraySize = typeInfosArray.Length * sizeof(IntPtr);
            var typeTableArrayPointer = Allocator.Allocate(arraySize);
            fixed (IntPtr* pointer = &typeInfosArray[0])
            {
                Buffer.MemoryCopy(pointer, typeTableArrayPointer.ToPointer(), arraySize, arraySize);
            }

            *(ArrayStruct*)_typeTablePointer = new ArrayStruct {Length = typeInfosArray.Length, Data = typeTableArrayPointer};
        }
    }

    public static void AddGlobalVariable(GlobalVariable variable)
    {
        var pointer = Allocator.Allocate(variable.Size);
        var index = Globals.Count;
        Globals.Add(pointer);

        if (_typeTablePointer == IntPtr.Zero && variable.Name == "__type_table")
        {
            _typeTablePointer = pointer;
            _typeTableIndex = index;
        }
        #if _LINUX
        else if (variable.Name == "__environment_variables_pointer")
        {
            fixed (IntPtr* p = &EnvironmentVariablesPointer)
            {
                Buffer.MemoryCopy(p, pointer.ToPointer(), 8, 8);
            }
        }
        #endif
        else if (variable.InitialValue != null)
        {
            InitializeGlobalVariable(pointer, variable.InitialValue);
        }
    }

    private static void InitializeGlobalVariable(IntPtr pointer, InstructionValue value)
    {
        switch (value?.ValueType)
        {
            case InstructionValueType.Value:
                var globalPointer = Globals[value.ValueIndex];
                *(IntPtr*)pointer = globalPointer;
                break;
            case InstructionValueType.Constant:
                var constant = GetConstant(value);
                switch (value.Type.TypeKind)
                {
                    case TypeKind.Boolean:
                        *(byte*)pointer = constant.Byte;
                        break;
                    case TypeKind.Integer:
                    case TypeKind.Enum:
                    case TypeKind.Type:
                        switch (value.Type.Size)
                        {
                            case 1:
                                *(byte*)pointer = constant.Byte;
                                break;
                            case 2:
                                *(ushort*)pointer = constant.UShort;
                                break;
                            case 4:
                                *(uint*)pointer = constant.UInteger;
                                break;
                            case 8:
                                *(ulong*)pointer = constant.ULong;
                                break;
                        }
                        break;
                    case TypeKind.Float:
                        if (value.Type.Size == 4)
                        {
                            *(float*)pointer = constant.Float;
                        }
                        else
                        {
                            *(double*)pointer = constant.Double;
                        }
                        break;
                    case TypeKind.String:
                        Buffer.MemoryCopy(constant.Pointer.ToPointer(), pointer.ToPointer(), Allocator.StringLength, Allocator.StringLength);
                        break;
                }
                break;
            case InstructionValueType.Null:
                *(IntPtr*)pointer = IntPtr.Zero;
                break;
            case InstructionValueType.TypeIndex:
                *(int*)pointer = value.ValueIndex;
                break;
            case InstructionValueType.SizeOf:
                *(uint*)pointer = TypeTable.Types[value.ValueIndex].Size;
                break;
            case InstructionValueType.ConstantStruct:
                var structDef = (StructAst)value.Type;
                for (var i = 0; i < value.Values.Length; i++)
                {
                    var field = structDef.Fields[i];
                    var fieldPointer = pointer + (int)field.Offset;
                    InitializeGlobalVariable(fieldPointer, value.Values[i]);
                }
                break;
            case InstructionValueType.ConstantArray:
                var size = (int)value.Type.Size;
                if (value.Values == null)
                {
                    var length = size * (int)value.ArrayLength;
                    ClearMemory(pointer, length);
                }
                else
                {
                    var i = 0;
                    for (; i < value.Values.Length; i++)
                    {
                        var arrayPointer = pointer + i * size;
                        InitializeGlobalVariable(arrayPointer, value.Values[i]);
                    }

                    if (value.ArrayLength > value.Values.Length)
                    {
                        var length = size * (int)(value.ArrayLength - i);
                        ClearMemory(pointer + i * size, length);
                    }
                }
                break;
            case InstructionValueType.ConstantUnion:
                ClearMemory(pointer, (int)value.Type.Size);
                break;
        }
    }

    public static void RunProgram(FunctionIR function, IAst source)
    {
        try
        {
            var returnRegister = ExecuteFunction(function);
        }
        catch (Exception e)
        {
            ErrorReporter.Report("Internal compiler error running program", source);
            #if DEBUG
            Console.WriteLine(e);
            #endif
        }
    }

    public static bool ExecuteCondition(FunctionIR function, IAst source)
    {
        try
        {
            var returnRegister = ExecuteFunction(function);
            return returnRegister.Bool;
        }
        catch (Exception e)
        {
            ErrorReporter.Report("Internal compiler error executing condition", source);
            #if DEBUG
            Console.WriteLine(e);
            #endif
            return false;
        }
    }

    public static string ExecuteInsert(FunctionIR function, IAst source)
    {
        try
        {
            var returnRegister = ExecuteFunction(function);
            var code = *(String*)returnRegister.Pointer;
            return Marshal.PtrToStringAnsi(code.Data, (int)code.Length);
        }
        catch (Exception e)
        {
            ErrorReporter.Report("Internal compiler error executing insert code", source);
            #if DEBUG
            Console.WriteLine(e);
            #endif
            return string.Empty;
        }
    }

    private static BuildTarget ResolveTarget(uint targetId, int fileIndex, uint line, uint column)
    {
        var target = BuildSettings.GetTarget(targetId);
        if (target == null)
        {
            ErrorReporter.Report($"Invalid build target '{targetId}'", fileIndex, line, column);
        }
        return target;
    }

    private static uint CreateTarget(String name, byte outputType)
    {
        var nameString = Marshal.PtrToStringAnsi(name.Data, (int)name.Length);
        var target = BuildSettings.CreateTarget(nameString, (OutputType)outputType);
        return target.Id;
    }

    private static void SetLinker(BuildTarget target, byte linker)
    {
        target.Linker = (LinkerType)linker;
    }

    private static void SetOutputType(BuildTarget target, byte type)
    {
        target.OutputType = (OutputType)type;
    }

    private static void SetOutputName(BuildTarget target, String name)
    {
        target.Name = Marshal.PtrToStringAnsi(name.Data, (int)name.Length);
    }

    private static void SetEntryPoint(BuildTarget target, String name)
    {
        target.EntryPointName = Marshal.PtrToStringAnsi(name.Data, (int)name.Length);
        target.EntryPoint = null;
    }

    private static void SetEntryPoint(BuildTarget target, IntPtr functionPointer, int fileIndex, uint line, uint column)
    {
        if (functionPointer == IntPtr.Zero)
        {
            ErrorReporter.Report("Attempted to set entry point to a null function", fileIndex, line, column);
            return;
        }

        var function = *(Messages.Function*)functionPointer;
        var handle = GCHandle.FromIntPtr(function.Source);
        if (handle.Target is FunctionAst functionAst)
        {
            target.EntryPoint = functionAst;
            target.EntryPointName = functionAst.Name;
        }
        else
        {
            ErrorReporter.Report("Entry point must be a regular function", fileIndex, line, column);
        }
    }

    private static void AddExport(BuildTarget target, String name)
    {
        var nameString = Marshal.PtrToStringAnsi(name.Data, (int)name.Length);
        if (!target.ExportNames.Contains(nameString))
        {
            target.ExportNames.Add(nameString);
        }
    }

    private static void AddExport(BuildTarget target, IntPtr functionPointer, int fileIndex, uint line, uint column)
    {
        if (functionPointer == IntPtr.Zero)
        {
            ErrorReporter.Report("Attempted to export a null function", fileIndex, line, column);
            return;
        }

        var function = *(Messages.Function*)functionPointer;
        var handle = GCHandle.FromIntPtr(function.Source);
        if (handle.Target is FunctionAst functionAst)
        {
            if (!target.Exports.Contains(functionAst))
            {
                target.Exports.Add(functionAst);
            }
        }
        else
        {
            ErrorReporter.Report("Exported symbol must be a regular function", fileIndex, line, column);
        }
    }

    private static void SetOutputTypeTable(BuildTarget target, byte config)
    {
        target.OutputTypeTable = (OutputTypeTableConfiguration)config;
    }

    private static void SetOutputDirectory(BuildTarget target, String directory, int fileIndex, uint line, uint column)
    {
        var directoryPath = Marshal.PtrToStringAnsi(directory.Data, (int)directory.Length);
        target.OutputDirectory = Path.IsPathRooted(directoryPath) ? directoryPath : Path.Combine(BuildSettings.Path, directoryPath);

        if (!Directory.Exists(target.OutputDirectory))
        {
            Directory.CreateDirectory(target.OutputDirectory);
        }
    }

    private static void AddLibraryDirectory(BuildTarget target, String directory, int fileIndex, uint line, uint column)
    {
        var directoryPath = Marshal.PtrToStringAnsi(directory.Data, (int)directory.Length);
        if (Path.IsPathRooted(directoryPath))
        {
            target.LibraryDirectories.Add(directoryPath);
        }
        else
        {
            directoryPath = Path.Combine(BuildSettings.Path, directoryPath);
            target.LibraryDirectories.Add(directoryPath);
        }

        if (!Directory.Exists(directoryPath))
        {
            ErrorReporter.Report($"Directory '{directoryPath}' not found, unable to set as library directory", fileIndex, line, column);
        }
    }

    private static void CopyToOutputDirectory(BuildTarget target, String file, int fileIndex, uint line, uint column)
    {
        var filePath = Marshal.PtrToStringAnsi(file.Data, (int)file.Length);
        FileInfo fileInfo;
        if (Path.IsPathRooted(filePath))
        {
            fileInfo = new(filePath);
        }
        else
        {
            var fullPath = Path.Combine(BuildSettings.Path, filePath);
            fileInfo = new(fullPath);
        }

        if (!fileInfo.Exists)
        {
            ErrorReporter.Report($"File '{filePath}' not found, unable to copy to output directory", fileIndex, line, column);
        }
        else
        {
            target.FilesToCopy.Add(fileInfo);
        }
    }

    private static void SetOutputArchitecture(BuildTarget target, byte arch)
    {
        target.OutputArchitecture = (OutputArchitecture)arch;
    }

    #if _WINDOWS
    private static void AddWindowsResourceFile(BuildTarget target, String file, int fileIndex, uint line, uint column)
    {
        var fileString = Marshal.PtrToStringAnsi(file.Data, (int)file.Length);
        var filePath = Path.Combine(BuildSettings.Path, fileString);
        var resourceFile = Path.ChangeExtension(filePath, ".res");

        target.ResourceFiles.Add(resourceFile);

        // Check if the resource file needs to be regenerated
        if (File.Exists(resourceFile) && File.GetLastWriteTime(resourceFile) > File.GetLastWriteTime(filePath))
        {
            return;
        }

        var windowsKits = new DirectoryInfo(@"C:\Program Files (x86)\Windows Kits");

        if (!windowsKits.Exists)
        {
            ErrorReporter.Report($"Cannot find 'Windows Kits' directory '{windowsKits.FullName}'");
            return;
        }

        var latestVersion = windowsKits.GetDirectories().FirstOrDefault();

        if (latestVersion == null)
        {
            ErrorReporter.Report($"Cannot find Windows SDK version in directory '{windowsKits.FullName}'");
            return;
        }

        var binDirectory = latestVersion.GetDirectories("bin").FirstOrDefault();

        if (binDirectory == null)
        {
            ErrorReporter.Report($"Cannot find 'bin' directory in '{latestVersion.FullName}'");
            return;
        }

        latestVersion = binDirectory.GetDirectories($"{latestVersion.Name}*").LastOrDefault();

        if (latestVersion == null)
        {
            ErrorReporter.Report($"Cannot find Windows SDK version in directory '{binDirectory.FullName}'");
            return;
        }

        var x64LibDirectory = latestVersion.GetDirectories("x64").FirstOrDefault();

        if (x64LibDirectory == null)
        {
            ErrorReporter.Report($"Cannot find 'x64' directory in '{latestVersion.FullName}'");
            return;
        }

        var rc = Path.Combine(x64LibDirectory.FullName, "rc.exe");

        var rcProcess = new Process
        {
            StartInfo =
            {
                FileName = rc,
                Arguments = $"/nologo \"{filePath}\"",
            }
        };

        rcProcess.Start();
        rcProcess.WaitForExit();

        if (rcProcess.ExitCode != 0)
        {
            ErrorReporter.Report($"Unable to generate .res file for '{fileString}'", fileIndex, line, column);
        }
    }
    #endif

    private static IntPtr GetFunction(String name)
    {
        var functionName = Marshal.PtrToStringAnsi(name.Data, (int)name.Length);
        if (!TypeChecker.GlobalScope.Functions.TryGetValue(functionName, out var functions)) return IntPtr.Zero;

        var functionDef = functions[0];
        return Messages.GetOrCreatePointer(functionDef);
    }

    private static void InsertCode(IntPtr functionPointer, String code, int fileIndex, uint line, uint column)
    {
        if (functionPointer == IntPtr.Zero)
        {
            ErrorReporter.Report("Attempted to insert code into function that does not exist", fileIndex, line, column);
            return;
        }

        var codeString = Marshal.PtrToStringAnsi(code.Data, (int)code.Length);
        var function = *(Messages.Function*)functionPointer;

        var handle = GCHandle.FromIntPtr(function.Source);
        var functionDef = handle.Target as IFunction;

        if (functionDef?.Body != null)
        {
            var inserted = TypeChecker.InsertCode(codeString, functionDef, functionDef.Body, fileIndex, line, column);
            if ((functionDef.Flags & FunctionFlags.Verified) != 0)
            {
                TypeChecker.VerifyScope(functionDef.Body, functionDef, endIndex: inserted);
                if (ErrorReporter.Errors.Count == 0)
                {
                    var functionIR = Program.Functions[functionDef.FunctionIndex];
                    functionIR.Writing = 0;
                    functionIR.Written = false;
                    functionIR.CompiledFunction = null;
                    functionIR.JitState = 0;
                    functionIR.ExecutionCount = 0;
                    if (functionDef is FunctionAst functionAst)
                    {
                        ProgramIRBuilder.QueueBuildFunction(functionAst);
                    }
                    if (functionDef is OperatorOverloadAst overload)
                    {
                        ProgramIRBuilder.QueueBuildOperatorOverload(overload);
                    }
                }
            }
        }
        else
        {
            ErrorReporter.Report($"Cannot insert code into function '{functionDef.Name}' without a body'", fileIndex, line, column);
        }
    }

    private static void AddCode(String code, int fileIndex, uint line, uint column)
    {
        var codeString = Marshal.PtrToStringAnsi(code.Data, (int)code.Length);
        TypeChecker.AddCode(codeString, fileIndex, line, column);
    }

    private static IntPtr GetGlobalVariable(String name)
    {
        var variableName = Marshal.PtrToStringAnsi(name.Data, (int)name.Length);
        if (TypeChecker.GlobalScope.Identifiers.TryGetValue(variableName, out var ast) && ast is DeclarationAst variable)
        {
            return Messages.GetOrCreatePointer(variable);
        }

        return IntPtr.Zero;
    }

    private static int CompileFile(String entrypoint, IntPtr optionsPointer, int fileIndex, uint line, uint column)
    {
        var entryString = Marshal.PtrToStringAnsi(entrypoint.Data, (int)entrypoint.Length);
        var entryPath = Path.IsPathRooted(entryString) ? entryString : Path.Combine(BuildSettings.Path, entryString);

        var processPath = Environment.ProcessPath;
        var startInfo = new ProcessStartInfo
        {
            FileName = processPath,
            UseShellExecute = false
        };

        if (Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        {
            startInfo.ArgumentList.Add(System.Reflection.Assembly.GetEntryAssembly().Location);
        }

        if (optionsPointer == IntPtr.Zero)
        {
            if (BuildSettings.Release) startInfo.ArgumentList.Add("--release");
            if (!BuildSettings.EmitDebug) startInfo.ArgumentList.Add("--noDebug");
            if (BuildSettings.OutputAssembly) startInfo.ArgumentList.Add("-S");
            if (BuildSettings.NoThreads) startInfo.ArgumentList.Add("-noThreads");
            startInfo.ArgumentList.Add(entryPath);
        }
        else
        {
            var options = *(CompileOptions*)optionsPointer;
            if (options.Release != 0) startInfo.ArgumentList.Add("--release");
            if (options.NoDebug != 0) startInfo.ArgumentList.Add("--noDebug");
            if (options.OutputAssembly != 0) startInfo.ArgumentList.Add("-S");
            if (options.NoThreads != 0) startInfo.ArgumentList.Add("-noThreads");

            startInfo.ArgumentList.Add(entryPath);

            if (options.Variables.Length > 0 && options.Variables.Data != IntPtr.Zero)
            {
                startInfo.ArgumentList.Add("-V");
                var vars = (String*)options.Variables.Data;
                for (long i = 0; i < options.Variables.Length; i++)
                {
                    startInfo.ArgumentList.Add(Marshal.PtrToStringAnsi(vars[i].Data, (int)vars[i].Length));
                }
            }
        }

        using var process = Process.Start(startInfo);
        if (process == null)
        {
            ErrorReporter.Report($"Failed to start compiler process for '{entryString}'", fileIndex, line, column);
            return -1;
        }

        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            ErrorReporter.Report($"Failed to compile '{entryString}' (exit code {process.ExitCode})", fileIndex, line, column);
        }
        return process.ExitCode;
    }

    private static void SetGlobalVariableValue(IntPtr variablePointer, String code, BuildTarget target, int fileIndex, uint line, uint column)
    {
        if (variablePointer == IntPtr.Zero)
        {
            ErrorReporter.Report("Attempted to set value of global variable that does not exist", fileIndex, line, column);
            return;
        }

        var codeString = Marshal.PtrToStringAnsi(code.Data, (int)code.Length);
        var globalVariable = *(Messages.GlobalVariable*)variablePointer;

        var handle = GCHandle.FromIntPtr(globalVariable.Source);
        var variable = handle.Target as DeclarationAst;

        if (variable != null)
        {
            if (target.Id == 0)
            {
                TypeChecker.SetGlobalVariableValue(variable, codeString, fileIndex, line, column);
            }
            else
            {
                TypeChecker.SetTargetGlobalVariableValue(target, variable, codeString, fileIndex, line, column);
            }
        }
    }

    public static Register ExecuteFunction(FunctionIR function)
    {
        return ExecuteFunction(function, ReadOnlySpan<Register>.Empty);
    }

    [SkipLocalsInit]
    private static Register ExecuteFunction(FunctionIR function, ReadOnlySpan<Register> arguments)
    {
        if (function.Source != null && !function.Written)
        {
            if (function.Writing == 1)
            {
                var spinWait = new SpinWait();
                while (!function.Written)
                {
                    spinWait.SpinOnce();
                }
            }
            else if (function.Source is FunctionAst functionAst)
            {
                if (Volatile.Read(ref functionAst.BodyVerifyState) != 2)
                {
                    TypeChecker.VerifyFunction(functionAst, false);
                }
                ProgramIRBuilder.BuildFunction(functionAst);
            }
            else if (function.Source is OperatorOverloadAst overload)
            {
                if (Volatile.Read(ref overload.BodyVerifyState) != 2)
                {
                    TypeChecker.VerifyOperatorOverload(overload, false);
                }
                ProgramIRBuilder.BuildOperatorOverload(overload);
            }
        }

        if (function.JitState == 0)
        {
            var count = ++function.ExecutionCount;
            if (count >= 4 || (count == 1 && function.HasLoop))
            {
                var compiled = ProgramJit.TryCompile(function);
                if (compiled != null)
                {
                    function.CompiledFunction = compiled;
                    function.JitState = 1;
                }
                else
                {
                    function.JitState = 2;
                }
            }
        }

        if (function.JitState == 1)
        {
            function.Executing = true;
            fixed (Register* argsPtr = arguments)
            {
                var result = function.CompiledFunction(argsPtr);
                function.Executing = false;
                return result;
            }
        }

        function.Executing = true;

        var instructionPointer = 0;
        Span<Register> registers = stackalloc Register[function.ValueCount];
        #if _LINUX
        Span<long> syscallArgs = stackalloc long[6];
        #endif

        IntPtr stackPointer = IntPtr.Zero;
        int stackCursor = 0;
        MemoryBlock stackBlock = null;
        if (function.StackSize > 0)
        {
            (stackPointer, stackCursor, stackBlock) = Allocator.StackAllocate((int)function.StackSize);
        }
        List<(MemoryBlock block, int cursor)> additionalBlocks = null;
        int fileIndex = 0; uint line = 0, column = 0;

        var instructions = CollectionsMarshal.AsSpan(function.Instructions);
        var allocations = CollectionsMarshal.AsSpan(function.Allocations);

        while (true)
        {
            Debug.Assert(instructionPointer < instructions.Length);
            ref readonly var instruction = ref instructions[instructionPointer++];

            switch (instruction.Type)
            {
                case InstructionType.Jump:
                {
                    instructionPointer = instruction.Value1.JumpBlock.Location;
                    break;
                }
                case InstructionType.ConditionalJump:
                {
                    var condition = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    if (condition.Bool)
                    {
                        instructionPointer = instruction.Value2.JumpBlock.Location;
                    }
                    break;
                }
                case InstructionType.Return:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    if (stackBlock != null)
                    {
                        stackBlock.Cursor = stackCursor;
                    }
                    if (additionalBlocks != null)
                    {
                        foreach (var (block, cursor) in additionalBlocks)
                        {
                            if (block.Cursor > cursor)
                            {
                                block.Cursor = cursor;
                            }
                        }
                    }
                    function.Executing = false;
                    return value;
                }
                case InstructionType.ReturnVoid:
                {
                    if (stackBlock != null)
                    {
                        stackBlock.Cursor = stackCursor;
                    }
                    if (additionalBlocks != null)
                    {
                        foreach (var (block, cursor) in additionalBlocks)
                        {
                            if (block.Cursor > cursor)
                            {
                                block.Cursor = cursor;
                            }
                        }
                    }
                    function.Executing = false;
                    return new Register();
                }
                case InstructionType.Load:
                {
                    var pointer = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    switch (instruction.LoadType.TypeKind)
                    {
                        case TypeKind.Boolean:
                            register.Bool = *(byte*)pointer.Pointer != 0;
                            break;
                        case TypeKind.Integer:
                        case TypeKind.Enum:
                            switch (instruction.LoadType.Size)
                            {
                                case 1:
                                    register.Byte = *(byte*)pointer.Pointer;
                                    break;
                                case 2:
                                    register.UShort = *(ushort*)pointer.Pointer;
                                    break;
                                case 4:
                                    register.UInteger = *(uint*)pointer.Pointer;
                                    break;
                                case 8:
                                    register.ULong = *(ulong*)pointer.Pointer;
                                    break;
                            }
                            break;
                        case TypeKind.Type:
                            register.UInteger = *(uint*)pointer.Pointer;
                            break;
                        case TypeKind.Float:
                            if (instruction.LoadType.Size == 4)
                            {
                                register.Float = *(float*)pointer.Pointer;
                            }
                            else
                            {
                                register.Double = *(double*)pointer.Pointer;
                            }
                            break;
                        case TypeKind.Pointer:
                        case TypeKind.Interface:
                            register.Pointer = *(IntPtr*)pointer.Pointer;
                            break;
                        case TypeKind.String:
                        case TypeKind.Array:
                        case TypeKind.CArray:
                        case TypeKind.Struct:
                        case TypeKind.Union:
                        case TypeKind.Any:
                        case TypeKind.Compound:
                            // For structs, the pointer is kept in its original state, and any loads will copy the bytes if necessary
                            register.Pointer = pointer.Pointer;
                            break;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.LoadPointer:
                {
                    var pointer = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var loadedPointer = *(IntPtr*)pointer.Pointer;
                    registers[instruction.ValueIndex] = new Register {Pointer = loadedPointer};
                    break;
                }
                case InstructionType.Store:
                {
                    var pointer = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var value = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);

                    switch (instruction.Value2.Type.TypeKind)
                    {
                        case TypeKind.Boolean:
                            *(byte*)pointer.Pointer = value.Byte;
                            break;
                        case TypeKind.Integer:
                        case TypeKind.Enum:
                            switch (instruction.Value2.Type.Size)
                            {
                                case 1:
                                    *(byte*)pointer.Pointer = value.Byte;
                                    break;
                                case 2:
                                    *(ushort*)pointer.Pointer = value.UShort;
                                    break;
                                case 4:
                                    *(uint*)pointer.Pointer = value.UInteger;
                                    break;
                                case 8:
                                    *(ulong*)pointer.Pointer = value.ULong;
                                    break;
                            }
                            break;
                        case TypeKind.Type:
                            *(uint*)pointer.Pointer = value.UInteger;
                            break;
                        case TypeKind.Float:
                            if (instruction.Value2.Type.Size == 4)
                            {
                                *(float*)pointer.Pointer = value.Float;
                            }
                            else
                            {
                                *(double*)pointer.Pointer = value.Double;
                            }
                            break;
                        case TypeKind.Pointer:
                        case TypeKind.Interface:
                        case TypeKind.Function:
                            *(IntPtr*)pointer.Pointer = value.Pointer;
                            break;
                        case TypeKind.String:
                        case TypeKind.Array:
                        case TypeKind.CArray:
                        case TypeKind.Struct:
                        case TypeKind.Union:
                        case TypeKind.Any:
                        case TypeKind.Compound:
                            var copyBytes = instruction.Value2.Type.Size;
                            Buffer.MemoryCopy(value.Pointer.ToPointer(), pointer.Pointer.ToPointer(), copyBytes, copyBytes);
                            break;
                    }
                    break;
                }
                case InstructionType.InitializeUnion:
                {
                    var pointer = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    ClearMemory(pointer.Pointer, instruction.Int);
                    break;
                }
                case InstructionType.GetPointer:
                {
                    var pointer = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var index = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var indexedPointer = pointer.Pointer + instruction.Int * index.Integer;
                    registers[instruction.ValueIndex] = new Register {Pointer = indexedPointer};
                    break;
                }
                case InstructionType.GetStructPointer:
                {
                    var pointer = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var structPointer = pointer.Pointer + instruction.Int;
                    registers[instruction.ValueIndex] = new Register {Pointer = structPointer};
                    break;
                }
                case InstructionType.Call:
                {
                    var callingFunction = Program.Functions[instruction.Index];
                    registers[instruction.ValueIndex] = MakeCall(callingFunction, instruction.Value1.Values, registers, stackPointer, allocations, arguments, instruction.Int, fileIndex, line, column);
                    break;
                }
                case InstructionType.CallFunctionPointer:
                {
                    var functionPointer = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);

                    var interfaceAst = (InterfaceAst)instruction.Value1.Type;
                    registers[instruction.ValueIndex] = MakeCallToFunctionPointer(functionPointer.Pointer, interfaceAst.ReturnType, instruction.Value2.Values, registers, stackPointer, allocations, arguments);
                    break;
                }
                #if _LINUX
                case InstructionType.SystemCall:
                {
                    syscallArgs.Fill(0);
                    for (var i = 0; i < instruction.Value1.Values.Length; i++)
                    {
                        var value = GetValue(instruction.Value1.Values[i], registers, stackPointer, allocations, arguments);
                        syscallArgs[i] = value.Long;
                    }

                    var returnValue = syscall(instruction.Index, syscallArgs[0], syscallArgs[1], syscallArgs[2], syscallArgs[3], syscallArgs[4], syscallArgs[5]);
                    registers[instruction.ValueIndex] = new Register {Long = returnValue};
                    break;
                }
                #endif
                case InstructionType.InlineAssembly:
                {
                    var assembly = (AssemblyAst)instruction.Source;
                    ExecuteInlineAssembly(assembly, instruction, registers, stackPointer, allocations, arguments);
                    break;
                }
                case InstructionType.IntegerExtend:
                case InstructionType.IntegerTruncate:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    switch (instruction.Value2.Type.Size)
                    {
                        case 1:
                            register.SByte = instruction.Value1.Type.Size switch
                            {
                                1 => value.SByte,
                                2 => (sbyte)value.Short,
                                4 => (sbyte)value.Integer,
                                8 => (sbyte)value.Long,
                                _ => (sbyte)value.Integer
                            };
                            break;
                        case 2:
                            register.Short = instruction.Value1.Type.Size switch
                            {
                                1 => value.SByte,
                                2 => value.Short,
                                4 => (short)value.Integer,
                                8 => (short)value.Long,
                                _ => (short)value.Integer
                            };
                            break;
                        case 4:
                            register.Integer = instruction.Value1.Type.Size switch
                            {
                                1 => value.SByte,
                                2 => value.Short,
                                8 => (int)value.Long,
                                _ => value.Integer
                            };
                            break;
                        case 8:
                            register.Long = instruction.Value1.Type.Size switch
                            {
                                1 => value.SByte,
                                2 => value.Short,
                                4 => value.Integer,
                                8 => value.Long,
                                _ => value.Integer
                            };
                            break;
                        default:
                            register.Integer = instruction.Value1.Type.Size switch
                            {
                                1 => value.SByte,
                                2 => value.Short,
                                8 => (int)value.Long,
                                _ => value.Integer
                            };
                            break;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.UnsignedIntegerToIntegerExtend:
                case InstructionType.UnsignedIntegerToIntegerTruncate:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    switch (instruction.Value2.Type.Size)
                    {
                        case 1:
                            register.SByte = (sbyte)value.ULong;
                            break;
                        case 2:
                            register.Short = (short)value.ULong;
                            break;
                        case 4:
                            register.Integer = (int)value.ULong;
                            break;
                        case 8:
                            register.Long = (long)value.ULong;
                            break;
                        default:
                            register.Integer = (int)value.ULong;
                            break;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.UnsignedIntegerExtend:
                case InstructionType.UnsignedIntegerTruncate:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    switch (instruction.Value2.Type.Size)
                    {
                        case 1:
                            register.Byte = (byte)value.ULong;
                            break;
                        case 2:
                            register.UShort = (ushort)value.ULong;
                            break;
                        case 4:
                            register.UInteger = (uint)value.ULong;
                            break;
                        case 8:
                            register.ULong = value.ULong;
                            break;
                        default:
                            register.UInteger = (uint)value.ULong;
                            break;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.IntegerToUnsignedIntegerExtend:
                case InstructionType.IntegerToUnsignedIntegerTruncate:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    switch (instruction.Value2.Type.Size)
                    {
                        case 1:
                            register.Byte = instruction.Value1.Type.Size switch
                            {
                                1 => (byte)value.SByte,
                                2 => (byte)value.Short,
                                4 => (byte)value.Integer,
                                8 => (byte)value.Long,
                                _ => (byte)value.Integer
                            };
                            break;
                        case 2:
                            register.UShort = instruction.Value1.Type.Size switch
                            {
                                1 => (ushort)value.SByte,
                                2 => (ushort)value.Short,
                                4 => (ushort)value.Integer,
                                8 => (ushort)value.Long,
                                _ => (ushort)value.Integer
                            };
                            break;
                        case 4:
                            register.UInteger = instruction.Value1.Type.Size switch
                            {
                                1 => (uint)value.SByte,
                                2 => (uint)value.Short,
                                8 => (uint)value.Long,
                                _ => (uint)value.Integer
                            };
                            break;
                        case 8:
                            register.ULong = instruction.Value1.Type.Size switch
                            {
                                1 => (ulong)value.SByte,
                                2 => (ulong)value.Short,
                                4 => (ulong)value.Integer,
                                8 => (ulong)value.Long,
                                _ => (ulong)value.Integer
                            };
                            break;
                        default:
                            register.UInteger = instruction.Value1.Type.Size switch
                            {
                                1 => (uint)value.SByte,
                                2 => (uint)value.Short,
                                8 => (uint)value.Long,
                                _ => (uint)value.Integer
                            };
                            break;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.IntegerToFloatCast:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value2.Type.Size == 4)
                    {
                        register.Float = instruction.Value1.Type.Size switch
                        {
                            1 => value.SByte,
                            2 => value.Short,
                            4 => value.Integer,
                            8 => value.Long,
                            _ => value.Integer
                        };
                    }
                    else
                    {
                        register.Double = instruction.Value1.Type.Size switch
                        {
                            1 => value.SByte,
                            2 => value.Short,
                            4 => value.Integer,
                            8 => value.Long,
                            _ => value.Integer
                        };
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.UnsignedIntegerToFloatCast:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value2.Type.Size == 4)
                    {
                        register.Float = value.ULong;
                    }
                    else
                    {
                        register.Double = value.ULong;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.FloatCast:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value2.Type.Size == 4)
                    {
                        register.Float = (float)value.Double;
                    }
                    else
                    {
                        register.Double = value.Float;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.FloatToIntegerCast:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value1.Type.Size == 4)
                    {
                        switch (instruction.Value2.Type.Size)
                        {
                            case 1:
                                register.SByte = (sbyte)value.Float;
                                break;
                            case 2:
                                register.Short = (short)value.Float;
                                break;
                            case 4:
                                register.Integer = (int)value.Float;
                                break;
                            case 8:
                                register.Long = (long)value.Float;
                                break;
                            default:
                                register.Integer = (int)value.Float;
                                break;
                        };
                    }
                    else
                    {
                        switch (instruction.Value2.Type.Size)
                        {
                            case 1:
                                register.SByte = (sbyte)value.Double;
                                break;
                            case 2:
                                register.Short = (short)value.Double;
                                break;
                            case 4:
                                register.Integer = (int)value.Double;
                                break;
                            case 8:
                                register.Long = (long)value.Double;
                                break;
                            default:
                                register.Integer = (int)value.Double;
                                break;
                        };
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.FloatToUnsignedIntegerCast:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value1.Type.Size == 4)
                    {
                        register.ULong = (ulong)value.Float;
                    }
                    else
                    {
                        register.ULong = (ulong)value.Double;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.GetUnionPointer:
                case InstructionType.PointerCast:
                case InstructionType.PointerToIntegerCast:
                case InstructionType.IntegerToPointerCast:
                case InstructionType.IntegerToEnumCast:
                {
                    // These instructions are for LLVM, so this is a no-op
                    registers[instruction.ValueIndex] = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    break;
                }
                case InstructionType.AllocateArray:
                {
                    var pointer = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var length = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);

                    var size = instruction.LoadType.Size * length.Long;
                    var (arrayPointer, arrayCursor, arrayBlock) = Allocator.StackAllocate((int)size);
                    *(IntPtr*)pointer.Pointer = arrayPointer;

                    if (arrayBlock != stackBlock)
                    {
                        additionalBlocks ??= new List<(MemoryBlock block, int cursor)>();
                        var add = true;
                        foreach (var (block, _) in additionalBlocks)
                        {
                            if (arrayBlock == block)
                            {
                                add = false;
                                break;
                            }
                        }
                        if (add)
                        {
                            additionalBlocks.Add((arrayBlock, arrayCursor));
                        }
                    }
                    break;
                }
                case InstructionType.IsNull:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var isNull = value.Pointer == IntPtr.Zero;
                    registers[instruction.ValueIndex] = new Register {Bool = isNull};
                    break;
                }
                case InstructionType.IsNotNull:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var isNotNull = value.Pointer != IntPtr.Zero;
                    registers[instruction.ValueIndex] = new Register {Bool = isNotNull};
                    break;
                }
                case InstructionType.Not:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    if (instruction.Value1.Type.TypeKind == TypeKind.Boolean)
                    {
                        var not = !value.Bool;
                        registers[instruction.ValueIndex] = new Register {Bool = not};
                    }
                    else
                    {
                        var register = new Register();
                        switch (instruction.Value1.Type.Size)
                        {
                            case 1:
                                register.Byte = (byte)~value.Byte;
                                break;
                            case 2:
                                register.UShort = (ushort)~value.UShort;
                                break;
                            case 4:
                                register.UInteger = ~value.UInteger;
                                break;
                            case 8:
                                register.ULong = ~value.ULong;
                                break;
                            default:
                                register.UInteger = ~value.UInteger;
                                break;
                        }
                        registers[instruction.ValueIndex] = register;
                    }
                    break;
                }
                case InstructionType.IntegerNegate:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    switch (instruction.Value1.Type.Size)
                    {
                        case 1:
                            register.SByte = (sbyte)-value.SByte;
                            break;
                        case 2:
                            register.Short = (short)-value.Short;
                            break;
                        case 4:
                            register.Integer = -value.Integer;
                            break;
                        case 8:
                            register.Long = -value.Long;
                            break;
                        default:
                            register.Integer = -value.Integer;
                            break;
                    };
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.FloatNegate:
                {
                    var value = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value1.Type.Size == 4)
                    {
                        register.Float = -value.Float;
                    }
                    else
                    {
                        register.Double = -value.Double;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.And:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var and = lhs.Bool && rhs.Bool;
                    registers[instruction.ValueIndex] = new Register {Bool = and};
                    break;
                }
                case InstructionType.Or:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var or = lhs.Bool || rhs.Bool;
                    registers[instruction.ValueIndex] = new Register {Bool = or};
                    break;
                }
                case InstructionType.BitwiseAnd:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var bitwiseAnd = lhs.ULong & rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {ULong = bitwiseAnd};
                    break;
                }
                case InstructionType.BitwiseOr:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var bitwiseOr = lhs.ULong | rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {ULong = bitwiseOr};
                    break;
                }
                case InstructionType.Xor:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var xor = lhs.ULong ^ rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {ULong = xor};
                    break;
                }
                case InstructionType.PointerEquals:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var equals = lhs.Pointer == rhs.Pointer;
                    registers[instruction.ValueIndex] = new Register {Bool = equals};
                    break;
                }
                case InstructionType.IntegerEquals:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var equals = lhs.Long == rhs.Long;
                    registers[instruction.ValueIndex] = new Register {Bool = equals};
                    break;
                }
                case InstructionType.FloatEquals:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var equals = instruction.Value1.Type.Size == 4 ? lhs.Float == rhs.Float : lhs.Double == rhs.Double;
                    registers[instruction.ValueIndex] = new Register {Bool = equals};
                    break;
                }
                case InstructionType.PointerNotEquals:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var notEquals = lhs.Pointer != rhs.Pointer;
                    registers[instruction.ValueIndex] = new Register {Bool = notEquals};
                    break;
                }
                case InstructionType.IntegerNotEquals:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var notEquals = lhs.Long != rhs.Long;
                    registers[instruction.ValueIndex] = new Register {Bool = notEquals};
                    break;
                }
                case InstructionType.FloatNotEquals:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var equals = instruction.Value1.Type.Size == 4 ? lhs.Float != rhs.Float : lhs.Double != rhs.Double;
                    registers[instruction.ValueIndex] = new Register {Bool = equals};
                    break;
                }
                case InstructionType.IntegerGreaterThan:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var greaterThan = instruction.Value1.Type.Size switch {
                        1 => lhs.SByte > rhs.SByte,
                        2 => lhs.Short > rhs.Short,
                        4 => lhs.Integer > rhs.Integer,
                        _ => lhs.Long > rhs.Long,
                    };
                    registers[instruction.ValueIndex] = new Register {Bool = greaterThan};
                    break;
                }
                case InstructionType.UnsignedIntegerGreaterThan:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var greaterThan = lhs.ULong > rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {Bool = greaterThan};
                    break;
                }
                case InstructionType.FloatGreaterThan:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var greaterThan = instruction.Value1.Type.Size == 4 ? lhs.Float > rhs.Float : lhs.Double > rhs.Double;
                    registers[instruction.ValueIndex] = new Register {Bool = greaterThan};
                    break;
                }
                case InstructionType.IntegerGreaterThanOrEqual:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var greaterThanOrEqual = instruction.Value1.Type.Size switch {
                        1 => lhs.SByte >= rhs.SByte,
                        2 => lhs.Short >= rhs.Short,
                        4 => lhs.Integer >= rhs.Integer,
                        _ => lhs.Long >= rhs.Long,
                    };
                    registers[instruction.ValueIndex] = new Register {Bool = greaterThanOrEqual};
                    break;
                }
                case InstructionType.UnsignedIntegerGreaterThanOrEqual:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var greaterThanOrEqual = lhs.ULong >= rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {Bool = greaterThanOrEqual};
                    break;
                }
                case InstructionType.FloatGreaterThanOrEqual:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var greaterThanOrEqual = instruction.Value1.Type.Size == 4 ? lhs.Float >= rhs.Float : lhs.Double >= rhs.Double;
                    registers[instruction.ValueIndex] = new Register {Bool = greaterThanOrEqual};
                    break;
                }
                case InstructionType.IntegerLessThan:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var lessThan = instruction.Value1.Type.Size switch {
                        1 => lhs.SByte < rhs.SByte,
                        2 => lhs.Short < rhs.Short,
                        4 => lhs.Integer < rhs.Integer,
                        _ => lhs.Long < rhs.Long,
                    };
                    registers[instruction.ValueIndex] = new Register {Bool = lessThan};
                    break;
                }
                case InstructionType.UnsignedIntegerLessThan:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var lessThan = lhs.ULong < rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {Bool = lessThan};
                    break;
                }
                case InstructionType.FloatLessThan:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var lessThan = instruction.Value1.Type.Size == 4 ? lhs.Float < rhs.Float : lhs.Double < rhs.Double;
                    registers[instruction.ValueIndex] = new Register {Bool = lessThan};
                    break;
                }
                case InstructionType.IntegerLessThanOrEqual:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var lessThanOrEqual = instruction.Value1.Type.Size switch {
                        1 => lhs.SByte <= rhs.SByte,
                        2 => lhs.Short <= rhs.Short,
                        4 => lhs.Integer <= rhs.Integer,
                        _ => lhs.Long <= rhs.Long,
                    };
                    registers[instruction.ValueIndex] = new Register {Bool = lessThanOrEqual};
                    break;
                }
                case InstructionType.UnsignedIntegerLessThanOrEqual:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var lessThanOrEqual = lhs.ULong <= rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {Bool = lessThanOrEqual};
                    break;
                }
                case InstructionType.FloatLessThanOrEqual:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var lessThanOrEqual = instruction.Value1.Type.Size == 4 ? lhs.Float <= rhs.Float : lhs.Double <= rhs.Double;
                    registers[instruction.ValueIndex] = new Register {Bool = lessThanOrEqual};
                    break;
                }
                case InstructionType.PointerAdd:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var pointerType = (PointerType)instruction.Value1.Type;
                    var pointerAdd = lhs.Pointer + (rhs.Integer * (int)pointerType.PointedType.Size);
                    registers[instruction.ValueIndex] = new Register {Pointer = pointerAdd};
                    break;
                }
                case InstructionType.IntegerAdd:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var add = lhs.Long + rhs.Long;
                    registers[instruction.ValueIndex] = new Register {Long = add};
                    break;
                }
                case InstructionType.FloatAdd:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value1.Type.Size == 4)
                    {
                        register.Float = lhs.Float + rhs.Float;
                    }
                    else
                    {
                        register.Double = lhs.Double + rhs.Double;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.PointerSubtract:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var pointerType = (PointerType)instruction.Value1.Type;
                    var pointerSubtract = lhs.Pointer - (rhs.Integer * (int)pointerType.PointedType.Size);
                    registers[instruction.ValueIndex] = new Register {Pointer = pointerSubtract};
                    break;
                }
                case InstructionType.IntegerSubtract:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var subtract = lhs.Long - rhs.Long;
                    registers[instruction.ValueIndex] = new Register {Long = subtract};
                    break;
                }
                case InstructionType.FloatSubtract:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value1.Type.Size == 4)
                    {
                        register.Float = lhs.Float - rhs.Float;
                    }
                    else
                    {
                        register.Double = lhs.Double - rhs.Double;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.IntegerMultiply:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var multiply = lhs.Long * rhs.Long;
                    registers[instruction.ValueIndex] = new Register {Long = multiply};
                    break;
                }
                case InstructionType.FloatMultiply:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value1.Type.Size == 4)
                    {
                        register.Float = lhs.Float * rhs.Float;
                    }
                    else
                    {
                        register.Double = lhs.Double * rhs.Double;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.IntegerDivide:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var divide = lhs.Long / rhs.Long;
                    registers[instruction.ValueIndex] = new Register {Long = divide};
                    break;
                }
                case InstructionType.UnsignedIntegerDivide:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var divide = lhs.ULong / rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {ULong = divide};
                    break;
                }
                case InstructionType.FloatDivide:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var register = new Register();
                    if (instruction.Value1.Type.Size == 4)
                    {
                        register.Float = lhs.Float / rhs.Float;
                    }
                    else
                    {
                        register.Double = lhs.Double / rhs.Double;
                    }
                    registers[instruction.ValueIndex] = register;
                    break;
                }
                case InstructionType.IntegerModulus:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var modulus = lhs.Long % rhs.Long;
                    registers[instruction.ValueIndex] = new Register {Long = modulus};
                    break;
                }
                case InstructionType.UnsignedIntegerModulus:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var modulus = lhs.ULong % rhs.ULong;
                    registers[instruction.ValueIndex] = new Register {ULong = modulus};
                    break;
                }
                case InstructionType.ShiftRight:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var shift = lhs.ULong >> rhs.Integer;
                    registers[instruction.ValueIndex] = new Register {ULong = shift};
                    break;
                }
                case InstructionType.ShiftLeft:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var shift = lhs.ULong << rhs.Integer;
                    registers[instruction.ValueIndex] = new Register {ULong = shift};
                    break;
                }
                case InstructionType.RotateRight:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var shift = lhs.ULong >> rhs.Integer;

                    var maskSize = (int)instruction.Value1.Type.Size * 8;
                    var maskShift = maskSize - rhs.Integer;
                    var mask = lhs.ULong << maskShift;

                    var result = shift | mask;
                    registers[instruction.ValueIndex] = new Register {ULong = result};
                    break;
                }
                case InstructionType.RotateLeft:
                {
                    var lhs = GetValue(instruction.Value1, registers, stackPointer, allocations, arguments);
                    var rhs = GetValue(instruction.Value2, registers, stackPointer, allocations, arguments);
                    var shift = lhs.ULong << rhs.Integer;

                    var maskSize = (int)instruction.Value1.Type.Size * 8;
                    var maskShift = maskSize - rhs.Integer;
                    var mask = lhs.ULong >> maskShift;

                    var result = shift | mask;
                    registers[instruction.ValueIndex] = new Register {ULong = result};
                    break;
                }
                case InstructionType.DebugSetLocation:
                {
                    var source = instruction.Source;
                    fileIndex = source.FileIndex;
                    line = source.Line;
                    column = source.Column;
                    break;
                }
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Register GetValue(InstructionValue value, ReadOnlySpan<Register> registers, IntPtr stackPointer, ReadOnlySpan<Allocation> allocations, ReadOnlySpan<Register> arguments)
    {
        if (value.ValueType == InstructionValueType.Value)
        {
            return registers[value.ValueIndex];
        }

        return GetValueSlow(value, stackPointer, allocations, arguments);
    }

    private static Register GetValueSlow(InstructionValue value, IntPtr stackPointer, ReadOnlySpan<Allocation> allocations, ReadOnlySpan<Register> arguments)
    {
        switch (value.ValueType)
        {
            case InstructionValueType.Allocation:
                if (value.Global)
                {
                    if (value.ValueIndex == _typeTableIndex)
                    {
                        UpdateTypeTable();
                    }
                    var globalPointer = Globals[value.ValueIndex];
                    return new Register {Pointer = globalPointer};
                }
                var allocation = allocations[value.ValueIndex];
                var pointer = stackPointer + (int)allocation.Offset;
                return new Register {Pointer = pointer};
            case InstructionValueType.Argument:
                return arguments[value.ValueIndex];
            case InstructionValueType.Constant:
                return GetConstant(value);
            case InstructionValueType.Null:
                return new Register {Pointer = IntPtr.Zero};
            case InstructionValueType.TypeIndex:
                return new Register {Integer = value.ValueIndex};
            case InstructionValueType.TypeInfo:
                var typeInfoPointer = TypeTable.GetTypeInfo(value.ValueIndex);
                return new Register {Pointer = typeInfoPointer};
            case InstructionValueType.SizeOf:
                return new Register {Integer = (int)TypeTable.Types[value.ValueIndex].Size};
            case InstructionValueType.Function:
                var functionDef = Program.Functions[value.ValueIndex];
                return new Register {Pointer = CreateFunctionPointer(functionDef)};
            case InstructionValueType.FileName:
                return new Register {Pointer = BuildSettings.FileNames[value.ValueIndex]};
        }

        return new Register();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Register GetConstant(InstructionValue value)
    {
        if (value.HasCachedRegister)
        {
            return value.CachedRegister;
        }

        return ComputeAndCacheConstant(value);
    }

    private static Register ComputeAndCacheConstant(InstructionValue value)
    {
        var register = new Register();
        switch (value.Type.TypeKind)
        {
            case TypeKind.Boolean:
                register.Bool = value.ConstantValue.Boolean;
                break;
            case TypeKind.Integer:
                var sourceIntegerType = (PrimitiveAst)value.Type;
                register = GetIntegerValue(value.ConstantValue, sourceIntegerType);
                break;
            case TypeKind.Enum:
                var enumType = (EnumAst)value.Type;
                register = GetIntegerValue(value.ConstantValue, enumType.BaseType);
                break;
            case TypeKind.Type:
                register.Integer = (int)value.ConstantValue.Integer;
                break;
            case TypeKind.Float:
                if (value.Type.Size == 4)
                {
                    register.Float = (float)value.ConstantValue.Double;
                }
                else
                {
                    register.Double = value.ConstantValue.Double;
                }
                break;
            default:
                register.Pointer = Allocator.MakeString(value.ConstantString, value.UseRawString);
                break;
        }

        value.CachedRegister = register;
        value.HasCachedRegister = true;
        return register;
    }

    [SkipLocalsInit]
    private static Register MakeCall(FunctionIR callingFunction, InstructionValue[] arguments, ReadOnlySpan<Register> registers, IntPtr stackPointer, ReadOnlySpan<Allocation> allocations, ReadOnlySpan<Register> functionArgs, int externIndex, int fileIndex, uint line, uint column)
    {
        if ((callingFunction.Source.Flags & FunctionFlags.Extern) != 0)
        {
            var functionAst = (FunctionAst)callingFunction.Source;
            var functionPointer = callingFunction.FunctionPointer;
            if (functionPointer == IntPtr.Zero)
            {
                functionPointer = callingFunction.FunctionPointer = GetExternFunctionPointer(functionAst);
            }
            return MakeCallToFunctionPointer(functionPointer, functionAst.ReturnType, arguments, registers, stackPointer, allocations, functionArgs);
        }

        if ((callingFunction.Source.Flags & FunctionFlags.Wasm) != 0)
        {
            ErrorReporter.Report($"Wasm intrinsic '{callingFunction.Source.Name}' cannot be called at compile time", fileIndex, line, column);
            Environment.Exit(ErrorCodes.CompilationError);
        }

        if ((callingFunction.Source.Flags & FunctionFlags.Compiler) != 0)
        {
            Span<Register> args = stackalloc Register[arguments.Length];
            for (var i = 0; i < arguments.Length; i++)
            {
                args[i] = GetValue(arguments[i], registers, stackPointer, allocations, functionArgs);
            }
            return ExecuteCompilerFunction(callingFunction, args, fileIndex, line, column);
        }

        {
            Span<Register> args = stackalloc Register[arguments.Length];
            for (var i = 0; i < arguments.Length; i++)
            {
                args[i] = GetValue(arguments[i], registers, stackPointer, allocations, functionArgs);
            }

            return ExecuteFunction(callingFunction, args);
        }
    }

    private static Register ExecuteCompilerFunction(FunctionIR callingFunction, ReadOnlySpan<Register> args, int fileIndex, uint line, uint column)
    {
        var returnValue = new Register();
        switch (callingFunction.Source.Name)
        {
            case "create_target":
            {
                var name = *(String*)args[0].Pointer;
                returnValue.UInteger = CreateTarget(name, args[1].Byte);
                break;
            }
            case "set_linker":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) SetLinker(target, args[0].Byte);
                break;
            }
            case "set_output_type":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) SetOutputType(target, args[0].Byte);
                break;
            }
            case "set_output_name":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) SetOutputName(target, *(String*)args[0].Pointer);
                break;
            }
            case "set_entry_point":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null)
                {
                    if (callingFunction.Source.Arguments[0].Type.TypeKind == TypeKind.String)
                    {
                        SetEntryPoint(target, *(String*)args[0].Pointer);
                    }
                    else
                    {
                        SetEntryPoint(target, args[0].Pointer, fileIndex, line, column);
                    }
                }
                break;
            }
            case "add_export":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null)
                {
                    if (callingFunction.Source.Arguments[0].Type.TypeKind == TypeKind.String)
                    {
                        AddExport(target, *(String*)args[0].Pointer);
                    }
                    else
                    {
                        AddExport(target, args[0].Pointer, fileIndex, line, column);
                    }
                }
                break;
            }
            case "set_output_type_table":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) SetOutputTypeTable(target, args[0].Byte);
                break;
            }
            case "set_output_directory":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) SetOutputDirectory(target, *(String*)args[0].Pointer, fileIndex, line, column);
                break;
            }
            case "add_library_directory":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) AddLibraryDirectory(target, *(String*)args[0].Pointer, fileIndex, line, column);
                break;
            }
            case "copy_to_output_directory":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) CopyToOutputDirectory(target, *(String*)args[0].Pointer, fileIndex, line, column);
                break;
            }
            case "set_output_architecture":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) SetOutputArchitecture(target, args[0].Byte);
                break;
            }
            case "set_emit_debug":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) target.EmitDebug = args[0].Bool;
                break;
            }
            case "set_output_assembly":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) target.OutputAssembly = args[0].Bool;
                break;
            }
            #if _WINDOWS
            case "set_windows_subsystem":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) target.WindowsSubsystem = (Linker.WindowsSubsystem)args[0].Integer;
                break;
            }
            case "add_windows_resource_file":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) AddWindowsResourceFile(target, *(String*)args[0].Pointer, fileIndex, line, column);
                break;
            }
            #endif
            case "get_current_optimizations":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) *(ReleaseOptimizations*)args[0].Pointer = target.Optimizations;
                break;
            }
            case "set_optimizations":
            {
                var target = ResolveTarget(args[1].UInteger, fileIndex, line, column);
                if (target != null) target.Optimizations = *(ReleaseOptimizations*)args[0].Pointer;
                break;
            }
            case "compile_file":
            {
                var entrypoint = *(String*)args[0].Pointer;
                returnValue.Integer = CompileFile(entrypoint, args[1].Pointer, fileIndex, line, column);
                break;
            }
            case "add_source_file":
            {
                if (Messages.Intercepting)
                {
                    ErrorReporter.Report("Must call add_source_file before intercept_compiler_messages", fileIndex, line, column);
                }
                else
                {
                    var file = *(String*)args[0].Pointer;
                    var fileString = Marshal.PtrToStringAnsi(file.Data, (int)file.Length);
                    if (Parser.AddFile(fileString, fileIndex, line, column))
                    {
                        ThreadPool.CompleteWork(ThreadPool.ParseQueue);
                        TypeChecker.ClearDirectiveQueue();
                    }
                }
                break;
            }
            case "get_compiler_working_directory":
            {
                returnValue.Pointer = Allocator.MakeString(BuildSettings.Path, false);
                break;
            }
            case "report_error":
            {
                var error = *(String*)args[0].Pointer;
                var errorString = Marshal.PtrToStringAnsi(error.Data, (int)error.Length);

                var astPointer = args[1];
                if (astPointer.Pointer == IntPtr.Zero)
                {
                    ErrorReporter.Report(errorString, fileIndex, line, column);
                }
                else
                {
                    var ast = *(Messages.CompilerAst*)astPointer.Pointer;
                    var fileString = Marshal.PtrToStringAnsi(ast.File.Data, (int)ast.File.Length);
                    ErrorReporter.Report(errorString, fileString, ast.Line, ast.Column);
                }
                break;
            }
            case "intercept_compiler_messages":
            {
                if (Messages.Intercepting)
                {
                    returnValue.Bool = false;
                }
                else
                {
                    Messages.StartIntercepting();
                    returnValue.Bool = true;
                    ThreadPool.ReleaseRunExecuting();
                }
                break;
            }
            case "get_next_compiler_message":
            {
                if (Messages.Intercepting)
                {
                    returnValue.Bool = Messages.GetNextMessage(args[0].Pointer);
                }
                else
                {
                    ErrorReporter.Report("Must call intercept_compiler_messages successfully before get_next_compiler_message", fileIndex, line, column);
                }
                break;
            }
            case "get_function":
            {
                var name = *(String*)args[0].Pointer;
                returnValue.Pointer = GetFunction(name);
                break;
            }
            case "get_global_variable":
            {
                var name = *(String*)args[0].Pointer;
                returnValue.Pointer = GetGlobalVariable(name);
                break;
            }
            case "insert_code":
            {
                var code = *(String*)args[1].Pointer;
                InsertCode(args[0].Pointer, code, fileIndex, line, column);
                break;
            }
            case "add_code":
            {
                var code = *(String*)args[0].Pointer;
                AddCode(code, fileIndex, line, column);
                break;
            }
            case "set_global_variable_value":
            {
                var target = ResolveTarget(args[2].UInteger, fileIndex, line, column);
                if (target != null)
                {
                    var code = *(String*)args[1].Pointer;
                    SetGlobalVariableValue(args[0].Pointer, code, target, fileIndex, line, column);
                }
                break;
            }
            default:
                ErrorReporter.Report($"Undefined compiler function '{callingFunction.Source.Name}'", callingFunction.Source);
                break;
        }
        return returnValue;
    }

    internal static bool TryGetStaticGlobalPointer(int index, out IntPtr pointer)
    {
        if (index != _typeTableIndex && index >= 0 && index < Globals.Count)
        {
            pointer = Globals[index];
            return true;
        }
        pointer = IntPtr.Zero;
        return false;
    }

    internal static IntPtr JitStackAllocate(int size, out int cursor, out MemoryBlock block)
    {
        var (pointer, stackCursor, stackBlock) = Allocator.StackAllocate(size);
        cursor = stackCursor;
        block = stackBlock;
        return pointer;
    }

    internal static IntPtr JitGetGlobal(int index)
    {
        if (index == _typeTableIndex)
        {
            UpdateTypeTable();
        }
        return Globals[index];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Register JitCall(int functionIndex, Register* args, int argCount)
    {
        var callingFunction = Program.Functions[functionIndex];
        if (callingFunction.JitState == 1 && callingFunction.Written)
        {
            callingFunction.Executing = true;
            var res = callingFunction.CompiledFunction(args);
            callingFunction.Executing = false;
            return res;
        }
        return ExecuteFunction(callingFunction, new ReadOnlySpan<Register>(args, argCount));
    }

    internal static Register JitCallCompiler(int functionIndex, Register* args, int argCount, int fileIndex, uint line, uint column)
    {
        return ExecuteCompilerFunction(Program.Functions[functionIndex], new ReadOnlySpan<Register>(args, argCount), fileIndex, line, column);
    }

    internal static int RegisterNativeCallThunk(IType returnedType, InstructionValue[] arguments)
    {
        var thunk = GetOrCreateNativeCallThunk(returnedType, arguments);
        var index = JitNativeThunks.Count;
        JitNativeThunks.Add(thunk);
        return index;
    }

    internal static IntPtr GetOrResolveExternPointer(FunctionIR callingFunction)
    {
        var functionPointer = callingFunction.FunctionPointer;
        if (functionPointer == IntPtr.Zero)
        {
            functionPointer = callingFunction.FunctionPointer = GetExternFunctionPointer((FunctionAst)callingFunction.Source);
        }
        return functionPointer;
    }

    internal static Register JitCallFunctionPointer(IntPtr functionPointer, int thunkIndex, Register* args, int argCount)
    {
        if (ManagedFunctionPointers.TryGetValue(functionPointer, out var managedFunction))
        {
            if (managedFunction.JitState == 1 && managedFunction.Written)
            {
                managedFunction.Executing = true;
                var res = managedFunction.CompiledFunction(args);
                managedFunction.Executing = false;
                return res;
            }
            return ExecuteFunction(managedFunction, new ReadOnlySpan<Register>(args, argCount));
        }
        return JitNativeThunks[thunkIndex](functionPointer, args);
    }

    internal enum CallTypeKind : byte
    {
        Void = 0,
        Bool = 1,
        Byte = 2,
        UShort = 3,
        UInt = 4,
        ULong = 5,
        Float = 6,
        Double = 7,
        IntPtr = 8
    }

    private delegate Register NativeCallThunk(IntPtr functionPointer, Register* args);

    internal static CallTypeKind GetCallTypeKind(IType type)
    {
        switch (type?.TypeKind)
        {
            case TypeKind.Void:
                return CallTypeKind.Void;
            case TypeKind.Boolean:
                return CallTypeKind.Bool;
            case TypeKind.Integer:
            case TypeKind.Enum:
            case TypeKind.Type:
                return type.Size switch
                {
                    1 => CallTypeKind.Byte,
                    2 => CallTypeKind.UShort,
                    8 => CallTypeKind.ULong,
                    _ => CallTypeKind.UInt
                };
            case TypeKind.Float:
                return type.Size == 4 ? CallTypeKind.Float : CallTypeKind.Double;
            default:
                return CallTypeKind.IntPtr;
        }
    }

    internal static Type GetNativeType(CallTypeKind kind) => kind switch
    {
        CallTypeKind.Void => typeof(void),
        CallTypeKind.Bool => typeof(bool),
        CallTypeKind.Byte => typeof(byte),
        CallTypeKind.UShort => typeof(ushort),
        CallTypeKind.UInt => typeof(uint),
        CallTypeKind.ULong => typeof(ulong),
        CallTypeKind.Float => typeof(float),
        CallTypeKind.Double => typeof(double),
        _ => typeof(IntPtr)
    };

    // Emits a cached thunk with signature: Register NativeCallThunk(IntPtr functionPointer, Register* args)
    // Equivalent C#:
    //   Register returnLocal = default;
    //   *(T*)&returnLocal = ((delegate* unmanaged[Cdecl]<T0, T1, ..., T>)functionPointer)(*(T0*)&args[0], *(T1*)&args[1], ...);
    //   return returnLocal;
    private static NativeCallThunk CreateNativeCallThunk(CallTypeKind returnKind, ReadOnlySpan<CallTypeKind> argKinds)
    {
        var dynamicMethod = new DynamicMethod("NativeCallThunk", typeof(Register), [typeof(IntPtr), typeof(Register*)], typeof(ProgramRunner), true);
        var il = dynamicMethod.GetILGenerator();

        // Zero-initialized by default (InitLocals = true), so sub-8-byte returns leave upper bytes zeroed
        var returnLocal = il.DeclareLocal(typeof(Register));
        var nativeReturnType = GetNativeType(returnKind);
        var argumentTypes = argKinds.Length == 0 ? Type.EmptyTypes : new Type[argKinds.Length];

        if (returnKind != CallTypeKind.Void)
        {
            // Push &returnLocal onto the stack before arguments so that after calli pushes the return value,
            // the stack holds [&returnLocal, returnValue] ready for stind.*
            il.Emit(OpCodes.Ldloca_S, returnLocal);
        }

        for (var i = 0; i < argKinds.Length; i++)
        {
            var kind = argKinds[i];
            argumentTypes[i] = GetNativeType(kind);

            // Compute &args[i] = arg1 + i * sizeof(Register) (all Register union fields are at offset 0)
            il.Emit(OpCodes.Ldarg_1); // push args (Register*)
            if (i > 0)
            {
                il.Emit(OpCodes.Ldc_I4, i * sizeof(Register)); // push byte offset
                il.Emit(OpCodes.Add);                          // push args + byte offset
            }

            // Dereference &args[i] as the target C type and push the value onto the evaluation stack
            switch (kind)
            {
                case CallTypeKind.Bool:
                case CallTypeKind.Byte:
                    il.Emit(OpCodes.Ldind_U1); // load unsigned 1-byte int
                    break;
                case CallTypeKind.UShort:
                    il.Emit(OpCodes.Ldind_U2); // load unsigned 2-byte int
                    break;
                case CallTypeKind.UInt:
                    il.Emit(OpCodes.Ldind_U4); // load unsigned 4-byte int
                    break;
                case CallTypeKind.ULong:
                    il.Emit(OpCodes.Ldind_I8); // load 8-byte int
                    break;
                case CallTypeKind.Float:
                    il.Emit(OpCodes.Ldind_R4); // load 4-byte IEEE float
                    break;
                case CallTypeKind.Double:
                    il.Emit(OpCodes.Ldind_R8); // load 8-byte IEEE double
                    break;
                default:
                    il.Emit(OpCodes.Ldind_I);  // load native pointer-sized int (IntPtr)
                    break;
            }
        }

        // Push target function pointer (arg0) and invoke it indirectly using Cdecl calling convention
        il.Emit(OpCodes.Ldarg_0);
        il.EmitCalli(OpCodes.Calli, CallingConvention.Cdecl, nativeReturnType, argumentTypes);

        // Store the return value (if any) into &returnLocal that was pushed before the call
        switch (returnKind)
        {
            case CallTypeKind.Void:
                break;
            case CallTypeKind.Bool:
            case CallTypeKind.Byte:
                il.Emit(OpCodes.Stind_I1); // store 1-byte int into returnLocal
                break;
            case CallTypeKind.UShort:
                il.Emit(OpCodes.Stind_I2); // store 2-byte int into returnLocal
                break;
            case CallTypeKind.UInt:
                il.Emit(OpCodes.Stind_I4); // store 4-byte int into returnLocal
                break;
            case CallTypeKind.ULong:
                il.Emit(OpCodes.Stind_I8); // store 8-byte int into returnLocal
                break;
            case CallTypeKind.Float:
                il.Emit(OpCodes.Stind_R4); // store 4-byte float into returnLocal
                break;
            case CallTypeKind.Double:
                il.Emit(OpCodes.Stind_R8); // store 8-byte double into returnLocal
                break;
            default:
                il.Emit(OpCodes.Stind_I);  // store native pointer-sized int into returnLocal
                break;
        }

        // Load the completed Register struct and return it
        il.Emit(OpCodes.Ldloc_S, returnLocal);
        il.Emit(OpCodes.Ret);

        return dynamicMethod.CreateDelegate<NativeCallThunk>();
    }

    private static NativeCallThunk GetOrCreateNativeCallThunk(IType returnedType, InstructionValue[] arguments)
    {
        var argCount = arguments.Length;
        var returnKind = GetCallTypeKind(returnedType);

        if (argCount <= 14)
        {
            ulong key = (ulong)returnKind | ((ulong)argCount << 4);
            for (var i = 0; i < argCount; i++)
            {
                key |= (ulong)GetCallTypeKind(arguments[i].Type) << (8 + i * 4);
            }

            if (!NativeCallThunks.TryGetValue(key, out var thunk))
            {
                Span<CallTypeKind> argKinds = stackalloc CallTypeKind[argCount];
                for (var i = 0; i < argCount; i++)
                {
                    argKinds[i] = GetCallTypeKind(arguments[i].Type);
                }
                thunk = NativeCallThunks[key] = CreateNativeCallThunk(returnKind, argKinds);
            }
            return thunk;
        }
        else
        {
            Span<CallTypeKind> argKinds = stackalloc CallTypeKind[argCount];
            Span<char> keyChars = stackalloc char[argCount + 1];
            keyChars[0] = (char)('0' + (int)returnKind);
            for (var i = 0; i < argCount; i++)
            {
                var kind = GetCallTypeKind(arguments[i].Type);
                argKinds[i] = kind;
                keyChars[i + 1] = (char)('0' + (int)kind);
            }
            var key = new string(keyChars);
            if (!LargeNativeCallThunks.TryGetValue(key, out var thunk))
            {
                thunk = LargeNativeCallThunks[key] = CreateNativeCallThunk(returnKind, argKinds);
            }
            return thunk;
        }
    }

    [SkipLocalsInit]
    private static Register MakeCallToFunctionPointer(IntPtr functionPointer, IType returnedType, InstructionValue[] arguments, ReadOnlySpan<Register> registers, IntPtr stackPointer, ReadOnlySpan<Allocation> allocations, ReadOnlySpan<Register> functionArgs)
    {
        var argCount = arguments.Length;
        Span<Register> args = stackalloc Register[argCount];
        for (var i = 0; i < argCount; i++)
        {
            args[i] = GetValue(arguments[i], registers, stackPointer, allocations, functionArgs);
        }

        if (ManagedFunctionPointers.TryGetValue(functionPointer, out var managedFunction))
        {
            return ExecuteFunction(managedFunction, args);
        }

        var thunk = GetOrCreateNativeCallThunk(returnedType, arguments);

        fixed (Register* argsPtr = args)
        {
            return thunk(functionPointer, argsPtr);
        }
    }

    [SkipLocalsInit]
    private static void ExecuteInlineAssembly(AssemblyAst assembly, in Instruction instruction, ReadOnlySpan<Register> registers, IntPtr stackPointer, ReadOnlySpan<Allocation> allocations, ReadOnlySpan<Register> arguments)
    {
        if (assembly.CompiledStub == IntPtr.Zero)
        {
            assembly.CompiledStub = CompileInlineAssemblyStub(assembly, instruction);
        }

        var inCount = assembly.InRegisters.Count;
        var outCount = assembly.OutValues.Count;
        ulong* inValues = stackalloc ulong[inCount];
        ulong* outPointers = stackalloc ulong[outCount];

        for (var i = 0; i < inCount; i++)
        {
            inValues[i] = GetValue(instruction.Value1.Values[i], registers, stackPointer, allocations, arguments).ULong;
        }
        for (var i = 0; i < outCount; i++)
        {
            outPointers[i] = GetValue(instruction.Value2.Values[i], registers, stackPointer, allocations, arguments).ULong;
        }

        ((delegate* unmanaged<ulong*, ulong*, void>)assembly.CompiledStub)(inValues, outPointers);
    }

    private static IntPtr CompileInlineAssemblyStub(AssemblyAst assembly, in Instruction instruction)
    {
        var estimatedBytes = assembly.InRegisters.Count * 8 + assembly.Instructions.Count * 4 + assembly.OutValues.Count * 16 + 16;
        var assemblyCode = new List<byte>(estimatedBytes);

        #if _WINDOWS
        const byte arg0Offset = 1; // rcx
        const byte pushArg1Opcode = 0x52; // push rdx
        #elif _LINUX
        const byte arg0Offset = 7; // rdi
        const byte pushArg1Opcode = 0x56; // push rsi
        #endif

        // Preserve outPointers on the stack across the inline assembly body
        if (assembly.OutValues.Count > 0)
        {
            assemblyCode.Add(pushArg1Opcode);
        }

        // Find staging register for non-GP (XMM/YMM/ZMM) inputs, avoiding inputs and arg0
        RegisterDefinition stagingRegister = null;
        if (assembly.FindStagingInputRegister)
        {
            foreach (var (_, definition) in Assembly.Registers)
            {
                if (definition.Type != RegisterType.General)
                {
                    break;
                }
                if (definition.Size != 8 || (definition.Offset == 4 && definition.RexMode == RegisterRexMode.None))
                {
                    continue;
                }
                if (definition.Offset == arg0Offset && definition.RexMode != RegisterRexMode.Extended)
                {
                    continue;
                }
                var inInputs = false;
                foreach (var (_, input) in assembly.InRegisters)
                {
                    if (SamePhysicalRegister(input.RegisterDefinition, definition))
                    {
                        inInputs = true;
                        break;
                    }
                }
                if (!inInputs)
                {
                    stagingRegister = definition;
                    break;
                }
            }
            Debug.Assert(stagingRegister != null, "Unable to set staging register for capturing inputs");
        }

        // Load inputs from [arg0 + i * 8], deferring arg0 itself until last if it is an input
        var deferredArg0Index = -1;
        var i = 0;
        foreach (var (_, input) in assembly.InRegisters)
        {
            var def = input.RegisterDefinition;
            if (def.Type == RegisterType.General)
            {
                if (def.Offset == arg0Offset && def.RexMode != RegisterRexMode.Extended)
                {
                    deferredArg0Index = i;
                }
                else
                {
                    EmitMovFromMemory(assemblyCode, def.Offset, def.RexMode == RegisterRexMode.Extended, arg0Offset, false, i * 8);
                }
            }
            else
            {
                EmitMovFromMemory(assemblyCode, stagingRegister.Offset, stagingRegister.RexMode == RegisterRexMode.Extended, arg0Offset, false, i * 8);
                WriteAssemblyInstruction(Assembly.GetInstructions("movq")[0], def, stagingRegister, assemblyCode);
            }
            i++;
        }

        if (deferredArg0Index >= 0)
        {
            EmitMovFromMemory(assemblyCode, arg0Offset, false, arg0Offset, false, deferredArg0Index * 8);
        }

        // Emit body instructions
        foreach (var instr in assembly.Instructions)
        {
            WriteAssemblyInstruction(instr, assemblyCode);
        }

        // Capture output registers using outPointers saved at [rsp]
        if (assembly.OutValues.Count > 0)
        {
            stagingRegister = null;
            foreach (var (_, definition) in Assembly.Registers)
            {
                if (definition.Type != RegisterType.General)
                {
                    break;
                }
                if (definition.Size != 8 || (definition.Offset == 4 && definition.RexMode == RegisterRexMode.None))
                {
                    continue;
                }
                var inOutputs = false;
                foreach (var output in assembly.OutValues)
                {
                    if (SamePhysicalRegister(output.RegisterDefinition, definition))
                    {
                        inOutputs = true;
                        break;
                    }
                }
                if (!inOutputs)
                {
                    stagingRegister = definition;
                    break;
                }
            }
            Debug.Assert(stagingRegister != null, "Unable to set staging register for capturing outputs");

            var movDefs = Assembly.GetInstructions("mov");
            var stagingExt = stagingRegister.RexMode == RegisterRexMode.Extended;

            i = 0;
            foreach (var output in assembly.OutValues)
            {
                var outputValue = instruction.Value2.Values[i];

                // staging = [rsp] (outPointers); staging = [staging + i * 8] (destination pointer)
                EmitMovFromMemory(assemblyCode, stagingRegister.Offset, stagingExt, 4, false, 0);
                EmitMovFromMemory(assemblyCode, stagingRegister.Offset, stagingExt, stagingRegister.Offset, stagingExt, i * 8);

                if (outputValue.Type.TypeKind == TypeKind.Float)
                {
                    if (outputValue.Type.Size == 4)
                    {
                        WriteAssemblyInstruction(Assembly.GetInstructions("movss")[0], stagingRegister, output.RegisterDefinition, assemblyCode, deref1: true);
                    }
                    else
                    {
                        WriteAssemblyInstruction(Assembly.GetInstructions("movsd")[0], stagingRegister, output.RegisterDefinition, assemblyCode, deref1: true);
                    }
                }
                else
                {
                    var movStore = output.RegisterDefinition.Size switch
                    {
                        1 => movDefs[7],
                        2 => movDefs[5],
                        4 => movDefs[3],
                        _ => movDefs[1]
                    };
                    WriteAssemblyInstruction(movStore, stagingRegister, output.RegisterDefinition, assemblyCode, deref1: true);
                }
                i++;
            }

            // add rsp, 8
            assemblyCode.Add(0x48);
            assemblyCode.Add(0x83);
            assemblyCode.Add(0xC4);
            assemblyCode.Add(0x08);
        }

        // ret
        assemblyCode.Add(0xC3);

        return AllocateExecutableCode(CollectionsMarshal.AsSpan(assemblyCode));
    }

    private static void EmitMovFromMemory(List<byte> code, byte dstOffset, bool dstExt, byte baseOffset, bool baseExt, int disp)
    {
        byte rex = (byte)(0x48 | (dstExt ? 0x04 : 0) | (baseExt ? 0x01 : 0));
        code.Add(rex);
        code.Add(0x8B);

        if (disp == 0 && baseOffset != 5)
        {
            code.Add((byte)((dstOffset << 3) | baseOffset));
            if (baseOffset == 4) code.Add(0x24);
        }
        else if (disp >= sbyte.MinValue && disp <= sbyte.MaxValue)
        {
            code.Add((byte)(0x40 | (dstOffset << 3) | baseOffset));
            if (baseOffset == 4) code.Add(0x24);
            code.Add((byte)(sbyte)disp);
        }
        else
        {
            code.Add((byte)(0x80 | (dstOffset << 3) | baseOffset));
            if (baseOffset == 4) code.Add(0x24);
            WriteConstant(code, (ulong)(uint)disp, 4);
        }
    }

    private static IntPtr AllocateExecutableCode(ReadOnlySpan<byte> code)
    {
        var alignedLength = (code.Length + 15) & ~15;
        if (_assemblyPagePointer == IntPtr.Zero || _assemblyPageCursor + alignedLength > _assemblyPageSize)
        {
            var allocSize = Math.Max(AssemblyPageSize, alignedLength);
            #if _LINUX
            _assemblyPagePointer = mmap(IntPtr.Zero, allocSize, 0x7, 0x4022, 0, 0);
            #elif _WINDOWS
            _assemblyPagePointer = VirtualAlloc(IntPtr.Zero, allocSize, 0x3000, 0x40);
            #endif
            _assemblyPageSize = allocSize;
            _assemblyPageCursor = 0;
        }

        var target = _assemblyPagePointer + _assemblyPageCursor;
        _assemblyPageCursor += alignedLength;
        code.CopyTo(new Span<byte>(target.ToPointer(), code.Length));
        return target;
    }

    private static bool SamePhysicalRegister(RegisterDefinition a, RegisterDefinition b) =>
        a.Type == b.Type && a.Offset == b.Offset && (a.RexMode == RegisterRexMode.Extended) == (b.RexMode == RegisterRexMode.Extended);

    private static void WriteAssemblyInstruction(AssemblyInstructionAst instr, List<byte> code)
    {
        WriteAssemblyInstruction(
            instr.Definition,
            instr.Value1?.RegisterDefinition,
            instr.Value2?.RegisterDefinition,
            code,
            instr.Value1?.Constant?.Value.UnsignedInteger,
            instr.Value2?.Constant?.Value.UnsignedInteger,
            instr.Value1?.Dereference ?? false,
            instr.Value2?.Dereference ?? false,
            instr.Value3?.RegisterDefinition,
            instr.Value4?.RegisterDefinition,
            instr.Value3?.Constant?.Value.UnsignedInteger,
            instr.Value4?.Constant?.Value.UnsignedInteger,
            instr.Value3?.Dereference ?? false,
            instr.Value4?.Dereference ?? false,
            instr.MaskRegisterDefinition,
            instr.ZeroMasking);
    }

    private static void WriteAssemblyInstruction(
        InstructionDefinition definition,
        RegisterDefinition register1,
        RegisterDefinition register2,
        List<byte> code,
        ulong? value1 = null,
        ulong? value2 = null,
        bool deref1 = false,
        bool deref2 = false,
        RegisterDefinition register3 = null,
        RegisterDefinition register4 = null,
        ulong? value3 = null,
        ulong? value4 = null,
        bool deref3 = false,
        bool deref4 = false,
        RegisterDefinition maskReg = null,
        bool zeroMasking = false)
    {
        // var codeIndex = code.Count;

        RegisterDefinition regOp = null;
        RegisterDefinition rmOp = null;
        var rmDeref = false;
        RegisterDefinition opcodeAddOp = null;
        RegisterDefinition vvvvOp = null;
        RegisterDefinition imm4Reg = null;
        ulong? immVal = null;
        byte immSize = 0;

        void BindOperand(InstructionArgument arg, RegisterDefinition reg, ulong? val, bool deref)
        {
            if (arg == null) return;
            switch (arg.Encoding)
            {
                case OperandEncoding.Reg:
                    regOp = reg;
                    break;
                case OperandEncoding.RM:
                    rmOp = reg;
                    rmDeref = deref;
                    break;
                case OperandEncoding.OpcodeAdd:
                    opcodeAddOp = reg;
                    break;
                case OperandEncoding.VexVvvv:
                    vvvvOp = reg;
                    break;
                case OperandEncoding.Immediate:
                    immVal = val;
                    immSize = arg.Size;
                    break;
                case OperandEncoding.Imm4Reg:
                    imm4Reg = reg;
                    break;
            }
        }

        BindOperand(definition.Value1, register1, value1, deref1);
        BindOperand(definition.Value2, register2, value2, deref2);
        BindOperand(definition.Value3, register3, value3, deref3);
        BindOperand(definition.Value4, register4, value4, deref4);

        if (definition.Scheme == EncodingScheme.Legacy)
        {
            // Legacy prefixes
            if ((definition.Prefix & LegacyPrefix.LockF0) != 0) code.Add(0xF0);
            if ((definition.Prefix & LegacyPrefix.OperandSize66) != 0) code.Add(0x66);
            if ((definition.Prefix & LegacyPrefix.RepF3) != 0) code.Add(0xF3);
            if ((definition.Prefix & LegacyPrefix.RepneF2) != 0) code.Add(0xF2);

            // REX prefix
            byte rex = definition.RexW ? (byte)0x48 : (byte)0;
            if (regOp?.RexMode == RegisterRexMode.Extended) rex |= 0x44; // REX.R
            if (rmOp?.RexMode == RegisterRexMode.Extended || opcodeAddOp?.RexMode == RegisterRexMode.Extended) rex |= 0x41; // REX.B
            if (regOp?.RexMode == RegisterRexMode.Required || rmOp?.RexMode == RegisterRexMode.Required || opcodeAddOp?.RexMode == RegisterRexMode.Required) rex |= 0x40;

            if (rex != 0)
            {
                code.Add(rex);
            }

            // Opcode escape map
            switch (definition.Map)
            {
                case OpcodeMap.OF:
                    code.Add(0x0F);
                    break;
                case OpcodeMap.OF38:
                    code.Add(0x0F);
                    code.Add(0x38);
                    break;
                case OpcodeMap.OF3A:
                    code.Add(0x0F);
                    code.Add(0x3A);
                    break;
            }
        }
        else if (definition.Scheme == EncodingScheme.Vex)
        {
            var r = regOp?.RexMode == RegisterRexMode.Extended;
            var b = rmOp?.RexMode == RegisterRexMode.Extended || opcodeAddOp?.RexMode == RegisterRexMode.Extended;
            var vvvv = vvvvOp != null ? (byte)((vvvvOp.RexMode == RegisterRexMode.Extended ? 8 : 0) | vvvvOp.Offset) : (byte)0;
            byte pp = (definition.Prefix & LegacyPrefix.OperandSize66) != 0 ? (byte)1
                    : (definition.Prefix & LegacyPrefix.RepF3) != 0 ? (byte)2
                    : (definition.Prefix & LegacyPrefix.RepneF2) != 0 ? (byte)3
                    : (byte)0;
            byte mmmmm = (byte)definition.Map;
            byte l = (definition.Vex256 || definition.Length == VectorLength.L256) ? (byte)4 : (byte)0;

            if (!b && !definition.RexW && mmmmm == (byte)OpcodeMap.OF)
            {
                // 2-byte VEX: 0xC5 [~R | ~vvvv(4) | L | pp(2)]
                code.Add(0xC5);
                code.Add((byte)((r ? 0 : 0x80) | ((~vvvv & 0x0F) << 3) | l | pp));
            }
            else
            {
                // 3-byte VEX: 0xC4 [~R | ~X | ~B | mmmmm(5)] [W | ~vvvv(4) | L | pp(2)]
                code.Add(0xC4);
                code.Add((byte)((r ? 0 : 0x80) | 0x40 | (b ? 0 : 0x20) | mmmmm));
                code.Add((byte)((definition.RexW ? 0x80 : 0) | ((~vvvv & 0x0F) << 3) | l | pp));
            }
        }
        else // EncodingScheme.Evex
        {
            var r  = regOp?.RexMode == RegisterRexMode.Extended;
            var rp = regOp?.EvexHigh ?? false;
            var b  = rmOp?.RexMode == RegisterRexMode.Extended || opcodeAddOp?.RexMode == RegisterRexMode.Extended;
            var x  = !rmDeref && (rmOp?.EvexHigh ?? false);
            var vvvv = vvvvOp != null ? (byte)((vvvvOp.RexMode == RegisterRexMode.Extended ? 8 : 0) | vvvvOp.Offset) : (byte)0;
            var vp = vvvvOp?.EvexHigh ?? false;
            byte pp = (definition.Prefix & LegacyPrefix.OperandSize66) != 0 ? (byte)1
                    : (definition.Prefix & LegacyPrefix.RepF3) != 0 ? (byte)2
                    : (definition.Prefix & LegacyPrefix.RepneF2) != 0 ? (byte)3
                    : (byte)0;
            byte mm = (byte)definition.Map;
            byte ll = (byte)definition.Length;
            byte aaa = (byte)(maskReg?.Offset ?? 0);
            byte z = zeroMasking ? (byte)0x80 : (byte)0;

            // 4-byte EVEX: 0x62 [~R | ~X | ~B | ~R' | 00 | mm(2)] [W | ~vvvv(4) | 1 | pp(2)] [z | L'L(2) | b(0) | ~V' | aaa(3)]
            code.Add(0x62);
            code.Add((byte)((r ? 0 : 0x80) | (x ? 0 : 0x40) | (b ? 0 : 0x20) | (rp ? 0 : 0x10) | (mm & 0x03)));
            code.Add((byte)((definition.RexW ? 0x80 : 0) | ((~vvvv & 0x0F) << 3) | 0x04 | pp));
            code.Add((byte)(z | (ll << 5) | (vp ? 0 : 0x08) | (aaa & 0x07)));
        }

        // Primary opcode (+ fixed 2nd opcode byte if any)
        var opcode = definition.Opcode;
        if (opcodeAddOp != null)
        {
            opcode |= opcodeAddOp.Offset;
        }
        code.Add(opcode);
        if (definition.Opcode2.HasValue)
        {
            code.Add(definition.Opcode2.Value);
        }

        // ModR/M (+ SIB / disp8 for [rsp]/[r12] and [rbp]/[r13])
        if (rmOp != null)
        {
            byte regField = definition.Extension ?? regOp?.Offset ?? 0;
            if (!rmDeref)
            {
                code.Add((byte)(0xC0 | (regField << 3) | rmOp.Offset));
            }
            else if (rmOp.Offset == 5) // [rbp] or [r13] requires mod=01 + disp8=0
            {
                code.Add((byte)(0x40 | (regField << 3) | 5));
                code.Add(0x00);
            }
            else if (rmOp.Offset == 4) // [rsp] or [r12] requires SIB=0x24
            {
                code.Add((byte)((regField << 3) | 4));
                code.Add(0x24);
            }
            else
            {
                code.Add((byte)((regField << 3) | rmOp.Offset));
            }
        }

        // 4-operand register immediate (AVX) or constant immediate
        if (imm4Reg != null)
        {
            byte regIdx = (byte)((imm4Reg.RexMode == RegisterRexMode.Extended ? 8 : 0) | imm4Reg.Offset);
            code.Add((byte)(regIdx << 4));
        }

        if (immVal.HasValue)
        {
            WriteConstant(code, immVal.Value, immSize);
        }

        /* #if DEBUG
        for (; codeIndex < code.Count; codeIndex++)
        {
            Console.Write($"{code[codeIndex]:x} ");
        }
        Console.Write("\n");
        #endif */
    }

    private static void WriteConstant(List<byte> code, ulong value, byte size)
    {
        for (var x = 0; x < size; x++)
        {
            code.Add((byte)(value & 0xFF));
            value >>= 8;
        }
    }

    private static void ClearMemory(IntPtr pointer, int length)
    {
        if (length <= 0) return;

        NativeMemory.Clear(pointer.ToPointer(), (nuint)length);
    }

    private const string Libc = "c";

    #if _LINUX
    [DllImport(Libc)]
    private static extern long syscall(long number, long a, long b, long c, long d, long e, long f);

    [DllImport(Libc)]
    private static extern IntPtr mmap(IntPtr addr, long length, int prot, int flags, int fd, long offset);

    #elif _WINDOWS
    private const string Kernel32 = "kernel32";

    [DllImport(Kernel32)]
    private static extern IntPtr VirtualAlloc(IntPtr lpAddress, long dwSize, int flAllocationType, int flProtect);
    #endif

    private static IntPtr GetExternFunctionPointer(FunctionAst function)
    {
        var library = function.Library == null ? function.ExternLib : function.Library.FileName == null ?
        #if _LINUX
            $"{function.Library.AbsolutePath}.so" :
        #elif _WINDOWS
            $"{function.Library.AbsolutePath}.dll" :
        #endif
            function.Library.FileName;

        var libraryPointer = IntPtr.Zero;
        if (!LibraryFunctionPointers.TryGetValue(library, out var functionPointers))
        {
            if (!LibraryPointers.TryGetValue(library, out libraryPointer))
            {
                if (!LoadLibrary(library, function.Library, out libraryPointer))
                {
                    return IntPtr.Zero;
                }
                LibraryPointers[library] = libraryPointer;
            }
            functionPointers = LibraryFunctionPointers[library] = new();
        }

        if (functionPointers.TryGetValue(function.Name, out var functionPointer))
        {
            return functionPointer;
        }

        if (libraryPointer == IntPtr.Zero)
        {
            LibraryPointers.TryGetValue(library, out libraryPointer);
        }

        if (!NativeLibrary.TryGetExport(libraryPointer, function.Name, out functionPointer))
        {
            return IntPtr.Zero;
        }

        functionPointers[function.Name] = functionPointer;
        return functionPointer;
    }

    private static bool LoadLibrary(string library, Library lib, out IntPtr pointer)
    {
        if (lib == null || lib.FileName != null)
        {
             return NativeLibrary.TryLoad(library, typeof(ProgramRunner).Assembly, null, out pointer);
        }

        return NativeLibrary.TryLoad(library, out pointer);
    }

    private static Register GetIntegerValue(Constant value, PrimitiveAst integerType)
    {
        var register = new Register();

        if (integerType.Signed)
        {
            switch (integerType.Size)
            {
                case 1:
                    register.SByte = (sbyte)value.Integer;
                    break;
                case 2:
                    register.Short = (short)value.Integer;
                    break;
                case 8:
                    register.Long = value.Integer;
                    break;
                default:
                    register.Integer = (int)value.Integer;
                    break;
            }
        }
        else
        {
            switch (integerType.Size)
            {
                case 1:
                    register.Byte = (byte)value.UnsignedInteger;
                    break;
                case 2:
                    register.UShort = (ushort)value.UnsignedInteger;
                    break;
                case 8:
                    register.ULong = value.UnsignedInteger;
                    break;
                default:
                    register.UInteger = (uint)value.UnsignedInteger;
                    break;
            }
        }

        return register;
    }

    internal static IntPtr CreateFunctionPointer(FunctionIR function)
    {
        if (function.FunctionPointer != IntPtr.Zero) return function.FunctionPointer;

        if ((function.Source.Flags & FunctionFlags.Extern) != 0)
        {
            var functionAst = (FunctionAst)function.Source;
            function.FunctionPointer = GetExternFunctionPointer(functionAst);
        }
        else
        {
            var argCount = function.Source.Arguments.Count;
            var argumentTypes = new Type[argCount];
            var dynamicParamTypes = new Type[argCount + 1];
            dynamicParamTypes[0] = typeof(FunctionIR);

            for (var i = 0; i < argCount; i++)
            {
                var type = GetType(function.Source.Arguments[i].Type);
                argumentTypes[i] = type;
                dynamicParamTypes[i + 1] = type;
            }

            // Emits a reverse-P/Invoke callback thunk bound to `function` (arg0) that packs typed arguments
            // into a stack-allocated Register* buffer without boxing and calls ExecuteFunctionFromPointer.
            // Equivalent C#:
            //   Register* args = stackalloc Register[argCount]; // zero-initialized via InitLocals
            //   *(T0*)&args[0] = p0; *(T1*)&args[1] = p1; ...
            //   return ExecuteFunctionFromPointer(function, args, argCount);
            var dynamicMethod = new DynamicMethod(function.Source.Name, typeof(Register), dynamicParamTypes, typeof(ProgramRunner), true);
            var il = dynamicMethod.GetILGenerator();

            if (argCount > 0)
            {
                // Allocate argCount * sizeof(Register) zero-initialized bytes on the stack and store pointer in local 0
                il.DeclareLocal(typeof(Register*));
                il.Emit(OpCodes.Ldc_I4, argCount * sizeof(Register)); // push byte count (int32)
                il.Emit(OpCodes.Conv_U);                              // convert to native unsigned int for localloc
                il.Emit(OpCodes.Localloc);                            // stackalloc buffer -> pushes Register*
                il.Emit(OpCodes.Stloc_0);                             // store Register* in local 0

                for (var i = 0; i < argCount; i++)
                {
                    // Push destination address &args[i] = local0 + i * sizeof(Register)
                    il.Emit(OpCodes.Ldloc_0);
                    if (i > 0)
                    {
                        il.Emit(OpCodes.Ldc_I4, i * sizeof(Register));
                        il.Emit(OpCodes.Add);
                    }
                    // Push callback parameter i (offset by +1 because arg0 is the bound FunctionIR)
                    il.Emit(OpCodes.Ldarg, i + 1);

                    // Store parameter directly into &args[i] (all Register fields are at offset 0)
                    switch (GetCallTypeKind(function.Source.Arguments[i].Type))
                    {
                        case CallTypeKind.Bool:
                        case CallTypeKind.Byte:
                            il.Emit(OpCodes.Stind_I1); // store 1-byte int
                            break;
                        case CallTypeKind.UShort:
                            il.Emit(OpCodes.Stind_I2); // store 2-byte int
                            break;
                        case CallTypeKind.UInt:
                            il.Emit(OpCodes.Stind_I4); // store 4-byte int
                            break;
                        case CallTypeKind.ULong:
                            il.Emit(OpCodes.Stind_I8); // store 8-byte int
                            break;
                        case CallTypeKind.Float:
                            il.Emit(OpCodes.Stind_R4); // store 4-byte float
                            break;
                        case CallTypeKind.Double:
                            il.Emit(OpCodes.Stind_R8); // store 8-byte double
                            break;
                        default:
                            il.Emit(OpCodes.Stind_I);  // store native pointer-sized int (IntPtr)
                            break;
                    }
                }

                // Call ExecuteFunctionFromPointer(function, args, argCount) and return its Register result
                il.Emit(OpCodes.Ldarg_0);          // push bound FunctionIR
                il.Emit(OpCodes.Ldloc_0);          // push Register* args
                il.Emit(OpCodes.Ldc_I4, argCount); // push int argCount
                il.Emit(OpCodes.Call, _executeFunction);
                il.Emit(OpCodes.Ret);
            }
            else
            {
                // No arguments: call ExecuteFunctionFromPointer(function, null, 0)
                il.Emit(OpCodes.Ldarg_0); // push bound FunctionIR
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Conv_I);  // push (Register*)0 (null native int)
                il.Emit(OpCodes.Ldc_I4_0);// push argCount = 0
                il.Emit(OpCodes.Call, _executeFunction);
                il.Emit(OpCodes.Ret);
            }

            var delegateType = CreateDelegateType(function.Source.Name, argumentTypes, typeof(Register));
            var functionDelegate = dynamicMethod.CreateDelegate(delegateType, function);
            GCHandle.Alloc(functionDelegate); // Prevent the pointer from being garbage collected
            function.FunctionPointer = Marshal.GetFunctionPointerForDelegate(functionDelegate);
            ManagedFunctionPointers[function.FunctionPointer] = function;
        }

        return function.FunctionPointer;
    }

    private static Type GetType(IType type) => GetNativeType(GetCallTypeKind(type));

    private static Register ExecuteFunctionFromPointer(FunctionIR function, Register* args, int argCount)
    {
        return ExecuteFunction(function, new ReadOnlySpan<Register>(args, argCount));
    }

    private static readonly MethodInfo _executeFunction = typeof(ProgramRunner).GetMethod(nameof(ExecuteFunctionFromPointer), BindingFlags.NonPublic | BindingFlags.Static);

    // Borrowed from https://source.dot.net/#System.Linq.Expressions/System/Linq/Expressions/Compiler/DelegateHelpers.cs,117 so I don't have to load the function with reflection
    private static Type CreateDelegateType(string name, Type[] argumentTypes, Type returnType)
    {
        var builder = ModuleBuilder.DefineType(name, DelegateTypeAttributes, typeof(MulticastDelegate));

        builder.DefineConstructor(CtorAttributes, CallingConventions.Standard, DelegateCtorSignature).SetImplementationFlags(ImplAttributes);
        builder.DefineMethod("Invoke", InvokeAttributes, returnType, argumentTypes).SetImplementationFlags(ImplAttributes);

        return builder.CreateTypeInfo();
    }

    private const TypeAttributes DelegateTypeAttributes = TypeAttributes.Class | TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.AnsiClass | TypeAttributes.AutoClass;
    private const MethodAttributes CtorAttributes = MethodAttributes.RTSpecialName | MethodAttributes.HideBySig | MethodAttributes.Public;
    private const MethodImplAttributes ImplAttributes = MethodImplAttributes.Runtime | MethodImplAttributes.Managed;
    private const MethodAttributes InvokeAttributes = MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Virtual;
    private static readonly Type[] DelegateCtorSignature = { typeof(object), typeof(IntPtr) };
}
