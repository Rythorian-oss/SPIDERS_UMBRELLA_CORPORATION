using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security;
using System.Security.Cryptography;
using System.Threading;

namespace SPIDERS_UMBRELLA_CORPORATION.Core
{
    public sealed class UmbrellaCrypto
    {
        private const int SaltSize = 32;
        private const int IvSize = 16;
        private const int KeySize = 32;
        private const int HmacSize = 32;
        private const int Iterations = 100000;
        private const int BufferSize = 81920;
        public const string Extension = ".T_VIRUS";

        public long EncryptFile(string sourceFile, SecureString password, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sourceFile))
                throw new ArgumentException("Source file path is required.", nameof(sourceFile));
            if (password == null || password.Length == 0)
                throw new ArgumentException("Containment key cannot be empty.", nameof(password));
            if (sourceFile.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                return 0L;

            cancellationToken.ThrowIfCancellationRequested();

            string tempFile = $"{sourceFile}.{Guid.NewGuid():N}.tmp";
            string finalFile = sourceFile + Extension;
            long processedBytes = 0L;

            byte[] passBytes = null;
            byte[] hwId = null;
            byte[] combinedKeyMaterial = null;
            byte[] keyEnc = null;
            byte[] keyHmac = null;
            byte[] ioBuffer = null;

            try
            {
                byte[] entropy = SecurityUtils.GetEntropy();
                byte[] salt = GenerateRandomBytes(SaltSize, entropy);
                byte[] iv = GenerateRandomBytes(IvSize, entropy);

                passBytes = SecurityUtils.ToByteArray(password);
                hwId = SecurityUtils.GetHardwareFingerprint();
                combinedKeyMaterial = new byte[passBytes.Length + hwId.Length];
                Buffer.BlockCopy(passBytes, 0, combinedKeyMaterial, 0, passBytes.Length);
                Buffer.BlockCopy(hwId, 0, combinedKeyMaterial, passBytes.Length, hwId.Length);

                using (var derive = new Rfc2898DeriveBytes(combinedKeyMaterial, salt, Iterations, HashAlgorithmName.SHA256))
                {
                    keyEnc = derive.GetBytes(KeySize);
                    keyHmac = derive.GetBytes(KeySize);
                }

                ioBuffer = new byte[BufferSize];

                using (var fsOut = new FileStream(tempFile, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, BufferSize))
                {
                    fsOut.Write(salt, 0, salt.Length);
                    fsOut.Write(iv, 0, iv.Length);

                    using (var aes = Aes.Create())
                    {
                        aes.KeySize = 256;
                        aes.Mode = CipherMode.CBC;
                        aes.Padding = PaddingMode.PKCS7;
                        aes.Key = keyEnc;
                        aes.IV = iv;

                        using (var cs = new CryptoStream(fsOut, aes.CreateEncryptor(), CryptoStreamMode.Write, true))
                        using (var fsIn = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.None, BufferSize))
                        {
                            int read;
                            while ((read = fsIn.Read(ioBuffer, 0, ioBuffer.Length)) > 0)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                cs.Write(ioBuffer, 0, read);
                                processedBytes += read;
                            }
                            cs.FlushFinalBlock();
                        }
                    }

                    // Encrypt-then-MAC over Salt || IV || Ciphertext
                    fsOut.Flush();
                    fsOut.Position = 0;

                    byte[] signature;
                    using (var hmac = new HMACSHA256(keyHmac))
                    {
                        signature = hmac.ComputeHash(fsOut);
                    }

                    fsOut.Seek(0, SeekOrigin.End);
                    fsOut.Write(signature, 0, signature.Length);
                    fsOut.Flush(true);
                }

