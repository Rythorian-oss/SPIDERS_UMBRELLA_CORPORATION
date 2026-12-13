using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace SPIDERS_UMBRELLA_CORPORATION.Core
{
    public sealed class ProtocolProgressReport
    {
        public int ProcessedCount { get; set; }
        public int TotalCount { get; set; }
        public int ErrorCount { get; set; }
        public long TotalBytesProcessed { get; set; }
        public double ThroughputMbps { get; set; }
    }

    public sealed class RedQueenController
    {
        private readonly UmbrellaCrypto _crypto;
        private readonly HiveScanner _scanner;
        private readonly Action<string, bool> _logger;
        private readonly Action _onSubjectProcessed;
        private readonly Action _onCpuActivity;
        private readonly Action<ProtocolProgressReport> _onProgress;

        public RedQueenController(
            Action<string, bool> logger,
            Action onSubjectProcessed,
            Action onCpuActivity,
            Action<ProtocolProgressReport> onProgress = null)
        {
            _crypto = new UmbrellaCrypto();
            _scanner = new HiveScanner();
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _onSubjectProcessed = onSubjectProcessed;
            _onCpuActivity = onCpuActivity;
            _onProgress = onProgress;
        }

        public async Task ExecuteProtocolAsync(
            SecureString password,
            bool encryptMode,
            IEnumerable<string> targetRoots,
            CancellationToken cancellationToken = default)
        {
            if (password == null || password.Length == 0)
            {
                _logger(SecurityUtils.BioText("CONTAINMENT ABORTED: AUTHORIZATION KEY REQUIRED."), true);
                return;
            }

            string[] searchRoots = (targetRoots ?? Enumerable.Empty<string>())
                .Where(p => !string.IsNullOrWhiteSpace(p) && Directory.Exists(p))
                .Select(p => Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (searchRoots.Length == 0)
            {
                _logger(SecurityUtils.BioText("CONTAINMENT ABORTED: NO VALID TARGET SECTOR DIRECTORY SELECTED."), true);
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            int processedCount = 0;
            int errorCount = 0;
            long totalBytes = 0L;

            try
            {
                _logger(SecurityUtils.BioText(encryptMode
                    ? $"INITIALIZING HIVE SCAN [T-VIRUS] :: {searchRoots[0]}"
                    : $"INITIALIZING HIVE SCAN [ANTI-VIRUS] :: {searchRoots[0]}"), false);

                List<string> targets = await Task.Run(() =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return _scanner.Scan(searchRoots)
                        .Where(file => encryptMode
                            ? !file.EndsWith(UmbrellaCrypto.Extension, StringComparison.OrdinalIgnoreCase)
                            : file.EndsWith(UmbrellaCrypto.Extension, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }, cancellationToken).ConfigureAwait(false);

                int totalTargets = targets.Count;
                _logger(SecurityUtils.BioText($"SPECIMENS ISOLATED IN SECTOR: {totalTargets}"), false);
                PublishProgress(0, totalTargets, 0, 0L, stopwatch);

                if (totalTargets == 0)
                {
                    _logger(SecurityUtils.BioText("SECTOR STERILE // NO ELIGIBLE SPECIMENS FOUND."), false);
                    return;
                }

                await Task.Run(() =>
                {
                    var options = new ParallelOptions
                    {
                        MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount),
                        CancellationToken = cancellationToken
                    };

                    Parallel.ForEach(targets, options, file =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            _onCpuActivity?.Invoke();
                            long bytes = encryptMode
                                ? _crypto.EncryptFile(file, password, cancellationToken)
                                : _crypto.DecryptFile(file, password, cancellationToken);

                            int current = Interlocked.Increment(ref processedCount);
                            long bytesSoFar = Interlocked.Add(ref totalBytes, bytes);

                            _onSubjectProcessed?.Invoke();
                            PublishProgress(current, totalTargets, Volatile.Read(ref errorCount), bytesSoFar, stopwatch);
                            _logger(SecurityUtils.BioText(
                                $"{(encryptMode ? "INFECTED" : "PURIFIED")}: {Path.GetFileName(file)}"), false);
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            int errs = Interlocked.Increment(ref errorCount);
                            PublishProgress(Volatile.Read(ref processedCount), totalTargets, errs, Volatile.Read(ref totalBytes), stopwatch);
                            _logger(SecurityUtils.BioText($"CONTAINMENT FAULT [{Path.GetFileName(file)}]: {ex.Message}"), true);
                        }
                    });
                }, cancellationToken).ConfigureAwait(false);

                stopwatch.Stop();
                double mb = totalBytes / (1024.0 * 1024.0);
                _logger(SecurityUtils.BioText(
                    $"PROTOCOL COMPLETE :: {processedCount}/{totalTargets} SPECIMENS ({mb:F2} MB) IN {stopwatch.Elapsed.TotalSeconds:F2}s."), false);
            }
            catch (OperationCanceledException)
            {
                _logger(SecurityUtils.BioText("EMERGENCY CONTAINMENT OVERRIDE: PROTOCOL ABORTED BY OPERATOR."), true);
            }
            catch (Exception ex)
            {
                _logger(SecurityUtils.BioText($"CRITICAL RED QUEEN FAILURE: {ex.Message}"), true);
            }
        }

        private void PublishProgress(int processed, int total, int errors, long bytes, Stopwatch sw)
        {
            if (_onProgress == null) return;
            double elapsedSec = Math.Max(0.05, sw.Elapsed.TotalSeconds);
            double mbps = (bytes / (1024.0 * 1024.0)) / elapsedSec;

            _onProgress(new ProtocolProgressReport
            {
                ProcessedCount = processed,
                TotalCount = total,
                ErrorCount = errors,
                TotalBytesProcessed = bytes,
                ThroughputMbps = mbps
            });
        }
    }
}