using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using LLVMSharp.Interop;

namespace ol;

public sealed unsafe class LLVMBackend
{
    private static readonly object _targetLock = new();
    private static readonly Dictionary<OutputArchitecture, (LLVMTargetRef Target, string Triple)> _targets = new();
    private static bool _asmSyntaxConfigured;

    private readonly BuildTarget _buildTarget;
    private readonly LLVMTargetRef _llvmTarget;
    private readonly string _llvmTargetTriple;
    private readonly int _cguIndex;
    private readonly bool _multiCgu;
    private readonly List<FunctionIR> _ownedFunctions;
    private readonly bool[] _hasTypeInfo;
    private readonly Dictionary<int, int> _typeIndexMap;
    private readonly string _baseFileName;

    private LLVMModuleRef _module;
    private LLVMContextRef _context;
    private LLVMBuilderRef _builder;
    private uint _elementTypeAttributeKind;
    private LLVMAttributeRef _framePointerAttribute;

    private LLVMTypeRef[] _types;
    private LLVMTypeRef[] _interfaceTypes;
    private LLVMTypeRef[] _functionTypes;
    private LLVMValueRef[] _typeInfos;
    private LLVMValueRef[] _globals;
    private LLVMValueRef[] _functions;
    private LLVMValueRef[] _fileNames;
    private Dictionary<string, LLVMValueRef> _strings;

    private LLVMTypeRef _structTypeInfoType;
    private LLVMTypeRef _typeInfoType;
    private LLVMTypeRef _typeInfoArrayType;
    private LLVMTypeRef _integerTypeInfoType;
    private LLVMTypeRef _pointerTypeInfoType;
    private LLVMTypeRef _arrayTypeInfoType;
    private LLVMTypeRef _enumTypeInfoType;
    private LLVMTypeRef _compoundTypeInfoType;
    private LLVMTypeRef _stringType;
    private LLVMTypeRef _stringArrayType;
    private LLVMTypeRef _enumValueType;
    private LLVMTypeRef _enumValueArrayType;
    private LLVMTypeRef _unionTypeInfoType;
    private LLVMTypeRef _unionFieldType;
    private LLVMTypeRef _unionFieldArrayType;
    private LLVMTypeRef _interfaceTypeInfoType;
    private LLVMTypeRef _typeFieldType;
    private LLVMTypeRef _typeFieldArrayType;
    private LLVMTypeRef _functionTypeInfoType;
    private LLVMTypeRef _argumentType;
    private LLVMTypeRef _argumentArrayType;

    private LLVMValueRef _defaultAttributes;
    private LLVMValueRef _defaultFields;
    private LLVMValueRef _defaultArguments;

    private bool _emitDebug;
    private LLVMDIBuilderRef _debugBuilder;
    private LLVMMetadataRef _debugCompilationUnit;
    private List<LLVMMetadataRef> _debugFiles;
    private LLVMMetadataRef[] _debugTypes;
    private LLVMMetadataRef[] _debugFunctions;

    private LLVMTypeRef _pointerType;
    private LLVMTypeRef _voidType;
    private LLVMTypeRef _int1Type;
    private LLVMTypeRef _int8Type;
    private LLVMTypeRef _int16Type;
    private LLVMTypeRef _int32Type;
    private LLVMTypeRef _int64Type;
    private LLVMTypeRef _floatType;
    private LLVMTypeRef _doubleType;
    private LLVMValueRef _null;
    private LLVMValueRef _zeroInt;
    private LLVMValueRef _interfaceTypeKind;
    private LLVMValueRef _functionTypeKind;

    private LLVMTypeRef _stackSaveType;
    private LLVMValueRef _stackSave;

    private LLVMTypeRef _stackRestoreType;
    private LLVMValueRef _stackRestore;

    private LLVMTypeRef _memsetType;
    private LLVMValueRef _memset;
    private LLVMValueRef _typeTable;
    private Dictionary<string, (LLVMValueRef Function, LLVMTypeRef Type)> _intrinsics;
    private LLVMValueRef _wasmHeapBase;
    private uint _pointerSize;
    private uint[] _targetSizes;
    private uint[] _targetAlignments;
    private bool[] _targetLayoutComputed;
    private Dictionary<int, uint[]> _targetStructOffsets;

    private LLVMBackend(BuildTarget buildTarget, LLVMTargetRef llvmTarget, string llvmTargetTriple, int cguIndex, bool multiCgu, List<FunctionIR> ownedFunctions, bool[] hasTypeInfo, Dictionary<int, int> typeIndexMap, string baseFileName)
    {
        _buildTarget = buildTarget;
        _llvmTarget = llvmTarget;
        _llvmTargetTriple = llvmTargetTriple;
        _cguIndex = cguIndex;
        _multiCgu = multiCgu;
        _ownedFunctions = ownedFunctions;
        _hasTypeInfo = hasTypeInfo;
        _typeIndexMap = typeIndexMap;
        _baseFileName = baseFileName;
    }

    public static string[] Build(BuildTarget target)
    {
        var (llvmTarget, llvmTargetTriple) = InitializeTarget(target);

        CollectReachable(target, out var reachableFunctions, out var hasTypeInfo, out var typeIndexMap);

        var cguCount = target.OutputAssembly || target.OutputType == OutputType.StaticLibrary || ThreadPool.Parallelism <= 1 || reachableFunctions.Count < 32
            ? 1
            : Math.Min(ThreadPool.Parallelism, Math.Max(1, reachableFunctions.Count / 24));

        var partitions = PartitionFunctions(target, reachableFunctions, cguCount);
        var multiCgu = cguCount > 1;
        var baseFileName = Path.Combine(BuildSettings.ObjectDirectory, target.Name);
        var objectFiles = new string[cguCount];

        if (!multiCgu)
        {
            var unit = new LLVMBackend(target, llvmTarget, llvmTargetTriple, 0, false, partitions[0], hasTypeInfo, typeIndexMap, baseFileName);
            objectFiles[0] = unit.BuildUnit();
        }
        else
        {
            for (var i = 0; i < cguCount; i++)
            {
                var cguIndex = i;
                var unit = new LLVMBackend(target, llvmTarget, llvmTargetTriple, cguIndex, true, partitions[cguIndex], hasTypeInfo, typeIndexMap, $"{baseFileName}_{cguIndex}");
                ThreadPool.QueueWork(ThreadPool.CodeGenQueue, _ =>
                {
                    objectFiles[cguIndex] = unit.BuildUnit();
                }, null);
            }

            ThreadPool.CompleteWork(ThreadPool.CodeGenQueue);
        }

        Messages.Submit(MessageType.CodeGenerated, target.Name);

        return objectFiles;
    }

    private static bool IsWasm(BuildTarget target) => target.OutputArchitecture is OutputArchitecture.Wasm32 or OutputArchitecture.Wasm64;

    private static bool IsTargetExported(BuildTarget target, IFunction function)
    {
        if (target.Exports.Count > 0)
        {
            return function is FunctionAst funcAst && target.Exports.Contains(funcAst);
        }
        return (function.Flags & FunctionFlags.Export) != 0;
    }

    private static void CollectReachable(BuildTarget target, out List<FunctionIR> reachableFunctions, out bool[] hasTypeInfo, out Dictionary<int, int> typeIndexMap)
    {
        reachableFunctions = new List<FunctionIR>();
        var typeInfoFlags = new bool[TypeTable.Count];

        void MarkTypeInfoTransitive(IType type)
        {
            if (type == null || typeInfoFlags[type.TypeIndex]) return;
            typeInfoFlags[type.TypeIndex] = true;

            switch (type)
            {
                case StructAst structAst:
                    for (var i = 0; i < structAst.Fields.Count; i++)
                        MarkTypeInfoTransitive(structAst.Fields[i].Type);
                    break;
                case EnumAst enumAst:
                    MarkTypeInfoTransitive(enumAst.BaseType);
                    break;
                case PointerType pointerType:
                    MarkTypeInfoTransitive(pointerType.PointedType);
                    break;
                case ArrayType arrayType:
                    MarkTypeInfoTransitive(arrayType.ElementType);
                    break;
                case UnionAst union:
                    for (var i = 0; i < union.Fields.Count; i++)
                        MarkTypeInfoTransitive(union.Fields[i].Type);
                    break;
                case CompoundType compoundType:
                    for (var i = 0; i < compoundType.Types.Length; i++)
                        MarkTypeInfoTransitive(compoundType.Types[i]);
                    break;
                case InterfaceAst interfaceAst:
                    for (var i = 0; i < interfaceAst.Arguments.Count; i++)
                        MarkTypeInfoTransitive(interfaceAst.Arguments[i].Type);
                    MarkTypeInfoTransitive(interfaceAst.ReturnType);
                    break;
                case FunctionAst function:
                    var argCount = (function.Flags & FunctionFlags.Varargs) != 0 ? function.Arguments.Count - 1 : function.Arguments.Count;
                    for (var i = 0; i < argCount; i++)
                        MarkTypeInfoTransitive(function.Arguments[i].Type);
                    MarkTypeInfoTransitive(function.ReturnType);
                    break;
            }
        }

        if (target.OutputTypeTable == OutputTypeTableConfiguration.Full)
        {
            Array.Fill(typeInfoFlags, true);
        }
        else if (target.OutputTypeTable == OutputTypeTableConfiguration.Used)
        {
            for (var i = 0; i < TypeTable.Types.Count; i++)
            {
                if (TypeTable.Types[i].Used)
                {
                    MarkTypeInfoTransitive(TypeTable.Types[i]);
                }
            }
        }

        var visited = new bool[Program.Functions.Count];
        var queue = new Queue<int>();

        void EnqueueFunction(int funcIndex)
        {
            if (funcIndex >= 0 && funcIndex < visited.Length && !visited[funcIndex])
            {
                visited[funcIndex] = true;
                queue.Enqueue(funcIndex);
            }
        }

        void ScanValue(InstructionValue val)
        {
            if (val == null) return;
            if (val.ValueType == InstructionValueType.Function)
            {
                EnqueueFunction(val.ValueIndex);
            }
            else if ((val.ValueType == InstructionValueType.TypeInfo || val.ValueType == InstructionValueType.TypeIndex) && target.OutputTypeTable != OutputTypeTableConfiguration.None)
            {
                MarkTypeInfoTransitive(TypeTable.Types[val.ValueIndex]);
            }
            if (val.Values != null)
            {
                for (var i = 0; i < val.Values.Length; i++)
                {
                    ScanValue(val.Values[i]);
                }
            }
        }

        // Seed from entrypoint (or exported functions for libraries) and global variable initializers
        if (target.OutputType == OutputType.Executable)
        {
            EnqueueFunction(Program.RuntimeInit.Source.FunctionIndex);
            EnqueueFunction(target.EntryPointIR.Source.FunctionIndex);
        }
        else if (target.Exports.Count > 0)
        {
            for (var i = 0; i < target.Exports.Count; i++)
            {
                EnqueueFunction(target.Exports[i].FunctionIndex);
            }
        }
        else
        {
            for (var i = 0; i < Program.Functions.Count; i++)
            {
                var func = Program.Functions[i];
                if (func.Instructions != null && (func.Source.Flags & FunctionFlags.Export) != 0)
                {
                    EnqueueFunction(i);
                }
            }
        }
        for (var i = 0; i < Program.GlobalVariables.Count; i++)
        {
            ScanValue(target.GetGlobalInitialValue(i));
        }

        while (queue.Count > 0)
        {
            var funcIdx = queue.Dequeue();
            var func = Program.Functions[funcIdx];

            if (func.Instructions == null)
            {
                if (func.Source is FunctionAst functionAst)
                {
                    if (functionAst.Library == null)
                    {
                        if (functionAst.ExternLib != null && !IsWasm(target))
                        {
                            target.LibraryNames.Add(functionAst.ExternLib);
                        }
                    }
                    else
                    {
                        target.Libraries.Add(functionAst.Library);
                    }
                }
                continue;
            }

            reachableFunctions.Add(func);

            var instructions = func.Instructions;
            for (var i = 0; i < instructions.Count; i++)
            {
                var instr = instructions[i];
                if (instr.Type == InstructionType.Call)
                {
                    EnqueueFunction(instr.Index);
                }
                ScanValue(instr.Value1);
                ScanValue(instr.Value2);
            }
        }

        hasTypeInfo = typeInfoFlags;

        if (target.OutputTypeTable == OutputTypeTableConfiguration.Used)
        {
            typeIndexMap = new Dictionary<int, int>();
            var nextIndex = 0;
            for (var i = 0; i < typeInfoFlags.Length; i++)
            {
                if (typeInfoFlags[i])
                {
                    typeIndexMap[i] = nextIndex++;
                }
            }
        }
        else
        {
            typeIndexMap = null;
        }
    }

    private static List<FunctionIR>[] PartitionFunctions(BuildTarget target, List<FunctionIR> reachableFunctions, int cguCount)
    {
        var partitions = new List<FunctionIR>[cguCount];
        for (var i = 0; i < cguCount; i++)
        {
            partitions[i] = new List<FunctionIR>();
        }

        if (cguCount == 1)
        {
            partitions[0].AddRange(reachableFunctions);
            return partitions;
        }

        // Pin entrypoint to Unit 0 and give Unit 0 a slight initial weight for globals + type table
        var weights = new long[cguCount];
        weights[0] = Program.GlobalVariables.Count * 2 + 256;
        var includeEntryPoint = target.OutputType == OutputType.Executable && target.EntryPointIR != null;
        if (includeEntryPoint)
        {
            partitions[0].Add(target.EntryPointIR);
            weights[0] += target.EntryPointIR.Instructions.Count;
        }

        // Sort remaining functions descending by instruction count (LPT greedy bin-packing)
        var others = new List<FunctionIR>(includeEntryPoint ? reachableFunctions.Count - 1 : reachableFunctions.Count);
        for (var i = 0; i < reachableFunctions.Count; i++)
        {
            if (!includeEntryPoint || reachableFunctions[i] != target.EntryPointIR)
            {
                others.Add(reachableFunctions[i]);
            }
        }
        others.Sort((a, b) => b.Instructions.Count.CompareTo(a.Instructions.Count));

        for (var i = 0; i < others.Count; i++)
        {
            var minIdx = 0;
            var minWeight = weights[0];
            for (var c = 1; c < cguCount; c++)
            {
                if (weights[c] < minWeight)
                {
                    minWeight = weights[c];
                    minIdx = c;
                }
            }
            partitions[minIdx].Add(others[i]);
            weights[minIdx] += others[i].Instructions.Count + 8;
        }

        return partitions;
    }

