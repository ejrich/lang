using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace ol;

public static class Linker
{
    private const string DefaultOutputDirectory = "bin";

    #if _LINUX
    private const string LinkerName = "ld";
    #elif _WINDOWS
    private const string LinkerName = "lld-link.exe";

    public enum WindowsSubsystem
    {
        Console,
        Windows
    }
    #endif

    public static void Link(BuildTarget target, string[] objectFiles)
    {
        // 1. Verify bin directory exists
        string outputDirectory;
        if (target.OutputDirectory == null)
        {
            outputDirectory = Path.Combine(BuildSettings.Path, DefaultOutputDirectory);
            if (!Directory.Exists(outputDirectory))
                Directory.CreateDirectory(outputDirectory);
        }
        else
        {
            outputDirectory = target.OutputDirectory;
        }

        // 2. Copy files to the output directory
        foreach (var file in target.FilesToCopy)
        {
            var outputPath = Path.Combine(outputDirectory, file.Name);
            if (File.Exists(outputPath))
            {
                File.SetAttributes(outputPath, FileAttributes.Normal);
                try {
                    File.Delete(outputPath);
                }
                catch {
                    Console.WriteLine($"Unable to copy file '{file}' to path '{outputPath}', file is either in use or path is invalid");
                    Environment.Exit(ErrorCodes.LinkError);
                }
            }
            file.CopyTo(outputPath, true);
        }

        // 3. Determine output path and linker/archiver arguments
        var objectFilesArg = string.Join(' ', objectFiles.Select(f => $"\"{f}\""));
        var linkerExecutable = LinkerName;
        string outputFile;
        string linkerArguments;

        // 4. Run the linker or archiver
        if (target.OutputType == OutputType.WasmLibrary)
        {
            #if _LINUX
            linkerExecutable = "wasm-ld";
            #elif _WINDOWS
            linkerExecutable = "wasm-ld.exe";
            #endif

            outputFile = Path.Combine(outputDirectory, $"{target.Name}.wasm");
            var libraryDirectories = string.Join(' ', target.LibraryDirectories.Select(d => $"-L\"{d}\""));
            var dependencies = string.Join(' ', target.Libraries.Select(lib => GetLibraryName(lib, "a")));
            var archFlag = target.OutputArchitecture == OutputArchitecture.Wasm64 ? "-mwasm64 " : string.Empty;
            linkerArguments = $"{archFlag}--no-entry --allow-undefined -o \"{outputFile}\" {objectFilesArg} {libraryDirectories} {dependencies}";

            Console.WriteLine($"Linking: {linkerExecutable} {linkerArguments}\n");
        }
        else
        {
        #if _LINUX
        if (target.OutputType == OutputType.StaticLibrary)
        {
            outputFile = Path.Combine(outputDirectory, $"lib{target.Name}.a");
            if (File.Exists(outputFile))
            {
                File.Delete(outputFile);
            }
            linkerExecutable = "ar";
            linkerArguments = $"rcs \"{outputFile}\" {objectFilesArg}";

            Console.WriteLine($"Archiving: ar {linkerArguments}\n");
        }
        else
        {
            var libraries = string.Join(' ', target.LibraryNames.Select(lib => $"-l{lib}"));
            var libraryDirectories = string.Join(' ', target.LibraryDirectories.Select(d => $"-L\"{d}\""));
            var dependencies = target.Linker == LinkerType.Static ?
                string.Join(' ', target.Libraries.Select(lib => GetLibraryName(lib, "a"))) :
                string.Join(' ', target.Libraries.Select(lib => GetLibraryName(lib, "so")));

            if (target.OutputType == OutputType.SharedLibrary)
            {
                outputFile = Path.Combine(outputDirectory, $"lib{target.Name}.so");
                linkerArguments = $"-shared -o \"{outputFile}\" {objectFilesArg} {libraryDirectories} --start-group {libraries} {dependencies} --end-group --no-warn-execstack";
            }
            else
            {
                var libDirectory = DetermineLibDirectory();
                var defaultObjects = DefaultObjects();
                outputFile = Path.Combine(outputDirectory, target.Name);
                var linker = DetermineLinker(target, libDirectory);
                linkerArguments = $"{linker} -o \"{outputFile}\" {objectFilesArg} \"{defaultObjects}\" {libraryDirectories} --start-group {libraries} {dependencies} --end-group --no-warn-execstack";
            }

            Console.WriteLine($"Linking: ld {linkerArguments}\n");
        }
        #elif _WINDOWS
        if (target.OutputType == OutputType.StaticLibrary)
        {
            outputFile = Path.Combine(outputDirectory, $"{target.Name}.lib");
            linkerArguments = $"/lib /out:\"{outputFile}\" {objectFilesArg}";

            Console.WriteLine($"Archiving: lld-link.exe {linkerArguments}\n");
        }
        else
        {
            var libDirectory = DetermineLibDirectory();
            var debug = target.EmitDebug ? "-debug " : string.Empty;
            var libraries = string.Join(' ', target.LibraryNames.Select(lib => $"{lib}.lib"));
            var libraryDirectories = string.Join(' ', target.LibraryDirectories.Select(d => $"/libpath:\"{d}\""));
            var dependencies = string.Join(' ', target.Libraries.Select(lib => GetLibraryName(lib, "lib")));
            var resources = string.Join(' ', target.ResourceFiles.Select(r => $"\"{r}\""));

            if (target.OutputType == OutputType.SharedLibrary)
            {
                var libRuntimeObject = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Runtime\\lib_runtime.obj");
                outputFile = Path.Combine(outputDirectory, $"{target.Name}.dll");
                linkerArguments = $"/dll /noentry {debug}/out:\"{outputFile}\" {objectFilesArg} \"{libRuntimeObject}\" {resources} /libpath:\"{libDirectory.FullName}\" {libraryDirectories} {libraries} {dependencies}";
            }
            else
            {
                var defaultObjects = DefaultObjects();
                var executableFile = Path.Combine(outputDirectory, target.Name);
                outputFile = executableFile;

                var subsystem = target.WindowsSubsystem switch
                {
                    WindowsSubsystem.Console => "console",
                    WindowsSubsystem.Windows => "windows",
                    _ => "console"
                };

                linkerArguments = $"/entry:_start {debug}/out:\"{executableFile}.exe\" {objectFilesArg} \"{defaultObjects}\" {resources} /libpath:\"{libDirectory.FullName}\" {libraryDirectories} {libraries} {dependencies} /subsystem:{subsystem}";
            }

            Console.WriteLine($"Linking: lld-link.exe {linkerArguments}\n");
        }
        #endif
        }

        var buildProcess = new Process
        {
            StartInfo =
            {
                FileName = linkerExecutable,
                Arguments = linkerArguments,
                WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                CreateNoWindow = true
            }
        };

        buildProcess.Start();
        buildProcess.WaitForExit();

        if (buildProcess.ExitCode != 0)
        {
            var action = target.OutputType == OutputType.StaticLibrary ? "archive static library" :
                target.OutputType == OutputType.SharedLibrary ? "link shared library" :
                target.OutputType == OutputType.WasmLibrary ? "link wasm library" : "link executable";
            Console.WriteLine($"Unable to {action}, please see output");
            Environment.Exit(ErrorCodes.LinkError);
        }

        Messages.Submit(MessageType.ExecutableLinked, outputFile);
    }

