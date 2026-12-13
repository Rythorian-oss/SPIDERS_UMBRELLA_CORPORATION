using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;

namespace SPIDERS_UMBRELLA_CORPORATION.Core
{
    public static class SecurityUtils
    {
        private static class NativeMethods
        {
            [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool IsDebuggerPresent();
        }

        private static readonly object _entropyLock = new object();
        private static readonly byte[] _entropyPool = new byte[64];
        private static int _entropyIndex;

        private static readonly Lazy<byte[]> _cachedHardwareFingerprint =
            new Lazy<byte[]>(ComputeHardwareFingerprint, true);

        public static bool IsDebuggerPresent()
        {
            return NativeMethods.IsDebuggerPresent();
        }

        public static void AddEntropy(int x, int y)
        {
            long ticks = Stopwatch.GetTimestamp();
            byte b0 = (byte)((x ^ (y >> 3) ^ (int)ticks) & 0xFF);
            byte b1 = (byte)((y ^ (x >> 5) ^ (int)(ticks >> 8)) & 0xFF);

            lock (_entropyLock)
            {
                _entropyPool[_entropyIndex] ^= b0;
                _entropyIndex = (_entropyIndex + 1) % _entropyPool.Length;
                _entropyPool[_entropyIndex] = (byte)((_entropyPool[_entropyIndex] + b1) ^ (b0 << 1));
                _entropyIndex = (_entropyIndex + 1) % _entropyPool.Length;
            }
        }

        public static byte[] GetEntropy()
        {
            byte[] snapshot = new byte[_entropyPool.Length + 16];
            byte[] osSalt = new byte[16];
            try
            {
                lock (_entropyLock)
                {
                    Buffer.BlockCopy(_entropyPool, 0, snapshot, 0, _entropyPool.Length);
                }

                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(osSalt);
                }
                Buffer.BlockCopy(osSalt, 0, snapshot, _entropyPool.Length, osSalt.Length);

                using (SHA256 sha = SHA256.Create())
                {
                    return sha.ComputeHash(snapshot);
                }
            }
            finally
            {
                Array.Clear(osSalt, 0, osSalt.Length);
                Array.Clear(snapshot, 0, snapshot.Length);
            }
        }

        public static byte[] GetHardwareFingerprint()
        {
            byte[] source = _cachedHardwareFingerprint.Value;
            byte[] copy = new byte[source.Length];
            Buffer.BlockCopy(source, 0, copy, 0, source.Length);
            return copy;
        }

        public static string GetHardwareBadgeId()
        {
            byte[] fp = _cachedHardwareFingerprint.Value;
            return $"{fp[0]:X2}{fp[1]:X2}-{fp[2]:X2}{fp[3]:X2}";
        }

        private static byte[] ComputeHardwareFingerprint()
        {
            string cpuId = QueryWmiProperty("Win32_Processor", "ProcessorId", "UNKNOWN_CPU", "FALLBACK_CPU");
            string mbId = QueryWmiProperty("Win32_BaseBoard", "SerialNumber", "UNKNOWN_MB", "FALLBACK_MB");

            string rawId = $"{cpuId}::{mbId}::UMBRELLA_CORP";
            using (SHA256 sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(rawId));
            }
        }

        private static string QueryWmiProperty(
            string wmiClass,
            string propertyName,
            string emptyDefault,
            string errorFallback)
        {
            try
            {
                using (var mc = new ManagementClass(wmiClass))
                using (var moc = mc.GetInstances())
                {
                    ManagementObject first = moc.Cast<ManagementObject>().FirstOrDefault();
                    if (first == null)
                        return emptyDefault;

                    using (first)
                    {
                        return first.Properties[propertyName]?.Value?.ToString() ?? "N/A";
                    }
                }
            }
            catch
            {
                return errorFallback;
            }
        }

        public static void SecureDelete(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return;

            byte[] buffer = new byte[8192];
            try
            {
                File.SetAttributes(filePath, FileAttributes.Normal);

                long length = new FileInfo(filePath).Length;
                if (length > 0)
                {
                    using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Write, FileShare.None))
                    using (var rng = RandomNumberGenerator.Create())
                    {
                        // 3-Pass DoD-style overwrite: 0x00 -> 0xFF -> CSPRNG
                        for (int pass = 0; pass < 3; pass++)
                        {
                            fs.Position = 0;
                            long written = 0;
                            if (pass == 0)
                            {
                                Array.Clear(buffer, 0, buffer.Length);
                            }
                            else if (pass == 1)
                            {
                                for (int i = 0; i < buffer.Length; i++)
                                    buffer[i] = 0xFF;
                            }

                            while (written < length)
                            {
                                if (pass == 2)
                                    rng.GetBytes(buffer);
                                int toWrite = (int)Math.Min(buffer.Length, length - written);
                                fs.Write(buffer, 0, toWrite);
                                written += toWrite;
                            }
                            fs.Flush(true);
                        }
                    }
                }

                File.Delete(filePath);
            }
            catch
            {
                try
                {
                    if (File.Exists(filePath))
                    {
                        File.SetAttributes(filePath, FileAttributes.Normal);
                        File.Delete(filePath);
                    }
                }
                catch
                {
                    // File remains locked by OS/external handle.
                }
            }
            finally
            {
                Array.Clear(buffer, 0, buffer.Length);
            }
        }

        public static byte[] ToByteArray(SecureString secureString)
        {
            if (secureString == null || secureString.Length == 0)
                return Array.Empty<byte>();

            IntPtr unmanagedBytes = IntPtr.Zero;
            try
            {
                int length = secureString.Length;
                unmanagedBytes = Marshal.SecureStringToGlobalAllocUnicode(secureString);
                byte[] bytes = new byte[length * 2];
                Marshal.Copy(unmanagedBytes, bytes, 0, bytes.Length);
                return bytes;
            }
            finally
            {
                if (unmanagedBytes != IntPtr.Zero)
                    Marshal.ZeroFreeGlobalAllocUnicode(unmanagedBytes);
            }
        }

        public static string BioText(string input) => input;
    }
}