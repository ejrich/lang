using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace ol;

public class GlobalVariableOverride
{
    public DeclarationAst Variable { get; init; }
    public string Code { get; init; }
    public int FileIndex { get; init; }
    public uint Line { get; init; }
    public uint Column { get; init; }
}

public class BuildTarget
{
    public uint Id { get; init; }
    public string Name { get; set; }
    public OutputType OutputType { get; set; }
    public LinkerType Linker { get; set; }
    public OutputTypeTableConfiguration OutputTypeTable { get; set; }
    public OutputArchitecture OutputArchitecture { get; set; }
    public bool Release { get; set; }
    public ReleaseOptimizations Optimizations { get; set; } = new();
    public bool EmitDebug { get; set; } = true;
    public bool OutputAssembly { get; set; }
    public string OutputDirectory { get; set; }
    public string EntryPointName { get; set; }
    public FunctionAst EntryPoint { get; set; }
    public FunctionIR EntryPointIR { get; set; }
    public List<string> ExportNames { get; } = new();
    public List<FunctionAst> Exports { get; } = new();
    public List<FileInfo> FilesToCopy { get; } = new();
    // These are the libraries that are linked in with -l{name}
    public HashSet<string> LibraryNames { get; } = new();
    // These are the paths the linker should look for libraries in
    public HashSet<string> LibraryDirectories { get; } = new();
    // These are additional dependencies that need to be linked with the executable
    public HashSet<Library> Libraries { get; } = new();
    // These are Windows resource files that are bundled into the exe
    public HashSet<string> ResourceFiles { get; } = new();
    // Per-target global variable initial value overrides (keyed by DeclarationAst.PointerIndex)
    public Dictionary<int, InstructionValue> GlobalVariableOverrides { get; } = new();
    public List<GlobalVariableOverride> PendingGlobalOverrides { get; } = new();
    #if _WINDOWS
    public Linker.WindowsSubsystem WindowsSubsystem { get; set; }
    #endif

    public InstructionValue GetGlobalInitialValue(int index)
    {
        return GlobalVariableOverrides.TryGetValue(index, out var value) ? value : Program.GlobalVariables[index].InitialValue;
    }
}

[StructLayout(LayoutKind.Explicit, Size=24)]
public struct CompileOptions
{
    [FieldOffset(0)] public byte Release;
    [FieldOffset(1)] public byte NoDebug;
    [FieldOffset(2)] public byte OutputAssembly;
    [FieldOffset(3)] public byte NoThreads;
    [FieldOffset(8)] public ArrayStruct Variables;
}

public static class BuildSettings
{
    public static BuildTarget DefaultTarget { get; } = new() { Id = 0 };
    public static List<BuildTarget> Targets { get; } = new() { DefaultTarget };

    public static string Name { get => DefaultTarget.Name; set => DefaultTarget.Name = value; }
    public static OutputType OutputType { get => DefaultTarget.OutputType; set => DefaultTarget.OutputType = value; }
    public static LinkerType Linker { get => DefaultTarget.Linker; set => DefaultTarget.Linker = value; }
    public static OutputTypeTableConfiguration OutputTypeTable { get => DefaultTarget.OutputTypeTable; set => DefaultTarget.OutputTypeTable = value; }
    public static OutputArchitecture OutputArchitecture { get => DefaultTarget.OutputArchitecture; set => DefaultTarget.OutputArchitecture = value; }
    public static bool Release { get => DefaultTarget.Release; set => DefaultTarget.Release = value; }
    public static ReleaseOptimizations Optimizations { get => DefaultTarget.Optimizations; set => DefaultTarget.Optimizations = value; }
    public static bool EmitDebug { get => DefaultTarget.EmitDebug; set => DefaultTarget.EmitDebug = value; }
    public static bool OutputAssembly { get => DefaultTarget.OutputAssembly; set => DefaultTarget.OutputAssembly = value; }
    public static bool NoThreads { get; set; }
    public static string Path { get; set; }
    public static string ObjectDirectory { get; set; }
    public static string OutputDirectory { get => DefaultTarget.OutputDirectory; set => DefaultTarget.OutputDirectory = value; }
    public static string GeneratedCodeFile { get; set; }
    public static List<string> Files { get; } = new();
    public static List<IntPtr> FileNames { get; } = new();
    public static List<FileInfo> FilesToCopy => DefaultTarget.FilesToCopy;
    public static HashSet<string> LibraryNames => DefaultTarget.LibraryNames;
    public static HashSet<string> LibraryDirectories => DefaultTarget.LibraryDirectories;
    public static HashSet<Library> Libraries => DefaultTarget.Libraries;
    public static HashSet<string> ResourceFiles => DefaultTarget.ResourceFiles;
    public static Dictionary<string, InputVariable> InputVariables { get; } = new();

