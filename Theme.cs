using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace LiveMusic
{
    // ============================ 主题 ============================
    internal static class T
    {
        public static readonly Color Bg = Color.FromArgb(13, 15, 20);
        public static readonly Color Card = Color.FromArgb(23, 26, 34);
        public static readonly Color CardHi = Color.FromArgb(32, 36, 46);
        public static readonly Color Border = Color.FromArgb(42, 47, 59);
        public static readonly Color BorderHi = Color.FromArgb(76, 84, 104);
        public static readonly Color Text = Color.FromArgb(232, 236, 243);
        public static readonly Color Muted = Color.FromArgb(132, 141, 158);
        public static readonly Color Dim = Color.FromArgb(94, 102, 118);
        public static readonly Color Accent = Color.FromArgb(99, 102, 241);
        public static readonly Color AccentHi = Color.FromArgb(129, 132, 255);
        public static readonly Color Ok = Color.FromArgb(52, 211, 153);
        public static readonly Color Warn = Color.FromArgb(251, 191, 36);
        public static readonly Color Err = Color.FromArgb(248, 113, 113);
        public static readonly Color InputBg = Color.FromArgb(17, 19, 25);

        public static Font F(float size, FontStyle style)
        {
            return new Font(L.FontFamily, size, style);
        }

        // 语言切换后重建字体（字体族跟着语言走）
        public static void RefreshFonts(Control root)
        {
            if (root == null) return;
            foreach (Control c in root.Controls)
            {
                Font f = c.Font;
                if (f != null) c.Font = new Font(L.FontFamily, f.Size, f.Style);
                if (c is Label)
                {
                    foreach (Control k in c.Controls)
                    {
                        Font kf = k.Font;
                        if (kf != null) k.Font = new Font(L.FontFamily, kf.Size, kf.Style);
                    }
                }
                RefreshFonts(c);
            }
        }
    }

    // ============================ 绘图工具 ============================
    internal static class Gfx
    {
        public static GraphicsPath Round(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            if (rad <= 0 || r.Width <= 0 || r.Height <= 0) { p.AddRectangle(r); return p; }
            int d = rad * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, Rectangle r, int rad, Color c)
        {
            using (GraphicsPath p = Round(r, rad))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void Stroke(Graphics g, Rectangle r, int rad, Color c)
        {
            using (GraphicsPath p = Round(r, rad))
            using (Pen pen = new Pen(c)) g.DrawPath(pen, p);
        }

        public static Color Mix(Color a, Color b, double t)
        {
            int r = (int)(a.R + (b.R - a.R) * t);
            int gg = (int)(a.G + (b.G - a.G) * t);
            int bb = (int)(a.B + (b.B - a.B) * t);
            return Color.FromArgb(r, gg, bb);
        }
    }

    // ============================ 卡片 ============================
    internal class Card : Panel
    {
        public int Radius = 14;
        public Color FillColor = T.Card;
        public Color LineColor = T.Border;

        public Card()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.ResizeRedraw, true);
            BackColor = T.Card;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent != null ? Parent.BackColor : T.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.Fill(e.Graphics, r, Radius, FillColor);
            Gfx.Stroke(e.Graphics, r, Radius, LineColor);
        }
    }

    // ============================ 按钮 ============================
    internal class FlatBtn : Control
    {
        public Color FillColor = T.Accent;
        public Color HoverColor = T.AccentHi;
        public Color LineColor = Color.Empty;
        public Color ForeColorNormal = Color.White;
        public int Radius = 10;

        private bool hover, down;

        public FlatBtn()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            Font = T.F(9.5f, FontStyle.Regular);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill;
            Color fore;
            if (!Enabled) { fill = Gfx.Mix(T.Card, T.Bg, 0.35); fore = T.Dim; }
            else if (down) { fill = Gfx.Mix(FillColor, Color.Black, 0.18); fore = ForeColorNormal; }
            else if (hover) { fill = HoverColor; fore = ForeColorNormal; }
            else { fill = FillColor; fore = ForeColorNormal; }

            Gfx.Fill(g, r, Radius, fill);
            if (LineColor != Color.Empty) Gfx.Stroke(g, r, Radius, Enabled ? LineColor : T.Border);

            TextRenderer.DrawText(g, Text, Font, r, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    // ============================ 开关 ============================
    internal class Toggle : Control
    {
        public bool Checked = false;
        public event EventHandler Changed;

        private bool hover;

        public Toggle()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Checked = !Checked;
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);

            int h = Height - 1;
            int rad = h / 2;
            Rectangle track = new Rectangle(0, 0, Width - 1, h);
            Color tc = !Enabled ? T.CardHi
                     : Checked ? (hover ? T.AccentHi : T.Accent)
                     : (hover ? Color.FromArgb(70, 78, 96) : Color.FromArgb(55, 61, 75));
            Gfx.Fill(g, track, rad, tc);

            int knob = h - 8;
            int kx = Checked ? (Width - 1 - knob - 4) : 4;
            using (SolidBrush b = new SolidBrush(Enabled ? Color.White : T.Muted))
                g.FillEllipse(b, kx, 4, knob, knob);
        }
    }

    // ============================ 分段选择 ============================
    internal class Segmented : Control
    {
        public string[] Items = new string[0];
        public string[] Keys = new string[0];
        public int Index = 0;
        public event EventHandler Changed;

        private int hoverIdx = -1;

        // 按 Keys 重新翻译（语言切换后调用）
        public void Relocalize()
        {
            if (Keys.Length == 0) return;
            string[] it = new string[Keys.Length];
            for (int i = 0; i < Keys.Length; i++) it[i] = L.T(Keys[i]);
            Items = it;
            Invalidate();
        }

        public Segmented()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            Font = T.F(9.5f, FontStyle.Regular);
        }

        private int Hit(MouseEventArgs e)
        {
            if (Items.Length == 0) return -1;
            int seg = (Width - 2) / Items.Length;
            int i = (e.X - 1) / Math.Max(1, seg);
            if (i < 0) i = 0;
            if (i >= Items.Length) i = Items.Length - 1;
            return i;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            hoverIdx = Hit(e);
            Invalidate();
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hoverIdx = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                int i = Hit(e);
                if (i >= 0 && i != Index)
                {
                    Index = i;
                    Invalidate();
                    if (Changed != null) Changed(this, EventArgs.Empty);
                }
            }
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);

            Rectangle all = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.Fill(g, all, 9, T.InputBg);
            Gfx.Stroke(g, all, 9, T.Border);

            if (Items.Length == 0) return;
            int seg = (Width - 2) / Items.Length;
            for (int i = 0; i < Items.Length; i++)
            {
                Rectangle cell = new Rectangle(1 + i * seg, 1, seg, Height - 2);
                if (i == Index)
                {
                    Gfx.Fill(g, new Rectangle(cell.X + 2, cell.Y + 2, cell.Width - 4, cell.Height - 4), 7, Enabled ? T.Accent : T.CardHi);
                }
                else if (i == hoverIdx && Enabled)
                {
                    Gfx.Fill(g, new Rectangle(cell.X + 2, cell.Y + 2, cell.Width - 4, cell.Height - 4), 7, T.CardHi);
                }
                Color c = !Enabled ? T.Dim : (i == Index ? Color.White : T.Muted);
                TextRenderer.DrawText(g, Items[i], Font, cell, c,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    // ============================ 下拉 ============================
    internal class Dropdown : Control
    {
        public string[] Items = new string[0];
        public string[] Keys = new string[0];
        public int Index = -1;
        public event EventHandler Changed;

        private bool hover;

        public void Relocalize()
        {
            if (Keys.Length == 0) return;
            string[] it = new string[Keys.Length];
            for (int i = 0; i < Keys.Length; i++) it[i] = L.T(Keys[i]);
            Items = it;
            Invalidate();
        }

        public Dropdown()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            Font = T.F(9.5f, FontStyle.Regular);
        }

        public string Value
        {
            get
            {
                if (Keys.Length > 0)
                    return (Index >= 0 && Index < Keys.Length) ? Keys[Index] : "";
                return (Index >= 0 && Index < Items.Length) ? Items[Index] : "";
            }
            set
            {
                string v = value == null ? "" : value;
                int found = -1;
                for (int i = 0; i < Keys.Length; i++) if (Keys[i] == v) { found = i; break; }
                if (found < 0)
                    for (int i = 0; i < Items.Length; i++) if (Items[i] == v) { found = i; break; }
                if (found >= 0) Index = found;
            }
        }

        // 显示用文本（已按当前语言翻译）
        public string Display
        {
            get { return (Index >= 0 && Index < Items.Length) ? Items[Index] : ""; }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled) ShowPopup();
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : T.Bg);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.Fill(g, r, 9, T.InputBg);
            Gfx.Stroke(g, r, 9, Enabled && hover ? T.BorderHi : T.Border);

            Rectangle txt = new Rectangle(12, 0, Width - 42, Height);
            TextRenderer.DrawText(g, Display, Font, txt, Enabled ? T.Text : T.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            int cx = Width - 22;
            int cy = Height / 2;
            using (Pen p = new Pen(Enabled ? T.Muted : T.Dim, 1.6f))
            {
                g.DrawLine(p, cx - 4, cy - 2, cx, cy + 3);
                g.DrawLine(p, cx, cy + 3, cx + 4, cy - 2);
            }
        }

        private void ShowPopup()
        {
            if (Items.Length == 0) return;
            Form f = new Form();
            f.FormBorderStyle = FormBorderStyle.None;
            f.ShowInTaskbar = false;
            f.StartPosition = FormStartPosition.Manual;
            f.BackColor = T.Border;
            f.Padding = new Padding(1);

            int itemH = 32;
            int hgt = Items.Length * itemH + 6;
            Point sp = PointToScreen(new Point(0, Height + 3));
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            if (sp.Y + hgt > wa.Bottom) sp = PointToScreen(new Point(0, -hgt - 3));
            f.Bounds = new Rectangle(sp.X, sp.Y, Math.Max(Width, 140), hgt);

            ListBox lb = new ListBox();
            lb.Dock = DockStyle.Fill;
            lb.BorderStyle = BorderStyle.None;
            lb.DrawMode = DrawMode.OwnerDrawFixed;
            lb.ItemHeight = itemH;
            lb.BackColor = T.Card;
            lb.ForeColor = T.Text;
            lb.Font = T.F(9.5f, FontStyle.Regular);
            lb.Items.AddRange(Items);
            if (Index >= 0) lb.SelectedIndex = Index;
            lb.DrawItem += delegate(object s, DrawItemEventArgs ee)
            {
                if (ee.Index < 0) return;
                bool sel = (ee.State & DrawItemState.Selected) != 0;
                using (SolidBrush b = new SolidBrush(sel ? T.CardHi : T.Card))
                    ee.Graphics.FillRectangle(b, ee.Bounds);
                Color c = (ee.Index == Index) ? T.AccentHi : T.Text;
                TextRenderer.DrawText(ee.Graphics, Items[ee.Index], lb.Font, ee.Bounds, c,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            lb.Click += delegate
            {
                if (lb.SelectedIndex >= 0)
                {
                    Index = lb.SelectedIndex;
                    f.Close();
                    Invalidate();
                    if (Changed != null) Changed(this, EventArgs.Empty);
                }
            };
            lb.KeyDown += delegate(object s, KeyEventArgs ke) { if (ke.KeyCode == System.Windows.Forms.Keys.Escape) f.Close(); };

            f.Controls.Add(lb);
            f.Deactivate += delegate { f.Close(); };
            f.Show();
            lb.Focus();
        }
    }

    // ============================ 输入框 ============================
    internal class Input : Panel
    {
        public TextBox Box;
        private bool focus;

        public Input()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.ResizeRedraw, true);
            BackColor = T.InputBg;

            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = T.InputBg;
            Box.ForeColor = T.Text;
            Box.Font = T.F(9.5f, FontStyle.Regular);
            Box.GotFocus += delegate { focus = true; Invalidate(); };
            Box.LostFocus += delegate { focus = false; Invalidate(); };
            Box.TextChanged += delegate { Invalidate(); };
            Controls.Add(Box);
        }

        public string Value
        {
            get { return Box.Text; }
            set { Box.Text = value; }
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LayoutBox(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutBox(); }

        private void LayoutBox()
        {
            if (Box == null) return;
            int ph = Box.PreferredHeight;
            Box.SetBounds(12, (Height - ph) / 2, Width - 24, ph);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent != null ? Parent.BackColor : T.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Gfx.Fill(e.Graphics, r, 9, T.InputBg);
            Gfx.Stroke(e.Graphics, r, 9, focus ? T.Accent : T.Border);
        }
    }

}
