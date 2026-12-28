using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;

namespace ol;

public enum MessageType
{
    ReadyToBeTypeChecked = 0,
    TypeCheckSuccessful,
    TypeCheckFailed,
    IRGenerated,
    ReadyForCodeGeneration,
    CodeGenerationFailed,
    CodeGenerated,
    ExecutableLinked
}

[StructLayout(LayoutKind.Explicit, Size=Size)]
public struct MessageValue
{
    [FieldOffset(0)] public IntPtr Ast;
    [FieldOffset(0)] public String Name;

    public const int Size = 16;
}

[StructLayout(LayoutKind.Explicit, Size=Size)]
public struct CompilerMessage
{
    [FieldOffset(0)] public MessageType Type;
    [FieldOffset(8)] public MessageValue Value;

    public const int Size = 24;
}

public static unsafe class Messages
{
    public enum AstType
    {
        None = 0,
        Function,
        OperatorOverload,
        Enum,
        Struct,
        Union,
        Interface,
        GlobalVariable
    }

    [StructLayout(LayoutKind.Explicit, Size=Size)]
    public struct CompilerAst
    {
        [FieldOffset(0)] public AstType Type;
        [FieldOffset(8)] public String File;
        [FieldOffset(24)] public uint Line;
        [FieldOffset(28)] public uint Column;

        public const int Size = 32;
    }

    [StructLayout(LayoutKind.Explicit, Size=Size)]
    public struct Function
    {
        [FieldOffset(0)] public AstType Type;
        [FieldOffset(8)] public String File;
        [FieldOffset(24)] public uint Line;
        [FieldOffset(28)] public uint Column;
        [FieldOffset(32)] public String Name;
        [FieldOffset(48)] public FunctionFlags Flags;
        [FieldOffset(56)] public IntPtr ReturnType;
        [FieldOffset(64)] public ArrayStruct Arguments;
        [FieldOffset(80)] public ArrayStruct Attributes;
        [FieldOffset(96)] public IntPtr Source;

        public const int Size = 104;
    }

    [StructLayout(LayoutKind.Explicit, Size=Size)]
    public struct Enum
    {
        [FieldOffset(0)] public AstType Type;
        [FieldOffset(8)] public String File;
        [FieldOffset(24)] public uint Line;
        [FieldOffset(28)] public uint Column;
        [FieldOffset(32)] public String Name;
        [FieldOffset(48)] public IntPtr BaseType;
        [FieldOffset(56)] public ArrayStruct Values;
        [FieldOffset(72)] public ArrayStruct Attributes;
        [FieldOffset(88)] public IntPtr Source;

        public const int Size = 96;
    }

    [StructLayout(LayoutKind.Explicit, Size=Size)]
    public struct Struct
    {
        [FieldOffset(0)] public AstType Type;
        [FieldOffset(8)] public String File;
        [FieldOffset(24)] public uint Line;
        [FieldOffset(28)] public uint Column;
        [FieldOffset(32)] public String Name;
        [FieldOffset(48)] public ArrayStruct Fields;
        [FieldOffset(64)] public ArrayStruct Attributes;
        [FieldOffset(80)] public IntPtr Source;

        public const int Size = 88;
    }

    [StructLayout(LayoutKind.Explicit, Size=Size)]
    public struct Union
    {
        [FieldOffset(0)] public AstType Type;
        [FieldOffset(8)] public String File;
        [FieldOffset(24)] public uint Line;
        [FieldOffset(28)] public uint Column;
        [FieldOffset(32)] public String Name;
        [FieldOffset(48)] public ArrayStruct Fields;
        [FieldOffset(64)] public IntPtr Source;

        public const int Size = 72;
    }

    [StructLayout(LayoutKind.Explicit, Size=Size)]
    public struct Interface
    {
        [FieldOffset(0)] public AstType Type;
        [FieldOffset(8)] public String File;
        [FieldOffset(24)] public uint Line;
        [FieldOffset(28)] public uint Column;
        [FieldOffset(32)] public String Name;
        [FieldOffset(48)] public IntPtr ReturnType;
        [FieldOffset(56)] public ArrayStruct Arguments;
        [FieldOffset(72)] public IntPtr Source;

        public const int Size = 80;
    }

    [StructLayout(LayoutKind.Explicit, Size=Size)]
    public struct GlobalVariable
    {
        [FieldOffset(0)] public AstType Type;
        [FieldOffset(8)] public String File;
        [FieldOffset(24)] public uint Line;
        [FieldOffset(28)] public uint Column;
        [FieldOffset(32)] public String Name;
        [FieldOffset(48)] public IntPtr VariableType;
        [FieldOffset(56)] public IntPtr Source;