    public static BuildTarget CreateTarget(string name, OutputType outputType)
    {
        lock (Targets)
        {
            var target = new BuildTarget
            {
                Id = (uint)Targets.Count,
                Name = name,
                OutputType = outputType,
                Linker = DefaultTarget.Linker,
                OutputTypeTable = DefaultTarget.OutputTypeTable,
                OutputArchitecture = DefaultTarget.OutputArchitecture,
                Release = DefaultTarget.Release,
                Optimizations = DefaultTarget.Optimizations,
                EmitDebug = DefaultTarget.EmitDebug,
                OutputAssembly = DefaultTarget.OutputAssembly,
                OutputDirectory = DefaultTarget.OutputDirectory,
                #if _WINDOWS
                WindowsSubsystem = DefaultTarget.WindowsSubsystem,
                #endif
            };
            Targets.Add(target);
            return target;
        }
    }

    public static BuildTarget GetTarget(uint id)
    {
        lock (Targets)
        {
            return id < Targets.Count ? Targets[(int)id] : null;
        }
    }

    private static readonly ConcurrentDictionary<string, int> FileIndices = new();

    public static string FileName(int index) => GetFileName(BuildSettings.Files[index]);

    public static bool TryAddFile(string file, out int fileIndex)
    {
        if (FileIndices.TryGetValue(file, out fileIndex))
        {
            return false;
        }

        lock (Files)
        {
            if (FileIndices.TryGetValue(file, out fileIndex))
            {
                return false;
            }

            fileIndex = Files.Count;
            Files.Add(file);
            FileNames.Add(Allocator.MakeString(GetFileName(file), false));
            TypeChecker.PrivateScopes.Add(null);
            FileIndices[file] = fileIndex;
            return true;
        }
    }

    public static int AddFile(string file)
    {
        lock (Files)
        {
            var fileIndex = Files.Count;
            Files.Add(file);
            FileNames.Add(Allocator.MakeString(GetFileName(file), false));
            TypeChecker.PrivateScopes.Add(null);
            FileIndices[file] = fileIndex;
            return fileIndex;
        }
    }

    private static string GetFileName(string name) => name.Replace(BuildSettings.Path, string.Empty);
}

public enum OutputType : byte
{
    Executable,
    SharedLibrary,
    StaticLibrary,
    WasmLibrary,
    None
}

public enum LinkerType : byte
{
    Static,
    Dynamic
}

public enum OutputTypeTableConfiguration : byte
{
    Full,
    Used,
    None
}

public enum OutputArchitecture : byte
{
    None,
    X64,
    Arm64,
    Wasm32,
    Wasm64
}

[StructLayout(LayoutKind.Explicit, Size=12)]
public struct ReleaseOptimizations
{
    public ReleaseOptimizations()
    {
        LoopInterleaving = 1;
        LoopVectorization = 1;
        LoopUnrolling = 1;
        ForgetScalarEvolutionInLoopUnrolling = 0;
        InstructionVectorization = 1;
        ProfileCallGraph = 0;
        MergeFunctions = 1;
        InlineThreshold = InlineThreshold.Default;
        GlobalValueNumbering = 1;
        CombineRedundantInstruction = 1;
        PromoteMemoryToRegister = 1;
        SimplifyControlFlow = 1;
    }

    [FieldOffset(0)] public byte LoopInterleaving;
    [FieldOffset(1)] public byte LoopVectorization;
    [FieldOffset(2)] public byte LoopUnrolling;
    [FieldOffset(3)] public byte ForgetScalarEvolutionInLoopUnrolling;
    [FieldOffset(4)] public byte InstructionVectorization;
    [FieldOffset(5)] public byte ProfileCallGraph;
    [FieldOffset(6)] public byte MergeFunctions;
    [FieldOffset(7)] public InlineThreshold InlineThreshold;
    [FieldOffset(8)] public byte GlobalValueNumbering;
    [FieldOffset(9)] public byte CombineRedundantInstruction;
    [FieldOffset(10)] public byte PromoteMemoryToRegister;
    [FieldOffset(11)] public byte SimplifyControlFlow;
}

public enum InlineThreshold : byte {
    Default,
    Small,
    Minimum
}

public class InputVariable
{
    public Token Token { get; set; }
    public bool Used { get; set; }
}