    private string BuildUnit()
    {
        // 1. Initialize the LLVM module and builder
        _pointerSize = _buildTarget.OutputArchitecture == OutputArchitecture.Wasm32 ? 4u : 8u;
        if (_pointerSize != 8)
        {
            _targetSizes = new uint[TypeTable.Count];
            _targetAlignments = new uint[TypeTable.Count];
            _targetLayoutComputed = new bool[TypeTable.Count];
            _targetStructOffsets = new Dictionary<int, uint[]>();
        }
        InitLLVM();

        // 2. Declare types
        _types = new LLVMTypeRef[TypeTable.Count];
        _typeInfos = new LLVMValueRef[TypeTable.Count];
        _interfaceTypes = new LLVMTypeRef[TypeTable.Count];
        _functionTypes = new LLVMTypeRef[Program.Functions.Count];
        _functions = new LLVMValueRef[Program.Functions.Count];
        _fileNames = new LLVMValueRef[BuildSettings.Files.Count];
        _strings = new();
        _intrinsics = new();
        _globals = new LLVMValueRef[Program.GlobalVariables.Count];

        _stringType = CreateStruct("string");

        if (_cguIndex == 0)
        {
            _structTypeInfoType = CreateStruct("StructTypeInfo");
            _typeInfoType = CreateStruct("TypeInfo");
            _typeInfoArrayType = CreateStruct("Array<TypeInfo*>");
            _integerTypeInfoType = CreateStruct("IntegerTypeInfo");
            _pointerTypeInfoType = CreateStruct("PointerTypeInfo");
            _arrayTypeInfoType = CreateStruct("CArrayTypeInfo");
            _enumTypeInfoType = CreateStruct("EnumTypeInfo");
            _compoundTypeInfoType = CreateStruct("CompoundTypeInfo");
            _stringArrayType = CreateStruct("Array<string>");
            _enumValueType = CreateStruct("EnumValue");
            _enumValueArrayType = CreateStruct("Array<EnumValue>");
            _unionTypeInfoType = CreateStruct("UnionTypeInfo");
            _unionFieldType = CreateStruct("UnionField");
            _unionFieldArrayType = CreateStruct("Array<UnionField>");
            _interfaceTypeInfoType = CreateStruct("InterfaceTypeInfo");
            _typeFieldType = CreateStruct("TypeField");
            _typeFieldArrayType = CreateStruct("Array<TypeField>");
            _functionTypeInfoType = CreateStruct("FunctionTypeInfo");
            _argumentType = CreateStruct("ArgumentType");
            _argumentArrayType = CreateStruct("Array<ArgumentType>");

            Span<LLVMValueRef> defaultArrayValues = stackalloc LLVMValueRef[] {_zeroInt, _null};
            _defaultAttributes = LLVMValueRef.CreateConstNamedStruct(_stringArrayType, defaultArrayValues);
            _defaultFields = LLVMValueRef.CreateConstNamedStruct(_typeFieldArrayType, defaultArrayValues);
            _defaultArguments = LLVMValueRef.CreateConstNamedStruct(_argumentArrayType, defaultArrayValues);

            for (var i = 0; i < TypeTable.Types.Count; i++)
            {
                if (_hasTypeInfo[i])
                {
                    CreateTypeInfoIfNotExists(TypeTable.Types[i]);
                }
            }
        }

        // 3. Define all functions owned by this CGU before emitting globals so global initializers reference owned definitions
        for (var i = 0; i < _ownedFunctions.Count; i++)
        {
            var func = _ownedFunctions[i];
            WriteFunctionDefinition(GetFunctionSymbolName(func), func, isOwned: true);
        }

        if (_cguIndex == 0)
        {
            // 4. Declare global variables in Unit 0
            for (var i = 0; i < Program.GlobalVariables.Count; i++)
            {
                GetOrSetGlobal(i);
            }
        }

        // 5. Write bodies for all functions owned by this CGU
        for (var i = 0; i < _ownedFunctions.Count; i++)
        {
            var func = _ownedFunctions[i];
            WriteFunction(_functions[func.Source.FunctionIndex], func);
        }

        // Emit __start trampoline in Unit 0 for Executable targets
        if (_cguIndex == 0 && _buildTarget.OutputType == OutputType.Executable)
        {
            EmitStartFunction();
        }

        // 6. Write type table in Unit 0
        if (_cguIndex == 0)
        {
            if (_buildTarget.OutputTypeTable == OutputTypeTableConfiguration.None)
            {
                Span<LLVMValueRef> emptyTypeTable = stackalloc LLVMValueRef[] { _zeroInt, _null };
                LLVM.SetInitializer(_typeTable, LLVMValueRef.CreateConstNamedStruct(_typeInfoArrayType, emptyTypeTable));
            }
            else if (_typeIndexMap != null)
            {
                var compactedTypeInfos = new LLVMValueRef[_typeIndexMap.Count];
                for (var i = 0; i < _typeInfos.Length; i++)
                {
                    if (_typeIndexMap.TryGetValue(i, out var compactedIndex))
                    {
                        compactedTypeInfos[compactedIndex] = _typeInfos[i].Handle != IntPtr.Zero ? _typeInfos[i] : _null;
                    }
                }
                var typeArray = CreateConstantArray(_pointerType, _typeInfoArrayType, compactedTypeInfos, "____type_array");
                LLVM.SetInitializer(_typeTable, typeArray);
            }
            else
            {
                for (var i = 0; i < _typeInfos.Length; i++)
                {
                    if (_typeInfos[i].Handle == IntPtr.Zero)
                    {
                        _typeInfos[i] = _null;
                    }
                }
                var typeArray = CreateConstantArray(_pointerType, _typeInfoArrayType, _typeInfos, "____type_array");
                LLVM.SetInitializer(_typeTable, typeArray);
            }
        }

        // 7. Compile to object file
        return Compile(_baseFileName);
    }

    private void EmitStartFunction()
    {
        var startParamTypes = new[] { _int32Type, _pointerType };
        var startFuncType = LLVMTypeRef.CreateFunction(_voidType, startParamTypes, false);
        var startFunc = _module.AddFunction("__start", startFuncType);
        LLVM.AddAttributeAtIndex(startFunc, LLVMAttributeIndex.LLVMAttributeFunctionIndex, _framePointerAttribute);
        var entryBlock = startFunc.AppendBasicBlock("entry");
        _builder.PositionAtEnd(entryBlock);

        var initIndex = Program.RuntimeInit.Source.FunctionIndex;
        var initFunc = GetOrCreateFunctionDefinition(initIndex);
        var entryIndex = _buildTarget.EntryPointIR.Source.FunctionIndex;
        var entryFunc = GetOrCreateFunctionDefinition(entryIndex);
        _builder.BuildCall2(_functionTypes[initIndex], initFunc, new[] { startFunc.GetParam(0), startFunc.GetParam(1), entryFunc });

        _builder.BuildRetVoid();
    }

    private string GetFunctionSymbolName(FunctionIR function)
    {
        if (function.Instructions == null || IsTargetExported(_buildTarget, function.Source))
        {
            return function.Source.Name;
        }
        if (!_multiCgu && _buildTarget.OutputType == OutputType.Executable)
        {
            return function.Source.Name;
        }
        return $"{function.Source.Name}__{function.Source.FunctionIndex}";
    }

    private void InitLLVM()
    {
        _context = LLVMContextRef.Create();
        _module = _context.CreateModuleWithName(_multiCgu ? $"{_buildTarget.Name}_{_cguIndex}" : _buildTarget.Name);
        _builder = LLVMBuilderRef.Create(_context);

        using var elementType = new MarshaledString("elementtype");
        _elementTypeAttributeKind = LLVM.GetEnumAttributeKindForName(elementType.Value, (UIntPtr)elementType.Length);

        using var framePointer = new MarshaledString("frame-pointer");
        using var allValue = new MarshaledString("all");
        _framePointerAttribute = LLVM.CreateStringAttribute(_context, framePointer.Value, (uint)framePointer.Length, allValue.Value, (uint)allValue.Length);

        _pointerType = LLVM.PointerTypeInContext(_context, 0);
        _voidType = LLVM.VoidTypeInContext(_context);
        _int1Type = LLVM.Int1TypeInContext(_context);
        _int8Type = LLVM.Int8TypeInContext(_context);
        _int16Type = LLVM.Int16TypeInContext(_context);
        _int32Type = LLVM.Int32TypeInContext(_context);
        _int64Type = LLVM.Int64TypeInContext(_context);
        _floatType = LLVM.FloatTypeInContext(_context);
        _doubleType = LLVM.DoubleTypeInContext(_context);
        _null = LLVM.ConstNull(_pointerType);
        _zeroInt = LLVMValueRef.CreateConstInt(_int32Type, 0);
        _interfaceTypeKind = LLVM.ConstInt(_int32Type, (uint)TypeKind.Interface, 0);
        _functionTypeKind = LLVM.ConstInt(_int32Type, (uint)TypeKind.Function, 0);

        if (_buildTarget.EmitDebug)
        {
            _emitDebug = true;
            _debugBuilder = _module.CreateDIBuilder();
            _debugFiles = BuildSettings.Files.Select(file => _debugBuilder.CreateFile(Path.GetFileName(file), Path.GetDirectoryName(file))).ToList();
            _debugCompilationUnit = _debugBuilder.CreateCompileUnit(LLVMDWARFSourceLanguage.LLVMDWARFSourceLanguageC, _debugFiles[0], "ol", 0, string.Empty, 0, string.Empty, LLVMDWARFEmissionKind.LLVMDWARFEmissionFull, 0, 0, 0, string.Empty, string.Empty);

            if (IsWasm(_buildTarget))
            {
                AddModuleFlag("Dwarf Version", 4);
                AddModuleFlag("Debug Info Version", LLVM.DebugMetadataVersion());
            }
            else
            {
                #if _LINUX
                AddModuleFlag("Dwarf Version", 4);
                #elif _WINDOWS
                AddModuleFlag("CodeView", 1);
                AddModuleFlag("uwtable", 1);
                #endif
                AddModuleFlag("Debug Info Version", LLVM.DebugMetadataVersion());
                AddModuleFlag(_buildTarget.OutputType == OutputType.Executable ? "PIE Level" : "PIC Level", 2);
            }

            _debugTypes = new LLVMMetadataRef[TypeTable.Count];
            _debugFunctions = new LLVMMetadataRef[Program.Functions.Count];
        }
    }

    private void AddModuleFlag(string flagName, uint flagValue)
    {
        using var name = new MarshaledString(flagName);
        var value = LLVM.ValueAsMetadata(LLVM.ConstInt(_int32Type, flagValue, 0));
        LLVM.AddModuleFlag(_module, LLVMModuleFlagBehavior.LLVMModuleFlagBehaviorWarning, name.Value, (UIntPtr)name.Length, value);
    }

    private uint GetTargetSize(IType type)
    {
        if (type == null) return 0;
        if (_pointerSize == 8) return type.Size;
        GetTargetLayout(type, out var size, out _);
        return size;
    }

    private uint GetTargetFieldOffset(StructAst structAst, int fieldIndex)
    {
        if (_pointerSize == 8) return structAst.Fields[fieldIndex].Offset;
        GetTargetLayout(structAst, out _, out _);
        return _targetStructOffsets[structAst.TypeIndex][fieldIndex];
    }

    private void GetTargetLayout(IType type, out uint size, out uint alignment)
    {
        if (_targetLayoutComputed[type.TypeIndex])
        {
            size = _targetSizes[type.TypeIndex];
            alignment = _targetAlignments[type.TypeIndex];
            return;
        }

        switch (type)
        {
            case PointerType:
            case InterfaceAst:
                size = _pointerSize;
                alignment = _pointerSize;
                break;
            case StructAst structAst:
            {
                var offsets = new uint[structAst.Fields.Count];
                uint currentSize = 0;
                uint maxAlign = 0;
                for (var i = 0; i < structAst.Fields.Count; i++)
                {
                    GetTargetLayout(structAst.Fields[i].Type, out var fieldSize, out var fieldAlign);
                    if (fieldAlign > 0)
                    {
                        if (fieldAlign > maxAlign) maxAlign = fieldAlign;
                        currentSize = (currentSize + fieldAlign - 1) & ~(fieldAlign - 1);
                    }
                    offsets[i] = currentSize;
                    currentSize += fieldSize;
                }
                if (currentSize > 0 && maxAlign > 0)
                {
                    currentSize = (currentSize + maxAlign - 1) & ~(maxAlign - 1);
                }
                _targetStructOffsets[structAst.TypeIndex] = offsets;
                size = currentSize;
                alignment = maxAlign;
                break;
            }
            case UnionAst union:
            {
                uint maxSize = 0;
                uint maxAlign = 0;
                for (var i = 0; i < union.Fields.Count; i++)
                {
                    GetTargetLayout(union.Fields[i].Type, out var fieldSize, out var fieldAlign);
                    if (fieldAlign > maxAlign) maxAlign = fieldAlign;
                    if (fieldSize > maxSize) maxSize = fieldSize;
                }
                if (maxSize > 0 && maxAlign > 0)
                {
                    maxSize = (maxSize + maxAlign - 1) & ~(maxAlign - 1);
                }
                size = maxSize;
                alignment = maxAlign;
                break;
            }
            case ArrayType arrayType:
            {
                GetTargetLayout(arrayType.ElementType, out var elemSize, out var elemAlign);
                size = elemSize * arrayType.Length;
                alignment = elemAlign;
                break;
            }
            case CompoundType compoundType:
            {
                uint totalSize = 0;
                for (var i = 0; i < compoundType.Types.Length; i++)
                {
                    totalSize += GetTargetSize(compoundType.Types[i]);
                }
                size = totalSize;
                alignment = 1;
                break;
            }
            default:
                size = type.Size;
                alignment = type.Alignment;
                break;
        }

        _targetSizes[type.TypeIndex] = size;
        _targetAlignments[type.TypeIndex] = alignment;
        _targetLayoutComputed[type.TypeIndex] = true;
    }

    private LLVMTypeRef CreateStruct(string typeName)
    {
        return GetLLVMType(TypeChecker.GlobalScope.Types[typeName]);
    }

    private LLVMTypeRef GetLLVMType(IType type)
    {
        if (type == null || type.TypeKind == TypeKind.Void)
        {
            return _voidType;
        }

        var existing = _types[type.TypeIndex];
        if (existing.Handle != IntPtr.Zero)
        {
            return existing;
        }

        switch (type)
        {
            case StructAst structAst:
            {
                var namedStruct = _types[structAst.TypeIndex] = _context.CreateNamedStruct(structAst.Name);
                if (structAst.Fields.Count > 0)
                {
                    Span<LLVMTypeRef> structFields = stackalloc LLVMTypeRef[structAst.Fields.Count];
                    for (var i = 0; i < structAst.Fields.Count; i++)
                    {
                        structFields[i] = GetLLVMType(structAst.Fields[i].Type);
                    }
                    namedStruct.StructSetBody(structFields, false);
                }
                return namedStruct;
            }
            case EnumAst enumAst:
                return _types[enumAst.TypeIndex] = GetIntegerType(enumAst.BaseType.Size);
            case PrimitiveAst primitive:
                return _types[primitive.TypeIndex] = primitive.TypeKind switch
                {
                    TypeKind.Void => _voidType,
                    TypeKind.Boolean => _int1Type,
                    TypeKind.Integer => GetIntegerType(primitive.Size),
                    TypeKind.Float => primitive.Size == 4 ? _floatType : _doubleType,
                    TypeKind.Type => _int32Type,
                    _ => default
                };
            case PointerType pointerType:
                return _types[pointerType.TypeIndex] = _pointerType;
            case ArrayType arrayType:
                return _types[arrayType.TypeIndex] = LLVM.ArrayType(GetLLVMType(arrayType.ElementType), arrayType.Length);
            case UnionAst union:
            {
                var unionStruct = _types[union.TypeIndex] = _context.CreateNamedStruct(union.Name);
                Span<LLVMTypeRef> fields = stackalloc[] { LLVMTypeRef.CreateArray(_int8Type, GetTargetSize(union)) };
                unionStruct.StructSetBody(fields, false);
                return unionStruct;
            }
            case CompoundType compoundType:
            {
                Span<LLVMTypeRef> types = stackalloc LLVMTypeRef[compoundType.Types.Length];
                for (var i = 0; i < types.Length; i++)
                {
                    types[i] = GetLLVMType(compoundType.Types[i]);
                }
                return _types[compoundType.TypeIndex] = _context.GetStructType(types, true);
            }
            case InterfaceAst interfaceAst:
                GetInterfaceType(interfaceAst);
                return _pointerType;
            case FunctionAst functionAst:
                return _types[functionAst.TypeIndex] = _pointerType;
            default:
                Debug.Assert(false, $"Unhandled type {type.Name}");
                return default;
        }
    }

    private LLVMTypeRef GetInterfaceType(InterfaceAst interfaceAst)
    {
        var existing = _interfaceTypes[interfaceAst.TypeIndex];
        if (existing.Handle != IntPtr.Zero)
        {
            return existing;
        }

        _types[interfaceAst.TypeIndex] = _pointerType;
        Span<LLVMTypeRef> argumentTypes = stackalloc LLVMTypeRef[interfaceAst.Arguments.Count];
        for (var arg = 0; arg < argumentTypes.Length; arg++)
        {
            argumentTypes[arg] = GetLLVMType(interfaceAst.Arguments[arg].Type);
        }

        return _interfaceTypes[interfaceAst.TypeIndex] = LLVMTypeRef.CreateFunction(GetLLVMType(interfaceAst.ReturnType), argumentTypes, false);
    }

