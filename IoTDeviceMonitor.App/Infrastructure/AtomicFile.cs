using System.Text;
using IoTDeviceMonitor.Domain;

namespace IoTDeviceMonitor.Infrastructure;

/// <summary>
/// Writes a file so that it is always either the complete old version or the complete new one.
/// The new content goes to a temporary file first. Only when that is safely on disk is it swapped in,
/// so a crash, power cut or full disk halfway through cannot damage the existing file.
/// </summary>
public static class AtomicFile
{
    private const int Attempts = 3;

    /// <param name="backupPath">If given, the version being replaced is kept here.</param>
    public static void Write(string path, string content, string? backupPath = null)
    {
        string temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                // The byte order mark lets Excel recognise UTF-8, so "°C" shows correctly.
                using (var writer = new StreamWriter(stream, new UTF8Encoding(true), leaveOpen: true))
                    writer.Write(content);
                stream.Flush(flushToDisk: true);
            }
            SwapIn(temp, path, backupPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new StorageException($"Could not save {Path.GetFileName(path)}: {ex.Message}", ex);
        }
    }

    private static void SwapIn(string temp, string path, string? backupPath)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                if (File.Exists(path) && backupPath is not null)
                    File.Replace(temp, path, backupPath);
                else
                    File.Move(temp, path, overwrite: true);
                return;
            }
            catch (IOException) when (attempt < Attempts)
            {
                // On Windows, antivirus or a sync tool can hold a file open for a moment. Wait and retry.
                Thread.Sleep(50 * attempt);
            }
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A leftover temporary file is harmless: the next save overwrites it.
        }
    }
}