public static class Ol
{
    public static void Main(string[] args)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        // 1. Load cli args into build settings
        string entrypoint = null;
        var noThreads = false;
        var parsingVariables = false;
        foreach (var arg in args)
        {
            switch (arg)
            {
                case "-h":
                case "--help":
                    Console.WriteLine(@"Usage: ol [options] file

Options:
  -h, --help        Display this help text
  -R, --release     Build the program in release mode
  --noDebug         Disable debug information in the resulting executable
  -S                Output the resulting .ll and .s files
  -V                Begin to parse values for global variables, e.g.: foo=1 bar=true
                    Can only be used after the entrypoint file is declared
  -noThreads       Runs the compiler in single-threaded mode, can be used to avoid compiler race conditions

Looking for more options? Command-line options in this compiler are only used to modify how the compiler executes and not the program definition. To modify the program definition, include the functions in the compiler module by using '#import compiler' and call the functions in a #run directive. These functions cannot be used in the main function of the program and will result in a compilation error if done so.");
                    return;
                case "-R":
                case "--release":
                    BuildSettings.Release = true;
                    break;
                case "--noDebug":
                    BuildSettings.EmitDebug = false;
                    break;
                case "-S":
                    BuildSettings.OutputAssembly = true;
                    break;
                case "-V":
                    parsingVariables = true;
                    break;
                case "-noThreads":
                    noThreads = true;
                    BuildSettings.NoThreads = true;
                    break;
                default:
                    if (arg[0] == '-')
                    {
                        ErrorReporter.Report($"Unrecognized compiler flag '{arg}'");
                    }
                    else if (parsingVariables)
                    {
                        var tokens = new List<Token>(3);
                        Lexer.ParseTokens(arg, -1, tokens);
                        if (tokens.Count != 3 || tokens[0].Type != TokenType.Identifier || tokens[1].Type != TokenType.Equals || tokens[2].Type is not (TokenType.Number or TokenType.Boolean))
                        {
                            ErrorReporter.Report($"Malformed input variable '{arg}', should be formatted like 'foo=true'");
                        }
                        else if (!BuildSettings.InputVariables.TryAdd(tokens[0].Value, new InputVariable {Token = tokens[2]}))
                        {
                            ErrorReporter.Report($"Multiple definitions for input variable '{arg}'");
                        }
                    }
                    else if (entrypoint != null)
                    {
                        ErrorReporter.Report($"Multiple program entrypoints defined '{arg}'");
                    }
                    else
                    {
                        if (!File.Exists(arg) || !arg.EndsWith(".ol"))
                        {
                            ErrorReporter.Report($"Entrypoint file does not exist or is not an .ol file '{arg}'");
                        }
                        else
                        {
                            BuildSettings.Name = Path.GetFileNameWithoutExtension(arg);
                            entrypoint = Path.GetFullPath(arg);
                            BuildSettings.Path = Path.GetDirectoryName(entrypoint);
                            BuildSettings.ObjectDirectory = Path.Combine(BuildSettings.Path, "obj");
                            BuildSettings.GeneratedCodeFile = Path.Combine(BuildSettings.ObjectDirectory, ".generated_code.ol");
                            if (!Directory.Exists(BuildSettings.ObjectDirectory))
                                Directory.CreateDirectory(BuildSettings.ObjectDirectory);
                        }
                    }
                    break;
            }
        }
        if (entrypoint == null)
        {
            ErrorReporter.Report("Program entrypoint not defined");
        }

        ErrorReporter.ListErrorsAndExit(ErrorCodes.ArgumentsError);

        // 2. Parse source files to asts
        ThreadPool.Init(noThreads);
        TypeChecker.Init();
        Parser.Parse(entrypoint);
        ErrorReporter.ListErrorsAndExit(ErrorCodes.ParsingError);

        // 3. Check types and build the program ir
        TypeChecker.CheckTypes();
        ErrorReporter.ListErrorsAndExit(ErrorCodes.CompilationError);
        ThreadPool.CompleteWork(ThreadPool.IRQueue);
        var frontEndTime = stopwatch.Elapsed;

        // 4. Build and link targets
        var buildTime = TimeSpan.Zero;
        var linkTime = TimeSpan.Zero;

        foreach (var target in BuildSettings.Targets)
        {
            if (target.OutputType == OutputType.None) continue;

            stopwatch.Restart();
            var objectFiles = LLVMBackend.Build(target);
            stopwatch.Stop();
            buildTime += stopwatch.Elapsed;

            stopwatch.Restart();
            Linker.Link(target, objectFiles);
            stopwatch.Stop();
            linkTime += stopwatch.Elapsed;
        }

        // 6. Wait for intercepting loop to complete
        Messages.CompleteAndWait();

        // 7. Log statistics
        Console.WriteLine($"Front-end time: {frontEndTime.TotalSeconds} seconds");
        Console.WriteLine($"LLVM build time: {buildTime.TotalSeconds} seconds");
        Console.WriteLine($"Linking time: {linkTime.TotalSeconds} seconds");

        Allocator.Free();
        Environment.Exit(0);
    }
}