        public const int Size = 64;
    }

    private readonly struct QueuedMessage
    {
        public readonly MessageType Type;
        public readonly object Ast;
        public readonly string Name;
        public readonly bool WaitForNext;

        public QueuedMessage(MessageType type, object ast, string name, bool waitForNext)
        {
            Type = type;
            Ast = ast;
            Name = name;
            WaitForNext = waitForNext;
        }
    }

    private static readonly ConcurrentQueue<QueuedMessage> MessageQueue = new();
    private static readonly ManualResetEventSlim MessageAvailableEvent = new(false);
    private static readonly Semaphore MessageReceiveMutex = new(0, int.MaxValue);
    private static readonly ManualResetEventSlim InterceptingDoneEvent = new(true);

    private static int _completed;
    private static int _consumerWaiting;
    public static volatile bool Intercepting;

    public static void Submit(MessageType type) => Enqueue(type, null, null);

    public static void Submit(MessageType type, string name) => Enqueue(type, null, name);

    public static void Submit(MessageType type, IFunction function) => Enqueue(type, function, null);

    public static void Submit(MessageType type, EnumAst enumAst) => Enqueue(type, enumAst, null);

    public static void Submit(MessageType type, StructAst structAst) => Enqueue(type, structAst, null);

    public static void Submit(MessageType type, UnionAst unionAst) => Enqueue(type, unionAst, null);

    public static void Submit(MessageType type, InterfaceAst interfaceAst) => Enqueue(type, interfaceAst, null);

    public static void Submit(MessageType type, DeclarationAst variable) => Enqueue(type, variable, null);

    private static void Enqueue(MessageType type, object ast, string name)
    {
        if ((type != MessageType.TypeCheckFailed && ErrorReporter.Errors.Count > 0) || Volatile.Read(ref _completed) != 0) return;

        var waitForNext = Intercepting && type != MessageType.IRGenerated && ThreadPool.RunThreadId != Environment.CurrentManagedThreadId;

        MessageQueue.Enqueue(new QueuedMessage(type, ast, name, waitForNext));
        if (Intercepting)
        {
            Thread.MemoryBarrier();
            if (Volatile.Read(ref _consumerWaiting) != 0)
            {
                MessageAvailableEvent.Set();
            }
        }

        if (waitForNext)
        {
            MessageReceiveMutex.WaitOne();
        }
    }

    public static IntPtr GetOrCreatePointer(IFunction function)
    {
        return MaterializeFunction(MessageType.TypeCheckSuccessful, function);
    }

    public static IntPtr GetOrCreatePointer(DeclarationAst variable)
    {
        return MaterializeGlobalVariable(MessageType.TypeCheckSuccessful, variable);
    }

    private static CompilerMessage Materialize(in QueuedMessage queued)
    {
        if (queued.Name != null)
        {
            return new CompilerMessage { Type = queued.Type, Value = new() { Name = Allocator.MakeString(queued.Name) } };
        }

        if (queued.Ast == null)
        {
            return new CompilerMessage { Type = queued.Type };
        }

        var astPointer = queued.Ast switch
        {
            IFunction function => MaterializeFunction(queued.Type, function),
            EnumAst enumAst => MaterializeEnum(queued.Type, enumAst),
            StructAst structAst => MaterializeStruct(queued.Type, structAst),
            UnionAst unionAst => MaterializeUnion(queued.Type, unionAst),
            InterfaceAst interfaceAst => MaterializeInterface(queued.Type, interfaceAst),
            DeclarationAst variable => MaterializeGlobalVariable(queued.Type, variable),
            _ => IntPtr.Zero
        };

        return new CompilerMessage { Type = queued.Type, Value = new() { Ast = astPointer } };
    }

