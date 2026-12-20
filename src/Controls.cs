using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace T0ptimizer
{
    class Theme
    {
        public bool IsDark;
        public Color Bg, Side, Card, Border, Text, Sub, Accent, Accent2, ToggleOff, Hover, Input, Warn, Danger, Ok;
        public static Theme Cur;

        public static Theme Dark()
        {
            return new Theme
            {
                IsDark = true,
                Bg = Color.FromArgb(19, 20, 25),
                Side = Color.FromArgb(26, 27, 33),
                Card = Color.FromArgb(32, 34, 42),
                Border = Color.FromArgb(46, 49, 59),
                Text = Color.FromArgb(236, 238, 244),
                Sub = Color.FromArgb(148, 153, 168),
                Accent = Color.FromArgb(91, 135, 255),
                Accent2 = Color.FromArgb(150, 95, 250),
                ToggleOff = Color.FromArgb(70, 74, 88),
                Hover = Color.FromArgb(38, 40, 50),
                Input = Color.FromArgb(32, 34, 42),
                Warn = Color.FromArgb(245, 166, 35),
                Danger = Color.FromArgb(240, 90, 90),
                Ok = Color.FromArgb(52, 199, 120)
            };
        }

        public static Theme Light()
        {
            return new Theme
            {
                IsDark = false,
                Bg = Color.FromArgb(242, 244, 248),
                Side = Color.FromArgb(255, 255, 255),
                Card = Color.FromArgb(255, 255, 255),
                Border = Color.FromArgb(224, 227, 235),
                Text = Color.FromArgb(24, 26, 33),
                Sub = Color.FromArgb(96, 102, 118),
                Accent = Color.FromArgb(37, 99, 235),
                Accent2 = Color.FromArgb(124, 58, 237),
                ToggleOff = Color.FromArgb(196, 200, 212),
                Hover = Color.FromArgb(240, 242, 247),
                Input = Color.FromArgb(255, 255, 255),
                Warn = Color.FromArgb(200, 110, 0),
                Danger = Color.FromArgb(215, 40, 40),
                Ok = Color.FromArgb(22, 150, 70)
            };
        }
    }

    static class UI
    {
        public static float S = 1f;
        public static Font FPage, FCardTitle, FBody, FBodyL, FBadge, FNav, FIcon, FIconL, FIconXL, FLogo, FStat, FHero, FBtn, FSection;

        public static void InitFonts()
        {
            FPage = new Font("Segoe UI Semibold", 17f);
            FCardTitle = new Font("Segoe UI Semibold", 10.5f);
            FBody = new Font("Segoe UI", 9f);
            FBodyL = new Font("Segoe UI", 10f);
            FBadge = new Font("Segoe UI Semibold", 7.5f);
            FNav = new Font("Segoe UI", 10f);
            FIcon = new Font("Segoe MDL2 Assets", 11f);
            FIconL = new Font("Segoe MDL2 Assets", 14f);
            FIconXL = new Font("Segoe MDL2 Assets", 40f);
            FLogo = new Font("Segoe UI Semibold", 12.5f);
            FStat = new Font("Segoe UI Semibold", 11f);
            FHero = new Font("Segoe UI Semibold", 15f);
            FBtn = new Font("Segoe UI Semibold", 9f);
            FSection = new Font("Segoe UI Semibold", 11.5f);
        }

        public static int Sc(int v) { return (int)Math.Round(v * S); }
        public static Size Sz(int w, int h) { return new Size(Sc(w), Sc(h)); }

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath RoundF(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void DrawTGlyph(Graphics g, RectangleF box, Color color)
        {
            float rad = box.Width * (10f / 240f);
            var topBar = new RectangleF(
                box.X + box.Width * (50f / 240f),
                box.Y + box.Height * (50f / 240f),
                box.Width * (140f / 240f),
                box.Height * (36f / 240f));
            var stem = new RectangleF(
                box.X + box.Width * (101f / 240f),
                box.Y + box.Height * (50f / 240f),
                box.Width * (38f / 240f),
                box.Height * (142f / 240f));
            using (var p1 = RoundF(topBar, rad))
            using (var p2 = RoundF(stem, rad))
            using (var b = new SolidBrush(color))
            {
                g.FillPath(b, p1);
                g.FillPath(b, p2);
            }
        }

        public static Color Blend(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static void Styles(Control c)
        {
            typeof(Control).GetMethod("SetStyle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(c, new object[] { ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true });
        }
    }

    interface ICard { void SetWidth(int w); }

    class DBFlow : FlowLayoutPanel
    {
        public DBFlow()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
    }

    // ---------------------------------------------------------------- Toggle switch
    class ToggleSwitch : Control
    {
        bool on, hover;
        float pos;
        readonly Timer tm;
        public event EventHandler Toggled;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            Cursor = Cursors.Hand;
            tm = new Timer { Interval = 15 };
            tm.Tick += (s, e) =>
            {
                float target = on ? 1f : 0f;
                const float step = 0.16f;
                if (Math.Abs(pos - target) <= step) { pos = target; tm.Stop(); }
                else pos += pos < target ? step : -step;
                Invalidate();
            };
        }

        public bool Checked
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                if (IsHandleCreated && Visible && !IsDisposed) tm.Start(); else pos = on ? 1 : 0;
                Invalidate();
            }
        }

        public void SetInstant(bool v) { on = v; pos = v ? 1 : 0; Invalidate(); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            Checked = !Checked;
            if (Toggled != null) Toggled(this, EventArgs.Empty);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            var th = Theme.Cur;
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            Color track = UI.Blend(th.ToggleOff, th.Accent, pos);
            if (hover && Enabled) track = UI.Blend(track, th.IsDark ? Color.White : Color.Black, 0.08f);
            if (!Enabled) track = UI.Blend(track, BackColor, 0.55f);
            using (var p = UI.Round(r, r.Height / 2))
            using (var b = new SolidBrush(track))
                g.FillPath(b, p);
            int pad = UI.Sc(3);
            int d = r.Height - pad * 2;
            float x = r.X + pad + (r.Width - pad * 2 - d) * pos;
            using (var kb = new SolidBrush(Enabled ? Color.White : Color.FromArgb(220, 220, 220)))
                g.FillEllipse(kb, x, r.Y + pad, d, d);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tm.Dispose();
            base.Dispose(disposing);
        }
    }

    // ---------------------------------------------------------------- Language selector
    class LangSelector : Control
    {
        int hoverIdx = -1;
        public event EventHandler Changed;

        public LangSelector()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            Cursor = Cursors.Hand;
            Font = UI.FBtn;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = e.X < Width / 2 ? 0 : 1;
            if (idx != hoverIdx) { hoverIdx = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverIdx = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            string target = e.X < Width / 2 ? "en" : "vi";
            if (Lang.Code == target) return;
            Lang.Code = target;
            Invalidate();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            var th = Theme.Cur;
            var outer = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var op = UI.Round(outer, UI.Sc(8)))
            {
                using (var ob = new SolidBrush(UI.Blend(th.Side, th.Border, 0.45f)))
                    g.FillPath(ob, op);
                using (var pen = new Pen(th.Border))
                    g.DrawPath(pen, op);
            }

            int pad = UI.Sc(3);
            int hw = (Width - pad * 2) / 2;
            var left = new Rectangle(pad, pad, hw, Height - pad * 2);
            var right = new Rectangle(pad + hw, pad, Width - pad * 2 - hw, Height - pad * 2);
            bool isVi = Lang.IsVi;

            if (hoverIdx == 0 && isVi)
            {
                using (var hp = UI.Round(left, UI.Sc(6)))
                using (var hb = new SolidBrush(th.Hover))
                    g.FillPath(hb, hp);
            }
            if (hoverIdx == 1 && !isVi)
            {
                using (var hp = UI.Round(right, UI.Sc(6)))
                using (var hb = new SolidBrush(th.Hover))
                    g.FillPath(hb, hp);
            }

            var active = isVi ? right : left;
            using (var ap = UI.Round(active, UI.Sc(6)))
            using (var ab = new SolidBrush(th.Accent))
                g.FillPath(ab, ap);

            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, "English", Font, left, isVi ? th.Sub : Color.White, flags);
            TextRenderer.DrawText(g, "Tiếng Việt", Font, right, isVi ? Color.White : th.Sub, flags);
        }
    }

    // ---------------------------------------------------------------- Button
    class FlatBtn : Control
    {
        bool hover, down;
        public bool Secondary;

        public FlatBtn()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.StandardDoubleClick, false);
            Cursor = Cursors.Hand;
            Font = UI.FBtn;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            var th = Theme.Cur;
            Color c = Secondary ? UI.Blend(BackColor, th.Accent, th.IsDark ? 0.22f : 0.12f) : th.Accent;
            Color fg = Secondary ? th.Accent : Color.White;
            if (!Enabled) { c = UI.Blend(c, BackColor, 0.5f); fg = UI.Blend(fg, BackColor, 0.3f); }
            else if (down) c = UI.Blend(c, Color.Black, 0.15f);
            else if (hover) c = UI.Blend(c, Color.White, 0.12f);
            using (var p = UI.Round(new Rectangle(0, 0, Width - 1, Height - 1), UI.Sc(7)))
            using (var b = new SolidBrush(c))
                g.FillPath(b, p);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    // ---------------------------------------------------------------- Badge
    class Badge : Control
    {
        readonly Color col;

        public Badge(string text, Color c, Color back)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Text = text; col = c; BackColor = back; Font = UI.FBadge;
            var s = TextRenderer.MeasureText(text, Font);
            Size = new Size(s.Width + UI.Sc(8), s.Height + UI.Sc(3));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using (var p = UI.Round(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2))
            using (var b = new SolidBrush(UI.Blend(BackColor, col, Theme.Cur.IsDark ? 0.2f : 0.13f)))
                g.FillPath(b, p);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, col, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ---------------------------------------------------------------- Nav button
    class NavButton : Control
    {
        public string Key, Glyph;
        public bool Selected;
        bool hover;

        public NavButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            var th = Theme.Cur;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (Selected || hover)
            {
                Color f = Selected ? UI.Blend(BackColor, th.Accent, th.IsDark ? 0.2f : 0.1f) : th.Hover;
                using (var p = UI.Round(r, UI.Sc(8)))
                using (var b = new SolidBrush(f))
                    g.FillPath(b, p);
            }
            if (Selected)
            {
                using (var p = UI.Round(new Rectangle(UI.Sc(4), Height / 2 - UI.Sc(9), UI.Sc(3), UI.Sc(18)), UI.Sc(2)))
                using (var b = new SolidBrush(th.Accent))
                    g.FillPath(b, p);
            }
            TextRenderer.DrawText(g, Glyph, UI.FIcon, new Rectangle(UI.Sc(14), 0, UI.Sc(28), Height),
                Selected ? th.Accent : th.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Text, UI.FNav, new Rectangle(UI.Sc(50), 0, Width - UI.Sc(54), Height),
                th.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ---------------------------------------------------------------- Logo
    class LogoControl : Control
    {
        public LogoControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(BackColor);
            var th = Theme.Cur;
            int s = UI.Sc(40);
            var r = new Rectangle(0, (Height - s) / 2, s, s);
            using (var p = UI.Round(r, UI.Sc(10)))
            using (var b = new LinearGradientBrush(r, th.Accent, th.Accent2, 45f))
                g.FillPath(b, p);
            UI.DrawTGlyph(g, r, Color.White);
            int x = s + UI.Sc(12);
            TextRenderer.DrawText(g, "T0ptimizer", UI.FLogo, new Point(x, r.Y - UI.Sc(2)), th.Text);
            TextRenderer.DrawText(g, Lang.S("Windows 10 / 11 Optimizer", "Tối ưu Windows 10 / 11"), UI.FBody, new Point(x + UI.Sc(1), r.Y + UI.Sc(22)), th.Sub);
        }
    }

    // ---------------------------------------------------------------- Search box
    class SearchBox : Panel
    {
        public TextBox Box;
        string cue = "Search tweaks...";

        public SearchBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Box = new TextBox { BorderStyle = BorderStyle.None, Font = UI.FBodyL };
            Controls.Add(Box);
            Box.GotFocus += (s, e) => Invalidate();
            Box.LostFocus += (s, e) => Invalidate();
            Box.HandleCreated += (s, e) => Native.SendMessage(Box.Handle, 0x1501, (IntPtr)1, cue);
            Box.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Box.Text = ""; };
            Cursor = Cursors.IBeam;
        }

        public void UpdateCue(string text)
        {
            cue = text;
            if (Box.IsHandleCreated) Native.SendMessage(Box.Handle, 0x1501, (IntPtr)1, cue);
        }

        protected override void OnClick(EventArgs e) { Box.Focus(); base.OnClick(e); }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Box.Location = new Point(UI.Sc(38), (Height - Box.Height) / 2);
            Box.Width = Width - UI.Sc(50);
        }

        public void ApplyTheme()
        {
            var th = Theme.Cur;
            BackColor = th.Bg;
            Box.BackColor = th.Input;
            Box.ForeColor = th.Text;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            var th = Theme.Cur;
            using (var p = UI.Round(new Rectangle(0, 0, Width - 1, Height - 1), UI.Sc(8)))
            {
                using (var b = new SolidBrush(th.Input)) g.FillPath(b, p);
                using (var pen = new Pen(Box.Focused ? th.Accent : th.Border, Box.Focused ? 1.6f : 1f)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, "\uE721", UI.FIcon, new Rectangle(UI.Sc(8), 0, UI.Sc(28), Height), th.Sub,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // ---------------------------------------------------------------- Cards
    class CardBase : Panel, ICard
    {
        public Color Fill;
        public int Radius;

        public CardBase()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Fill = Theme.Cur.Card;
            BackColor = Theme.Cur.Bg;
            Radius = UI.Sc(10);
            Margin = new Padding(0, 0, 0, UI.Sc(10));
        }

        public virtual void SetWidth(int w) { Width = w; }

        protected Label MakeLabel(string text, Font f, Color fore)
        {
            var l = new Label { Text = text, Font = f, ForeColor = fore, BackColor = Fill, AutoSize = false, UseMnemonic = false };
            Controls.Add(l);
            return l;
        }

        protected static int FitText(Label l, int width)
        {
            var sz = TextRenderer.MeasureText(l.Text, l.Font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak);
            l.Size = new Size(width, sz.Height + 2);
            return l.Height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var p = UI.Round(r, Radius))
            {
                PaintFill(g, p, r);
                PaintBorder(g, p);
            }
        }

        protected virtual void PaintFill(Graphics g, GraphicsPath p, Rectangle r)
        {
            using (var b = new SolidBrush(Fill)) g.FillPath(b, p);
        }

        protected virtual void PaintBorder(Graphics g, GraphicsPath p)
        {
            using (var pen = new Pen(Theme.Cur.Border)) g.DrawPath(pen, p);
        }
    }

    class TweakCard : CardBase
    {
        public readonly Tweak Tweak;
        public readonly ToggleSwitch Switch;
        readonly Label title, desc;
        readonly List<Badge> badges = new List<Badge>();

        public TweakCard(Tweak t)
        {
            Tweak = t;
            var th = Theme.Cur;
            title = MakeLabel(t.Name, UI.FCardTitle, th.Text);
            title.AutoSize = true;
            desc = MakeLabel(t.Desc, UI.FBody, th.Sub);
            if (t.Rec) badges.Add(new Badge(Lang.S("Recommended", "Khuyến nghị"), th.Ok, Fill));
            if (t.Win11) badges.Add(new Badge("Windows 11", th.Accent, Fill));
            if (t.Risky) badges.Add(new Badge(Lang.S("Caution", "Cẩn thận"), th.Danger, Fill));
            if (t.Restart == RestartKind.Explorer) badges.Add(new Badge(Lang.S("Restart Explorer", "Khởi động lại Explorer"), th.Warn, Fill));
            if (t.Restart == RestartKind.Reboot) badges.Add(new Badge(Lang.S("Restart required", "Cần khởi động lại máy"), th.Warn, Fill));
            foreach (var b in badges) Controls.Add(b);
            Switch = new ToggleSwitch { Size = UI.Sz(46, 24), BackColor = Fill };
            Switch.SetInstant(t.SafeCheck());
            Controls.Add(Switch);
            Height = UI.Sc(80);
        }

        public override void SetWidth(int w)
        {
            Width = w;
            int x = UI.Sc(20);
            title.Location = new Point(x, UI.Sc(15));
            int bx = title.Right + UI.Sc(8);
            int by = title.Top + UI.Sc(3);
            int maxRight = w - UI.Sc(90);
            foreach (var b in badges)
            {
                if (bx + b.Width > maxRight) { bx = x; by = title.Bottom + UI.Sc(4); }
                b.Location = new Point(bx, by + (title.Height - UI.Sc(6) - b.Height) / 2);
                bx = b.Right + UI.Sc(6);
            }
            int top = title.Bottom;
            foreach (var b in badges) top = Math.Max(top, b.Bottom);
            desc.Location = new Point(x, top + UI.Sc(5));
            FitText(desc, w - x - UI.Sc(96));
            Height = desc.Bottom + UI.Sc(15);
            Switch.Location = new Point(w - UI.Sc(22) - Switch.Width, (Height - Switch.Height) / 2);
        }
    }

    class ActionCard : CardBase
    {
        readonly Label icon, title, desc;
        public readonly FlatBtn Btn;

        public ActionCard(string glyph, string t, string d, string btnText)
        {
            var th = Theme.Cur;
            icon = MakeLabel(glyph, UI.FIconL, th.Accent);
            icon.TextAlign = ContentAlignment.MiddleCenter;
            title = MakeLabel(t, UI.FCardTitle, th.Text);
            title.AutoSize = true;
            desc = MakeLabel(d, UI.FBody, th.Sub);
            Btn = new FlatBtn { Text = btnText, BackColor = Fill };
            var ms = TextRenderer.MeasureText(btnText, UI.FBtn);
            Btn.Size = new Size(Math.Max(UI.Sc(110), ms.Width + UI.Sc(30)), UI.Sc(34));
            Controls.Add(Btn);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(icon.Left - UI.Sc(4), icon.Top - UI.Sc(4), icon.Width + UI.Sc(8), icon.Height + UI.Sc(8));
            using (var p = UI.Round(r, UI.Sc(10)))
            using (var b = new SolidBrush(UI.Blend(Fill, Theme.Cur.Accent, Theme.Cur.IsDark ? 0.18f : 0.1f)))
                g.FillPath(b, p);
        }

        public override void SetWidth(int w)
        {
            Width = w;
            int iconSize = UI.Sc(32);
            int x = UI.Sc(74);
            title.Location = new Point(x, UI.Sc(15));
            desc.Location = new Point(x, title.Bottom + UI.Sc(4));
            FitText(desc, w - x - Btn.Width - UI.Sc(44));
            Height = Math.Max(desc.Bottom + UI.Sc(15), UI.Sc(72));
            icon.Size = new Size(iconSize, iconSize);
            icon.Location = new Point(UI.Sc(22), (Height - iconSize) / 2);
            icon.BackColor = UI.Blend(Fill, Theme.Cur.Accent, Theme.Cur.IsDark ? 0.18f : 0.1f);
            Btn.Location = new Point(w - UI.Sc(22) - Btn.Width, (Height - Btn.Height) / 2);
            Invalidate();
        }
    }

    class HeroCard : CardBase
    {
        readonly Label title, desc;

        public HeroCard(string t, string d)
        {
            Fill = Theme.Cur.Accent;
            title = MakeLabel(t, UI.FHero, Color.White);
            title.AutoSize = true;
            title.BackColor = Color.Transparent;
            desc = MakeLabel(d, UI.FBodyL, Color.FromArgb(235, 240, 255));
            desc.BackColor = Color.Transparent;
            Margin = new Padding(0, UI.Sc(6), 0, UI.Sc(10));
        }

        protected override void PaintFill(Graphics g, GraphicsPath p, Rectangle r)
        {
            using (var b = new LinearGradientBrush(r, Theme.Cur.Accent, Theme.Cur.Accent2, 0f))
                g.FillPath(b, p);
            int s = UI.Sc(74);
            var gr = new RectangleF(r.Right - s - UI.Sc(28), r.Y + (r.Height - s) / 2f, s, s);
            using (var gp = UI.RoundF(gr, UI.Sc(18)))
            using (var gb = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                g.FillPath(gb, gp);
            UI.DrawTGlyph(g, gr, Color.FromArgb(95, 255, 255, 255));
        }

        protected override void PaintBorder(Graphics g, GraphicsPath p) { }

        public override void SetWidth(int w)
        {
            Width = w;
            int x = UI.Sc(28);
            title.Location = new Point(x, UI.Sc(22));
            desc.Location = new Point(x + UI.Sc(1), title.Bottom + UI.Sc(6));
            FitText(desc, w - x - UI.Sc(150));
            Height = desc.Bottom + UI.Sc(24);
        }
    }

    class StatTile : CardBase
    {
        readonly Label icon, cap, val;

        public StatTile(string glyph, string caption, string value)
        {
            var th = Theme.Cur;
            icon = MakeLabel(glyph, UI.FIconL, th.Accent);
            icon.TextAlign = ContentAlignment.MiddleCenter;
            cap = MakeLabel(caption, UI.FBody, th.Sub);
            val = MakeLabel(value, UI.FStat, th.Text);
            val.AutoEllipsis = true;
            Margin = new Padding(0);
        }

        public override void SetWidth(int w)
        {
            Width = w;
            Height = UI.Sc(78);
            int s = UI.Sc(40);
            icon.Size = new Size(s, s);
            icon.Location = new Point(UI.Sc(16), (Height - s) / 2);
            icon.BackColor = UI.Blend(Fill, Theme.Cur.Accent, Theme.Cur.IsDark ? 0.18f : 0.1f);
            int x = UI.Sc(70);
            cap.Location = new Point(x, UI.Sc(16));
            cap.Size = new Size(w - x - UI.Sc(12), UI.Sc(20));
            val.Location = new Point(x, UI.Sc(37));
            val.Size = new Size(w - x - UI.Sc(12), UI.Sc(26));
        }
    }

    class StatsPanel : Panel, ICard
    {
        readonly List<StatTile> tiles = new List<StatTile>();

        public StatsPanel()
        {
            BackColor = Theme.Cur.Bg;
            Margin = new Padding(0, 0, 0, UI.Sc(10));
            DoubleBuffered = true;
        }

        public void Add(StatTile t) { tiles.Add(t); Controls.Add(t); }

        public void SetWidth(int w)
        {
            Width = w;
            int cols = w > UI.Sc(820) ? 3 : 2;
            int gap = UI.Sc(10);
            int tw = (w - gap * (cols - 1)) / cols;
            int y = 0, h = 0;
            for (int i = 0; i < tiles.Count; i++)
            {
                int c = i % cols;
                if (c == 0 && i > 0) y += h + gap;
                tiles[i].SetWidth(tw);
                tiles[i].Location = new Point(c * (tw + gap), y);
                h = tiles[i].Height;
            }
            Height = y + h;
        }
    }

    class SectionLabel : Label
    {
        public SectionLabel(string text)
        {
            Text = text;
            Font = UI.FSection;
            ForeColor = Theme.Cur.Text;
            BackColor = Theme.Cur.Bg;
            AutoSize = false;
            Height = UI.Sc(42);
            TextAlign = ContentAlignment.BottomLeft;
            Margin = new Padding(0, 0, 0, UI.Sc(8));
            UseMnemonic = false;
        }
    }
}