    private static DirectoryInfo DetermineLibDirectory()
    {
        #if _LINUX
        return new("/usr/lib");
        #elif _WINDOWS
        var windowsKits = new DirectoryInfo(@"C:\Program Files (x86)\Windows Kits");

        if (!windowsKits.Exists)
        {
            Console.WriteLine($"Cannot find 'Windows Kits' directory '{windowsKits.FullName}'");
            Environment.Exit(ErrorCodes.LinkError);
        }

        var latestVersion = windowsKits.GetDirectories().FirstOrDefault();

        if (latestVersion == null)
        {
            Console.WriteLine($"Cannot find Windows SDK version in directory '{windowsKits.FullName}'");
            Environment.Exit(ErrorCodes.LinkError);
        }

        var libDirectory = latestVersion.GetDirectories("Lib").FirstOrDefault();

        if (libDirectory == null)
        {
            Console.WriteLine($"Cannot find 'lib' directory in '{latestVersion.FullName}'");
            Environment.Exit(ErrorCodes.LinkError);
        }

        latestVersion = libDirectory.GetDirectories().LastOrDefault();

        if (latestVersion == null)
        {
            Console.WriteLine($"Cannot find Windows SDK version in directory '{libDirectory.FullName}'");
            Environment.Exit(ErrorCodes.LinkError);
        }

        libDirectory = latestVersion.GetDirectories("um").FirstOrDefault();

        if (libDirectory == null)
        {
            Console.WriteLine($"Cannot find 'um' directory in '{latestVersion.FullName}'");
            Environment.Exit(ErrorCodes.LinkError);
        }

        var x64LibDirectory = libDirectory.GetDirectories("x64").FirstOrDefault();

        if (x64LibDirectory == null)
        {
            Console.WriteLine($"Cannot find 'x64' directory in '{libDirectory.FullName}'");
            Environment.Exit(ErrorCodes.LinkError);
        }

        return x64LibDirectory;
        #endif
    }

