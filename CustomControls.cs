using SPIDERS_UMBRELLA_CORPORATION.Core;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Security;
using System.Windows.Forms;

namespace SPIDERS_UMBRELLA_CORPORATION.UI.Controls
{
    // 1. Tactical Bio-Containment Actuator Button
    public sealed class UmbrellaButton : Button
    {
        private readonly Timer _pulseTimer;
        private readonly Font _ownedFont;
        private float _pulsePhase;
        private float _hoverCharge;
        private float _scanSweep;
        private bool _isHovered;
        private bool _isPressed;

        public Color AccentColor { get; set; } = Color.FromArgb(225, 25, 45);

        public UmbrellaButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            ForeColor = Color.White;
            BackColor = Color.FromArgb(145, 12, 22);
            _ownedFont = new Font("Consolas", 11f, FontStyle.Bold);
            Font = _ownedFont;
            Cursor = Cursors.Hand;

            _pulseTimer = new Timer { Interval = 16 };
            _pulseTimer.Tick += OnPulseTick;
            UpdateTimerState();
        }

        private void OnPulseTick(object sender, EventArgs e)
        {
            _pulsePhase += 0.085f;
            float targetHover = _isHovered ? 1f : 0f;
            _hoverCharge += (targetHover - _hoverCharge) * 0.22f;
            if (_isHovered || _hoverCharge > 0.02f)
            {
                _scanSweep = (_scanSweep + 0.035f) % 1.4f;
            }
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                _isHovered = false;
                _isPressed = false;
                _hoverCharge = 0f;
                _scanSweep = 0f;
            }
            UpdateTimerState();
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateTimerState();
        }

        private void UpdateTimerState()
        {
            if (_pulseTimer == null) return;
            bool shouldRun = Enabled && Visible && !DesignMode;
            if (shouldRun && !_pulseTimer.Enabled)
                _pulseTimer.Start();
            else if (!shouldRun && _pulseTimer.Enabled)
                _pulseTimer.Stop();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!Enabled) return;
            _isHovered = true;
            _scanSweep = 0f;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            if (Enabled && mevent.Button == MouseButtons.Left)
                _isPressed = true;
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            _isPressed = false;
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(7, 8, 11));

            const int chamfer = 11;
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            if (r.Width <= chamfer * 2 || r.Height <= chamfer * 2) return;

            using (GraphicsPath path = CreateChamferedPath(r, chamfer))
            {
                float breath = (float)(0.5 + 0.5 * Math.Sin(_pulsePhase));
                int baseAlpha = Enabled
                    ? (int)(135 + breath * 60 + _hoverCharge * 60)
                    : 36;
                baseAlpha = Math.Max(30, Math.Min(255, baseAlpha));

                Color fillTop = Color.FromArgb(baseAlpha, BackColor);
                Color fillBottom = Color.FromArgb(Math.Max(22, baseAlpha / 2), 8, 10, 14);

                using (var bgBrush = new LinearGradientBrush(r, fillTop, fillBottom, LinearGradientMode.Vertical))
                {
                    g.FillPath(bgBrush, path);
                }

                g.SetClip(path);

                // Upper glass specular bevel
                Rectangle specRect = new Rectangle(r.X, r.Y, r.Width, r.Height / 3);
                using (var specBrush = new LinearGradientBrush(
                    specRect,
                    Color.FromArgb(Enabled ? 48 : 10, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255),
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(specBrush, specRect);
                }

                // Hover plasma energy sweep
                if (Enabled && _hoverCharge > 0.05f)
                {
                    float sweepX = r.X + (_scanSweep - 0.2f) * r.Width;
                    using (var sweepPen = new Pen(Color.FromArgb((int)(_hoverCharge * 110), 255, 255, 255), 14f))
                    {
                        g.DrawLine(sweepPen, sweepX, r.Top, sweepX - 18f, r.Bottom);
                    }
                }

                // Bio-hazard diagonal caution chevron strip
                int stripeHeight = 6;
                Rectangle stripeBar = new Rectangle(r.X, r.Bottom - stripeHeight, r.Width, stripeHeight);
                using (var stripePen = new Pen(Color.FromArgb(Enabled ? 130 : 25, AccentColor), 2.2f))
                {
                    for (int x = r.X - 12; x < r.Right + 12; x += 10)
                    {
                        g.DrawLine(stripePen, x, stripeBar.Bottom, x + 6, stripeBar.Top);
                    }
                }

                g.ResetClip();

                int borderAlpha = Enabled ? (int)(175 + breath * 45 + _hoverCharge * 35) : 50;
                borderAlpha = Math.Max(40, Math.Min(255, borderAlpha));
                using (var borderPen = new Pen(Color.FromArgb(borderAlpha, AccentColor), _isHovered ? 2.2f : 1.6f))
                {
                    g.DrawPath(borderPen, path);
                }
            }

            Rectangle textRect = _isPressed
                ? new Rectangle(1, 2, Width, Height)
                : ClientRectangle;

            Color textColor = Enabled ? ForeColor : Color.FromArgb(105, 115, 122);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static GraphicsPath CreateChamferedPath(Rectangle r, int c)
        {
            var path = new GraphicsPath();
            path.AddLine(r.Left + c, r.Top, r.Right - c, r.Top);
            path.AddLine(r.Right, r.Top + c, r.Right, r.Bottom - c);
            path.AddLine(r.Right - c, r.Bottom, r.Left + c, r.Bottom);
            path.AddLine(r.Left, r.Bottom - c, r.Left, r.Top + c);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _pulseTimer?.Stop();
                _pulseTimer?.Dispose();
                _ownedFont?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // 2. Z-Sorted 3D Specular DNA Double-Helix Visualizer with Nucleotide Rungs
    public sealed class DnaHelixSpinner : Control
    {
        private struct HelixRenderNode
        {
            public float X;
            public float Y;
            public float Z; // -1.0 (far) .. +1.0 (near)
            public Color BaseColor;
        }

        private readonly Timer _animTimer;
        private readonly Font _ownedFont;
        private readonly List<HelixRenderNode> _nodeSortBuffer = new List<HelixRenderNode>(128);
        private readonly Pen _rungLeftPen;
        private readonly Pen _rungRightPen;
        private readonly SolidBrush _bondBrush;
        private readonly SolidBrush _nodeBrush;
        private float _phase;
        private float _velocity = 0.075f;
        private float _excitation;

        public Color HelixColor { get; set; } = Color.FromArgb(235, 25, 45);
        public Color SecondaryStrandColor { get; set; } = Color.FromArgb(145, 20, 38);

        public DnaHelixSpinner()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(6, 8, 11);
            _ownedFont = new Font("Consolas", 7.4f, FontStyle.Bold);
            Font = _ownedFont;

            _rungLeftPen = new Pen(Color.FromArgb(100, 170, 195, 210), 1.3f);
            _rungRightPen = new Pen(HelixColor, 1.3f);
            _bondBrush = new SolidBrush(Color.FromArgb(120, 230, 240, 250));
            _nodeBrush = new SolidBrush(HelixColor);

            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += (s, e) =>
            {
                _phase += _velocity;
                _velocity += (0.075f - _velocity) * 0.07f;
                _excitation *= 0.92f;
                Invalidate();
            };
            if (!DesignMode)
                _animTimer.Start();
        }

        public void BoostRotation()
        {
            _velocity = Math.Min(0.36f, _velocity + 0.065f);
            _excitation = Math.Min(1f, _excitation + 0.35f);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (_animTimer == null) return;
            if (Visible && !DesignMode && !_animTimer.Enabled)
                _animTimer.Start();
            else if (!Visible && _animTimer.Enabled)
                _animTimer.Stop();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            using (var framePen = new Pen(Color.FromArgb(70, HelixColor), 1f))
            {
                g.DrawRectangle(framePen, 0, 0, Width - 1, Height - 1);
            }

            float centerX = Width / 2f;
            using (var axisPen = new Pen(Color.FromArgb(35, HelixColor), 1f) { DashStyle = DashStyle.Dot })
            {
                g.DrawLine(axisPen, centerX, 22, centerX, Height - 22);
            }

            float amp = Math.Max(14f, (Width / 2f) - 18f);
            const float freq = 0.048f;
            const int stepY = 11;

            _nodeSortBuffer.Clear();

            for (int y = 26; y < Height - 24; y += stepY)
            {
                float angle = y * freq + _phase;
                float sin1 = (float)Math.Sin(angle);
                float cos1 = (float)Math.Cos(angle);

                float x1 = centerX + sin1 * amp;
                float x2 = centerX - sin1 * amp;

                int rungAlpha = (int)(38 + Math.Abs(cos1) * 75 + _excitation * 45);
                rungAlpha = Math.Min(230, rungAlpha);

                _rungLeftPen.Color = Color.FromArgb(rungAlpha, 170, 195, 210);
                _rungRightPen.Color = Color.FromArgb(rungAlpha, HelixColor);
                _bondBrush.Color = Color.FromArgb(rungAlpha, 230, 240, 250);

                g.DrawLine(_rungLeftPen, x1, y, centerX, y);
                g.DrawLine(_rungRightPen, centerX, y, x2, y);
                g.FillEllipse(_bondBrush, centerX - 1.5f, y - 1.5f, 3f, 3f);

                _nodeSortBuffer.Add(new HelixRenderNode { X = x1, Y = y, Z = cos1, BaseColor = HelixColor });
                _nodeSortBuffer.Add(new HelixRenderNode { X = x2, Y = y, Z = -cos1, BaseColor = SecondaryStrandColor });
            }

            _nodeSortBuffer.Sort((a, b) => a.Z.CompareTo(b.Z));

            for (int i = 0; i < _nodeSortBuffer.Count; i++)
            {
                DrawNucleotideNode(g, _nodeSortBuffer[i], _excitation);
            }

            TextRenderer.DrawText(
                g,
                "SEQ // T-HELIX",
                Font,
                new Rectangle(0, 4, Width, 16),
                Color.FromArgb(190, HelixColor),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            TextRenderer.DrawText(
                g,
                _excitation > 0.25f ? "MUTATING..." : "STRAIN-09",
                Font,
                new Rectangle(0, Height - 18, Width, 16),
                Color.FromArgb(145, 185, 195),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void DrawNucleotideNode(Graphics g, HelixRenderNode node, float excitation)
        {
            float normalizedDepth = (node.Z + 1f) * 0.5f;
            int alpha = Math.Min(255, (int)(75 + normalizedDepth * 175));
            float diameter = 4.2f + normalizedDepth * 5.4f + excitation * 1.1f;

            float haloDiameter = diameter * 2.0f;
            _nodeBrush.Color = Color.FromArgb(alpha / 4, node.BaseColor);
            g.FillEllipse(_nodeBrush, node.X - haloDiameter / 2f, node.Y - haloDiameter / 2f, haloDiameter, haloDiameter);

            _nodeBrush.Color = Color.FromArgb(alpha, node.BaseColor);
            g.FillEllipse(_nodeBrush, node.X - diameter / 2f, node.Y - diameter / 2f, diameter, diameter);

            if (normalizedDepth > 0.50f)
            {
                float specSize = diameter * 0.36f;
                _nodeBrush.Color = Color.FromArgb((int)(normalizedDepth * 210), 255, 255, 255);
                g.FillEllipse(
                    _nodeBrush,
                    node.X - diameter * 0.24f,
                    node.Y - diameter * 0.24f,
                    specSize,
                    specSize);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer?.Stop();
                _animTimer?.Dispose();
                _rungLeftPen?.Dispose();
                _rungRightPen?.Dispose();
                _bondBrush?.Dispose();
                _nodeBrush?.Dispose();
                _ownedFont?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // 3. Acoustic Bio-Sonar Radar with Phosphor Persistence & Doppler Rings
    public sealed class SonarRadar : Control
    {
        private sealed class RadarBlip
        {
            public float X;
            public float Y;
            public float VX;
            public float VY;
            public float Life;
        }

        private readonly Timer _sweepTimer;
        private readonly Font _ownedFont;
        private readonly List<RadarBlip> _blips = new List<RadarBlip>();
        private readonly Random _rnd = new Random();
        private readonly Pen _ringPen;
        private readonly Pen _subRingPen;
        private readonly Pen _leadBeamPen;
        private readonly Pen _pingPen;
        private readonly SolidBrush _coreBrush;
        private readonly SolidBrush _sliceBrush;
        private float _angle;

        public SonarRadar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(5, 9, 8);
            _ownedFont = new Font("Consolas", 7.2f, FontStyle.Bold);
            Font = _ownedFont;

            _ringPen = new Pen(Color.FromArgb(100, 0, 220, 100), 1.1f);
            _subRingPen = new Pen(Color.FromArgb(45, 0, 210, 95), 1f);
            _leadBeamPen = new Pen(Color.FromArgb(230, 130, 255, 180), 1.6f);
            _pingPen = new Pen(Color.FromArgb(120, 255, 45, 65), 1.2f);
            _coreBrush = new SolidBrush(Color.FromArgb(245, 255, 42, 65));
            _sliceBrush = new SolidBrush(Color.FromArgb(60, 0, 255, 115));

            _sweepTimer = new Timer { Interval = 16 };
            _sweepTimer.Tick += (s, e) =>
            {
                _angle = (_angle + 3.4f) % 360f;
                lock (_blips)
                {
                    for (int i = _blips.Count - 1; i >= 0; i--)
                    {
                        var b = _blips[i];
                        b.X += b.VX;
                        b.Y += b.VY;
                        b.Life -= 0.011f;
                        if (b.Life <= 0f)
                            _blips.RemoveAt(i);
                    }
                }
                Invalidate();
            };
            if (!DesignMode)
                _sweepTimer.Start();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (_sweepTimer == null) return;
            if (Visible && !DesignMode && !_sweepTimer.Enabled)
                _sweepTimer.Start();
            else if (!Visible && _sweepTimer.Enabled)
                _sweepTimer.Stop();
        }

        public void AddBlip()
        {
            float maxRadius = Math.Max(14f, Math.Min(Width, Height) / 2f - 16f);
            float r = 12f + (float)_rnd.NextDouble() * (maxRadius - 12f);
            float a = (float)(_rnd.NextDouble() * Math.PI * 2.0);
            float cx = Width / 2f;
            float cy = Height / 2f;

            lock (_blips)
            {
                if (_blips.Count > 64)
                    _blips.RemoveAt(0);

                _blips.Add(new RadarBlip
                {
                    X = cx + (float)Math.Cos(a) * r,
                    Y = cy + (float)Math.Sin(a) * r,
                    VX = (float)(_rnd.NextDouble() - 0.5) * 0.15f,
                    VY = (float)(_rnd.NextDouble() - 0.5) * 0.15f,
                    Life = 1.0f
                });
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float cx = Width / 2f;
            float cy = Height / 2f;
            float r = Math.Min(Width, Height) / 2f - 10f;
            if (r <= 10f) return;

            using (var bgPath = new GraphicsPath())
            {
                bgPath.AddEllipse(cx - r, cy - r, r * 2f, r * 2f);
                using (var pgb = new PathGradientBrush(bgPath))
                {
                    pgb.CenterColor = Color.FromArgb(32, 0, 215, 95);
                    pgb.SurroundColors = new[] { Color.FromArgb(5, 0, 32, 16) };
                    g.FillEllipse(pgb, cx - r, cy - r, r * 2f, r * 2f);
                }
            }

            g.DrawEllipse(_ringPen, cx - r, cy - r, r * 2f, r * 2f);
            g.DrawEllipse(_subRingPen, cx - r * 0.66f, cy - r * 0.66f, r * 1.32f, r * 1.32f);
            g.DrawEllipse(_subRingPen, cx - r * 0.33f, cy - r * 0.33f, r * 0.66f, r * 0.66f);
            g.DrawLine(_subRingPen, cx, cy - r, cx, cy + r);
            g.DrawLine(_subRingPen, cx - r, cy, cx + r, cy);

            for (int deg = 0; deg < 360; deg += 30)
            {
                double rad = deg * Math.PI / 180.0;
                float cos = (float)Math.Cos(rad);
                float sin = (float)Math.Sin(rad);
                g.DrawLine(_subRingPen, cx + cos * (r - 5f), cy + sin * (r - 5f), cx + cos * r, cy + sin * r);
            }

            const int slices = 20;
            const float sweepSpan = 62f;
            float sliceAngle = sweepSpan / slices;
            for (int i = 0; i < slices; i++)
            {
                float t = (float)(i + 1) / slices;
                int alpha = (int)(t * t * 120);
                _sliceBrush.Color = Color.FromArgb(alpha, 0, 255, 115);
                g.FillPie(
                    _sliceBrush,
                    cx - r,
                    cy - r,
                    r * 2f,
                    r * 2f,
                    _angle - sweepSpan + i * sliceAngle,
                    sliceAngle + 0.5f);
            }

            float radLead = (float)(_angle * Math.PI / 180.0);
            g.DrawLine(_leadBeamPen, cx, cy, cx + (float)Math.Cos(radLead) * r, cy + (float)Math.Sin(radLead) * r);

            int activeCount;
            lock (_blips)
            {
                activeCount = _blips.Count;
                for (int i = 0; i < _blips.Count; i++)
                {
                    var b = _blips[i];
                    int alpha = (int)(b.Life * 245);
                    float pingRadius = (1f - b.Life) * 13f + 2.5f;

                    _pingPen.Color = Color.FromArgb(alpha / 2, 255, 45, 65);
                    g.DrawEllipse(_pingPen, b.X - pingRadius, b.Y - pingRadius, pingRadius * 2f, pingRadius * 2f);

                    _coreBrush.Color = Color.FromArgb(alpha, 255, 42, 65);
                    g.FillEllipse(_coreBrush, b.X - 2.6f, b.Y - 2.6f, 5.2f, 5.2f);
                }
            }

            TextRenderer.DrawText(
                g,
                $"BIO-SONAR // TGT:{activeCount:00}",
                Font,
                new Rectangle(4, 2, Width - 8, 14),
                Color.FromArgb(180, 0, 240, 115),
                TextFormatFlags.Left | TextFormatFlags.Top);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _sweepTimer?.Stop();
                _sweepTimer?.Dispose();
                _ringPen?.Dispose();
                _subRingPen?.Dispose();
                _leadBeamPen?.Dispose();
                _pingPen?.Dispose();
                _coreBrush?.Dispose();
                _sliceBrush?.Dispose();
                _ownedFont?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // 4. Physiological P-QRS-T Cardiac & Core-Temp Telemetry Monitor
    public sealed class EkgMonitor : Control
    {
        private readonly List<float> _history = new List<float>();
        private readonly Queue<float> _waveformQueue = new Queue<float>();
        private readonly Timer _timer;
        private readonly Font _ownedFont;
        private readonly Random _rnd = new Random();
        private readonly Pen _minorGridPen;
        private readonly Pen _majorGridPen;
        private readonly Pen _borderPen;
        private readonly Pen _glowPen;
        private readonly Pen _tracePen;
        private readonly SolidBrush _headBrush;

        private int _idleBeatCounter;
        private float _respiratoryPhase;
        private int _bpm = 72;
        private float _coreTempC = 37.0f;

        public EkgMonitor()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(5, 9, 8);
            _ownedFont = new Font("Consolas", 7.4f, FontStyle.Bold);
            Font = _ownedFont;

            _minorGridPen = new Pen(Color.FromArgb(20, 0, 255, 110), 1f);
            _majorGridPen = new Pen(Color.FromArgb(46, 0, 255, 110), 1f);
            _borderPen = new Pen(Color.FromArgb(85, 0, 210, 95), 1f);
            _glowPen = new Pen(Color.FromArgb(75, 0, 255, 120), 4.6f);
            _tracePen = new Pen(Color.FromArgb(245, 85, 255, 155), 1.8f);
            _headBrush = new SolidBrush(Color.FromArgb(245, 215, 255, 230));

            for (int i = 0; i < 120; i++)
                _history.Add(0.5f);

            _timer = new Timer { Interval = 22 };
            _timer.Tick += (s, e) => UpdateGraph();
            if (!DesignMode)
                _timer.Start();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (_timer == null) return;
            if (Visible && !DesignMode && !_timer.Enabled)
                _timer.Start();
            else if (!Visible && _timer.Enabled)
                _timer.Stop();
        }

        public void TriggerSpike()
        {
            lock (_waveformQueue)
            {
                if (_waveformQueue.Count > 24) return;
                _waveformQueue.Enqueue(0.43f);
                _waveformQueue.Enqueue(0.50f);
                _waveformQueue.Enqueue(0.60f);
                _waveformQueue.Enqueue(0.08f);
                _waveformQueue.Enqueue(0.86f);
                _waveformQueue.Enqueue(0.50f);
                _waveformQueue.Enqueue(0.36f);
                _waveformQueue.Enqueue(0.50f);
                _bpm = Math.Min(174, _bpm + 5);
                _coreTempC = Math.Min(41.2f, _coreTempC + 0.08f);
            }
        }

        private void UpdateGraph()
        {
            _respiratoryPhase += 0.05f;
            float baselineDrift = (float)Math.Sin(_respiratoryPhase) * 0.025f;
            float sample = 0.5f + baselineDrift + (float)(_rnd.NextDouble() - 0.5) * 0.016f;

            lock (_waveformQueue)
            {
                if (_waveformQueue.Count > 0)
                {
                    sample = _waveformQueue.Dequeue() + baselineDrift;
                }
                else
                {
                    _idleBeatCounter++;
                    if (_idleBeatCounter >= 36)
                    {
                        _idleBeatCounter = 0;
                        _waveformQueue.Enqueue(0.45f);
                        _waveformQueue.Enqueue(0.55f);
                        _waveformQueue.Enqueue(0.22f);
                        _waveformQueue.Enqueue(0.70f);
                        _waveformQueue.Enqueue(0.42f);
                        _waveformQueue.Enqueue(0.50f);
                    }
                    if (_bpm > 72) _bpm--;
                    if (_coreTempC > 37.0f) _coreTempC = Math.Max(37.0f, _coreTempC - 0.02f);
                }
            }

            _history.Add(Math.Max(0.04f, Math.Min(0.96f, sample)));
            int maxPoints = Math.Max(20, Width / 3);
            while (_history.Count > maxPoints)
                _history.RemoveAt(0);

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            for (int x = 0; x < Width; x += 15)
                g.DrawLine((x % 60 == 0) ? _majorGridPen : _minorGridPen, x, 0, x, Height);
            for (int y = 0; y < Height; y += 15)
                g.DrawLine((y % 45 == 0) ? _majorGridPen : _minorGridPen, 0, y, Width, y);

            g.DrawRectangle(_borderPen, 0, 0, Width - 1, Height - 1);

            if (_history.Count >= 2)
            {
                PointF[] points = new PointF[_history.Count];
                float stepX = (float)(Width - 8) / Math.Max(1, _history.Count - 1);
                for (int i = 0; i < _history.Count; i++)
                {
                    float y = 16f + _history[i] * (Height - 24f);
                    points[i] = new PointF(4f + i * stepX, y);
                }

                g.DrawLines(_glowPen, points);
                g.DrawLines(_tracePen, points);

                PointF head = points[points.Length - 1];
                g.FillEllipse(_headBrush, head.X - 3f, head.Y - 3f, 6f, 6f);
            }

            Color statusColor = _bpm > 115 ? Color.FromArgb(255, 65, 80) : Color.FromArgb(95, 248, 145);
            TextRenderer.DrawText(
                g,
                $"NEURAL-EKG // {_bpm} BPM // {_coreTempC:F1}°C",
                Font,
                new Rectangle(6, 3, Width - 12, 14),
                statusColor,
                TextFormatFlags.Left | TextFormatFlags.Top);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Stop();
                _timer?.Dispose();
                _minorGridPen?.Dispose();
                _majorGridPen?.Dispose();
                _borderPen?.Dispose();
                _glowPen?.Dispose();
                _tracePen?.Dispose();
                _headBrush?.Dispose();
                _ownedFont?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // 5. Secure Bio-Passphrase Terminal Input (Streams directly into SecureString)
    public sealed class BioPassphraseBox : Control
    {
        private const int MaxPassphraseLength = 64;
        private readonly SecureString _secureBuffer = new SecureString();
        private readonly Timer _caretTimer;
        private readonly Font _ownedFont;
        private bool _caretVisible = true;
        private bool _focused;

        public event EventHandler PassphraseChanged;

        public int PassphraseLength => _secureBuffer.Length;

        public BioPassphraseBox()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);

            BackColor = Color.FromArgb(9, 11, 15);
            ForeColor = Color.FromArgb(240, 245, 250);
            _ownedFont = new Font("Consolas", 9.75f, FontStyle.Bold);
            Font = _ownedFont;
            Cursor = Cursors.IBeam;
            Height = 32;

            _caretTimer = new Timer { Interval = 460 };
            _caretTimer.Tick += (s, e) =>
            {
                if (_focused)
                {
                    _caretVisible = !_caretVisible;
                    Invalidate();
                }
            };
        }

        public SecureString CreateReadOnlyCopy()
        {
            return _secureBuffer.Copy();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _focused = true;
            _caretVisible = true;
            if (!DesignMode)
                _caretTimer.Start();
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _focused = false;
            _caretTimer.Stop();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Back && _secureBuffer.Length > 0)
            {
                _secureBuffer.RemoveAt(_secureBuffer.Length - 1);
                PassphraseChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape && _secureBuffer.Length > 0)
            {
                _secureBuffer.Clear();
                PassphraseChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.V && Clipboard.ContainsText())
            {
                string pasted = Clipboard.GetText();
                if (!string.IsNullOrEmpty(pasted))
                {
                    int added = 0;
                    for (int i = 0; i < pasted.Length && _secureBuffer.Length < MaxPassphraseLength; i++)
                    {
                        char ch = pasted[i];
                        if (!char.IsControl(ch))
                        {
                            _secureBuffer.AppendChar(ch);
                            SecurityUtils.AddEntropy(ch, Environment.TickCount + i);
                            added++;
                        }
                    }

                    if (added > 0)
                    {
                        PassphraseChanged?.Invoke(this, EventArgs.Empty);
                        Invalidate();
                    }
                }
                e.Handled = true;
            }
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (!char.IsControl(e.KeyChar) && _secureBuffer.Length < MaxPassphraseLength)
            {
                _secureBuffer.AppendChar(e.KeyChar);
                SecurityUtils.AddEntropy(e.KeyChar, Environment.TickCount);
                PassphraseChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            int len = _secureBuffer.Length;
            Color borderColor = _focused
                ? Color.FromArgb(235, 35, 55)
                : (len >= 8 ? Color.FromArgb(0, 215, 115) : Color.FromArgb(85, 95, 105));

            using (var borderPen = new Pen(borderColor, _focused ? 1.6f : 1f))
            {
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }

            string prefix = "BIO-CIPHER KEY // ";
            string caret = (_focused && _caretVisible) ? "▌" : "";
            string display;
            Color textColor;

            if (len == 0)
            {
                display = prefix + "[ENTER CONTAINMENT KEY - MIN 8 CHARS]" + caret;
                textColor = Color.FromArgb(115, 125, 135);
            }
            else if (len < 8)
            {
                display = prefix + new string('●', len) + caret + $" ({len}/8 CHARS)";
                textColor = Color.FromArgb(245, 185, 55);
            }
            else
            {
                display = prefix + new string('●', len) + caret + " [ARMED]";
                textColor = Color.FromArgb(85, 245, 155);
            }

            TextRenderer.DrawText(
                g,
                display,
                Font,
                new Rectangle(8, 0, Width - 16, Height),
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _caretTimer?.Stop();
                _caretTimer?.Dispose();
                _secureBuffer.Dispose();
                _ownedFont?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}