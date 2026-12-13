using SPIDERS_UMBRELLA_CORPORATION.Core;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SPIDERS_UMBRELLA_CORPORATION.UI
{
    public partial class Form1 : Form
    {
        private sealed class BioSpore
        {
            public float X;
            public float Y;
            public float VX;
            public float VY;
            public float Radius;
            public float Depth;
            public float Alpha;
            public float PulsePhase;
            public float BrownianPhase;
            public bool IsMutagen;
        }

        private sealed class CapillaryBranch
        {
            public PointF[] Points;
            public float Width;
            public float PhaseOffset;
        }

        private readonly RedQueenController _controller;
        private readonly List<BioSpore> _spores = new List<BioSpore>();
        private readonly List<CapillaryBranch> _capillaries = new List<CapillaryBranch>();
        private readonly Queue<Point> _cursorTrail = new Queue<Point>();
        private readonly ConcurrentQueue<string> _pendingLogs = new ConcurrentQueue<string>();
        private readonly PointF[] _hexOuterVertices = new PointF[6];
        private readonly PointF[] _hexInnerVertices = new PointF[6];
        private readonly Random _rnd = new Random();
        private readonly ToolTip _toolTip = new ToolTip();

        private readonly Pen _scanlinePen;
        private readonly Pen _chassisPen;
        private readonly Pen _hexOuterPen;
        private readonly Pen _hexInnerPen;
        private readonly Pen _capillaryPen;

        private System.Windows.Forms.Timer _masterTimer;
        private CancellationTokenSource _protocolCts;
        private string _selectedTargetDirectory;
        private float _hexOffset;
        private float _vascularPulse;
        private int _glitchFramesRemaining;
        private bool _dragging;
        private Point _dragStart;
        private bool _isExecuting;
        private bool _activeEncryptMode;

        // Lock-free cross-thread telemetry accumulators (drained at 60 FPS)
        private int _pendingSonarBlips;
        private int _pendingEkgSpikes;
        private volatile ProtocolProgressReport _latestProgress;

        public Form1()
        {
            InitializeComponent();

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            _scanlinePen = new Pen(Color.FromArgb(18, 0, 0, 0), 1f);
            _chassisPen = new Pen(Color.FromArgb(120, 195, 25, 42), 1.5f);
            _hexOuterPen = new Pen(Color.FromArgb(16, 225, 22, 42), 1f);
            _hexInnerPen = new Pen(Color.FromArgb(8, 225, 22, 42), 1f);
            _capillaryPen = new Pen(Color.FromArgb(24, 185, 16, 32), 1.4f);

            _controller = new RedQueenController(
                EnqueueLog,
                () => Interlocked.Increment(ref _pendingSonarBlips),
                () => Interlocked.Increment(ref _pendingEkgSpikes),
                report => _latestProgress = report);

            SetupVisualSystems();

            string hwBadge = SecurityUtils.GetHardwareBadgeId();
            lblTelemetry.Text = $"HW-NODE: {hwBadge} | AES-256-HMAC | ENTROPY: LIVE";
            EnqueueLog(SecurityUtils.BioText($"RED QUEEN KERNEL ONLINE // HW NODE [{hwBadge}] VERIFIED."), false);
            EnqueueLog(SecurityUtils.BioText("SELECT OR DROP TARGET DIRECTORY AND ENTER KEY (>= 8 CHARS) TO ARM."), false);
        }

        private void SetupVisualSystems()
        {
            int w = Math.Max(800, ClientSize.Width);
            int h = Math.Max(500, ClientSize.Height);

            for (int c = 0; c < 14; c++)
            {
                int segments = 10;
                PointF[] pts = new PointF[segments];
                float curX = (float)(_rnd.NextDouble() * w);
                float curY = (float)(42 + _rnd.NextDouble() * (h - 42));
                double angle = _rnd.NextDouble() * Math.PI * 2.0;

                for (int s = 0; s < segments; s++)
                {
                    pts[s] = new PointF(curX, curY);
                    angle += (_rnd.NextDouble() - 0.5) * 0.85;
                    float step = 28f + (float)_rnd.NextDouble() * 34f;
                    curX += (float)Math.Cos(angle) * step;
                    curY += (float)Math.Sin(angle) * step;
                }

                _capillaries.Add(new CapillaryBranch
                {
                    Points = pts,
                    Width = 0.9f + (float)_rnd.NextDouble() * 1.4f,
                    PhaseOffset = (float)(_rnd.NextDouble() * Math.PI * 2.0)
                });
            }

            for (int i = 0; i < 85; i++)
            {
                bool mutagen = (i % 3 == 0);
                float depth = 0.35f + (float)_rnd.NextDouble() * 0.65f;
                _spores.Add(new BioSpore
                {
                    X = (float)(_rnd.NextDouble() * w),
                    Y = (float)(42 + _rnd.NextDouble() * (h - 42)),
                    VX = (float)(_rnd.NextDouble() - 0.5) * 0.55f * depth,
                    VY = (float)(_rnd.NextDouble() - 0.5) * 0.55f * depth,
                    Radius = (mutagen ? 2.1f : 1.3f) * depth + (float)_rnd.NextDouble() * 1.2f,
                    Depth = depth,
                    Alpha = (35f + (float)_rnd.NextDouble() * 110f) * depth,
                    PulsePhase = (float)(_rnd.NextDouble() * Math.PI * 2.0),
                    BrownianPhase = (float)(_rnd.NextDouble() * Math.PI * 2.0),
                    IsMutagen = mutagen
                });
            }

            _masterTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _masterTimer.Tick += OnMasterFrameTick;
            _masterTimer.Start();
        }

        private void OnMasterFrameTick(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing) return;

            for (int i = 0; i < _spores.Count; i++)
            {
                var s = _spores[i];
                s.BrownianPhase += 0.09f;
                s.PulsePhase += 0.05f;
                s.X += s.VX + (float)Math.Cos(s.BrownianPhase) * 0.14f * s.Depth;
                s.Y += s.VY + (float)Math.Sin(s.BrownianPhase * 1.3f) * 0.14f * s.Depth;

                if (s.X < 0f) { s.X = 0f; s.VX = Math.Abs(s.VX); }
                else if (s.X > ClientSize.Width) { s.X = ClientSize.Width; s.VX = -Math.Abs(s.VX); }

                if (s.Y < 42f) { s.Y = 42f; s.VY = Math.Abs(s.VY); }
                else if (s.Y > ClientSize.Height) { s.Y = ClientSize.Height; s.VY = -Math.Abs(s.VY); }
            }

            Point mp = PointToClient(Cursor.Position);
            if (ClientRectangle.Contains(mp))
            {
                SecurityUtils.AddEntropy(mp.X, mp.Y);
                _cursorTrail.Enqueue(mp);
                while (_cursorTrail.Count > 18)
                    _cursorTrail.Dequeue();
            }
            else if (_cursorTrail.Count > 0)
            {
                _cursorTrail.Dequeue();
            }

            _hexOffset += 0.032f;
            _vascularPulse += 0.07f;

            int currentGlitch = Volatile.Read(ref _glitchFramesRemaining);
            if (currentGlitch == 0 && _rnd.Next(0, 460) == 0)
            {
                Interlocked.CompareExchange(ref _glitchFramesRemaining, 3, 0);
            }
            else if (currentGlitch > 0)
            {
                Interlocked.Decrement(ref _glitchFramesRemaining);
            }

            int blips = Interlocked.Exchange(ref _pendingSonarBlips, 0);
            if (blips > 0)
            {
                int cappedBlips = Math.Min(6, blips);
                for (int i = 0; i < cappedBlips; i++)
                    sonarRadar.AddBlip();
                dnaSpinner.BoostRotation();
            }

            int spikes = Interlocked.Exchange(ref _pendingEkgSpikes, 0);
            if (spikes > 0)
            {
                ekgMonitor.TriggerSpike();
            }

            ProtocolProgressReport report = Interlocked.Exchange(ref _latestProgress, null);
            if (report != null)
            {
                bioProgressBar.Maximum = Math.Max(1, report.TotalCount);
                bioProgressBar.Value = Math.Min(bioProgressBar.Maximum, report.ProcessedCount);
                bioProgressBar.StatusOverlay =
                    $"SPECIMENS {report.ProcessedCount}/{report.TotalCount} // {report.ThroughputMbps:F1} MB/s";
                lblTelemetry.Text =
                    $"HW-NODE: {SecurityUtils.GetHardwareBadgeId()} | PROCESSED: {report.ProcessedCount}/{report.TotalCount} | FAULTS: {report.ErrorCount}";
            }

            FlushPendingLogs();
            Invalidate();
        }

        private void FlushPendingLogs()
        {
            if (_pendingLogs.IsEmpty) return;

            consoleList.BeginUpdate();
            try
            {
                int drained = 0;
                while (drained < 45 && _pendingLogs.TryDequeue(out string entry))
                {
                    consoleList.Items.Add(entry);
                    drained++;
                }

                while (consoleList.Items.Count > 500)
                {
                    consoleList.Items.RemoveAt(0);
                }

                if (consoleList.Items.Count > 0)
                    consoleList.TopIndex = consoleList.Items.Count - 1;
            }
            finally
            {
                consoleList.EndUpdate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawVascularNetwork(g);
            DrawBioHexLattice(g, ClientRectangle);

            for (int i = 0; i < _spores.Count; i++)
            {
                var s = _spores[i];
                float pulse = (float)(0.72 + 0.28 * Math.Sin(s.PulsePhase));
                int alpha = Math.Max(15, Math.Min(225, (int)(s.Alpha * pulse)));

                Color coreColor = s.IsMutagen
                    ? Color.FromArgb(alpha, 230, 26, 48)
                    : Color.FromArgb(alpha, 115, 138, 150);

                float haloR = s.Radius * 2.1f;
                using (var haloBrush = new SolidBrush(Color.FromArgb(alpha / 4, coreColor)))
                {
                    g.FillEllipse(haloBrush, s.X - haloR, s.Y - haloR, haloR * 2f, haloR * 2f);
                }

                using (var coreBrush = new SolidBrush(coreColor))
                {
                    g.FillEllipse(coreBrush, s.X - s.Radius, s.Y - s.Radius, s.Radius * 2f, s.Radius * 2f);
                }
            }

            if (_cursorTrail.Count > 2)
            {
                Point[] trail = _cursorTrail.ToArray();
                for (int i = 1; i < trail.Length; i++)
                {
                    int alpha = (int)(135f * i / trail.Length);
                    using (var pen = new Pen(Color.FromArgb(alpha, 245, 32, 54), 1.6f))
                    {
                        g.DrawLine(pen, trail[i - 1], trail[i]);
                    }
                }
            }

            if (Volatile.Read(ref _glitchFramesRemaining) > 0)
            {
                int bandY = _rnd.Next(48, Math.Max(60, Height - 40));
                int bandH = _rnd.Next(6, 22);
                using (var redTear = new SolidBrush(Color.FromArgb(32, 255, 20, 45)))
                using (var cyanTear = new SolidBrush(Color.FromArgb(26, 20, 235, 255)))
                {
                    g.FillRectangle(redTear, 0, bandY, Width, bandH);
                    g.FillRectangle(cyanTear, 4, bandY + 2, Width - 8, Math.Max(2, bandH / 2));
                }
            }

            using (var path = new GraphicsPath())
            {
                path.AddRectangle(ClientRectangle);
                using (var pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = Color.Transparent;
                    pgb.SurroundColors = new[] { Color.FromArgb(190, 0, 0, 0) };
                    g.FillRectangle(pgb, ClientRectangle);
                }
            }

            for (int y = 42; y < Height; y += 3)
                g.DrawLine(_scanlinePen, 0, y, Width, y);

            g.DrawRectangle(_chassisPen, 0, 0, Width - 1, Height - 1);
        }

        private void DrawVascularNetwork(Graphics g)
        {
            for (int i = 0; i < _capillaries.Count; i++)
            {
                var branch = _capillaries[i];
                float systolic = (float)(0.5 + 0.5 * Math.Sin(_vascularPulse + branch.PhaseOffset));
                int alpha = (int)(14 + systolic * 22);
                _capillaryPen.Color = Color.FromArgb(alpha, 205, 18, 36);
                _capillaryPen.Width = branch.Width * (0.9f + systolic * 0.25f);
                g.DrawCurve(_capillaryPen, branch.Points, 0.45f);
            }
        }

        private void DrawBioHexLattice(Graphics g, Rectangle bounds)
        {
            const float outerRadius = 38f;
            const float innerRadius = 31f;
            float w = (float)(Math.Sqrt(3.0) * outerRadius);
            float h = 2f * outerRadius;
            float rowStep = h * 0.75f;

            int rowIndex = 0;
            for (float y = 20f; y < bounds.Height + h; y += rowStep, rowIndex++)
            {
                float rowOffset = (rowIndex % 2 == 0) ? 0f : w * 0.5f;
                for (float x = -w; x < bounds.Width + w; x += w)
                {
                    float cx = x + rowOffset;
                    float wave = (float)Math.Sin(_hexOffset + (cx * 0.008f) + (y * 0.006f));
                    int alpha = (int)(11 + (wave + 1f) * 9f);

                    _hexOuterPen.Color = Color.FromArgb(alpha, 225, 25, 45);
                    _hexInnerPen.Color = Color.FromArgb(Math.Max(4, alpha / 2), 225, 25, 45);

                    for (int i = 0; i < 6; i++)
                    {
                        double rad = Math.PI / 180.0 * (60 * i + 30);
                        float cos = (float)Math.Cos(rad);
                        float sin = (float)Math.Sin(rad);
                        _hexOuterVertices[i] = new PointF(cx + outerRadius * cos, y + outerRadius * sin);
                        _hexInnerVertices[i] = new PointF(cx + innerRadius * cos, y + innerRadius * sin);
                    }

                    g.DrawPolygon(_hexOuterPen, _hexOuterVertices);
                    if (wave > 0.35f)
                    {
                        g.DrawPolygon(_hexInnerPen, _hexInnerVertices);
                    }
                }
            }
        }

        private void EnqueueLog(string msg, bool isError)
        {
            if (isError)
            {
                Interlocked.Exchange(ref _glitchFramesRemaining, 5);
            }
            _pendingLogs.Enqueue($"> {DateTime.Now:HH:mm:ss.ff} :: {msg}");
        }

        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void BtnBrowseSector_Click(object sender, EventArgs e)
        {
            if (_isExecuting) return;

            string initialDir = !string.IsNullOrEmpty(_selectedTargetDirectory) && Directory.Exists(_selectedTargetDirectory)
                ? _selectedTargetDirectory
                : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            string chosen = FolderExplorerDialog.ShowDialog(
                this.Handle,
                "UMBRELLA CORP // SELECT CONTAINMENT SECTOR DIRECTORY",
                initialDir);

            if (!string.IsNullOrWhiteSpace(chosen))
            {
                SetTargetDirectory(chosen);
            }
        }

        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            if (!_isExecuting && e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            if (_isExecuting || e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            if (!(e.Data.GetData(DataFormats.FileDrop) is string[] dropped) || dropped.Length == 0)
                return;

            string path = dropped[0];
            string directory = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                SetTargetDirectory(directory);
            }
        }

        private void SetTargetDirectory(string candidatePath)
        {
            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(candidatePath.Trim())
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch (Exception ex)
            {
                EnqueueLog(SecurityUtils.BioText($"INVALID SECTOR PATH: {ex.Message}"), true);
                return;
            }

            if (!Directory.Exists(fullPath))
            {
                EnqueueLog(SecurityUtils.BioText($"SECTOR NOT FOUND: {fullPath}"), true);
                return;
            }

            if (IsRestrictedSystemPath(fullPath))
            {
                EnqueueLog(SecurityUtils.BioText($"ACCESS DENIED // PROTECTED OS ROOT BLOCKED: {fullPath}"), true);
                return;
            }

            _selectedTargetDirectory = fullPath;
            txtTargetSector.Text = $"SECTOR // {fullPath}";
            txtTargetSector.ForeColor = Color.FromArgb(115, 240, 165);
            _toolTip.SetToolTip(txtTargetSector, fullPath);
            UpdateActuatorState();

            if (txtPassphrase.PassphraseLength < 8)
            {
                EnqueueLog(SecurityUtils.BioText($"TARGET SECTOR LOCKED: {fullPath} — ENTER KEY (MIN 8 CHARS) TO ARM."), false);
                txtPassphrase.Focus();
            }
            else
            {
                EnqueueLog(SecurityUtils.BioText($"TARGET SECTOR LOCKED & ACTUATORS ARMED: {fullPath}"), false);
            }
        }

        private static bool IsRestrictedSystemPath(string fullPath)
        {
            string root = Path.GetPathRoot(fullPath)?
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase))
                return true;

            Environment.SpecialFolder[] protectedFolders =
            {
                Environment.SpecialFolder.Windows,
                Environment.SpecialFolder.System,
                Environment.SpecialFolder.SystemX86,
                Environment.SpecialFolder.ProgramFiles,
                Environment.SpecialFolder.ProgramFilesX86,
                Environment.SpecialFolder.CommonProgramFiles,
                Environment.SpecialFolder.CommonProgramFilesX86
            };

            foreach (Environment.SpecialFolder folder in protectedFolders)
            {
                string sysPath = Environment.GetFolderPath(folder);
                if (string.IsNullOrWhiteSpace(sysPath)) continue;
                string normalizedSys = Path.GetFullPath(sysPath)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                if (string.Equals(fullPath, normalizedSys, StringComparison.OrdinalIgnoreCase) ||
                    fullPath.StartsWith(normalizedSys + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void TxtPassphrase_PassphraseChanged(object sender, EventArgs e)
        {
            UpdateActuatorState();
        }

        private void UpdateActuatorState()
        {
            if (IsDisposed || Disposing)
                return;

            if (_isExecuting)
            {
                btnBrowseSector.Enabled = false;
                btnEncrypt.Enabled = _activeEncryptMode;
                btnDecrypt.Enabled = !_activeEncryptMode;
                btnEncrypt.Text = _activeEncryptMode ? "EMERGENCY ABORT [HALT]" : "DEPLOY T-VIRUS [LOCKED]";
                btnDecrypt.Text = !_activeEncryptMode ? "EMERGENCY ABORT [HALT]" : "INJECT ANTI-VIRUS [LOCKED]";
                return;
            }

            btnBrowseSector.Enabled = true;
            bool hasTarget = !string.IsNullOrWhiteSpace(_selectedTargetDirectory) && Directory.Exists(_selectedTargetDirectory);
            int keyLen = txtPassphrase.PassphraseLength;
            bool hasKey = keyLen >= 8;
            bool armed = hasTarget && hasKey;

            btnEncrypt.Enabled = armed;
            btnDecrypt.Enabled = armed;

            if (!hasTarget)
            {
                btnEncrypt.Text = "SELECT TARGET DIRECTORY [LOCKED]";
                btnDecrypt.Text = "INJECT ANTI-VIRUS [AWAITING FOLDER]";
            }
            else if (!hasKey)
            {
                btnEncrypt.Text = $"ENTER KEY ({keyLen}/8 CHARS) TO ARM";
                btnDecrypt.Text = "INJECT ANTI-VIRUS [AWAITING KEY]";
            }
            else
            {
                btnEncrypt.Text = "DEPLOY T-VIRUS [LOCK]";
                btnDecrypt.Text = "INJECT ANTI-VIRUS [RESTORE]";
            }
        }

        private void CancelActiveProtocol()
        {
            CancellationTokenSource cts = Volatile.Read(ref _protocolCts);
            if (cts == null)
                return;

            try
            {
                if (!cts.IsCancellationRequested)
                    cts.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // Already disposed during shutdown.
            }
        }

        private async void BtnEncrypt_Click(object sender, EventArgs e)
        {
            if (_isExecuting && _activeEncryptMode)
            {
                CancelActiveProtocol();
                return;
            }

            Color crimson = Color.FromArgb(235, 25, 45);
            dnaSpinner.HelixColor = crimson;
            dnaSpinner.SecondaryStrandColor = Color.FromArgb(145, 20, 38);
            bioProgressBar.LiquidColor = crimson;
            await RunProtocolAsync(true);
        }

        private async void BtnDecrypt_Click(object sender, EventArgs e)
        {
            if (_isExecuting && !_activeEncryptMode)
            {
                CancelActiveProtocol();
                return;
            }

            Color bioCyan = Color.FromArgb(30, 215, 245);
            dnaSpinner.HelixColor = bioCyan;
            dnaSpinner.SecondaryStrandColor = Color.FromArgb(15, 110, 145);
            bioProgressBar.LiquidColor = bioCyan;
            await RunProtocolAsync(false);
        }

        private async Task RunProtocolAsync(bool encrypt)
        {
            if (_isExecuting || txtPassphrase.PassphraseLength < 8 || string.IsNullOrWhiteSpace(_selectedTargetDirectory))
                return;

            string targetSnapshot = _selectedTargetDirectory;
            _isExecuting = true;
            _activeEncryptMode = encrypt;
            UpdateActuatorState();
            bioProgressBar.Value = 0;
            bioProgressBar.StatusOverlay = encrypt ? "INJECTING T-VIRUS..." : "SYNTHESIZING ANTI-VIRUS...";

            var cts = new CancellationTokenSource();
            CancellationTokenSource previous = Interlocked.Exchange(ref _protocolCts, cts);
            previous?.Dispose();
            CancellationToken token = cts.Token;

            try
            {
                using (SecureString passCopy = txtPassphrase.CreateReadOnlyCopy())
                {
                    passCopy.MakeReadOnly();
                    await _controller.ExecuteProtocolAsync(
                        passCopy,
                        encrypt,
                        new[] { targetSnapshot },
                        token);
                }
            }
            finally
            {
                CancellationTokenSource current = Interlocked.Exchange(ref _protocolCts, null);
                current?.Dispose();
                _isExecuting = false;
                UpdateActuatorState();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            CancelActiveProtocol();
            base.OnFormClosing(e);
        }

        private void Header_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragStart = e.Location;
            }
        }

        private void Header_MouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        private void Header_MouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                Point p = PointToScreen(e.Location);
                Location = new Point(p.X - _dragStart.X, p.Y - _dragStart.Y);
            }
        }

        /// <summary>
        /// Opens the native Windows Explorer folder picker via COM IFileOpenDialog (FOS_PICKFOLDERS),
        /// falling back to WinForms FolderBrowserDialog if COM instantiation is unavailable.
        /// </summary>
        private static class FolderExplorerDialog
        {
            private const uint FosPickFolders = 0x00000020;
            private const uint FosForceFileSystem = 0x00000040;
            private const uint SigdnFileSysPath = 0x80058000;
            private const int ErrorCancelled = unchecked((int)0x800704C7);

            public static string ShowDialog(IntPtr ownerHandle, string title, string initialDirectory)
            {
                try
                {
                    Type dialogType = Type.GetTypeFromCLSID(new Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7"));
                    if (dialogType != null)
                    {
                        var dialog = (IFileOpenDialog)Activator.CreateInstance(dialogType);
                        try
                        {
                            dialog.GetOptions(out uint options);
                            dialog.SetOptions(options | FosPickFolders | FosForceFileSystem);
                            dialog.SetTitle(title);

                            if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
                            {
                                Guid shellItemGuid = typeof(IShellItem).GUID;
                                if (NativeMethods.SHCreateItemFromParsingName(initialDirectory, IntPtr.Zero, ref shellItemGuid, out IShellItem folderItem) == 0 &&
                                    folderItem != null)
                                {
                                    dialog.SetFolder(folderItem);
                                    Marshal.ReleaseComObject(folderItem);
                                }
                            }

                            int hr = dialog.Show(ownerHandle);
                            if (hr == ErrorCancelled)
                                return null;
                            Marshal.ThrowExceptionForHR(hr);

                            dialog.GetResult(out IShellItem resultItem);
                            if (resultItem != null)
                            {
                                try
                                {
                                    resultItem.GetDisplayName(SigdnFileSysPath, out string selectedPath);
                                    return selectedPath;
                                }
                                finally
                                {
                                    Marshal.ReleaseComObject(resultItem);
                                }
                            }
                            return null;
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(dialog);
                        }
                    }
                }
                catch
                {
                    // Fall back to standard WinForms FolderBrowserDialog below.
                }

                using (var fallback = new FolderBrowserDialog())
                {
                    fallback.Description = title;
                    fallback.ShowNewFolderButton = false;
                    if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
                    {
                        fallback.SelectedPath = initialDirectory;
                    }

                    return fallback.ShowDialog() == DialogResult.OK ? fallback.SelectedPath : null;
                }
            }

            private static class NativeMethods
            {
                [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
                internal static extern int SHCreateItemFromParsingName(
                    [In, MarshalAs(UnmanagedType.LPWStr)] string pszPath,
                    IntPtr pbc,
                    [In] ref Guid riid,
                    [MarshalAs(UnmanagedType.Interface)] out IShellItem ppv);
            }

            [ComImport]
            [Guid("42f85136-db7e-439c-85f1-e4075d135fc8")]
            [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface IFileOpenDialog
            {
                [PreserveSig] int Show([In] IntPtr hwndOwner);
                void SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);
                void SetFileTypeIndex(uint iFileType);
                void GetFileTypeIndex(out uint piFileType);
                void Advise(IntPtr pfde, out uint pdwCookie);
                void Unadvise(uint dwCookie);
                void SetOptions([In] uint fos);
                void GetOptions(out uint pfos);
                void SetDefaultFolder([In, MarshalAs(UnmanagedType.Interface)] IShellItem psi);
                void SetFolder([In, MarshalAs(UnmanagedType.Interface)] IShellItem psi);
                void GetFolder([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
                void GetCurrentSelection([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
                void SetFileName([In, MarshalAs(UnmanagedType.LPWStr)] string pszName);
                void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
                void SetTitle([In, MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
                void SetOkButtonLabel([In, MarshalAs(UnmanagedType.LPWStr)] string pszText);
                void SetFileNameLabel([In, MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
                void GetResult([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
                void AddPlace([In, MarshalAs(UnmanagedType.Interface)] IShellItem psi, int fdap);
                void SetDefaultExtension([In, MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
                void Close([MarshalAs(UnmanagedType.Error)] int hr);
                void SetClientGuid([In] ref Guid guid);
                void ClearClientData();
                void SetFilter(IntPtr pFilter);
            }

            [ComImport]
            [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
            [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface IShellItem
            {
                void BindToHandler(IntPtr pbc, [In] ref Guid bhid, [In] ref Guid riid, out IntPtr ppv);
                void GetParent([MarshalAs(UnmanagedType.Interface)] out IShellItem ppsi);
                void GetDisplayName([In] uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
                void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
                void Compare([In, MarshalAs(UnmanagedType.Interface)] IShellItem psi, uint hint, out int piOrder);
            }
        }
    }
}