                CommitOutputFile(tempFile, finalFile, sourceFile);
                return processedBytes;
            }
            catch
            {
                TryDeleteQuietly(tempFile);
                throw;
            }
            finally
            {
                ClearArray(passBytes);
                ClearArray(hwId);
                ClearArray(combinedKeyMaterial);
                ClearArray(keyEnc);
                ClearArray(keyHmac);
                ClearArray(ioBuffer);
            }
        }

        public long DecryptFile(string sourceFile, SecureString password, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sourceFile))
                throw new ArgumentException("Source file path is required.", nameof(sourceFile));
            if (password == null || password.Length == 0)
                throw new ArgumentException("Containment key cannot be empty.", nameof(password));
            if (!sourceFile.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                return 0L;

            cancellationToken.ThrowIfCancellationRequested();

            string restoredFile = sourceFile.Substring(0, sourceFile.Length - Extension.Length);
            string workingFile = $"{sourceFile}.{Guid.NewGuid():N}.decoding";
            long restoredPlaintextBytes = 0L;

            byte[] passBytes = null;
            byte[] hwId = null;
            byte[] combinedKeyMaterial = null;
            byte[] keyEnc = null;
            byte[] keyHmac = null;
            byte[] ioBuffer = null;

            try
            {
                passBytes = SecurityUtils.ToByteArray(password);
                hwId = SecurityUtils.GetHardwareFingerprint();
                combinedKeyMaterial = new byte[passBytes.Length + hwId.Length];
                Buffer.BlockCopy(passBytes, 0, combinedKeyMaterial, 0, passBytes.Length);
                Buffer.BlockCopy(hwId, 0, combinedKeyMaterial, passBytes.Length, hwId.Length);

                ioBuffer = new byte[BufferSize];

                using (var fsIn = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.None, BufferSize))
                {
                    if (fsIn.Length < SaltSize + IvSize + HmacSize)
                        throw new InvalidDataException("TRUNCATED SPECIMEN HEADER.");

                    byte[] salt = new byte[SaltSize];
                    byte[] iv = new byte[IvSize];
                    ReadExact(fsIn, salt, 0, salt.Length);
                    ReadExact(fsIn, iv, 0, iv.Length);

                    using (var derive = new Rfc2898DeriveBytes(combinedKeyMaterial, salt, Iterations, HashAlgorithmName.SHA256))
                    {
                        keyEnc = derive.GetBytes(KeySize);
                        keyHmac = derive.GetBytes(KeySize);
                    }

                    long dataLen = fsIn.Length - HmacSize;
                    byte[] storedHmac = new byte[HmacSize];
                    fsIn.Seek(-HmacSize, SeekOrigin.End);
                    ReadExact(fsIn, storedHmac, 0, HmacSize);

                    fsIn.Position = 0;
                    byte[] calculatedHmac;
                    using (var hmac = new HMACSHA256(keyHmac))
                    {
                        long remaining = dataLen;
                        while (remaining > 0)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            int toRead = (int)Math.Min(ioBuffer.Length, remaining);
                            int read = fsIn.Read(ioBuffer, 0, toRead);
                            if (read <= 0) throw new EndOfStreamException();
                            hmac.TransformBlock(ioBuffer, 0, read, null, 0);
                            remaining -= read;
                        }
                        hmac.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                        calculatedHmac = hmac.Hash;
                    }

                    if (!SafeEquals(storedHmac, calculatedHmac))
                        throw new CryptographicException("INTEGRITY FAILURE: SPECIMEN TAMPERING OR INVALID KEY.");

                    fsIn.Position = SaltSize + IvSize;
                    using (var aes = Aes.Create())
                    {
                        aes.KeySize = 256;
                        aes.Key = keyEnc;
                        aes.IV = iv;
                        aes.Mode = CipherMode.CBC;
                        aes.Padding = PaddingMode.PKCS7;

                        using (var fsOut = new FileStream(workingFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize))
                        using (var cs = new CryptoStream(fsOut, aes.CreateDecryptor(), CryptoStreamMode.Write))
                        {
                            long remainingCipher = fsIn.Length - HmacSize - SaltSize - IvSize;
                            while (remainingCipher > 0)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                int toRead = (int)Math.Min(ioBuffer.Length, remainingCipher);
                                int read = fsIn.Read(ioBuffer, 0, toRead);
                                if (read <= 0) throw new EndOfStreamException();
                                cs.Write(ioBuffer, 0, read);
                                remainingCipher -= read;
                            }
                            cs.FlushFinalBlock();
                            fsOut.Flush(true);
                            restoredPlaintextBytes = fsOut.Length;
                        }
                    }
                }

                CommitOutputFile(workingFile, restoredFile, sourceFile);
                return restoredPlaintextBytes;
            }
            catch
            {
                TryDeleteQuietly(workingFile);
                throw;
            }
            finally
            {
                ClearArray(passBytes);
                ClearArray(hwId);
                ClearArray(combinedKeyMaterial);
                ClearArray(keyEnc);
                ClearArray(keyHmac);
                ClearArray(ioBuffer);
            }
        }

        private static void CommitOutputFile(string stagedFile, string destinationFile, string sourceFile)
        {
            string backupFile = null;
            try
            {
                if (File.Exists(destinationFile))
                {
                    backupFile = $"{destinationFile}.{Guid.NewGuid():N}.bak";
                    File.Move(destinationFile, backupFile);
                }

                File.Move(stagedFile, destinationFile);
            }
            catch
            {
                if (backupFile != null && File.Exists(backupFile) && !File.Exists(destinationFile))
                {
                    try { File.Move(backupFile, destinationFile); } catch { }
                }
                throw;
            }

            // Destination is safely committed on disk; now securely remove source and any backup.
            SecurityUtils.SecureDelete(sourceFile);
            if (backupFile != null)
            {
                TryDeleteQuietly(backupFile);
            }
        }

        private static void ReadExact(Stream stream, byte[] buffer, int offset, int count)
        {
            int totalRead = 0;
            while (totalRead < count)
            {
                int read = stream.Read(buffer, offset + totalRead, count - totalRead);
                if (read <= 0)
                    throw new EndOfStreamException("Unexpected end of encrypted stream.");
                totalRead += read;
            }
        }

        private static byte[] GenerateRandomBytes(int length, byte[] seed)
        {
            byte[] buffer = new byte[length];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(buffer);
            }

            if (seed != null && seed.Length > 0)
            {
                for (int i = 0; i < length; i++)
                    buffer[i] ^= seed[i % seed.Length];
            }
            return buffer;
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static bool SafeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static void ClearArray(byte[] buffer)
        {
            if (buffer != null)
                Array.Clear(buffer, 0, buffer.Length);
        }

        private static void TryDeleteQuietly(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Best-effort cleanup of temp artifact.
            }
        }
    }
}