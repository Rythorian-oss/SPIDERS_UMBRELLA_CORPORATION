using System;
using System.Collections.Generic;
using System.IO;

namespace SPIDERS_UMBRELLA_CORPORATION.Core
{
    public sealed class HiveScanner
    {
        public IEnumerable<string> Scan(string[] rootPaths)
        {
            if (rootPaths == null || rootPaths.Length == 0)
                yield break;

            var pendingDirs = new Stack<string>();
            for (int i = rootPaths.Length - 1; i >= 0; i--)
            {
                if (!string.IsNullOrWhiteSpace(rootPaths[i]) && Directory.Exists(rootPaths[i]))
                {
                    pendingDirs.Push(rootPaths[i]);
                }
            }

            while (pendingDirs.Count > 0)
            {
                string currentDir = pendingDirs.Pop();

                string[] files;
                try
                {
                    files = Directory.GetFiles(currentDir);
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                catch (IOException)
                {
                    continue;
                }

                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i];
                    if (IsEligibleSpecimen(file))
                    {
                        yield return file;
                    }
                }

                string[] subDirs;
                try
                {
                    subDirs = Directory.GetDirectories(currentDir);
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                catch (IOException)
                {
                    continue;
                }

                for (int i = subDirs.Length - 1; i >= 0; i--)
                {
                    string subDir = subDirs[i];
                    try
                    {
                        FileAttributes attrs = File.GetAttributes(subDir);
                        if ((attrs & FileAttributes.ReparsePoint) != 0)
                            continue;

                        pendingDirs.Push(subDir);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // Skip inaccessible subdirectory.
                    }
                    catch (IOException)
                    {
                        // Skip transient or locked subdirectory.
                    }
                }
            }
        }

        private static bool IsEligibleSpecimen(string filePath)
        {
            string fileName = Path.GetFileName(filePath);
            if (string.IsNullOrEmpty(fileName))
                return false;

            if (fileName.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                fileName.EndsWith(".decoding", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "desktop.ini", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "thumbs.db", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }
    }
}