using System;
using System.IO;

namespace Gateway.Snapshot
{
    /// <summary>Writes a file so that a reader sees either the old contents or the new ones, never a half-written file.</summary>
    internal static class AtomicFile
    {
        /// <summary>Suffix of the temporary file written beside the target before it is swapped in.</summary>
        public const string TempSuffix = ".tmp";

        /// <summary>Writes <paramref name="bytes"/> to a temp file in the same folder, then swaps it in for <paramref name="path"/>.</summary>
        public static void WriteAllBytes(string path, byte[] bytes)
        {
            // A unique temp name per write: the teardown save is not under the service's IO lock, so two
            // writes to the same target can overlap, and a shared temp file would mix their bytes.
            var tempPath = string.Concat(path, ".", Guid.NewGuid().ToString("N"), TempSuffix);
            try
            {
                File.WriteAllBytes(tempPath, bytes);
                if (File.Exists(path))
                    File.Replace(tempPath, path, null);
                else
                    File.Move(tempPath, path);
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }
    }
}
