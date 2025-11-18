// <copyright file="Program.cs" company="Ilya Krivtsov">
// Copyright (c) Ilya Krivtsov. All rights reserved.
// </copyright>

using System.Diagnostics;
using CheckSumCalc;

if ((args.Length > 0 && args[0] is "--help" or "-h") || args.Length < 1)
{
    Console.WriteLine("""
    Hash calculator
    Usage:
        dotnet run -- {path}

    If {path} if file, its hash is outputed.
    Else if {path} is directory, hash of all files in it is computed.
    """);
    return 0;
}

var path = args[0];

if (!File.Exists(path) && !Directory.Exists(path))
{
    Console.Error.WriteLine($"Path '{path}' not found");
    return 1;
}

var entry = new HashableFileSystemEntry(path);

var sw = Stopwatch.StartNew();
await entry.CalculateHashSerial();
var serialResult = entry.Hash.ToArray();
sw.Stop();

var elapsedSerial = sw.Elapsed;

sw.Restart();
await entry.CalculateHashParallel();
var parallelResult = entry.Hash.ToArray();
sw.Stop();

var elapsedParallel = sw.Elapsed;

void PrintResult(byte[] hash, TimeSpan time)
{
    Console.WriteLine($"Result: {string.Join('-', hash.Select(x => x.ToString("X2")))}");
    Console.WriteLine($"Elapsed: {time.TotalMilliseconds} ms");
}

Console.WriteLine("Serial:");
PrintResult(serialResult, elapsedSerial);
Console.WriteLine();
Console.WriteLine("Parallel:");
PrintResult(parallelResult, elapsedParallel);

return 0;