    private static IntPtr MaterializeFunction(MessageType type, IFunction function)
    {
        var pointer = function.MessagePointer;
        if (pointer == IntPtr.Zero)
        {
            var handle = GCHandle.Alloc(function);
            pointer = Allocator.Allocate(Function.Size);
            *(Function*)pointer = new Function
            {
                Type = function is FunctionAst ? AstType.Function : AstType.OperatorOverload,
                File = *(String*)BuildSettings.FileNames[function.FileIndex],
                Line = function.Line,
                Column = function.Column,
                Name = Allocator.MakeString(function.Name),
                Source = GCHandle.ToIntPtr(handle)
            };
            function.MessagePointer = pointer;
        }

        if (type != MessageType.ReadyToBeTypeChecked)
        {
            var msg = (Function*)pointer;
            if (function is FunctionAst functionAst)
            {
                var typeInfoPointer = TypeTable.GetTypeInfo(functionAst.TypeIndex);
                if (typeInfoPointer != IntPtr.Zero)
                {
                    var functionTypeInfo = (TypeTable.FunctionTypeInfo*)typeInfoPointer;
                    msg->Flags = functionAst.Flags & FunctionFlags.PublicFlagsMask;
                    msg->ReturnType = functionTypeInfo->ReturnType;
                    msg->Arguments = functionTypeInfo->Arguments;
                    msg->Attributes = functionTypeInfo->Attributes;
                }
            }
            else if (type == MessageType.TypeCheckSuccessful && function is OperatorOverloadAst)
            {
                msg->Flags = function.Flags & FunctionFlags.PublicFlagsMask;
                msg->ReturnType = TypeTable.GetTypeInfo(function.ReturnType.TypeIndex);
                msg->Arguments = TypeTable.MakeArguments(function.Arguments);
            }
        }

        return pointer;
    }

    private static IntPtr MaterializeEnum(MessageType type, EnumAst enumAst)
    {
        var pointer = enumAst.MessagePointer;
        if (pointer == IntPtr.Zero)
        {
            var handle = GCHandle.Alloc(enumAst);
            pointer = Allocator.Allocate(Enum.Size);
            *(Enum*)pointer = new Enum
            {
                Type = AstType.Enum,
                File = *(String*)BuildSettings.FileNames[enumAst.FileIndex],
                Line = enumAst.Line,
                Column = enumAst.Column,
                Name = Allocator.MakeString(enumAst.Name),
                Source = GCHandle.ToIntPtr(handle)
            };
            enumAst.MessagePointer = pointer;
        }

        if (type != MessageType.ReadyToBeTypeChecked)
        {
            var typeInfoPointer = TypeTable.GetTypeInfo(enumAst.TypeIndex);
            if (typeInfoPointer != IntPtr.Zero)
            {
                var enumTypeInfo = (TypeTable.EnumTypeInfo*)typeInfoPointer;
                var msg = (Enum*)pointer;
                msg->BaseType = enumTypeInfo->BaseType;
                msg->Values = enumTypeInfo->Values;
                msg->Attributes = enumTypeInfo->Attributes;
            }
        }

        return pointer;
    }

    private static IntPtr MaterializeStruct(MessageType type, StructAst structAst)
    {
        var pointer = structAst.MessagePointer;
        if (pointer == IntPtr.Zero)
        {
            var handle = GCHandle.Alloc(structAst);
            pointer = Allocator.Allocate(Struct.Size);
            *(Struct*)pointer = new Struct
            {
                Type = AstType.Struct,
                File = *(String*)BuildSettings.FileNames[structAst.FileIndex],
                Line = structAst.Line,
                Column = structAst.Column,
                Name = Allocator.MakeString(structAst.Name),
                Source = GCHandle.ToIntPtr(handle)
            };
            structAst.MessagePointer = pointer;
        }

        if (type != MessageType.ReadyToBeTypeChecked)
        {
            var typeInfoPointer = TypeTable.GetTypeInfo(structAst.TypeIndex);
            if (typeInfoPointer != IntPtr.Zero)
            {
                var structTypeInfo = (TypeTable.StructTypeInfo*)typeInfoPointer;
                var msg = (Struct*)pointer;
                msg->Fields = structTypeInfo->Fields;
                msg->Attributes = structTypeInfo->Attributes;
            }
        }

        return pointer;
    }

    private static IntPtr MaterializeUnion(MessageType type, UnionAst unionAst)
    {
        var pointer = unionAst.MessagePointer;
        if (pointer == IntPtr.Zero)
        {
            var handle = GCHandle.Alloc(unionAst);
            pointer = Allocator.Allocate(Union.Size);
            *(Union*)pointer = new Union
            {
                Type = AstType.Union,
                File = *(String*)BuildSettings.FileNames[unionAst.FileIndex],
                Line = unionAst.Line,
                Column = unionAst.Column,
                Name = Allocator.MakeString(unionAst.Name),
                Source = GCHandle.ToIntPtr(handle)
            };
            unionAst.MessagePointer = pointer;
        }

        if (type != MessageType.ReadyToBeTypeChecked)
        {
            var typeInfoPointer = TypeTable.GetTypeInfo(unionAst.TypeIndex);
            if (typeInfoPointer != IntPtr.Zero)
            {
                var unionTypeInfo = (TypeTable.UnionTypeInfo*)typeInfoPointer;
                var msg = (Union*)pointer;
                msg->Fields = unionTypeInfo->Fields;
            }
        }

        return pointer;
    }