    private LLVMValueRef CreateTypeInfoIfNotExists(IType type)
    {
        var typeInfo = _typeInfos[type.TypeIndex];

        if (typeInfo.Handle != IntPtr.Zero) return typeInfo;

        switch (type)
        {
            case StructAst structAst:
                CreateTypeInfo(_structTypeInfoType, structAst.TypeIndex);
                SetStructTypeInfo(structAst);
                break;
            case EnumAst enumAst:
                CreateTypeInfoIfNotExists(enumAst.BaseType);
                DeclareEnumTypeInfo(enumAst);
                break;
            case PrimitiveAst primitive:
                DeclarePrimitiveTypeInfo(primitive);
                break;
            case PointerType pointerType:
                var typeName = GetString(pointerType.Name);
                var typeKind = LLVM.ConstInt(_int32Type, (uint)TypeKind.Pointer, 0);
                var typeSize = LLVM.ConstInt(_int32Type, _pointerSize, 0);

                typeInfo = CreateTypeInfo(_pointerTypeInfoType, pointerType.TypeIndex);

                var pointerTypeInfo = CreateTypeInfoIfNotExists(pointerType.PointedType);
                Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize, pointerTypeInfo};

                var typeInfoStruct = LLVMValueRef.CreateConstNamedStruct(_pointerTypeInfoType, fields);
                LLVM.SetInitializer(typeInfo, typeInfoStruct);
                break;
            case ArrayType arrayType:
                CreateTypeInfoIfNotExists(arrayType.ElementType);
                DeclareArrayTypeInfo(arrayType);
                break;
            case UnionAst union:
                CreateTypeInfo(_unionTypeInfoType, union.TypeIndex);

                Span<LLVMValueRef> unionFields = stackalloc LLVMValueRef[union.Fields.Count];
                Span<LLVMValueRef> unionFieldValues = stackalloc LLVMValueRef[2];
                for (var i = 0; i < union.Fields.Count; i++)
                {
                    var field = union.Fields[i];
                    unionFieldValues[0] = GetString(field.Name);
                    unionFieldValues[1] = CreateTypeInfoIfNotExists(field.Type);

                    unionFields[i] = LLVMValueRef.CreateConstNamedStruct(_unionFieldType, unionFieldValues);
                }

                DeclareUnionTypeInfo(union, unionFields);
                break;
            case CompoundType compoundType:
                Span<LLVMValueRef> typeInfos = stackalloc LLVMValueRef[compoundType.Types.Length];
                for (var i = 0; i < typeInfos.Length; i++)
                {
                    typeInfos[i] = CreateTypeInfoIfNotExists(compoundType.Types[i]);
                }

                DeclareCompoundTypeInfo(compoundType, typeInfos);
                break;
            case InterfaceAst interfaceAst:
            {
                CreateTypeInfo(_interfaceTypeInfoType, interfaceAst.TypeIndex);

                Span<LLVMValueRef> argumentValues = stackalloc LLVMValueRef[interfaceAst.Arguments.Count];
                for (var arg = 0; arg < argumentValues.Length; arg++)
                {
                    var argument = interfaceAst.Arguments[arg];
                    var argumentTypeInfo = CreateTypeInfoIfNotExists(argument.Type);

                    argumentValues[arg] = CreateArgumentType(argument, argumentTypeInfo);
                }

                var returnType = CreateTypeInfoIfNotExists(interfaceAst.ReturnType);

                DeclareInterfaceTypeInfo(interfaceAst, argumentValues, returnType);
                break;
            }
            case FunctionAst function:
            {
                var argumentCount = (function.Flags & FunctionFlags.Varargs) != 0 ? function.Arguments.Count - 1 : function.Arguments.Count;
                Span<LLVMValueRef> argumentValues = stackalloc LLVMValueRef[argumentCount];
                for (var arg = 0; arg < argumentCount; arg++)
                {
                    var argument = function.Arguments[arg];
                    var argumentTypeInfo = CreateTypeInfoIfNotExists(argument.Type);

                    argumentValues[arg] = CreateArgumentType(argument, argumentTypeInfo);
                }

                var returnType = CreateTypeInfoIfNotExists(function.ReturnType);

                CreateFunctionTypeInfo(function, argumentValues, returnType);
                break;
            }
            default:
                Debug.Assert(false, "Unhandled type info");
                break;
        }

