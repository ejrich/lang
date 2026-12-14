using System;
using System.Collections.Generic;
using System.Linq;

namespace ol;

public static class ErrorCodes
{
    public const int ArgumentsError = 1;
    public const int ParsingError = 2;
    public const int CompilationError = 3;
    public const int BuildError = 4;
    public const int LinkError = 5;
    public const int InternalError = 6;
}

public class Error
{
    public string Message { get; init; }
    public int? FileIndex { get; set; }
    public string FileName { get; set; }
    public uint Line { get; set; }
    public uint Column { get; set; }
}

public static class ErrorReporter
{
    public static List<Error> Errors { get; } = new();

    public static void Report(string message, int fileIndex, Token token)
    {
        Report(message, fileIndex, token.Line, token.Column);
    }

    public static void Report(string message, IAst ast)
    {
        if (ast != null)
        {
            Report(message, ast.FileIndex, ast.Line, ast.Column);
        }
        else
        {
            Report(message);
        }
    }

    public static void Report(string message)
    {
        Report(new Error {Message = message});
    }

    public static void Report(string message, int fileIndex, uint line, uint column)
    {
        Report(new Error {Message = message, FileIndex = fileIndex, Line = line, Column = column});
    }

    public static void Report(string message, string fileName, uint line, uint column)
    {
        Report(new Error {Message = message, FileName = fileName, Line = line, Column = column});
    }

    private static void Report(Error error)
    {
        bool firstError;
        lock (Errors)
        {
            firstError = Errors.Count == 0;
            Errors.Add(error);
        }

        if (firstError)
        {
            Messages.Submit(MessageType.TypeCheckFailed);
            Messages.Completed();
        }
    }

    public static void ListErrorsAndExit(int errorCode)
    {
        if (Errors.Count > 0)
        {
            Messages.WaitForIntercepting();

            Errors.Sort((a, b) =>
            {
                var fileCmp = (a.FileIndex ?? -1).CompareTo(b.FileIndex ?? -1);
                if (fileCmp != 0) return fileCmp;
                var lineCmp = a.Line.CompareTo(b.Line);
                if (lineCmp != 0) return lineCmp;
                return a.Column.CompareTo(b.Column);
            });

            Console.WriteLine($"{Errors.Count} compilation error(s):\n");

            foreach (var error in Errors)
            {
                if (error.FileIndex.HasValue && error.FileIndex >= 0)
                {
                    Console.WriteLine($"{BuildSettings.FileName(error.FileIndex.Value)}: {error.Message} at line {error.Line}:{error.Column}");
                }
                else if (error.FileName != null)
                {
                    Console.WriteLine($"{error.FileName}: {error.Message} at line {error.Line}:{error.Column}");
                }
                else
                {
                    Console.WriteLine(error.Message);
                }
            }

            Environment.Exit(errorCode);
        }
    }
}
