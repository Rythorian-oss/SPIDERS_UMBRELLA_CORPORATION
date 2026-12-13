using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SPIDERS_UMBRELLA_CORPORATION.UI.Controls
{
    public sealed class BioProgressBar : Control
    {
        private sealed class VacuoleBubble
        {
            public float X;
            public float Y;
            public float Radius;
            public float SpeedY;
            public float WobblePhase;
            public float WobbleFreq;
        }

        private static readonly Color DefaultLiquidColor = Color.FromArgb(225, 22, 42);

        private readonly Timer _fluidTimer;
        private readonly Font _ownedFont;
        private readonly List<VacuoleBubble> _bubbles = new List<VacuoleBubble>();
        private readonly Random _rnd = new Random();
        private readonly Pen _tickPen;
        private readonly Pen _outerFramePen;
        private readonly Pen _innerFramePen;
        private readonly Pen _meniscusGlowPen;
        private readonly Pen _meniscusEdgePen;
        private readonly SolidBrush _bubbleCoreBrush;
        private readonly SolidBrush _bubbleSpecBrush;

        private float _wavePhase;
        private float _displayedFill;
        private float _fillVelocity;
        private int _maximum = 100;
        private int _value;
        private Color _liquidColor = DefaultLiquidColor;
        private string _statusOverlay = "BIO-REACTOR CHAMBER // STANDBY";

        [Category("Behavior")]
        [DefaultValue(100)]
        public int Maximum
        {
            get => _maximum;
            set
            {
                _maximum = Math.Max(1, value);
                if (_value > _maximum) _value = _maximum;
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(0)]
        public int Value
        {
            get => _value;
            set
            {
                int clamped = Math.Max(0, Math.Min(_maximum, value));
                if (clamped != _value)
                {
                    _fillVelocity += (clamped > _value ? 0.015f : -0.015f);
                    _value = clamped;
                    Invalidate();
                }
            }
        }

        [Category("Appearance")]
        public Color LiquidColor
        {
            get => _liquidColor;
            set
            {
                _liquidColor = value;
                _innerFramePen.Color = Color.FromArgb(100, _liquidColor);
                _meniscusGlowPen.Color = Color.FromArgb(110, _liquidColor);
                Invalidate();
            }
        }

        public bool ShouldSerializeLiquidColor() => _liquidColor != DefaultLiquidColor;

        public void ResetLiquidColor() => LiquidColor = DefaultLiquidColor;

        [Category("Appearance")]
        [DefaultValue("BIO-REACTOR CHAMBER // STANDBY")]
        public string StatusOverlay
        {
            get => _statusOverlay;
            set
            {
                _statusOverlay = value ?? string.Empty;
                Invalidate();
            }
        }

        public BioProgressBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(7, 9, 12);
            ForeColor = Color.White;
            _ownedFont = new Font("Consolas", 8.5f, FontStyle.Bold);
            Font = _ownedFont;
            Height = 34;

            _tickPen = new Pen(Color.FromArgb(48, 255, 255, 255), 1f);
            _outerFramePen = new Pen(Color.FromArgb(105, 118, 128), 1.5f);
            _innerFramePen = new Pen(Color.FromArgb(100, _liquidColor), 1f);
            _meniscusGlowPen = new Pen(Color.FromArgb(110, _liquidColor), 4f);
            _meniscusEdgePen = new Pen(Color.FromArgb(235, 255, 235, 235), 1.5f);
            _bubbleCoreBrush = new SolidBrush(Color.FromArgb(85, 255, 255, 255));
            _bubbleSpecBrush = new SolidBrush(Color.FromArgb(190, 255, 255, 255));

            for (int i = 0; i < 24; i++)
            {
                _bubbles.Add(new VacuoleBubble
                {
                    X = (float)_rnd.NextDouble(),
                    Y = (float)_rnd.NextDouble(),
                    Radius = 1.1f + (float)_rnd.NextDouble() * 2.4f,
                    SpeedY = 0.010f + (float)_rnd.NextDouble() * 0.022f,
                    WobblePhase = (float)(_rnd.NextDouble() * Math.PI * 2.0),
                    WobbleFreq = 0.08f + (float)_rnd.NextDouble() * 0.08f
                });
            }

            _fluidTimer = new Timer { Interval = 16 };
            _fluidTimer.Tick += OnFluidTick;
            UpdateTimerState();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateTimerState();
        }

        private void UpdateTimerState()
        {
            if (_fluidTimer == null) return;
            bool isDesign = DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime;
            bool shouldRun = Visible && !isDesign;

            if (shouldRun && !_fluidTimer.Enabled)
                _fluidTimer.Start();
            else if (!shouldRun && _fluidTimer.Enabled)
                _fluidTimer.Stop();
        }

        private void OnFluidTick(object sender, EventArgs e)
        {
            _wavePhase += 0.15f;

            // Spring-damper fluid meniscus integration
            float targetRatio = _maximum > 0 ? (float)_value / _maximum : 0f;
            float force = (targetRatio - _displayedFill) * 0.14f;
            _fillVelocity = (_fillVelocity + force) * 0.72f;
            _displayedFill = Math.Max(0f, Math.Min(1f, _displayedFill + _fillVelocity));

            if (Math.Abs(targetRatio - _displayedFill) < 0.0008f && Math.Abs(_fillVelocity) < 0.0008f)
            {
                _displayedFill = targetRatio;
                _fillVelocity = 0f;
            }

            for (int i = 0; i < _bubbles.Count; i++)
            {
                var b = _bubbles[i];
                b.Y -= b.SpeedY * (1f + Math.Abs(_fillVelocity) * 14f);
                b.WobblePhase += b.WobbleFreq;
                if (b.Y < 0.04f)
                {
                    b.Y = 0.96f;
                    b.X = (float)_rnd.NextDouble();
                }
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Rectangle chamber = new Rectangle(2, 2, Width - 5, Height - 5);
            if (chamber.Width <= 6 || chamber.Height <= 6) return;

            // Borosilicate glass cylinder interior shadow
            using (var cavityBrush = new LinearGradientBrush(
                chamber,
                Color.FromArgb(16, 19, 24),
                Color.FromArgb(5, 7, 10),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(cavityBrush, chamber);
            }

            int fillWidth = (int)(chamber.Width * Math.Max(0f, Math.Min(1f, _displayedFill)));
            if (fillWidth > 1)
            {
                Rectangle fluidRect = new Rectangle(chamber.X, chamber.Y, fillWidth, chamber.Height);

                Color topRim = Color.FromArgb(185, _liquidColor);
                Color luminescentCore = Color.FromArgb(250,
                    Math.Min(255, _liquidColor.R + 30),
                    Math.Min(255, _liquidColor.G + 25),
                    Math.Min(255, _liquidColor.B + 25));
                Color sedimentBase = Color.FromArgb(255,
                    Math.Max(0, _liquidColor.R / 3),
                    Math.Max(0, _liquidColor.G / 3),
                    Math.Max(0, _liquidColor.B / 3));

                using (var fluidBrush = new LinearGradientBrush(
                    fluidRect, topRim, sedimentBase, LinearGradientMode.Vertical))
                {
                    fluidBrush.InterpolationColors = new ColorBlend
                    {
                        Positions = new[] { 0f, 0.38f, 0.82f, 1f },
                        Colors = new[] { topRim, luminescentCore, _liquidColor, sedimentBase }
                    };
                    g.FillRectangle(fluidBrush, fluidRect);
                }

                // Organic harmonic meniscus interface
                if (fillWidth < chamber.Width - 2)
                {
                    int segments = Math.Max(8, chamber.Height / 2);
                    PointF[] meniscus = new PointF[segments + 1];
                    float sloshAmp = 2.0f + Math.Min(4.5f, Math.Abs(_fillVelocity) * 65f);

                    for (int i = 0; i <= segments; i++)
                    {
                        float t = (float)i / segments;
                        float y = chamber.Y + t * chamber.Height;
                        float primaryWave = (float)Math.Sin(t * Math.PI * 3.0 + _wavePhase) * sloshAmp;
                        float harmonicWave = (float)Math.Cos(t * Math.PI * 5.0 - _wavePhase * 1.4f) * (sloshAmp * 0.35f);
                        meniscus[i] = new PointF(chamber.X + fillWidth + primaryWave + harmonicWave, y);
                    }

                    g.DrawCurve(_meniscusGlowPen, meniscus);
                    g.DrawCurve(_meniscusEdgePen, meniscus);
                }

                // Suspended mutagen vacuoles with specular crescent highlights
                g.SetClip(fluidRect);
                for (int i = 0; i < _bubbles.Count; i++)
                {
                    var b = _bubbles[i];
                    float bx = chamber.X + b.X * fillWidth + (float)Math.Sin(b.WobblePhase) * 2.2f;
                    float by = chamber.Y + b.Y * chamber.Height;
                    float d = b.Radius * 2f;

                    g.FillEllipse(_bubbleCoreBrush, bx - b.Radius, by - b.Radius, d, d);
                    g.FillEllipse(_bubbleSpecBrush, bx - b.Radius * 0.55f, by - b.Radius * 0.55f, b.Radius * 0.75f, b.Radius * 0.75f);
                }
                g.ResetClip();
            }

            // Volumetric ml graduation markings
            for (int x = chamber.X + 14; x < chamber.Right; x += 14)
            {
                int tickH = ((x - chamber.X) % 56 == 0) ? 8 : 4;
                g.DrawLine(_tickPen, x, chamber.Bottom - tickH, x, chamber.Bottom);
            }

            // Upper cylindrical glass refraction sheen
            Rectangle topGloss = new Rectangle(chamber.X + 1, chamber.Y + 1, chamber.Width - 2, Math.Max(2, chamber.Height / 3));
            using (var glossBrush = new LinearGradientBrush(
                topGloss,
                Color.FromArgb(68, 255, 255, 255),
                Color.FromArgb(0, 255, 255, 255),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(glossBrush, topGloss);
            }

            g.DrawRectangle(_outerFramePen, 0, 0, Width - 1, Height - 1);
            g.DrawRectangle(_innerFramePen, 1, 1, Width - 3, Height - 3);

            int pct = _maximum > 0 ? (int)Math.Round(100.0 * _value / _maximum) : 0;
            string caption = $"{_statusOverlay} [{pct}%]";
            TextRenderer.DrawText(
                g,
                caption,
                Font,
                chamber,
                Color.FromArgb(242, 248, 252),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fluidTimer?.Stop();
                _fluidTimer?.Dispose();
                _tickPen?.Dispose();
                _outerFramePen?.Dispose();
                _innerFramePen?.Dispose();
                _meniscusGlowPen?.Dispose();
                _meniscusEdgePen?.Dispose();
                _bubbleCoreBrush?.Dispose();
                _bubbleSpecBrush?.Dispose();
                _ownedFont?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}