    private static string DefaultObjects()
    {
        #if _LINUX
        const string runtime = "Runtime/runtime.o";
        #elif _WINDOWS
        const string runtime = "Runtime\\runtime.obj";
        #endif

        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, runtime);
    }

    #if _LINUX
    private static string DetermineLinker(BuildTarget target, DirectoryInfo libDirectory)
    {
        if (target.Linker == LinkerType.Static)
        {
            return "-static";
        }

        string linkerPattern = null, lib = null;
        switch (target.OutputArchitecture)
        {
            case OutputArchitecture.X64:
                linkerPattern = "ld-linux-x86-64.so*";
                lib = "x86_64";
                break;
            case OutputArchitecture.Arm64:
                linkerPattern = "ld-linux-aarch64.so*";
                lib = "aarch64";
                break;
            default:
                Debug.Assert(false, "Incompatible target architecture");
                break;
        }

        var linker = libDirectory.GetFiles(linkerPattern).FirstOrDefault();
        if (linker == null)
        {
            var platformDirectory = libDirectory.GetDirectories($"{lib}*gnu").FirstOrDefault();
            if (platformDirectory == null)
            {
                Console.WriteLine($"Cannot find {lib} libs in directory '{platformDirectory.FullName}'");
                Environment.Exit(ErrorCodes.LinkError);
            }

            linker = platformDirectory.GetFiles(linkerPattern).FirstOrDefault();

            if (linker == null)
            {
                Console.WriteLine($"Cannot find linker in directory '{libDirectory.FullName}'");
                Environment.Exit(ErrorCodes.LinkError);
            }
        }

        return $"-dynamic-linker {linker.FullName}";
    }
    #endif

    private static string GetLibraryName(Library library, string extension)
    {
        if (library.FileName == null)
        {
            return $"\"{library.AbsolutePath}.{extension}\"";
        }

        #if _LINUX
        if (library.LibPath == null)
        {
            return $"-l{library.FileName}";
        }
        return $"-L\"{library.LibPath}\" -l{library.FileName}";
        #elif _WINDOWS
        if (library.LibPath == null)
        {
            return $"{library.FileName}.{extension}";
        }
        return $"/libpath:\"{library.LibPath}\" {library.FileName}.lib";
        #endif
    }
}