    private static IntPtr MaterializeInterface(MessageType type, InterfaceAst interfaceAst)
    {
        var pointer = interfaceAst.MessagePointer;
        if (pointer == IntPtr.Zero)
        {
            var handle = GCHandle.Alloc(interfaceAst);
            pointer = Allocator.Allocate(Interface.Size);
            *(Interface*)pointer = new Interface
            {
                Type = AstType.Interface,
                File = *(String*)BuildSettings.FileNames[interfaceAst.FileIndex],
                Line = interfaceAst.Line,
                Column = interfaceAst.Column,
                Name = Allocator.MakeString(interfaceAst.Name),
                Source = GCHandle.ToIntPtr(handle)
            };
            interfaceAst.MessagePointer = pointer;
        }

        if (type != MessageType.ReadyToBeTypeChecked)
        {
            var typeInfoPointer = TypeTable.GetTypeInfo(interfaceAst.TypeIndex);
            if (typeInfoPointer != IntPtr.Zero)
            {
                var interfaceTypeInfo = (TypeTable.InterfaceTypeInfo*)typeInfoPointer;
                var msg = (Interface*)pointer;
                msg->ReturnType = interfaceTypeInfo->ReturnType;
                msg->Arguments = interfaceTypeInfo->Arguments;
            }
        }

        return pointer;
    }

    private static IntPtr MaterializeGlobalVariable(MessageType type, DeclarationAst variable)
    {
        var pointer = variable.MessagePointer;
        if (pointer == IntPtr.Zero)
        {
            var handle = GCHandle.Alloc(variable);
            pointer = Allocator.Allocate(GlobalVariable.Size);
            *(GlobalVariable*)pointer = new GlobalVariable
            {
                Type = AstType.GlobalVariable,
                File = *(String*)BuildSettings.FileNames[variable.FileIndex],
                Line = variable.Line,
                Column = variable.Column,
                Name = Allocator.MakeString(variable.Name),
                Source = GCHandle.ToIntPtr(handle)
            };
            variable.MessagePointer = pointer;
        }

        if (type != MessageType.ReadyToBeTypeChecked && variable.Type != null)
        {
            var msg = (GlobalVariable*)pointer;
            msg->VariableType = TypeTable.GetTypeInfo(variable.Type.TypeIndex);
        }

        return pointer;
    }

    public static void StartIntercepting()
    {
        InterceptingDoneEvent.Reset();
        Intercepting = true;
    }

    public static void StopIntercepting()
    {
        Intercepting = false;

        if (_waitingForNext)
        {
            _waitingForNext = false;
            MessageReceiveMutex.Release();
        }

        while (MessageQueue.TryDequeue(out var remaining))
        {
            if (remaining.WaitForNext)
            {
                MessageReceiveMutex.Release();
            }
        }

        InterceptingDoneEvent.Set();
    }

    public static void WaitForIntercepting()
    {
        InterceptingDoneEvent.Wait();
    }

    public static void CompleteAndWait()
    {
        Completed();
        WaitForIntercepting();
    }

    public static void Completed()
    {
        if (Interlocked.Exchange(ref _completed, 1) == 0)
        {
            MessageAvailableEvent.Set();
        }
    }

    private static bool _waitingForNext;
    public static bool GetNextMessage(IntPtr messagePointer)
    {
        if (_waitingForNext)
        {
            _waitingForNext = false;
            try
            {
                MessageReceiveMutex.Release();
            }
            catch (SemaphoreFullException e)
            {
                ErrorReporter.Report("Internal compiler error running program");
                #if DEBUG
                Console.WriteLine(e);
                #endif
                Environment.Exit(ErrorCodes.InternalError);
            }
        }

        QueuedMessage queued;
        while (!MessageQueue.TryDequeue(out queued))
        {
            if (Volatile.Read(ref _completed) != 0)
            {
                if (MessageQueue.TryDequeue(out queued))
                {
                    break;
                }
                return false;
            }

            MessageAvailableEvent.Reset();
            Interlocked.Exchange(ref _consumerWaiting, 1);

            if (MessageQueue.TryDequeue(out queued))
            {
                Interlocked.Exchange(ref _consumerWaiting, 0);
                break;
            }

            if (Volatile.Read(ref _completed) != 0)
            {
                Interlocked.Exchange(ref _consumerWaiting, 0);
                if (MessageQueue.TryDequeue(out queued))
                {
                    break;
                }
                return false;
            }

            MessageAvailableEvent.Wait();
            Interlocked.Exchange(ref _consumerWaiting, 0);
        }

        *(CompilerMessage*)messagePointer = Materialize(in queued);
        _waitingForNext = queued.WaitForNext;

        return true;
    }
}
