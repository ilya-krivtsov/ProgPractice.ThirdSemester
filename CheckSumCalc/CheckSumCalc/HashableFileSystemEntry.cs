// <copyright file="HashableFileSystemEntry.cs" company="Ilya Krivtsov">
// Copyright (c) Ilya Krivtsov. All rights reserved.
// </copyright>

namespace CheckSumCalc;

using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Filesystem entry that can calculate hash of itself:
/// hash of (filename + contents) if entry is file,
/// hash of (directory name + hash of (all files)) if entry is directory.
/// </summary>
public class HashableFileSystemEntry
{
    private readonly byte[] buffer = new byte[MD5.HashSizeInBytes];
    private readonly string path;

    /// <summary>
    /// Initializes a new instance of the <see cref="HashableFileSystemEntry"/> class.
    /// </summary>
    /// <param name="path">Path of the filesystem entry.</param>
    public HashableFileSystemEntry(string path)
    {
        if (!Directory.Exists(path) && !File.Exists(path))
        {
            throw new DirectoryNotFoundException();
        }

        this.path = path;
    }

    /// <summary>
    /// Gets path of this entry.
    /// </summary>
    public string Path => path;

    /// <summary>
    /// Gets hash of this entry, uninitialized by default.
    /// </summary>
    public ReadOnlySpan<byte> Hash => buffer;

    /// <summary>
    /// Calculates hash of this entry in parallel.
    /// </summary>
    /// <param name="token">Token that monitors for cancellation requests.</param>
    /// <returns>Task that represents the asynchronous compute hash operation.</returns>
    public async Task CalculateHashParallel(CancellationToken token = default)
    {
        await CalculateHash(CalculateHashForFilesParallel, token);
    }

    /// <summary>
    /// Calculates hash of this entry in one thread.
    /// </summary>
    /// <param name="token">Token that monitors for cancellation requests.</param>
    /// <returns>Task that represents the asynchronous compute hash operation.</returns>
    public async Task CalculateHashSerial(CancellationToken token = default)
    {
        await CalculateHash(CalculateHashForFilesSerial, token);
    }

    private static async Task CalculateHashForFilesParallel(IEnumerable<HashableFileSystemEntry> files, CancellationToken token)
    {
        await Parallel.ForEachAsync(files, token, async (entry, token) => await entry.CalculateHashParallel(token));
    }

    private static async Task CalculateHashForFilesSerial(IEnumerable<HashableFileSystemEntry> files, CancellationToken token)
    {
        foreach (var file in files)
        {
            await file.CalculateHashSerial(token);
        }
    }

    private async Task CalculateHash(Func<IEnumerable<HashableFileSystemEntry>, CancellationToken, Task> directoryHashComputer, CancellationToken token)
    {
        var md5 = MD5.Create();
        byte[] result;
        if (Directory.Exists(path))
        {
            var files = Directory.EnumerateFileSystemEntries(path)
                .OrderBy(x => x)
                .Select(x => new HashableFileSystemEntry(x));
            await directoryHashComputer(files, token);

            var stream = new MemoryStream();
            await stream.WriteAsync(Encoding.UTF8.GetBytes(path), token);
            foreach (var file in files)
            {
                await stream.WriteAsync(file.buffer, token);
            }

            result = await md5.ComputeHashAsync(stream, token);
        }
        else if (File.Exists(path))
        {
            using var file = File.OpenRead(path);
            md5.ComputeHash(Encoding.UTF8.GetBytes(path));
            result = await md5.ComputeHashAsync(file, token);
        }
        else
        {
            throw new DirectoryNotFoundException();
        }

        result.AsSpan().CopyTo(buffer);
    }
}