        return _typeInfos[type.TypeIndex];
    }

    private LLVMValueRef CreateTypeInfo(LLVMTypeRef typeInfoType, int typeIndex)
    {
        var typeInfo = _module.AddGlobal(typeInfoType, $"____type_info_{typeIndex}");
        if (_multiCgu)
        {
            LLVM.SetGlobalConstant(typeInfo, 1);
            LLVM.SetUnnamedAddr(typeInfo, 1);
            if (_buildTarget.OutputType != OutputType.Executable)
            {
                LLVM.SetVisibility(typeInfo, LLVMVisibility.LLVMHiddenVisibility);
            }
        }
        else
        {
            SetPrivateConstant(typeInfo);
        }
        return _typeInfos[typeIndex] = typeInfo;
    }

    private LLVMValueRef CreateConstantArray(LLVMTypeRef elementType, LLVMTypeRef arrayType, Span<LLVMValueRef> data, string name)
    {
        var array = LLVMValueRef.CreateConstArray(elementType, data);
        var arrayGlobal = _module.AddGlobal(LLVM.TypeOf(array), name);
        SetPrivateConstant(arrayGlobal);
        LLVM.SetInitializer(arrayGlobal, array);

        var length = LLVM.ConstInt(_int64Type, (ulong)data.Length, 0);
        Span<LLVMValueRef> arrayFields = stackalloc LLVMValueRef[] {length, arrayGlobal};
        return LLVMValueRef.CreateConstNamedStruct(arrayType, arrayFields);
    }

    private void DeclareEnum(EnumAst enumAst)
    {
        _types[enumAst.TypeIndex] = GetIntegerType(enumAst.BaseType.Size);
    }

    private void DeclareEnumTypeInfo(EnumAst enumAst)
    {
        var typeName = GetString(enumAst.Name);
        var typeKind = LLVM.ConstInt(_int32Type, (uint)TypeKind.Enum, 0);
        var typeSize = LLVM.ConstInt(_int32Type, enumAst.Size, 0);

        Span<LLVMValueRef> enumValueRefs = stackalloc LLVMValueRef[enumAst.Values.Count];
        foreach (var (name, value) in enumAst.Values)
        {
            enumValueRefs[value.Index] = CreateEnumValue(name, value);
        }

        var valuesArray = CreateConstantArray(_enumValueType, _enumValueArrayType, enumValueRefs, "____enum_values");
        var attributes = MakeAttributes(enumAst.Attributes, "____enum_attributes");

        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize, _typeInfos[enumAst.BaseType.TypeIndex], valuesArray, attributes};
        CreateAndSetTypeInfo(_enumTypeInfoType, fields, enumAst.TypeIndex);
    }

    private LLVMValueRef CreateEnumValue(string name, EnumValueAst value)
    {
        var enumValueNameString = GetString(name);
        var enumValue = LLVM.ConstInt(_int64Type, (ulong)value.Value, 0);

        Span<LLVMValueRef> enumValueFields = stackalloc LLVMValueRef[] {enumValueNameString, enumValue};
        return LLVMValueRef.CreateConstNamedStruct(_enumValueType, enumValueFields);
    }

    private void DeclarePrimitive(PrimitiveAst primitive)
    {
        _types[primitive.TypeIndex] = primitive.TypeKind switch
        {
            TypeKind.Void => _voidType,
            TypeKind.Boolean => _int1Type,
            TypeKind.Integer => GetIntegerType(primitive.Size),
            TypeKind.Float => primitive.Size == 4 ? _floatType : _doubleType,
            TypeKind.Type => _int32Type,
            _ => null
        };
    }

    private void DeclarePrimitiveTypeInfo(PrimitiveAst primitive)
    {
        var typeName = GetString(primitive.Name);
        var typeKind = LLVM.ConstInt(_int32Type, (uint)primitive.TypeKind, 0);
        var typeSize = LLVM.ConstInt(_int32Type, primitive.Size, 0);

        if (primitive.TypeKind == TypeKind.Integer)
        {
            var signed = LLVM.ConstInt(_int1Type, (byte)(primitive.Signed ? 1 : 0), 0);
            Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize, signed};
            CreateAndSetTypeInfo(_integerTypeInfoType, fields, primitive.TypeIndex);
        }
        else
        {
            Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize};
            CreateAndSetTypeInfo(_typeInfoType, fields, primitive.TypeIndex);
        }
    }

    private void DeclarePointerType(PointerType pointerType)
    {
        _types[pointerType.TypeIndex] = _pointerType;
    }

    private void DeclarePointerTypeInfo(PointerType pointerType)
    {
        var typeName = GetString(pointerType.Name);
        var typeKind = LLVM.ConstInt(_int32Type, (uint)TypeKind.Pointer, 0);
        var typeSize = LLVM.ConstInt(_int32Type, _pointerSize, 0);

        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize, _typeInfos[pointerType.PointedType.TypeIndex]};
        CreateAndSetTypeInfo(_pointerTypeInfoType, fields, pointerType.TypeIndex);
    }

    private void DeclareArrayType(ArrayType arrayType)
    {
        _types[arrayType.TypeIndex] = LLVM.ArrayType(_types[arrayType.ElementType.TypeIndex], arrayType.Length);
    }

    private void DeclareArrayTypeInfo(ArrayType arrayType)
    {
        var typeName = GetString(arrayType.Name);
        var typeKind = LLVM.ConstInt(_int32Type, (uint)TypeKind.CArray, 0);
        var typeSize = LLVM.ConstInt(_int32Type, GetTargetSize(arrayType), 0);
        var arrayLength = LLVM.ConstInt(_int32Type, arrayType.Length, 0);

        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize, arrayLength, _typeInfos[arrayType.ElementType.TypeIndex]};
        CreateAndSetTypeInfo(_arrayTypeInfoType, fields, arrayType.TypeIndex);
    }

    private void DeclareUnion(UnionAst union)
    {
        var type = _types[union.TypeIndex] = _context.CreateNamedStruct(union.Name);

        Span<LLVMTypeRef> fields = stackalloc []{LLVMTypeRef.CreateArray(_int8Type, GetTargetSize(union))};
        type.StructSetBody(fields, false);
    }

    private void DeclareUnionTypeInfo(UnionAst union)
    {
        Span<LLVMValueRef> unionFields = stackalloc LLVMValueRef[union.Fields.Count];
        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[2];

        for (var i = 0; i < union.Fields.Count; i++)
        {
            var field = union.Fields[i];
            fields[0] = GetString(field.Name);
            fields[1] = _typeInfos[field.Type.TypeIndex];

            unionFields[i] = LLVMValueRef.CreateConstNamedStruct(_unionFieldType, fields);
        }

        DeclareUnionTypeInfo(union, unionFields);
    }

    private void DeclareUnionTypeInfo(UnionAst union, Span<LLVMValueRef> unionFields)
    {
        var typeName = GetString(union.Name);

        var typeKind = LLVM.ConstInt(_int32Type, (uint)TypeKind.Union, 0);
        var typeSize = LLVM.ConstInt(_int32Type, GetTargetSize(union), 0);
        var unionFieldsArray = CreateConstantArray(_unionFieldType, _unionFieldArrayType, unionFields, "____union_fields");

        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize, unionFieldsArray};
        var typeInfoStruct = LLVMValueRef.CreateConstNamedStruct(_unionTypeInfoType, fields);

        LLVM.SetInitializer(_typeInfos[union.TypeIndex], typeInfoStruct);
    }

    private void DeclareCompoundType(CompoundType compoundType)
    {
        Span<LLVMTypeRef> types = stackalloc LLVMTypeRef[compoundType.Types.Length];

        for (var i = 0; i < types.Length; i++)
        {
            var type = compoundType.Types[i];
            types[i] = _types[type.TypeIndex];
        }

        _types[compoundType.TypeIndex] = _context.GetStructType(types, true);
    }

    private void DeclareCompoundTypeAndTypeInfo(CompoundType compoundType)
    {
        Span<LLVMTypeRef> types = stackalloc LLVMTypeRef[compoundType.Types.Length];
        Span<LLVMValueRef> typeInfos = stackalloc LLVMValueRef[compoundType.Types.Length];

        for (var i = 0; i < types.Length; i++)
        {
            var type = compoundType.Types[i];
            types[i] = _types[type.TypeIndex];
            typeInfos[i] = _typeInfos[type.TypeIndex];
        }

        _types[compoundType.TypeIndex] = _context.GetStructType(types, true);

        DeclareCompoundTypeInfo(compoundType, typeInfos);
    }

    private void DeclareCompoundTypeInfo(CompoundType compoundType, Span<LLVMValueRef> typeInfos)
    {
        var typeName = GetString(compoundType.Name);
        var typeKind = LLVM.ConstInt(_int32Type, (uint)TypeKind.Compound, 0);
        var typeSize = LLVM.ConstInt(_int32Type, GetTargetSize(compoundType), 0);
        var typeInfoArray = CreateConstantArray(_typeInfoType, _typeInfoArrayType, typeInfos, "____compound_types");

        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize, typeInfoArray};
        CreateAndSetTypeInfo(_compoundTypeInfoType, fields, compoundType.TypeIndex);
    }

    private void DeclareInterfaceType(InterfaceAst interfaceAst)
    {
        Span<LLVMTypeRef> argumentTypes = stackalloc LLVMTypeRef[interfaceAst.Arguments.Count];
        for (var arg = 0; arg < argumentTypes.Length; arg++)
        {
            var argument = interfaceAst.Arguments[arg];
            argumentTypes[arg] = _types[argument.Type.TypeIndex];
        }

        _interfaceTypes[interfaceAst.TypeIndex] = LLVMTypeRef.CreateFunction(_types[interfaceAst.ReturnType.TypeIndex], argumentTypes, false);
        _types[interfaceAst.TypeIndex] = _pointerType;
    }

    private void DeclareInterfaceTypeAndTypeInfo(InterfaceAst interfaceAst)
    {
        var argumentCount = interfaceAst.Arguments.Count;
        Span<LLVMTypeRef> argumentTypes = stackalloc LLVMTypeRef[argumentCount];
        Span<LLVMValueRef> argumentValues = stackalloc LLVMValueRef[argumentCount];
        for (var arg = 0; arg < argumentCount; arg++)
        {
            var argument = interfaceAst.Arguments[arg];
            argumentTypes[arg] = _types[argument.Type.TypeIndex];
            var argumentTypeInfo = _typeInfos[argument.Type.TypeIndex];

            argumentValues[arg] = CreateArgumentType(argument, argumentTypeInfo);
        }

        _interfaceTypes[interfaceAst.TypeIndex] = LLVMTypeRef.CreateFunction(_types[interfaceAst.ReturnType.TypeIndex], argumentTypes, false);
        _types[interfaceAst.TypeIndex] = _pointerType;

        var returnType = _typeInfos[interfaceAst.ReturnType.TypeIndex];

        DeclareInterfaceTypeInfo(interfaceAst, argumentValues, returnType);
    }

    private void DeclareInterfaceTypeInfo(InterfaceAst interfaceAst, Span<LLVMValueRef> argumentValues, LLVMValueRef returnType)
    {
        var typeName = GetString(interfaceAst.Name);
        var typeSize = LLVM.ConstInt(_int32Type, _pointerSize, 0);
        var arguments = argumentValues.Length == 0 ? _defaultArguments : CreateConstantArray(_argumentType, _argumentArrayType, argumentValues, "____arguments");
        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, _interfaceTypeKind, typeSize, returnType, arguments};

        var typeInfoStruct = LLVMValueRef.CreateConstNamedStruct(_interfaceTypeInfoType, fields);
        LLVM.SetInitializer(_typeInfos[interfaceAst.TypeIndex], typeInfoStruct);
    }

    private void SetStructTypeFields(StructAst structAst)
    {
        Span<LLVMTypeRef> structFields = stackalloc LLVMTypeRef[structAst.Fields.Count];

        for (var i = 0; i < structAst.Fields.Count; i++)
        {
            var field = structAst.Fields[i];
            structFields[i] = _types[field.Type.TypeIndex];
        }
        _types[structAst.TypeIndex].StructSetBody(structFields, false);

        if (_emitDebug)
        {
            CreateDebugStructType(structAst);
        }
    }

    private void SetStructTypeFieldsAndTypeInfo(StructAst structAst)
    {
        LLVMValueRef structTypeInfoFields;

        if (structAst.Fields.Any())
        {
            Span<LLVMTypeRef> structFields = stackalloc LLVMTypeRef[structAst.Fields.Count];
            Span<LLVMValueRef> typeFields = stackalloc LLVMValueRef[structAst.Fields.Count];

            for (var i = 0; i < structAst.Fields.Count; i++)
            {
                var field = structAst.Fields[i];
                structFields[i] = _types[field.Type.TypeIndex];
                typeFields[i] = GetStructFieldTypeInfo(field, GetTargetFieldOffset(structAst, i), _typeInfos[field.Type.TypeIndex]);
            }
            _types[structAst.TypeIndex].StructSetBody(structFields, false);

            structTypeInfoFields = CreateConstantArray(_typeFieldType, _typeFieldArrayType, typeFields, "____type_fields");

            if (_emitDebug)
            {
                CreateDebugStructType(structAst);
            }
        }
        else
        {
            structTypeInfoFields = _defaultFields;
        }

        SetStructTypeInfo(structAst, structTypeInfoFields);
    }

    private void SetStructTypeInfo(StructAst structAst)
    {
        LLVMValueRef structTypeInfoFields;

        if (structAst.Fields.Any())
        {
            Span<LLVMValueRef> typeFields = stackalloc LLVMValueRef[structAst.Fields.Count];

            for (var i = 0; i < structAst.Fields.Count; i++)
            {
                var field = structAst.Fields[i];
                var fieldTypeInfo = CreateTypeInfoIfNotExists(field.Type);

                typeFields[i] = GetStructFieldTypeInfo(field, GetTargetFieldOffset(structAst, i), fieldTypeInfo);
            }

            structTypeInfoFields = CreateConstantArray(_typeFieldType, _typeFieldArrayType, typeFields, "____type_fields");
        }
        else
        {
            structTypeInfoFields = _defaultFields;
        }

        SetStructTypeInfo(structAst, structTypeInfoFields);
    }

    private LLVMValueRef GetStructFieldTypeInfo(StructFieldAst field, uint offset, LLVMValueRef fieldTypeInfo)
    {
        var fieldNameString = GetString(field.Name);
        var fieldOffset = LLVM.ConstInt(_int32Type, offset, 0);
        var fieldAttributes = MakeAttributes(field.Attributes, "____field_attributes");

        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[] {fieldNameString, fieldOffset, fieldTypeInfo, fieldAttributes};
        return LLVMValueRef.CreateConstNamedStruct(_typeFieldType, fields);
    }

    private void SetStructTypeInfo(StructAst structAst, LLVMValueRef structTypeInfoFields)
    {
        var typeName = GetString(structAst.Name);
        var typeKind = LLVM.ConstInt(_int32Type, (uint)structAst.TypeKind, 0);
        var typeSize = LLVM.ConstInt(_int32Type, GetTargetSize(structAst), 0);
        var attributes = MakeAttributes(structAst.Attributes, "____struct_attributes");

        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeName, typeKind, typeSize, structTypeInfoFields, attributes};
        var typeInfoStruct = LLVMValueRef.CreateConstNamedStruct(_structTypeInfoType, fields);

        LLVM.SetInitializer(_typeInfos[structAst.TypeIndex], typeInfoStruct);
    }

    private void CreateFunctionTypeInfo(FunctionAst function)
    {
        var argumentCount = (function.Flags & FunctionFlags.Varargs) != 0 ? function.Arguments.Count - 1 : function.Arguments.Count;
        Span<LLVMValueRef> argumentValues = stackalloc LLVMValueRef[argumentCount];
        for (var arg = 0; arg < argumentCount; arg++)
        {
            var argument = function.Arguments[arg];
            var argumentTypeInfo = _typeInfos[argument.Type.TypeIndex];

            argumentValues[arg] = CreateArgumentType(argument, argumentTypeInfo);
        }

        var returnType = _typeInfos[function.ReturnType.TypeIndex];

        CreateFunctionTypeInfo(function, argumentValues, returnType);
    }

    private LLVMValueRef CreateArgumentType(DeclarationAst argument, LLVMValueRef argumentTypeInfo)
    {
        var argNameString = GetString(argument.Name);
        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[] {argNameString, argumentTypeInfo};
        return LLVMValueRef.CreateConstNamedStruct(_argumentType, fields);
    }

    private void CreateFunctionTypeInfo(FunctionAst function, Span<LLVMValueRef> argumentValues, LLVMValueRef returnType)
    {
        var typeNameString = GetString(function.Name);
        var arguments = argumentValues.Length == 0 ? _defaultArguments : CreateConstantArray(_argumentType, _argumentArrayType, argumentValues, "____arguments");
        var attributes = MakeAttributes(function.Attributes, "____function_attributes");
        Span<LLVMValueRef> fields = stackalloc LLVMValueRef[]{typeNameString, _functionTypeKind, _zeroInt, returnType, arguments, attributes};

        CreateAndSetTypeInfo(_functionTypeInfoType, fields, function.TypeIndex);
    }

    private LLVMValueRef MakeAttributes(List<string> attributes, string name)
    {
        if (attributes == null) return _defaultAttributes;

        Span<LLVMValueRef> attributeRefs = stackalloc LLVMValueRef[attributes.Count];
        for (var i = 0; i < attributeRefs.Length; i++)
        {
            attributeRefs[i] = GetString(attributes[i]);
        }
        return CreateConstantArray(_stringType, _stringArrayType, attributeRefs, name);
    }

    private void CreateAndSetTypeInfo(LLVMTypeRef typeInfoType, Span<LLVMValueRef> fields, int typeIndex)
    {
        var typeInfo = CreateTypeInfo(typeInfoType, typeIndex);

        var typeInfoStruct = LLVMValueRef.CreateConstNamedStruct(typeInfoType, fields);
        LLVM.SetInitializer(typeInfo, typeInfoStruct);
    }

    private LLVMTypeRef GetIntegerType(uint size)
    {
        return size switch
        {
            1 => _int8Type,
            2 => _int16Type,
            4 => _int32Type,
            8 => _int64Type,
            _ => _int32Type
        };
    }

    private void SetPrivateConstant(LLVMValueRef variable)
    {
        LLVM.SetLinkage(variable, LLVMLinkage.LLVMPrivateLinkage);
        LLVM.SetGlobalConstant(variable, 1);
        LLVM.SetUnnamedAddr(variable, 1);
    }

    private LLVMValueRef WriteFunctionDefinition(string name, FunctionIR function, bool isOwned)
    {
        LLVMValueRef functionPointer;

        if (_emitDebug && isOwned && function.Instructions != null)
        {
            var varargs = (function.Source.Flags & FunctionFlags.Varargs) != 0;
            var sourceArguments = function.Source.Arguments;
            var argumentCount = varargs ? sourceArguments.Count - 1 : sourceArguments.Count;

            // Get the argument types and create debug symbols
            Span<LLVMTypeRef> argumentTypes = stackalloc LLVMTypeRef[argumentCount];
            Span<LLVMMetadataRef> debugArgumentTypes = stackalloc LLVMMetadataRef[argumentCount + 1];
            debugArgumentTypes[0] = GetDebugType(function.Source.ReturnType);

            for (var i = 0; i < argumentCount; i++)
            {
                var argumentType = sourceArguments[i].Type;
                argumentTypes[i] = GetLLVMType(argumentType);
                debugArgumentTypes[i + 1] = GetDebugType(argumentType);
            }

            var file = _debugFiles[function.Source.FileIndex];
            var debugFunctionType = _debugBuilder.CreateSubroutineType(file, debugArgumentTypes, LLVMDIFlags.LLVMDIFlagZero);
            var debugFunction = _debugFunctions[function.Source.FunctionIndex] = _debugBuilder.CreateFunction(file, function.Source.Name, name, file, function.Source.Line, debugFunctionType, 0, 1, function.Source.Line, LLVMDIFlags.LLVMDIFlagPrototyped, 0);

            // Declare the function
            var functionType = _functionTypes[function.Source.FunctionIndex] = LLVMTypeRef.CreateFunction(GetLLVMType(function.Source.ReturnType), argumentTypes, varargs);
            functionPointer = _module.AddFunction(name, functionType);
            LLVM.SetSubprogram(functionPointer, debugFunction);
        }
        else
        {
            var functionType = GetFunctionType(function.Source);
            functionPointer = _module.AddFunction(name, functionType);
        }

        LLVM.AddAttributeAtIndex(functionPointer, LLVMAttributeIndex.LLVMAttributeFunctionIndex, _framePointerAttribute);

        if (function.Instructions == null && IsWasm(_buildTarget) && function.Source is FunctionAst externFunc && externFunc.ExternLib != null)
        {
            AddStringAttribute(functionPointer, "wasm-import-module", externFunc.ExternLib);
            AddStringAttribute(functionPointer, "wasm-import-name", externFunc.Name);
        }

        if (function.Instructions != null && _buildTarget.OutputType != OutputType.Executable)
        {
            if (IsTargetExported(_buildTarget, function.Source))
            {
                if (isOwned && IsWasm(_buildTarget))
                {
                    AddStringAttribute(functionPointer, "wasm-export-name", name);
                }
                #if _WINDOWS
                else if (isOwned && _buildTarget.OutputType == OutputType.SharedLibrary)
                {
                    LLVM.SetDLLStorageClass(functionPointer, LLVMDLLStorageClass.LLVMDLLExportStorageClass);
                }
                #endif
            }
            else if (isOwned && !_multiCgu)
            {
                LLVM.SetLinkage(functionPointer, LLVMLinkage.LLVMInternalLinkage);
            }
            else if (_multiCgu)
            {
                LLVM.SetVisibility(functionPointer, LLVMVisibility.LLVMHiddenVisibility);
            }
        }

        if (function.Source is FunctionAst sourceFunction)
        {
            _types[sourceFunction.TypeIndex] = _pointerType;
        }

        _functions[function.Source.FunctionIndex] = functionPointer;
        return functionPointer;
    }

    private LLVMTypeRef GetFunctionType(IFunction function)
    {
        var type = _functionTypes[function.FunctionIndex];
        if (type.Handle != IntPtr.Zero)
        {
            return type;
        }

        var varargs = (function.Flags & FunctionFlags.Varargs) != 0;
        var sourceArguments = function.Arguments;
        var argumentCount = varargs ? sourceArguments.Count - 1 : sourceArguments.Count;

        Span<LLVMTypeRef> argumentTypes = stackalloc LLVMTypeRef[argumentCount];
        for (var i = 0; i < argumentCount; i++)
        {
            argumentTypes[i] = GetLLVMType(sourceArguments[i].Type);
        }
        return _functionTypes[function.FunctionIndex] = LLVMTypeRef.CreateFunction(GetLLVMType(function.ReturnType), argumentTypes, varargs);
    }

    private LLVMValueRef GetOrCreateFunctionDefinition(int functionIndex)
    {
        var functionPointer = _functions[functionIndex];
        if (functionPointer.Handle == IntPtr.Zero)
        {
            var function = Program.Functions[functionIndex];
            functionPointer = WriteFunctionDefinition(GetFunctionSymbolName(function), function, isOwned: false);
        }

        return functionPointer;
    }

    private void WriteFunction(LLVMValueRef functionPointer, FunctionIR function)
    {
        var stackBlock = _context.AppendBasicBlock(functionPointer, "__stack");
        LLVM.PositionBuilderAtEnd(_builder, stackBlock);
        _builder.CurrentDebugLocation = null;

        // Allocate the function stack
        Span<LLVMValueRef> allocations = stackalloc LLVMValueRef[function.Allocations.Count];
        foreach (var allocation in function.Allocations)
        {
            if (allocation.Array)
            {
                allocations[allocation.Index] = _builder.BuildAlloca(LLVM.ArrayType(GetLLVMType(allocation.Type), allocation.ArrayLength));
            }
            else
            {
                allocations[allocation.Index] = _builder.BuildAlloca(GetLLVMType(allocation.Type));
            }
        }

        LLVMValueRef stackPointer = null;
        if (function.SaveStack)
        {
            stackPointer = _builder.BuildAlloca(_pointerType);

            if (_stackSave == null)
            {
                _stackSaveType = LLVMTypeRef.CreateFunction(_pointerType, Array.Empty<LLVMTypeRef>());
                _stackSave = _module.AddFunction("llvm.stacksave.p0", _stackSaveType);
            }

            var stackPointerValue = _builder.BuildCall2(_stackSaveType, _stackSave, Array.Empty<LLVMValueRef>(), "stackPointer");
            _builder.BuildStore(stackPointerValue, stackPointer);
        }

        // Declare the basic blocks
        Span<LLVMBasicBlockRef> basicBlocks = stackalloc LLVMBasicBlockRef[function.BasicBlocks.Count];
        foreach (var block in function.BasicBlocks)
        {
            basicBlocks[block.Index] = _context.AppendBasicBlock(functionPointer, block.Index.ToString());
        }

        if (function.BasicBlocks.Any())
        {
            _builder.BuildBr(basicBlocks[0]);
        }

        LLVMMetadataRef debugBlock = null;
        LLVMMetadataRef file = null;
        LLVMMetadataRef expression = null;
        IScope currentScope = null;
        Dictionary<IScope, LLVMMetadataRef> lexicalBlocks = null;
        if (_emitDebug)
        {
            debugBlock = _debugFunctions[function.Source.FunctionIndex];
            file = _debugFiles[function.Source.FileIndex];
            expression = LLVM.DIBuilderCreateExpression(_debugBuilder, null, UIntPtr.Zero);
            currentScope = function.Source.Body;
            lexicalBlocks = new() { [function.Source.Body] = debugBlock };
        }

        // Write the instructions
        var blockIndex = 0;
        var instructionIndex = 0;
        var instructions = CollectionsMarshal.AsSpan(function.Instructions);
        Span<LLVMValueRef> values = stackalloc LLVMValueRef[function.ValueCount];
        while (blockIndex < function.BasicBlocks.Count)
        {
            LLVM.PositionBuilderAtEnd(_builder, basicBlocks[blockIndex]); // Redundant for the first pass, not a big deal
            var instructionToStopAt = blockIndex < function.BasicBlocks.Count - 1 ? function.BasicBlocks[blockIndex + 1].Location : instructions.Length;
            var breakToNextBlock = true;
            while (instructionIndex < instructionToStopAt)
            {
                ref readonly var instruction = ref instructions[instructionIndex++];

                if (_emitDebug && currentScope != instruction.Scope)
                {
                    if (!lexicalBlocks.TryGetValue(instruction.Scope, out var newDebugBlock))
                    {
                        var newScope = (ScopeAst)instruction.Scope;
                        newDebugBlock = lexicalBlocks[newScope] = LLVM.DIBuilderCreateLexicalBlock(_debugBuilder, debugBlock, _debugFiles[newScope.FileIndex], newScope.Line, newScope.Column);
                    }
                    currentScope = instruction.Scope;
                    debugBlock = newDebugBlock;
                }

                switch (instruction.Type)
                {
                    case InstructionType.Jump:
                    {
                        _builder.BuildBr(basicBlocks[instruction.Value1.JumpBlock.Index]);
                        breakToNextBlock = false;
                        break;
                    }
                    case InstructionType.ConditionalJump:
                    {
                        var condition = GetValue(instruction.Value1, values, allocations, functionPointer);
                        _builder.BuildCondBr(condition, basicBlocks[instruction.Value2.JumpBlock.Index], basicBlocks[blockIndex + 1]);
                        breakToNextBlock = false;
                        break;
                    }
                    case InstructionType.Return:
                    {
                        if (function.SaveStack)
                        {
                            BuildStackRestore(stackPointer);
                        }
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        _builder.BuildRet(value);
                        breakToNextBlock = false;
                        break;
                    }
                    case InstructionType.ReturnVoid:
                    {
                        if (function.SaveStack)
                        {
                            BuildStackRestore(stackPointer);
                        }
                        _builder.BuildRetVoid();
                        breakToNextBlock = false;
                        break;
                    }
                    case InstructionType.Load:
                    case InstructionType.LoadPointer:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildLoad2(GetLLVMType(instruction.LoadType), value);
                        break;
                    }
                    case InstructionType.Store:
                    {
                        var pointer = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var value = GetValue(instruction.Value2, values, allocations, functionPointer);
                        _builder.BuildStore(value, pointer);
                        break;
                    }
                    case InstructionType.InitializeUnion:
                    {
                        if (_memset == null)
                        {
                            Span<LLVMTypeRef> argumentTypes = stackalloc LLVMTypeRef[]{_pointerType, _int8Type, _int32Type, _int1Type};
                            _memsetType = LLVMTypeRef.CreateFunction(_voidType, argumentTypes, false);
                            _memset = _module.AddFunction("llvm.memset.inline.p0.i32", _memsetType);
                        }

                        var pointer = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var zero = LLVMValueRef.CreateConstInt(_int8Type, 0, false);
                        var unionSize = instruction.LoadType != null ? GetTargetSize(instruction.LoadType) : (uint)instruction.Int;
                        var length = LLVMValueRef.CreateConstInt(_int32Type, unionSize, false);
                        var volatileFlag = LLVMValueRef.CreateConstInt(_int1Type, 0, false);
                        Span<LLVMValueRef> arguments = stackalloc []{pointer, zero, length, volatileFlag};
                        _builder.BuildCall2(_memsetType, _memset, arguments, string.Empty);
                        break;
                    }
                    case InstructionType.GetPointer:
                    {
                        var pointer = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var index = GetValue(instruction.Value2, values, allocations, functionPointer);
                        var elementType = GetPointerElementType(instruction.LoadType);
                        Span<LLVMValueRef> indices = stackalloc []{index};
                        values[instruction.ValueIndex] = _builder.BuildGEP2(elementType, pointer, indices, string.Empty);
                        break;
                    }
                    case InstructionType.GetStructPointer:
                    {
                        var pointer = GetValue(instruction.Value1, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildStructGEP2(GetLLVMType(instruction.LoadType), pointer, (uint)instruction.Index);
                        break;
                    }
                    case InstructionType.GetUnionPointer:
                    {
                        values[instruction.ValueIndex] = GetValue(instruction.Value1, values, allocations, functionPointer);
                        break;
                    }
                    case InstructionType.Call:
                    {
                        var callee = Program.Functions[instruction.Index];
                        if ((callee.Source.Flags & FunctionFlags.Wasm) != 0)
                        {
                            values[instruction.ValueIndex] = BuildWasmIntrinsic(callee.Source, instruction, values, allocations, functionPointer);
                            break;
                        }

                        var callFunction = GetOrCreateFunctionDefinition(instruction.Index);
                        var callFunctionType = _functionTypes[instruction.Index];
                        Span<LLVMValueRef> arguments = stackalloc LLVMValueRef[instruction.Value1.Values.Length];
                        for (var i = 0; i < instruction.Value1.Values.Length; i++)
                        {
                            arguments[i] = GetValue(instruction.Value1.Values[i], values, allocations, functionPointer);
                        }
                        values[instruction.ValueIndex] = _builder.BuildCall2(callFunctionType, callFunction, arguments, string.Empty);
                        break;
                    }
                    case InstructionType.CallFunctionPointer:
                    {
                        var callFunction = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var callFunctionType = GetInterfaceType((InterfaceAst)instruction.Value1.Type);
                        Debug.Assert(callFunctionType != null);
                        Span<LLVMValueRef> arguments = stackalloc LLVMValueRef[instruction.Value2.Values.Length];
                        for (var i = 0; i < instruction.Value2.Values.Length; i++)
                        {
                            arguments[i] = GetValue(instruction.Value2.Values[i], values, allocations, functionPointer);
                        }
                        values[instruction.ValueIndex] = _builder.BuildCall2(callFunctionType, callFunction, arguments, string.Empty);
                        break;
                    }
                    case InstructionType.SystemCall:
                    {
                        if (IsWasm(_buildTarget))
                        {
                            Console.WriteLine($"Error: System calls are not supported for WebAssembly target ({BuildSettings.FileName(instruction.Source.FileIndex)}:{instruction.Source.Line}:{instruction.Source.Column})");
                            Environment.Exit(ErrorCodes.BuildError);
                        }

                        Span<LLVMValueRef> arguments = stackalloc LLVMValueRef[instruction.Value1.Values.Length];
                        for (var i = 0; i < arguments.Length; i++)
                        {
                            arguments[i] = GetValue(instruction.Value1.Values[i], values, allocations, functionPointer);
                        }

                        var syscallFunction = (FunctionAst)instruction.Source;
                        var functionType = GetFunctionType(syscallFunction);

                        var assembly = $"mov rax, {instruction.Index}; syscall;";

                        string constraint;
                        if (instruction.Flag)
                        {
                            constraint = arguments.Length switch
                            {
                                1 => "{di},~{rcx},~{r11}",
                                2 => "{di},{si},~{rcx},~{r11}",
                                3 => "{di},{si},{dx},~{rcx},~{r11}",
                                4 => "{di},{si},{dx},{r10},~{rcx},~{r11}",
                                5 => "{di},{si},{dx},{r10},{r8},~{rcx},~{r11}",
                                6 => "{di},{si},{dx},{r10},{r8},{r9},~{rcx},~{r11}",
                                _ => "~{rcx},~{r11}"
                            };
                        }
                        else
                        {
                            constraint = arguments.Length switch
                            {
                                1 => "=A,{di},~{rcx},~{r11}",
                                2 => "=A,{di},{si},~{rcx},~{r11}",
                                3 => "=A,{di},{si},{dx},~{rcx},~{r11}",
                                4 => "=A,{di},{si},{dx},{r10},~{rcx},~{r11}",
                                5 => "=A,{di},{si},{dx},{r10},{r8},~{rcx},~{r11}",
                                6 => "=A,{di},{si},{dx},{r10},{r8},{r9},~{rcx},~{r11}",
                                _ => "=A,~{rcx},~{r11}"
                            };
                        }

                        values[instruction.ValueIndex] = BuildAssemblyCall(assembly, constraint, functionType, arguments);
                        break;
                    }
                    case InstructionType.InlineAssembly:
                    {
                        if (IsWasm(_buildTarget))
                        {
                            Console.WriteLine($"Error: Inline assembly is not supported for WebAssembly target ({BuildSettings.FileName(instruction.Source.FileIndex)}:{instruction.Source.Line}:{instruction.Source.Column})");
                            Environment.Exit(ErrorCodes.BuildError);
                        }

                        var assembly = (AssemblyAst)instruction.Source;

                        var i = 0;
                        Span<LLVMValueRef> arguments = stackalloc LLVMValueRef[assembly.InRegisters.Count];
                        Span<LLVMTypeRef> argumentTypes = stackalloc LLVMTypeRef[assembly.InRegisters.Count];
                        var assemblyString = new StringBuilder();
                        var constraintString = new StringBuilder();

                        // Declare the inputs and write the assembly instructions
                        if (arguments.Length > 0)
                        {
                            foreach (var (register, input) in assembly.InRegisters)
                            {
                                var inputValue = instruction.Value1.Values[i];
                                arguments[i] = GetValue(inputValue, values, allocations, functionPointer);
                                argumentTypes[i++] = GetLLVMType(inputValue.Type);
                                constraintString.AppendFormat("{{{0}}},", register);
                            }
                            constraintString.Remove(constraintString.Length-1, 1);
                        }

                        if (assembly.Instructions.Count > 0)
                        {
                            foreach (var instr in assembly.Instructions)
                            {
                                assemblyString.Append(instr.Instruction);
                                AppendOperand(assemblyString, instr.Value1, instr.Definition.Value1, true);
                                if (instr.MaskRegister != null)
                                {
                                    assemblyString.AppendFormat(" {{{0}}}", instr.MaskRegister);
                                    if (instr.ZeroMasking)
                                    {
                                        assemblyString.Append("{z}");
                                    }
                                }
                                AppendOperand(assemblyString, instr.Value2, instr.Definition.Value2, false);
                                AppendOperand(assemblyString, instr.Value3, instr.Definition.Value3, false);
                                AppendOperand(assemblyString, instr.Value4, instr.Definition.Value4, false);
                                assemblyString.Append(";\n");
                            }

                            var assemblyBodyType = LLVMTypeRef.CreateFunction(_voidType, argumentTypes, false);
                            BuildAssemblyCall(assemblyString.ToString(), constraintString.ToString(), assemblyBodyType, arguments);
                        }

                        // Capture the output registers if necessary
                        if (assembly.OutValues.Count > 0)
                        {
                            arguments = stackalloc LLVMValueRef[assembly.OutValues.Count];
                            argumentTypes = stackalloc LLVMTypeRef[assembly.OutValues.Count];
                            Span<LLVMAttributeRef> argumentElementTypes = stackalloc LLVMAttributeRef[assembly.OutValues.Count];
                            assemblyString.Clear();
                            constraintString.Clear();
                            for (i = 0; i < assembly.OutValues.Count; i++)
                            {
                                var output = assembly.OutValues[i];
                                var outputValue = instruction.Value2.Values[i];
                                arguments[i] = GetValue(outputValue, values, allocations, functionPointer);
                                var type = outputValue.Type;
                                var pointedType = GetLLVMType(type);
                                argumentTypes[i] = _pointerType;
                                argumentElementTypes[i] = LLVM.CreateTypeAttribute(_context, _elementTypeAttributeKind, pointedType);

                                switch (type.TypeKind)
                                {
                                    case TypeKind.Void:
                                    case TypeKind.Boolean:
                                    case TypeKind.Integer:
                                    case TypeKind.Enum:
                                    case TypeKind.Type:
                                        assemblyString.Append("mov ");
                                        break;
                                    case TypeKind.Float:
                                        if (type.Size == 4)
                                        {
                                            assemblyString.Append("movss ");
                                        }
                                        else
                                        {
                                            assemblyString.Append("movsd ");
                                        }
                                        break;
                                    default:
                                        assemblyString.Append("mov ");
                                        break;
                                }
                                assemblyString.AppendFormat("%{0}, ${1}; ", output.Register, i);
                                constraintString.Append("=*m,");
                            }
                            constraintString.Remove(constraintString.Length-1, 1);

                            var assemblyOutputType = LLVMTypeRef.CreateFunction(_voidType, argumentTypes, false);
                            var call = BuildAssemblyCall(assemblyString.ToString(), constraintString.ToString(), assemblyOutputType, arguments, LLVMInlineAsmDialect.LLVMInlineAsmDialectATT);

                            for (i = 0; i < argumentElementTypes.Length; i++)
                            {
                                LLVM.AddCallSiteAttribute(call, (LLVMAttributeIndex)i + 1, argumentElementTypes[i]);
                            }
                        }
                        break;
                    }
                    case InstructionType.IntegerExtend:
                    case InstructionType.UnsignedIntegerToIntegerExtend:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildSExtOrBitCast(value, targetType);
                        break;
                    }
                    case InstructionType.UnsignedIntegerExtend:
                    case InstructionType.IntegerToUnsignedIntegerExtend:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildZExtOrBitCast(value, targetType);
                        break;
                    }
                    case InstructionType.IntegerTruncate:
                    case InstructionType.UnsignedIntegerToIntegerTruncate:
                    case InstructionType.UnsignedIntegerTruncate:
                    case InstructionType.IntegerToUnsignedIntegerTruncate:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildTrunc(value, targetType);
                        break;
                    }
                    case InstructionType.IntegerToFloatCast:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildSIToFP(value, targetType);
                        break;
                    }
                    case InstructionType.UnsignedIntegerToFloatCast:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildUIToFP(value, targetType);
                        break;
                    }
                    case InstructionType.FloatCast:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildFPCast(value, targetType);
                        break;
                    }
                    case InstructionType.FloatToIntegerCast:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildFPToSI(value, targetType);
                        break;
                    }
                    case InstructionType.FloatToUnsignedIntegerCast:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildFPToUI(value, targetType);
                        break;
                    }
                    case InstructionType.PointerCast:
                    {
                        values[instruction.ValueIndex] = GetValue(instruction.Value1, values, allocations, functionPointer);
                        break;
                    }
                    case InstructionType.PointerToIntegerCast:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildPtrToInt(value, targetType);
                        break;
                    }
                    case InstructionType.IntegerToPointerCast:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var targetType = GetLLVMType(instruction.Value2.Type);
                        values[instruction.ValueIndex] = _builder.BuildIntToPtr(value, targetType);
                        break;
                    }
                    case InstructionType.IntegerToEnumCast:
                    {
                        values[instruction.ValueIndex] = GetValue(instruction.Value1, values, allocations, functionPointer);
                        break;
                    }
                    case InstructionType.AllocateArray:
                    {
                        var pointer = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var length = GetValue(instruction.Value2, values, allocations, functionPointer);

                        var elementType = GetLLVMType(instruction.LoadType);
                        var arrayData = _builder.BuildArrayAlloca(elementType, length);
                        _builder.BuildStore(arrayData, pointer);
                        break;
                    }
                    case InstructionType.IsNull:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildIsNull(value);
                        break;
                    }
                    case InstructionType.IsNotNull:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildIsNotNull(value);
                        break;
                    }
                    case InstructionType.Not:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildNot(value);
                        break;
                    }
                    case InstructionType.IntegerNegate:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildNeg(value);
                        break;
                    }
                    case InstructionType.FloatNegate:
                    {
                        var value = GetValue(instruction.Value1, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFNeg(value);
                        break;
                    }
                    case InstructionType.And:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildAnd(lhs, rhs);
                        break;
                    }
                    case InstructionType.Or:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildOr(lhs, rhs);
                        break;
                    }
                    case InstructionType.BitwiseAnd:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildAnd(lhs, rhs);
                        break;
                    }
                    case InstructionType.BitwiseOr:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildOr(lhs, rhs);
                        break;
                    }
                    case InstructionType.Xor:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildXor(lhs, rhs);
                        break;
                    }
                    case InstructionType.PointerEquals:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        var diff = _builder.BuildPtrDiff2(lhs.TypeOf, lhs, rhs);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntEQ, diff, LLVMValueRef.CreateConstInt(LLVM.TypeOf(diff), 0, false));
                        break;
                    }
                    case InstructionType.IntegerEquals:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntEQ, lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatEquals:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFCmp(LLVMRealPredicate.LLVMRealOEQ, lhs, rhs);
                        break;
                    }
                    case InstructionType.PointerNotEquals:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        var diff = _builder.BuildPtrDiff2(lhs.TypeOf, lhs, rhs);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntNE, diff, LLVMValueRef.CreateConstInt(LLVM.TypeOf(diff), 0, false));
                        break;
                    }
                    case InstructionType.IntegerNotEquals:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntNE, lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatNotEquals:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFCmp(LLVMRealPredicate.LLVMRealONE, lhs, rhs);
                        break;
                    }
                    case InstructionType.IntegerGreaterThan:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntSGT, lhs, rhs);
                        break;
                    }
                    case InstructionType.UnsignedIntegerGreaterThan:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntUGT, lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatGreaterThan:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFCmp(LLVMRealPredicate.LLVMRealOGT, lhs, rhs);
                        break;
                    }
                    case InstructionType.IntegerGreaterThanOrEqual:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntSGE, lhs, rhs);
                        break;
                    }
                    case InstructionType.UnsignedIntegerGreaterThanOrEqual:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntUGE, lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatGreaterThanOrEqual:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFCmp(LLVMRealPredicate.LLVMRealOGE, lhs, rhs);
                        break;
                    }
                    case InstructionType.IntegerLessThan:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntSLT, lhs, rhs);
                        break;
                    }
                    case InstructionType.UnsignedIntegerLessThan:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntULT, lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatLessThan:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFCmp(LLVMRealPredicate.LLVMRealOLT, lhs, rhs);
                        break;
                    }
                    case InstructionType.IntegerLessThanOrEqual:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntSLE, lhs, rhs);
                        break;
                    }
                    case InstructionType.UnsignedIntegerLessThanOrEqual:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildICmp(LLVMIntPredicate.LLVMIntULE, lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatLessThanOrEqual:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFCmp(LLVMRealPredicate.LLVMRealOLE, lhs, rhs);
                        break;
                    }
                    case InstructionType.PointerAdd:
                    {
                        var pointer = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var index = GetValue(instruction.Value2, values, allocations, functionPointer);
                        var elementType = GetPointerElementType(instruction.LoadType);
                        Span<LLVMValueRef> indices = stackalloc []{index};
                        values[instruction.ValueIndex] = _builder.BuildGEP2(elementType, pointer, indices, string.Empty);
                        break;
                    }
                    case InstructionType.IntegerAdd:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildAdd(lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatAdd:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFAdd(lhs, rhs);
                        break;
                    }
                    case InstructionType.PointerSubtract:
                    {
                        var pointer = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var index = GetValue(instruction.Value2, values, allocations, functionPointer);
                        index = _builder.BuildNeg(index);
                        var elementType = GetPointerElementType(instruction.LoadType);
                        Span<LLVMValueRef> indices = stackalloc []{index};
                        values[instruction.ValueIndex] = _builder.BuildGEP2(elementType, pointer, indices, string.Empty);
                        break;
                    }
                    case InstructionType.IntegerSubtract:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildSub(lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatSubtract:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFSub(lhs, rhs);
                        break;
                    }
                    case InstructionType.IntegerMultiply:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildMul(lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatMultiply:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFMul(lhs, rhs);
                        break;
                    }
                    case InstructionType.IntegerDivide:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildSDiv(lhs, rhs);
                        break;
                    }
                    case InstructionType.UnsignedIntegerDivide:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildUDiv(lhs, rhs);
                        break;
                    }
                    case InstructionType.FloatDivide:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildFDiv(lhs, rhs);
                        break;
                    }
                    case InstructionType.IntegerModulus:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildSRem(lhs, rhs);
                        break;
                    }
                    case InstructionType.UnsignedIntegerModulus:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildURem(lhs, rhs);
                        break;
                    }
                    case InstructionType.ShiftRight:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildAShr(lhs, rhs);
                        break;
                    }
                    case InstructionType.ShiftLeft:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        values[instruction.ValueIndex] = _builder.BuildShl(lhs, rhs);
                        break;
                    }
                    case InstructionType.RotateRight:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        var result = _builder.BuildAShr(lhs, rhs);

                        var type = instruction.Value1.Type;
                        var maskSize = LLVMValueRef.CreateConstInt(GetLLVMType(type), type.Size * 8, false);
                        var maskShift = _builder.BuildSub(maskSize, rhs);

                        var mask = _builder.BuildShl(lhs, maskShift);

                        values[instruction.ValueIndex] = result.IsUndef ? mask : _builder.BuildOr(result, mask);
                        break;
                    }
                    case InstructionType.RotateLeft:
                    {
                        var lhs = GetValue(instruction.Value1, values, allocations, functionPointer);
                        var rhs = GetValue(instruction.Value2, values, allocations, functionPointer);
                        var result = _builder.BuildShl(lhs, rhs);

                        var type = instruction.Value1.Type;
                        var maskSize = LLVMValueRef.CreateConstInt(GetLLVMType(type), type.Size * 8, false);
                        var maskShift = _builder.BuildSub(maskSize, rhs);

                        var mask = _builder.BuildAShr(lhs, maskShift);

                        values[instruction.ValueIndex] = result.IsUndef ? mask : _builder.BuildOr(result, mask);
                        break;
                    }
                    case InstructionType.DebugSetLocation when _emitDebug:
                    {
                        var location = LLVM.DIBuilderCreateDebugLocation(_context, instruction.Source.Line, instruction.Source.Column, debugBlock, null);
                        LLVM.SetCurrentDebugLocation2(_builder, location);
                        break;
                    }
                    case InstructionType.DebugDeclareParameter when _emitDebug:
                    {
                        var functionArg = function.Source.Arguments[instruction.Index];

                        using var argName = new MarshaledString(functionArg.Name);

                        var debugType = GetDebugType(functionArg.Type);
                        var debugVariable = LLVM.DIBuilderCreateParameterVariable(_debugBuilder, debugBlock, argName.Value, (UIntPtr)argName.Length, (uint)instruction.Index+1, file, functionArg.Line, debugType, 0, LLVMDIFlags.LLVMDIFlagZero);
                        var location = LLVM.DIBuilderCreateDebugLocation(_context, functionArg.Line, functionArg.Column, debugBlock, null);

                        LLVM.DIBuilderInsertDeclareRecordAtEnd(_debugBuilder, allocations[instruction.Index], debugVariable, expression, location, basicBlocks[blockIndex]);
                        break;
                    }
                    case InstructionType.DebugDeclareVariable when _emitDebug:
                    {
                        using var name = new MarshaledString(instruction.String);

                        var scope = (ScopeAst)instruction.Scope;
                        var debugVariable = LLVM.DIBuilderCreateAutoVariable(_debugBuilder, debugBlock, name.Value, (UIntPtr)name.Length, _debugFiles[scope.FileIndex], instruction.Source.Line, GetDebugType(instruction.Value1.Type), 0, LLVMDIFlags.LLVMDIFlagZero, 0);
                        var location = LLVM.GetCurrentDebugLocation2(_builder);
                        var variable = GetValue(instruction.Value1, values, allocations, functionPointer);

                        LLVM.DIBuilderInsertDeclareRecordAtEnd(_debugBuilder, variable, debugVariable, expression, location, _builder.InsertBlock);
                        break;
                    }
                }
            }
            blockIndex++;

            if (breakToNextBlock)
            {
                _builder.BuildBr(basicBlocks[blockIndex]);
            }
        }
    }

    private LLVMValueRef GetValue(InstructionValue value, ReadOnlySpan<LLVMValueRef> values, ReadOnlySpan<LLVMValueRef> allocations, LLVMValueRef functionPointer)
    {
        switch (value.ValueType)
        {
            case InstructionValueType.Value:
                return values[value.ValueIndex];
            case InstructionValueType.Allocation:
                if (value.Global)
                {
                    return GetOrSetGlobal(value.ValueIndex);
                }
                return allocations[value.ValueIndex];
            case InstructionValueType.Argument:
                return functionPointer.GetParam((uint)value.ValueIndex);
            case InstructionValueType.Constant:
                return GetConstant(value);
            case InstructionValueType.Null:
                return _null;
            case InstructionValueType.TypeIndex:
                return GetTypeIndexRef(value.ValueIndex);
            case InstructionValueType.TypeInfo:
                return GetTypeInfoRef(value.ValueIndex);
            case InstructionValueType.SizeOf:
                return LLVMValueRef.CreateConstInt(_int32Type, GetTargetSize(TypeTable.Types[value.ValueIndex]), false);
            case InstructionValueType.Function:
                return GetOrCreateFunctionDefinition(value.ValueIndex);
            case InstructionValueType.FileName:
                var fileName = _fileNames[value.ValueIndex];
                if (fileName.Handle == IntPtr.Zero)
                {
                    _fileNames[value.ValueIndex] = fileName = GetString(BuildSettings.FileName(value.ValueIndex));
                }
                return fileName;
        }
        return null;
    }

    private LLVMValueRef GetTypeIndexRef(int typeIndex)
    {
        var remappedIndex = _typeIndexMap != null && _typeIndexMap.TryGetValue(typeIndex, out var mapped)
            ? mapped
            : typeIndex;
        return LLVMValueRef.CreateConstInt(_int32Type, (ulong)remappedIndex, false);
    }

    private LLVMValueRef GetTypeInfoRef(int typeIndex)
    {
        var typeInfoVal = _typeInfos[typeIndex];
        if (typeInfoVal.Handle != IntPtr.Zero)
        {
            return typeInfoVal;
        }

        if (_cguIndex > 0 && _hasTypeInfo[typeIndex])
        {
            var ext = _module.AddGlobal(_int8Type, $"____type_info_{typeIndex}");
            LLVM.SetGlobalConstant(ext, 1);
            if (_buildTarget.OutputType != OutputType.Executable)
            {
                LLVM.SetVisibility(ext, LLVMVisibility.LLVMHiddenVisibility);
            }
            return _typeInfos[typeIndex] = ext;
        }

        return _null;
    }

    private LLVMValueRef GetOrSetGlobal(int index)
    {
        var global = _globals[index];
        if (global.Handle != IntPtr.Zero) return global;

        var globalVariable = Program.GlobalVariables[index];
        var symbolName = $"{globalVariable.Name}__{index}";

        if (_cguIndex > 0)
        {
            LLVMTypeRef globalType = globalVariable.Array
                ? LLVM.ArrayType(GetLLVMType(globalVariable.Type), globalVariable.ArrayLength)
                : GetLLVMType(globalVariable.Type);
            global = _module.AddGlobal(globalType, symbolName);
            if (globalVariable.Name == "__type_table")
            {
                LLVM.SetGlobalConstant(global, 1);
            }
            if (_buildTarget.OutputType != OutputType.Executable)
            {
                LLVM.SetVisibility(global, LLVMVisibility.LLVMHiddenVisibility);
            }
            return _globals[index] = global;
        }

        var globalInitialValue = _buildTarget.GetGlobalInitialValue(index);

        if (globalVariable.Array)
        {
            var elementType = GetLLVMType(globalVariable.Type);
            var arrayType = LLVM.ArrayType(elementType, globalVariable.ArrayLength);
            global = _module.AddGlobal(arrayType, symbolName);

            if (globalInitialValue == null)
            {
                LLVM.SetInitializer(global, LLVM.ConstNull(arrayType));
            }
            else
            {
                var initialValue = GetConstantValue(globalInitialValue);
                LLVM.SetInitializer(global, initialValue);
            }
        }
        else
        {
            global = _module.AddGlobal(GetLLVMType(globalVariable.Type), symbolName);

            var initialValue = globalInitialValue != null
                ? GetConstantValue(globalInitialValue)
                : GetDefaultValue(globalVariable.Type);
            LLVM.SetInitializer(global, initialValue);
        }

        if (_emitDebug && globalVariable.FileIndex.HasValue)
        {
            using var name = new MarshaledString(globalVariable.Name);
            var file = _debugFiles[globalVariable.FileIndex.Value];
            var debugType = GetDebugType(globalVariable.Type);
            var globalDebug = LLVM.DIBuilderCreateGlobalVariableExpression(_debugBuilder, _debugCompilationUnit, name.Value, (UIntPtr)name.Length, null, UIntPtr.Zero, file, globalVariable.Line, debugType, 0, null, null, 0);
            LLVM.GlobalSetMetadata(global, 0, globalDebug);
        }

        if (!_multiCgu)
        {
            LLVM.SetLinkage(global, LLVMLinkage.LLVMPrivateLinkage);
        }
        else if (_buildTarget.OutputType != OutputType.Executable)
        {
            LLVM.SetVisibility(global, LLVMVisibility.LLVMHiddenVisibility);
        }
        _globals[index] = global;

        if (globalVariable.Name == "__type_table")
        {
            _typeTable = global;
            if (_multiCgu)
            {
                LLVM.SetGlobalConstant(_typeTable, 1);
                LLVM.SetUnnamedAddr(_typeTable, 1);
            }
            else
            {
                SetPrivateConstant(_typeTable);
            }
        }

        return global;
    }

    private LLVMValueRef GetConstantValue(InstructionValue value)
    {
        switch (value.ValueType)
        {
            case InstructionValueType.Value:
                return GetOrSetGlobal(value.ValueIndex);
            case InstructionValueType.Constant:
                return GetConstant(value);
            case InstructionValueType.Null:
                return _null;
            case InstructionValueType.TypeIndex:
                return GetTypeIndexRef(value.ValueIndex);
            case InstructionValueType.TypeInfo:
                return GetTypeInfoRef(value.ValueIndex);
            case InstructionValueType.SizeOf:
                return LLVMValueRef.CreateConstInt(_int32Type, GetTargetSize(TypeTable.Types[value.ValueIndex]), false);
            case InstructionValueType.Function:
                return GetOrCreateFunctionDefinition(value.ValueIndex);
            case InstructionValueType.ConstantStruct:
                Span<LLVMValueRef> fieldValues = stackalloc LLVMValueRef[value.Values.Length];
                for (var i = 0; i < fieldValues.Length; i++)
                {
                    fieldValues[i] = GetConstantValue(value.Values[i]);
                }
                return LLVMValueRef.CreateConstNamedStruct(GetLLVMType(value.Type), fieldValues);
            case InstructionValueType.ConstantArray:
                var elementType = GetLLVMType(value.Type);
                var length = value.ArrayLength;
                if (value.Values == null)
                {
                    return LLVM.ConstNull(LLVMTypeRef.CreateArray(elementType, length));
                }
                var values = new LLVMValueRef[(int)length];
                var idx = 0;
                for (; idx < value.Values.Length; idx++)
                {
                    values[idx] = GetConstantValue(value.Values[idx]);
                }
                if (idx < length)
                {
                    var defaultValue = GetDefaultValue(value.Type);
                    for (; idx < length; idx++)
                    {
                        values[idx] = defaultValue;
                    }
                }
                return LLVMValueRef.CreateConstArray(elementType, values);
            case InstructionValueType.ConstantUnion:
                return LLVM.ConstNull(GetLLVMType(value.Type));
        }

        Debug.Assert(false, "Unable to get constant value");
        return null;
    }

    private LLVMValueRef GetConstant(InstructionValue value)
    {
        switch (value.Type.TypeKind)
        {
            case TypeKind.Boolean:
                return LLVMValueRef.CreateConstInt(_int1Type, value.ConstantValue.UnsignedInteger, false);
            case TypeKind.Integer:
            case TypeKind.Enum:
            case TypeKind.Type:
                return LLVMValueRef.CreateConstInt(GetLLVMType(value.Type), value.ConstantValue.UnsignedInteger, false);
            case TypeKind.Float:
                return LLVMValueRef.CreateConstReal(GetLLVMType(value.Type), value.ConstantValue.Double);
            default:
                return GetString(value.ConstantString.Value, value.UseRawString);
        }
    }

    private LLVMValueRef GetDefaultValue(IType type)
    {
        return LLVM.ConstNull(GetLLVMType(type));
    }

    private LLVMValueRef GetString(string value, bool useRawString = false)
    {
        if (!_strings.TryGetValue(value, out var stringGlobal))
        {
            var stringValue = _context.GetConstString(value, false);
            stringGlobal = _module.AddGlobal(LLVM.TypeOf(stringValue), "str");
            SetPrivateConstant(stringGlobal);
            LLVM.SetInitializer(stringGlobal, stringValue);
            _strings[value] = stringGlobal;
        }

        if (useRawString)
        {
            return stringGlobal;
        }

        var length = LLVMValueRef.CreateConstInt(_int64Type, (ulong)value.Length);
        Span<LLVMValueRef> fields = stackalloc []{length, stringGlobal};
        return LLVMValueRef.CreateConstNamedStruct(_stringType, fields);
    }

    private void BuildStackRestore(LLVMValueRef stackPointer)
    {
        if (_stackRestore == null)
        {
            Span<LLVMTypeRef> argumentTypes = stackalloc []{_pointerType};
            _stackRestoreType = LLVMTypeRef.CreateFunction(_voidType, argumentTypes, false);
            _stackRestore = _module.AddFunction("llvm.stackrestore.p0", _stackRestoreType);
        }

        var stackPointerValue = _builder.BuildLoad2(_pointerType, stackPointer);
        Span<LLVMValueRef> arguments = stackalloc []{stackPointerValue};
        _builder.BuildCall2(_stackRestoreType, _stackRestore, arguments, string.Empty);
    }

    private LLVMTypeRef GetPointerElementType(IType type)
    {
        return type.TypeKind == TypeKind.Void ? _int8Type : GetLLVMType(type);
    }

    private static string GetAddressSpace(int addressSpace)
    {
        return addressSpace switch {
            1 => "byte ptr [",
            2 => "word ptr [",
            4 => "dword ptr [",
            10 => "tbyte ptr [",
            16 => "xmmword ptr [",
            32 => "ymmword ptr [",
            64 => "zmmword ptr [",
            _ => "qword ptr ["
        };
    }

    public static void AppendOperand(StringBuilder assemblyString, AssemblyValueAst value, InstructionArgument arg, bool first)
    {
        if (value == null) return;
        assemblyString.Append(first ? " " : ", ");
        if (value.Dereference)
        {
            assemblyString.Append(GetAddressSpace(arg.MemorySize));
            assemblyString.Append(value.Register);
            assemblyString.Append(']');
        }
        else if (value.Register != null)
        {
            assemblyString.Append(value.Register);
        }
        else
        {
            assemblyString.AppendFormat("0x{0:x}", value.Constant.Value.UnsignedInteger);
        }
    }

    private LLVMValueRef BuildAssemblyCall(string assembly, string constraint, LLVMTypeRef assemblyFunctionType, Span<LLVMValueRef> arguments, LLVMInlineAsmDialect dialect = LLVMInlineAsmDialect.LLVMInlineAsmDialectIntel)
    {
        using var assemblyString = new MarshaledString(assembly);
        using var constraintString = new MarshaledString(constraint);
        using var name = new MarshaledString(string.Empty);

        var asm = LLVM.GetInlineAsm(assemblyFunctionType, assemblyString.Value, (UIntPtr)assemblyString.Length, constraintString.Value, (UIntPtr)constraintString.Length, 1, 0, dialect, 1);
        if (arguments.Length > 0)
        {
            fixed (LLVMValueRef* pArgs = &arguments[0])
            {
                return LLVM.BuildCall2(_builder, assemblyFunctionType, asm, (LLVMOpaqueValue**)pArgs, (uint)arguments.Length, name);
            }
        }

        return LLVM.BuildCall2(_builder, assemblyFunctionType, asm, null, 0, name);
    }

    private string Compile(string baseFileName)
    {
        if (_emitDebug)
        {
            LLVM.DIBuilderFinalize(_debugBuilder);
        }

        var targetMachine = CreateTargetMachine();

        // Optimize the module when in release mode
        if (_buildTarget.Release)
        {
            var passBuilderOptions = LLVM.CreatePassBuilderOptions();

            LLVM.PassBuilderOptionsSetLoopInterleaving(passBuilderOptions, _buildTarget.Optimizations.LoopInterleaving);
            LLVM.PassBuilderOptionsSetLoopVectorization(passBuilderOptions, _buildTarget.Optimizations.LoopVectorization);
            LLVM.PassBuilderOptionsSetLoopUnrolling(passBuilderOptions, _buildTarget.Optimizations.LoopUnrolling);
            LLVM.PassBuilderOptionsSetForgetAllSCEVInLoopUnroll(passBuilderOptions, _buildTarget.Optimizations.ForgetScalarEvolutionInLoopUnrolling);
            LLVM.PassBuilderOptionsSetSLPVectorization(passBuilderOptions, _buildTarget.Optimizations.InstructionVectorization);
            LLVM.PassBuilderOptionsSetCallGraphProfile(passBuilderOptions, _buildTarget.Optimizations.ProfileCallGraph);
            LLVM.PassBuilderOptionsSetMergeFunctions(passBuilderOptions, _buildTarget.Optimizations.MergeFunctions);
            LLVM.PassBuilderOptionsSetInlinerThreshold(passBuilderOptions, _buildTarget.Optimizations.InlineThreshold switch
            {
                InlineThreshold.Small => 50,
                InlineThreshold.Minimum => 5,
                _ => 225
            });

            var passArray = new List<string>();
            if (_buildTarget.Optimizations.PromoteMemoryToRegister == 1)
                passArray.Add("mem2reg");

            if (_buildTarget.Optimizations.CombineRedundantInstruction == 1)
                passArray.Add("instcombine");

            if (_buildTarget.Optimizations.GlobalValueNumbering == 1)
                passArray.Add("gvn");

            if (_buildTarget.Optimizations.SimplifyControlFlow == 1)
                passArray.Add("simplifycfg");

            var passString = string.Join(',', passArray);
            using var passes = new MarshaledString(passString);
            var errors = LLVM.RunPasses(_module, passes.Value, targetMachine, passBuilderOptions);

            LLVM.DisposePassBuilderOptions(passBuilderOptions);

            if (errors != null)
            {
                var optimizeErrorMessage = LLVM.GetErrorMessage(errors);
                var optimizeErrorMessageString = SpanExtensions.AsString(optimizeErrorMessage);
                Console.WriteLine($"LLVM optimization error, see output:\n\n{optimizeErrorMessageString}");
                LLVM.DisposeErrorMessage(optimizeErrorMessage);
                Environment.Exit(ErrorCodes.BuildError);
            }
        }

        #if DEBUG
        {
            var errors = LLVM.VerifyModule(_module, LLVMVerifierFailureAction.LLVMPrintMessageAction, null);
            if (errors != 0)
            {
                Console.WriteLine("LLVM module failed verification, see output");
                Environment.Exit(ErrorCodes.BuildError);
            }
        }
        #endif

        if (_buildTarget.OutputAssembly)
        {
            var llvmIrFile = $"{baseFileName}.ll";
            _module.PrintToFile(llvmIrFile);

            var assemblyFile = $"{baseFileName}.s";
            targetMachine.TryEmitToFile(_module, assemblyFile, LLVMCodeGenFileType.LLVMAssemblyFile, out _);
        }

        #if _LINUX
        var objectFile = $"{baseFileName}.o";
        #elif _WINDOWS
        var objectFile = IsWasm(_buildTarget) ? $"{baseFileName}.o" : $"{baseFileName}.obj";
        #endif

        if (!targetMachine.TryEmitToFile(_module, objectFile, LLVMCodeGenFileType.LLVMObjectFile, out var errorMessage))
        {
            Console.WriteLine($"LLVM Build error: {errorMessage}");

            Messages.Submit(MessageType.CodeGenerationFailed);
            Messages.CompleteAndWait();

            Environment.Exit(ErrorCodes.BuildError);
        }

        LLVM.DisposeTargetMachine(targetMachine);
        if (_emitDebug)
        {
            LLVM.DisposeDIBuilder(_debugBuilder);
        }
        _builder.Dispose();
        _module.Dispose();
        _context.Dispose();

        return objectFile;
    }

    private static (LLVMTargetRef Target, string Triple) InitializeTarget(BuildTarget target)
    {
        // Use current architecture of machine if not specified
        if (target.OutputArchitecture == OutputArchitecture.None)
        {
            if (target.OutputType == OutputType.WasmLibrary)
            {
                target.OutputArchitecture = OutputArchitecture.Wasm64;
            }
            else
            {
                switch (RuntimeInformation.ProcessArchitecture)
                {
                    case Architecture.X64:
                        target.OutputArchitecture = OutputArchitecture.X64;
                        break;
                    case Architecture.Arm64:
                        target.OutputArchitecture = OutputArchitecture.Arm64;
                        break;
                    default:
                        Console.WriteLine($"Unsupported output architecture {RuntimeInformation.ProcessArchitecture}");
                        Environment.Exit(ErrorCodes.BuildError);
                        break;
                }
            }
        }

        lock (_targetLock)
        {
            if (target.OutputAssembly && !_asmSyntaxConfigured && target.OutputArchitecture == OutputArchitecture.X64)
            {
                _asmSyntaxConfigured = true;
                using var test = new MarshaledString("test");
                using var intelString = new MarshaledString("--x86-asm-syntax=intel");
                var args = new[] { test.Value, intelString.Value };

                fixed (sbyte** pointer = &args[0])
                {
                    LLVM.ParseCommandLineOptions(2, pointer, null);
                }
            }

            if (_targets.TryGetValue(target.OutputArchitecture, out var cached))
            {
                return cached;
            }

            string targetName = null, arch = null;
            switch (target.OutputArchitecture)
            {
                case OutputArchitecture.X64:
                    InitializeX86LLVM();
                    targetName = "x86-64";
                    arch = "x86_64";
                    break;
                case OutputArchitecture.Arm64:
                    InitializeArm64LLVM();
                    targetName = "aarch64";
                    arch = "aarch64";
                    break;
                case OutputArchitecture.Wasm32:
                    InitializeWebAssemblyLLVM();
                    targetName = "wasm32";
                    arch = "wasm32";
                    break;
                case OutputArchitecture.Wasm64:
                    InitializeWebAssemblyLLVM();
                    targetName = "wasm64";
                    arch = "wasm64";
                    break;
                default:
                    Console.WriteLine("Unsupported output architecture");
                    Environment.Exit(ErrorCodes.BuildError);
                    break;
            }

            var llvmTarget = LLVMTargetRef.Targets.FirstOrDefault(t => t.Name == targetName);
            if (llvmTarget == null)
            {
                Console.WriteLine($"Build target {targetName} not found");
                Environment.Exit(ErrorCodes.BuildError);
            }

            string targetTriple;
            if (IsWasm(target))
            {
                targetTriple = $"{arch}-unknown-unknown";
            }
            else
            {
                #if _LINUX
                targetTriple = $"{arch}-pc-linux-gnu";
                #elif _WINDOWS
                targetTriple = $"{arch}-pc-windows-msvc";
                #endif
            }

            var entry = (llvmTarget, targetTriple);
            _targets[target.OutputArchitecture] = entry;
            return entry;
        }
    }

    private (LLVMValueRef Function, LLVMTypeRef Type) GetOrCreateIntrinsic(string name, LLVMTypeRef returnType, ReadOnlySpan<LLVMTypeRef> paramTypes)
    {
        if (!_intrinsics.TryGetValue(name, out var entry))
        {
            var funcType = LLVMTypeRef.CreateFunction(returnType, paramTypes, false);
            var func = _module.AddFunction(name, funcType);
            entry = (func, funcType);
            _intrinsics[name] = entry;
        }
        return entry;
    }

    private LLVMValueRef BuildWasmIntrinsic(IFunction callee, in Instruction instruction, Span<LLVMValueRef> values, Span<LLVMValueRef> allocations, LLVMValueRef functionPointer)
    {
        if (!IsWasm(_buildTarget))
        {
            Console.WriteLine($"Error: Wasm intrinsic '{callee.Name}' cannot be used on non-WebAssembly target ({BuildSettings.FileName(instruction.Source.FileIndex)}:{instruction.Source.Line}:{instruction.Source.Column})");
            Environment.Exit(ErrorCodes.BuildError);
        }

        var argValues = instruction.Value1.Values;
        Span<LLVMValueRef> args = stackalloc LLVMValueRef[argValues.Length];
        for (var i = 0; i < argValues.Length; i++)
        {
            args[i] = GetValue(argValues[i], values, allocations, functionPointer);
        }

        var is64BitReturn = callee.ReturnType.Size == 8;
        var intReturnType = is64BitReturn ? _int64Type : _int32Type;
        var intSuffix = is64BitReturn ? "i64" : "i32";
        var floatReturnType = is64BitReturn ? _doubleType : _floatType;
        var floatSuffix = is64BitReturn ? "f64" : "f32";

        var isWasm32 = _buildTarget.OutputArchitecture == OutputArchitecture.Wasm32;

        switch (callee.Name)
        {
            case "wasm_memory_size":
            {
                if (isWasm32)
                {
                    var (function, type) = GetOrCreateIntrinsic("llvm.wasm.memory.size.i32", _int32Type, new[] { _int32Type });
                    var result = _builder.BuildCall2(type, function, new[] { _zeroInt }, string.Empty);
                    return _builder.BuildZExt(result, _int64Type);
                }
                else
                {
                    var (function, type) = GetOrCreateIntrinsic("llvm.wasm.memory.size.i64", _int64Type, new[] { _int32Type });
                    return _builder.BuildCall2(type, function, new[] { _zeroInt }, string.Empty);
                }
            }
            case "wasm_memory_grow":
            {
                if (isWasm32)
                {
                    var (function, type) = GetOrCreateIntrinsic("llvm.wasm.memory.grow.i32", _int32Type, new[] { _int32Type, _int32Type });
                    var delta32 = _builder.BuildTrunc(args[0], _int32Type);
                    var result = _builder.BuildCall2(type, function, new[] { _zeroInt, delta32 }, string.Empty);
                    return _builder.BuildSExt(result, _int64Type);
                }
                else
                {
                    var (function, type) = GetOrCreateIntrinsic("llvm.wasm.memory.grow.i64", _int64Type, new[] { _int32Type, _int64Type });
                    return _builder.BuildCall2(type, function, new[] { _zeroInt, args[0] }, string.Empty);
                }
            }
            case "wasm_heap_base":
            {
                if (_wasmHeapBase.Handle == IntPtr.Zero)
                {
                    _wasmHeapBase = _module.AddGlobal(_int8Type, "__heap_base");
                }
                return _wasmHeapBase;
            }
            case "wasm_memory_copy":
            {
                var volatileFlag = LLVMValueRef.CreateConstInt(_int1Type, 0, false);
                if (isWasm32)
                {
                    var (function, type) = GetOrCreateIntrinsic("llvm.memmove.p0.p0.i32", _voidType, new[] { _pointerType, _pointerType, _int32Type, _int1Type });
                    var len32 = _builder.BuildTrunc(args[2], _int32Type);
                    return _builder.BuildCall2(type, function, new[] { args[0], args[1], len32, volatileFlag }, string.Empty);
                }
                else
                {
                    var (function, type) = GetOrCreateIntrinsic("llvm.memmove.p0.p0.i64", _voidType, new[] { _pointerType, _pointerType, _int64Type, _int1Type });
                    return _builder.BuildCall2(type, function, new[] { args[0], args[1], args[2], volatileFlag }, string.Empty);
                }
            }
            case "wasm_memory_fill":
            {
                var volatileFlag = LLVMValueRef.CreateConstInt(_int1Type, 0, false);
                if (isWasm32)
                {
                    var (function, type) = GetOrCreateIntrinsic("llvm.memset.p0.i32", _voidType, new[] { _pointerType, _int8Type, _int32Type, _int1Type });
                    var len32 = _builder.BuildTrunc(args[2], _int32Type);
                    return _builder.BuildCall2(type, function, new[] { args[0], args[1], len32, volatileFlag }, string.Empty);
                }
                else
                {
                    var (function, type) = GetOrCreateIntrinsic("llvm.memset.p0.i64", _voidType, new[] { _pointerType, _int8Type, _int64Type, _int1Type });
                    return _builder.BuildCall2(type, function, new[] { args[0], args[1], args[2], volatileFlag }, string.Empty);
                }
            }
            case "wasm_trap":
            {
                var (function, type) = GetOrCreateIntrinsic("llvm.trap", _voidType, ReadOnlySpan<LLVMTypeRef>.Empty);
                return _builder.BuildCall2(type, function, Array.Empty<LLVMValueRef>(), string.Empty);
            }
            case "wasm_clz32":
            case "wasm_clz64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.ctlz.{intSuffix}", intReturnType, new[] { intReturnType, _int1Type });
                var isZeroPoison = LLVMValueRef.CreateConstInt(_int1Type, 0, false);
                return _builder.BuildCall2(type, function, new[] { args[0], isZeroPoison }, string.Empty);
            }
            case "wasm_ctz32":
            case "wasm_ctz64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.cttz.{intSuffix}", intReturnType, new[] { intReturnType, _int1Type });
                var isZeroPoison = LLVMValueRef.CreateConstInt(_int1Type, 0, false);
                return _builder.BuildCall2(type, function, new[] { args[0], isZeroPoison }, string.Empty);
            }
            case "wasm_popcnt32":
            case "wasm_popcnt64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.ctpop.{intSuffix}", intReturnType, new[] { intReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0] }, string.Empty);
            }
            case "wasm_rotl32":
            case "wasm_rotl64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.fshl.{intSuffix}", intReturnType, new[] { intReturnType, intReturnType, intReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0], args[0], args[1] }, string.Empty);
            }
            case "wasm_rotr32":
            case "wasm_rotr64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.fshr.{intSuffix}", intReturnType, new[] { intReturnType, intReturnType, intReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0], args[0], args[1] }, string.Empty);
            }
            case "wasm_sqrt32":
            case "wasm_sqrt64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.sqrt.{floatSuffix}", floatReturnType, new[] { floatReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0] }, string.Empty);
            }
            case "wasm_floor32":
            case "wasm_floor64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.floor.{floatSuffix}", floatReturnType, new[] { floatReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0] }, string.Empty);
            }
            case "wasm_ceil32":
            case "wasm_ceil64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.ceil.{floatSuffix}", floatReturnType, new[] { floatReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0] }, string.Empty);
            }
            case "wasm_trunc32":
            case "wasm_trunc64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.trunc.{floatSuffix}", floatReturnType, new[] { floatReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0] }, string.Empty);
            }
            case "wasm_nearest32":
            case "wasm_nearest64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.rint.{floatSuffix}", floatReturnType, new[] { floatReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0] }, string.Empty);
            }
            case "wasm_min32":
            case "wasm_min64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.minimum.{floatSuffix}", floatReturnType, new[] { floatReturnType, floatReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0], args[1] }, string.Empty);
            }
            case "wasm_max32":
            case "wasm_max64":
            {
                var (function, type) = GetOrCreateIntrinsic($"llvm.maximum.{floatSuffix}", floatReturnType, new[] { floatReturnType, floatReturnType });
                return _builder.BuildCall2(type, function, new[] { args[0], args[1] }, string.Empty);
            }
            default:
                Console.WriteLine($"Error: Unknown wasm intrinsic '{callee.Name}' ({BuildSettings.FileName(instruction.Source.FileIndex)}:{instruction.Source.Line}:{instruction.Source.Column})");
                Environment.Exit(ErrorCodes.BuildError);
                return default;
        }
    }

    private void AddStringAttribute(LLVMValueRef function, string key, string value)
    {
        using var keyStr = new MarshaledString(key);
        using var valStr = new MarshaledString(value);
        var attr = LLVM.CreateStringAttribute(_context, keyStr.Value, (uint)keyStr.Length, valStr.Value, (uint)valStr.Length);
        LLVM.AddAttributeAtIndex(function, LLVMAttributeIndex.LLVMAttributeFunctionIndex, attr);
    }

    private LLVMTargetMachineRef CreateTargetMachine()
    {
        _module.Target = _llvmTargetTriple;
        var isWasm = IsWasm(_buildTarget);
        var relocMode = isWasm || _buildTarget.OutputType == OutputType.Executable ? LLVMRelocMode.LLVMRelocDefault : LLVMRelocMode.LLVMRelocPIC;
        var features = isWasm ? "+bulk-memory,+mutable-globals,+simd128" : string.Empty;
        var targetMachine = _llvmTarget.CreateTargetMachine(_llvmTargetTriple, "generic", features, _buildTarget.Release ? LLVMCodeGenOptLevel.LLVMCodeGenLevelAggressive : LLVMCodeGenOptLevel.LLVMCodeGenLevelNone, relocMode, LLVMCodeModel.LLVMCodeModelDefault);
        var targetData = targetMachine.CreateTargetDataLayout();
        LLVM.SetModuleDataLayout(_module, targetData);
        LLVM.DisposeTargetData(targetData);
        return targetMachine;
    }

    private static void InitializeWebAssemblyLLVM()
    {
        LLVM.InitializeWebAssemblyTargetInfo();
        LLVM.InitializeWebAssemblyTarget();
        LLVM.InitializeWebAssemblyTargetMC();
        LLVM.InitializeWebAssemblyAsmParser();
        LLVM.InitializeWebAssemblyAsmPrinter();
    }

    private static void InitializeX86LLVM()
    {
        LLVM.InitializeX86TargetInfo();
        LLVM.InitializeX86Target();
        LLVM.InitializeX86TargetMC();
        LLVM.InitializeX86AsmParser();
        LLVM.InitializeX86AsmPrinter();
    }

    private static void InitializeArm64LLVM()
    {
        LLVM.InitializeAArch64TargetInfo();
        LLVM.InitializeAArch64Target();
        LLVM.InitializeAArch64TargetMC();
        LLVM.InitializeAArch64AsmParser();
        LLVM.InitializeAArch64AsmPrinter();
    }

    private LLVMMetadataRef GetDebugType(IType type)
    {
        if (type == null || type.TypeKind == TypeKind.Void)
        {
            return default;
        }

        var existing = _debugTypes[type.TypeIndex];
        if (existing.Handle != IntPtr.Zero)
        {
            return existing;
        }

        switch (type)
        {
            case StructAst structAst:
                if (structAst.Fields.Count > 0)
                {
                    CreateTemporaryDebugStructType(structAst);
                }
                CreateDebugStructType(structAst);
                break;
            case EnumAst enumAst:
                CreateDebugEnumType(enumAst);
                break;
            case PrimitiveAst primitive:
                CreateDebugBasicType(primitive, primitive.Name);
                break;
            case PointerType pointerType:
                CreatePointerDebugType(pointerType);
                break;
            case ArrayType arrayType:
                CreateArrayDebugType(arrayType);
                break;
            case UnionAst union:
                CreateTemporaryDebugUnionType(union);
                DeclareUnionDebugType(union);
                break;
            case CompoundType compoundType:
                DeclareCompoundDebugType(compoundType);
                break;
            case InterfaceAst interfaceAst:
                DeclareInterfaceDebugType(interfaceAst);
                break;
        }

        return _debugTypes[type.TypeIndex];
    }

    private void CreateTemporaryDebugStructType(StructAst structAst)
    {
        using var structName = new MarshaledString(structAst.Name);

        var file = _debugFiles[structAst.FileIndex];
        _debugTypes[structAst.TypeIndex] = LLVM.DIBuilderCreateReplaceableCompositeType(_debugBuilder, (uint)DwarfTag.Structure_type, structName.Value, (UIntPtr)structName.Length, null, file, structAst.Line, 0, GetTargetSize(structAst) * 8, 0, LLVMDIFlags.LLVMDIFlagZero, null, UIntPtr.Zero);
    }

    private void CreateDebugStructType(StructAst structAst)
    {
        using var structName = new MarshaledString(structAst.Name);

        var file = _debugFiles[structAst.FileIndex];
        Span<LLVMMetadataRef> fields = stackalloc LLVMMetadataRef[structAst.Fields.Count];

        if (fields.Length > 0)
        {
            var structDecl = _debugTypes[structAst.TypeIndex];
            for (var i = 0; i < fields.Length; i++)
            {
                var structField = structAst.Fields[i];
                using var fieldName = new MarshaledString(structField.Name);

                fields[i] = LLVM.DIBuilderCreateMemberType(_debugBuilder, structDecl, fieldName.Value, (UIntPtr)fieldName.Length, file, structField.Line, GetTargetSize(structField.Type) * 8, 0, GetTargetFieldOffset(structAst, i) * 8, LLVMDIFlags.LLVMDIFlagZero, GetDebugType(structField.Type));
            }
        }

        fixed (LLVMMetadataRef* fieldsPointer = fields)
        {
            var debugStruct = LLVM.DIBuilderCreateStructType(_debugBuilder, null, structName.Value, (UIntPtr)structName.Length, file, structAst.Line, GetTargetSize(structAst) * 8, 0, LLVMDIFlags.LLVMDIFlagZero, null, (LLVMOpaqueMetadata**)fieldsPointer, (uint)fields.Length, 0, null, null, UIntPtr.Zero);
            if (fields.Length > 0)
            {
                LLVM.MetadataReplaceAllUsesWith(_debugTypes[structAst.TypeIndex], debugStruct);
            }
            _debugTypes[structAst.TypeIndex] = debugStruct;
        }
    }

    private void CreateDebugEnumType(EnumAst enumAst)
    {
        using var enumName = new MarshaledString(enumAst.Name);

        var file = _debugFiles[enumAst.FileIndex];
        Span<LLVMMetadataRef> enumValues = stackalloc LLVMMetadataRef[enumAst.Values.Count];
        var isUnsigned = enumAst.BaseType.Signed ? 0 : 1;

        foreach (var (name, value) in enumAst.Values)
        {
            using var valueName = new MarshaledString(name);

            enumValues[value.Index] = LLVM.DIBuilderCreateEnumerator(_debugBuilder, valueName.Value, (UIntPtr)valueName.Length, (nint)value.Value, isUnsigned);
        }

        fixed (LLVMMetadataRef* enumValuesPointer = enumValues)
        {
            _debugTypes[enumAst.TypeIndex] = LLVM.DIBuilderCreateEnumerationType(_debugBuilder, null, enumName.Value, (UIntPtr)enumName.Length, file, enumAst.Line, enumAst.Size * 8, 0, (LLVMOpaqueMetadata**)enumValuesPointer, (uint)enumValues.Length, GetDebugType(enumAst.BaseType));
        }
    }

    private void CreateDebugBasicType(PrimitiveAst type, string typeName)
    {
        using var name = new MarshaledString(type.Name);
        switch (type.TypeKind)
        {
            case TypeKind.Void:
                _debugTypes[type.TypeIndex] = null;
                break;
            case TypeKind.Boolean:
                _debugTypes[type.TypeIndex] = LLVM.DIBuilderCreateBasicType(_debugBuilder, name.Value, (UIntPtr)name.Length, 8, (uint)DwarfTypeEncoding.Boolean, LLVMDIFlags.LLVMDIFlagZero);
                break;
            case TypeKind.Integer:
            case TypeKind.Type:
                var encoding = type.Signed ? DwarfTypeEncoding.Signed : DwarfTypeEncoding.Unsigned;
                _debugTypes[type.TypeIndex] = LLVM.DIBuilderCreateBasicType(_debugBuilder, name.Value, (UIntPtr)name.Length, type.Size * 8, (uint)encoding, LLVMDIFlags.LLVMDIFlagZero);
                break;
            case TypeKind.Float:
                _debugTypes[type.TypeIndex] = LLVM.DIBuilderCreateBasicType(_debugBuilder, name.Value, (UIntPtr)name.Length, type.Size * 8, (uint)DwarfTypeEncoding.Float, LLVMDIFlags.LLVMDIFlagZero);
                break;
            case TypeKind.Pointer:
                break;
        }
    }

    private void CreatePointerDebugType(PointerType pointerType)
    {
        using var name = new MarshaledString(pointerType.Name);
        var pointedType = GetDebugType(pointerType.PointedType);
        _debugTypes[pointerType.TypeIndex] = LLVM.DIBuilderCreatePointerType(_debugBuilder, pointedType, _pointerSize * 8, 0, 0, name.Value, (UIntPtr)name.Length);
    }

    private void CreateArrayDebugType(ArrayType arrayType)
    {
        var elementType = GetDebugType(arrayType.ElementType);
        _debugTypes[arrayType.TypeIndex] = LLVM.DIBuilderCreateArrayType(_debugBuilder, arrayType.Length, 0, elementType, null, 0);
    }

    private void CreateTemporaryDebugUnionType(UnionAst union)
    {
        using var unionName = new MarshaledString(union.Name);

        var file = _debugFiles[union.FileIndex];
        _debugTypes[union.TypeIndex] = LLVM.DIBuilderCreateReplaceableCompositeType(_debugBuilder, (uint)DwarfTag.Union_type, unionName.Value, (UIntPtr)unionName.Length, null, file, union.Line, 0, GetTargetSize(union) * 8, 0, LLVMDIFlags.LLVMDIFlagZero, null, UIntPtr.Zero);
    }

    private void DeclareCompoundDebugType(CompoundType compoundType)
    {
        using var typeName = new MarshaledString(compoundType.Name);

        var file = _debugFiles[0];
        Span<LLVMMetadataRef> types = stackalloc LLVMMetadataRef[compoundType.Types.Length];

        uint offset = 0;
        for (var i = 0; i < types.Length; i++)
        {
            var subType = compoundType.Types[i];
            var size = GetTargetSize(subType) * 8;
            using var subTypeName = new MarshaledString(subType.Name);

            types[i] = LLVM.DIBuilderCreateMemberType(_debugBuilder, file, subTypeName.Value, (UIntPtr)subTypeName.Length, file, 0, size, 0, offset, LLVMDIFlags.LLVMDIFlagZero, GetDebugType(subType));
            offset += size;
        }

        fixed (LLVMMetadataRef* typesPointer = types)
        {
            _debugTypes[compoundType.TypeIndex] = LLVM.DIBuilderCreateStructType(_debugBuilder, null, typeName.Value, (UIntPtr)typeName.Length, file, 0, GetTargetSize(compoundType) * 8, 0, LLVMDIFlags.LLVMDIFlagZero, null, (LLVMOpaqueMetadata**)typesPointer, (uint)types.Length, 0, null, null, UIntPtr.Zero);
        }
    }

    private void DeclareInterfaceDebugType(InterfaceAst interfaceAst)
    {
        Span<LLVMMetadataRef> debugArgumentTypes = stackalloc LLVMMetadataRef[interfaceAst.Arguments.Count + 1];
        debugArgumentTypes[0] = GetDebugType(interfaceAst.ReturnType);

        for (var i = 0; i < interfaceAst.Arguments.Count; i++)
        {
            var argument = interfaceAst.Arguments[i];
            debugArgumentTypes[i + 1] = GetDebugType(argument.Type);
        }

        var functionType = _debugBuilder.CreateSubroutineType(_debugFiles[interfaceAst.FileIndex], debugArgumentTypes, LLVMDIFlags.LLVMDIFlagZero);
        using var interfaceName = new MarshaledString(interfaceAst.Name);
        _debugTypes[interfaceAst.TypeIndex] = LLVM.DIBuilderCreatePointerType(_debugBuilder, functionType, _pointerSize * 8, 0, 0, interfaceName.Value, (UIntPtr)interfaceName.Length);
    }

    private void DeclareUnionDebugType(UnionAst union)
    {
        using var unionName = new MarshaledString(union.Name);

        var file = _debugFiles[union.FileIndex];
        Span<LLVMMetadataRef> debugFields = stackalloc LLVMMetadataRef[union.Fields.Count];

        var structDecl = _debugTypes[union.TypeIndex];
        for (var i = 0; i < debugFields.Length; i++)
        {
            var field = union.Fields[i];
            using var fieldName = new MarshaledString(field.Name);

            debugFields[i] = LLVM.DIBuilderCreateMemberType(_debugBuilder, structDecl, fieldName.Value, (UIntPtr)fieldName.Length, file, field.Line, GetTargetSize(field.Type) * 8, 0, 0, LLVMDIFlags.LLVMDIFlagZero, GetDebugType(field.Type));
        }

        fixed (LLVMMetadataRef* fieldsPointer = debugFields)
        {
             var debugUnion = LLVM.DIBuilderCreateStructType(_debugBuilder, null, unionName.Value, (UIntPtr)unionName.Length, file, union.Line, GetTargetSize(union) * 8, 0, LLVMDIFlags.LLVMDIFlagZero, null, (LLVMOpaqueMetadata**)fieldsPointer, (uint)debugFields.Length, 0, null, null, UIntPtr.Zero);
             LLVM.MetadataReplaceAllUsesWith(_debugTypes[union.TypeIndex], debugUnion);
            _debugTypes[union.TypeIndex] = debugUnion;
        }
    }

    private enum DwarfTag : uint
    {
        Lexical_block = 0x0b,
        Compile_unit = 0x11,
        Variable = 0x34,
        Base_type = 0x24,
        Pointer_type = 0x0F,
        Structure_type = 0x13,
        Subroutine_type = 0x15,
        Union_type = 0x17,
        File_type = 0x29,
        Subprogram = 0x2E,
        Auto_variable = 0x100,
        Arg_variable = 0x101
    }

    private enum DwarfTypeEncoding : uint
    {
        Address = 0x01,
        Boolean = 0x02,
        Complex_float = 0x03,
        Float = 0x04,
        Signed = 0x05,
        Signed_char = 0x06,
        Unsigned = 0x07,
        Unsigned_char = 0x08,
        Imaginary_float = 0x09,
        Packed_decimal = 0x0a,
        Numeric_string = 0x0b,
        Edited = 0x0c,
        Signed_fixed = 0x0d,
        Unsigned_fixed = 0x0e,
        Decimal_float = 0x0f,
        UTF = 0x10,
        Lo_user = 0x80,
        Hi_user = 0xff
    }
}
