using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace CampusConnect
{
    public static class Theme
    {
        public static bool Dark;
        public static readonly Color LightCanvas = Color.FromArgb(241, 246, 246);
        public static readonly Color LightInset = Color.FromArgb(247, 250, 250);
        public static readonly Color LightMuted = Color.FromArgb(86, 105, 112);
        public static Color Green { get { return Dark ? Color.FromArgb(105, 216, 183) : Color.FromArgb(0, 114, 91); } }
        public static Color Ink { get { return Dark ? Color.FromArgb(233, 241, 240) : Color.FromArgb(24, 46, 52); } }
        public static Color Muted { get { return Dark ? Color.FromArgb(168, 187, 189) : LightMuted; } }
        public static Color Line { get { return Dark ? Color.FromArgb(58, 74, 78) : Color.FromArgb(218, 229, 229); } }
        public static Color Canvas { get { return Dark ? Color.FromArgb(19, 27, 31) : LightCanvas; } }
        public static Color Surface { get { return Dark ? Color.FromArgb(30, 41, 45) : Color.White; } }
        public static Color Inset { get { return Dark ? Color.FromArgb(23, 33, 37) : LightInset; } }
        public static readonly Color LightSelected = Color.FromArgb(219, 244, 235);
        public static Color Selected { get { return Dark ? Color.FromArgb(33, 69, 63) : LightSelected; } }
        public static Color Accent { get { return Dark ? Color.FromArgb(91, 211, 176) : Color.FromArgb(0, 122, 98); } }
        public static Color OnAccent { get { return Dark ? Color.FromArgb(13, 47, 41) : Color.White; } }
        public static Font Font(float size = 14, bool bold = false) { return new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
        public static GraphicsPath Rounded(RectangleF rectangle, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(rectangle.Width, rectangle.Height));
            path.AddArc(rectangle.X, rectangle.Y, d, d, 180, 90);
            path.AddArc(rectangle.Right - d, rectangle.Y, d, d, 270, 90);
            path.AddArc(rectangle.Right - d, rectangle.Bottom - d, d, d, 0, 90);
            path.AddArc(rectangle.X, rectangle.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
    public class Card : Panel
    {
        public Color Fill = Color.White;
        public Color Border = Theme.Line;
        public int Radius = 9;
        public bool Raised, Input;

        public Card()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 10 || Height < 10) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new RectangleF(.5F, .5F, Width - 1, Height - 1);
            if (Raised)
            {
                bounds.Inflate(-4, -4);
                bounds.Y -= 2;
                for (int i = 4; i > 0; i--)
                {
                    var shadow = bounds;
                    shadow.Inflate(i, i);
                    shadow.Y += 2;
                    using (var path = Theme.Rounded(shadow, Radius + i))
                    using (var brush = new SolidBrush(Color.FromArgb(Theme.Dark ? 10 : 2 + (4 - i) * 2, 6, 31, 35)))
                        g.FillPath(brush, path);
                }
            }
            using (var path = Theme.Rounded(bounds, Radius))
            using (var brush = new SolidBrush(Fill))
            using (var pen = new Pen(Input && ContainsFocus ? Theme.Accent : Border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
                if (Input && ContainsFocus)
                {
                    pen.Width = 2;
                    g.DrawLine(pen, Radius, Height - 1, Width - Radius, Height - 1);
                }
            }
            base.OnPaint(e);
        }
    }

    // Keep native checkbox input, accessibility and keyboard behavior.
    public sealed class ToggleSwitch : CheckBox
    {
        bool hover;

        public ToggleSwitch()
        {
            AutoSize = false;
            Dock = DockStyle.Fill;
            Margin = Padding.Empty;
            Font = Theme.Font(15);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            // CheckBox can skip the background pass when the parent is disabled and re-enabled.
            g.Clear(Theme.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var textBounds = new Rectangle(0, 0, Math.Max(0, Width - 56), Height);
            TextRenderer.DrawText(g, Text, Font, textBounds, Enabled ? Theme.Ink : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            var track = new RectangleF(Width - 44, (Height - 22) / 2, 42, 22);
            var fill = Checked ? Theme.Accent : hover && Enabled ? Theme.Line : Theme.Inset;
            using (var path = Theme.Rounded(track, 11))
            using (var brush = new SolidBrush(Enabled ? fill : Theme.Line))
            using (var pen = new Pen(Checked && Enabled ? fill : Theme.Muted))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
            int diameter = hover && Enabled ? 16 : 14;
            using (var thumb = new SolidBrush(Checked && Enabled ? Theme.OnAccent : Theme.Muted))
                g.FillEllipse(thumb, track.X + (Checked ? 31 : 11) - diameter / 2, track.Y + 11 - diameter / 2, diameter, diameter);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -1, -1), Theme.Ink, Theme.Surface);
        }
    }

    public class ActionButton : Button
    {
        public string IconName = "";
        public bool Primary, Pill, Navigation, Selected;
        bool hover, pressed;
        public ActionButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent; Font = Theme.Font(14, true); Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) pressed = true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) { pressed = false; Invalidate(); } }
        // Compose the background and shape together: WM_PRINT and Button's flat
        // state repaint paths do not consistently request a separate background pass.
        protected override void OnPaintBackground(PaintEventArgs e) { }
        void PaintParentBackground(PaintEventArgs e)
        {
            // Button's flat renderer can leave a rectangular state background in the
            // rounded corners. Repaint the parent surface, including custom artwork.
            if (Parent == null) { e.Graphics.Clear(Theme.Canvas); return; }
            var state = e.Graphics.Save();
            try
            {
                e.Graphics.TranslateTransform(-Left, -Top);
                using (var background = new PaintEventArgs(e.Graphics, new Rectangle(Left, Top, Width, Height)))
                {
                    InvokePaintBackground(Parent, background);
                    InvokePaint(Parent, background);
                }
            }
            finally { e.Graphics.Restore(state); }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 2 || Height < 2) return;
            PaintParentBackground(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rectangle = new RectangleF(0.5F, 0.5F, Width - 1, Height - 1);
            bool onBanner = Parent is HeroCard;
            Color color = Enabled ? Theme.Ink : Theme.Muted;
            Color fill = Navigation ? Color.Transparent : Theme.Surface;
            if (Primary)
            {
                fill = onBanner && !Theme.Dark ? Color.White : Theme.Accent;
                color = onBanner && !Theme.Dark ? Color.FromArgb(0, 98, 79) : Theme.OnAccent;
                if (!Enabled) { fill = Theme.Line; color = Theme.Muted; }
            }
            else if (Selected || (hover && Enabled))
            {
                fill = Theme.Selected;
                color = Theme.Green;
            }
            using (var path = Theme.Rounded(rectangle, Pill ? Height / 2 : 8))
            {
                using (var brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                if (!Primary && !Navigation)
                    using (var pen = new Pen(Theme.Line)) e.Graphics.DrawPath(pen, path);
                if (Enabled && (pressed || (Primary && hover)))
                    using (var shade = new SolidBrush(Color.FromArgb(pressed ? 29 : 14, Color.Black))) e.Graphics.FillPath(shade, path);
            }
            int textWidth = TextRenderer.MeasureText(Text, Font).Width;
            int iconSpace = String.IsNullOrEmpty(IconName) ? 0 : 26;
            int start = (Width - textWidth - iconSpace) / 2;
            if (iconSpace > 0) Icons.Draw(e.Graphics, IconName, new RectangleF(start, (Height - 19) / 2, 19, 19), color);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(start + iconSpace, 0, textWidth + 2, Height), color, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), color, BackColor);
        }
    }
    public sealed class ThemeChoice : RadioButton
    {
        readonly bool night;
        public ThemeChoice(bool night)
        {
            this.night = night;
            Text = night ? "深色" : "浅色";
            Size = new Size(250, 190);
            AutoSize = false;
            Appearance = Appearance.Button;
            Cursor = Cursors.Hand;
            Font = Theme.Font(16, true);
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Surface);
            using (var frame = Theme.Rounded(new RectangleF(1, 1, Width - 3, Height - 3), 10))
            using (var border = new Pen(Checked ? Theme.Green : Theme.Line, Checked ? 2 : 1))
                g.DrawPath(border, frame);
            var background = night ? Color.FromArgb(19, 27, 31) : Theme.LightCanvas;
            var surface = night ? Color.FromArgb(30, 41, 45) : Color.White;
            var accent = night ? Color.FromArgb(36, 104, 88) : Color.FromArgb(6, 127, 103);
            var hint = night ? Color.FromArgb(67, 89, 93) : Color.FromArgb(208, 225, 227);
            using (var frame = Theme.Rounded(new RectangleF(12, 12, Width - 24, Height - 65), 7))
            using (var canvas = new SolidBrush(background))
            using (var banner = new SolidBrush(accent))
            using (var panel = new SolidBrush(surface))
            using (var fields = new SolidBrush(hint))
            {
                g.FillPath(canvas, frame);
                int x = 23, y = 24, w = Width - 46, h = Height - 90;
                int column = w / 3;
                int right = x + column + 7;
                g.FillRectangle(panel, x, y, column, h);
                for (int i = 0; i < 4; ++i)
                    g.FillRectangle(fields, x + 7, y + 10 + i * 18, column - 14, 10);
                g.FillRectangle(banner, x + 7, y + h - 17, column - 14, 10);
                g.FillRectangle(banner, right, y, w - column - 7, 42);
                Icons.Draw(g, "wifi", new RectangleF(x + w - 36, y + 11, 20, 20), Color.White);
                g.FillRectangle(panel, right + 8, y + 11, 38, 5);
                g.FillRectangle(panel, right + 8, y + 24, 27, 8);
                g.FillRectangle(panel, right, y + 48, w - column - 7, 17);
                g.FillRectangle(panel, right, y + 71, w - column - 7, h - 71);
                g.FillRectangle(fields, right + 8, y + 79, w / 3, 4);
                g.FillRectangle(fields, right + 8, y + 88, w / 4, 4);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(14, Height - 48, Width - 60, 40), Theme.Ink, TextFormatFlags.VerticalCenter);
            using (var pen = new Pen(Checked ? Theme.Green : Theme.Muted, 1.5f))
                g.DrawEllipse(pen, Width - 36, Height - 36, 16, 16);
            if (Checked) using (var dot = new SolidBrush(Theme.Green)) g.FillEllipse(dot, Width - 32, Height - 32, 8, 8);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -5, -5), Theme.Ink, Theme.Surface);
        }
    }

    public sealed class IconView : Control
    {
        public string IconName = "wifi";
        public Color IconColor = Theme.Green;
        public bool Disc;
        public IconView() { SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); BackColor = Color.Transparent; }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (Disc)
            {
                using (var shape = Theme.Rounded(new RectangleF(0, 0, Width - 1, Height - 1), Width * .3F))
                using (var brush = new LinearGradientBrush(ClientRectangle, Color.FromArgb(44, 178, 143), Color.FromArgb(0, 107, 91), 65))
                    e.Graphics.FillPath(brush, shape);
                Icons.Draw(e.Graphics, IconName, new RectangleF(Width * .24F, Height * .24F, Width * .52F, Height * .52F), Color.White);
            }
            else if (IconName == "lock")
            {
                using (var pen = new Pen(IconColor, 1.6F))
                using (var box = Theme.Rounded(new RectangleF(2, 8, 14, 9), 2))
                {
                    e.Graphics.DrawArc(pen, 5, 1, 8, 10, 155, 230);
                    e.Graphics.DrawPath(pen, box);
                    e.Graphics.DrawLine(pen, 9, 11, 9, 14);
                }
            }
            else Icons.Draw(e.Graphics, IconName, new RectangleF(0, 0, Width, Height), IconColor);
        }
    }
    // Caption buttons draw their glyphs directly, so the hit area and the glyph
    // size stay independent of font metrics.
    public sealed class WindowButton : Control
    {
        public enum Glyph { Minimize, Maximize, Restore, Close }
        public Glyph Kind = Glyph.Minimize;
        bool hover, pressed;
        public WindowButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
            AccessibleRole = AccessibleRole.PushButton;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) { pressed = false; Invalidate(); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 2 || Height < 2) return;
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            bool closing = Kind == Glyph.Close;
            Color color = Theme.Ink;
            if (hover || pressed)
            {
                Color fill = closing
                    ? (pressed ? Color.FromArgb(196, 20, 34) : Color.FromArgb(226, 34, 51))
                    : Theme.Dark ? (pressed ? Color.FromArgb(65, 82, 80) : Color.FromArgb(51, 66, 64)) : (pressed ? Color.FromArgb(222, 231, 238) : Color.FromArgb(237, 243, 248));
                using (var path = Theme.Rounded(new RectangleF(2.5F, 2.5F, Width - 5F, Height - 5F), 6F))
                using (var brush = new SolidBrush(fill)) graphics.FillPath(brush, path);
                if (closing) color = Color.White;
            }
            float size = Math.Min(15F, Math.Min(Width - 16F, Height - 12F));
            float half = size / 2F;
            float cx = Width / 2F, cy = Height / 2F;
            using (var pen = new Pen(color, 1.7F) { StartCap = LineCap.Flat, EndCap = LineCap.Flat })
            {
                switch (Kind)
                {
                    case Glyph.Minimize:
                        graphics.DrawLine(pen, cx - half, cy + 4F, cx + half, cy + 4F);
                        break;
                    case Glyph.Maximize:
                        graphics.DrawRectangle(pen, cx - half, cy - half, size, size);
                        break;
                    case Glyph.Restore:
                        float offset = size * 0.26F;
                        graphics.DrawRectangle(pen, cx - half + offset, cy - half, size - offset, size - offset);
                        graphics.DrawLines(pen, new[]
                        {
                            new PointF(cx - half + offset, cy - half + offset),
                            new PointF(cx - half, cy - half + offset),
                            new PointF(cx - half, cy + half),
                            new PointF(cx + half - offset, cy + half)
                        });
                        break;
                    case Glyph.Close:
                        graphics.DrawLine(pen, cx - half, cy - half, cx + half, cy + half);
                        graphics.DrawLine(pen, cx + half, cy - half, cx - half, cy + half);
                        break;
                }
            }
        }
    }
    public sealed class HeroCard : Card
    {
        public HeroCard()
        {
            Raised = true;
            Radius = 16;
            Fill = Border = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 12 || Height <= 12) return;
            base.OnPaint(e);
            var g = e.Graphics;
            var bounds = new Rectangle(4, 2, Width - 8, Height - 8);
            var state = g.Save();
            using (var clip = Theme.Rounded(bounds, Radius))
            using (var sky = new LinearGradientBrush(bounds,
                Theme.Dark ? Color.FromArgb(16, 60, 58) : Color.FromArgb(0, 87, 78),
                Theme.Dark ? Color.FromArgb(28, 98, 91) : Color.FromArgb(25, 149, 121), 10))
            {
                g.SetClip(clip, CombineMode.Intersect);
                g.FillPath(sky, clip);
                CampusScene.Draw(g, bounds);
            }
            g.Restore(state);
        }
    }

    public sealed class TimelineLog : ScrollableControl
    {
        const int MaxEntries = 150;
        const TextFormatFlags MessageFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        readonly List<Tuple<string, string>> entries = new List<Tuple<string, string>>();
        readonly int[] heights = new int[MaxEntries];
        bool measuring;
        int messageWidth;

        public TimelineLog()
        {
            DoubleBuffered = true;
            AutoScroll = true;
            BackColor = Color.White;
            Font = Theme.Font(15);
        }

        public void Add(string time, string message)
        {
            bool follow = !VerticalScroll.Visible || ClientSize.Height - AutoScrollPosition.Y >= AutoScrollMinSize.Height - 2;
            entries.Add(Tuple.Create(time, message));
            if (entries.Count > MaxEntries) entries.RemoveAt(0);
            MeasureEntries(follow);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (entries.Count > 0) MeasureEntries(false);
        }

        void MeasureEntries(bool follow)
        {
            if (measuring) return;
            measuring = true;
            try
            {
                // Reserve the scrollbar up front so a newly wrapped line can't change the layout again.
                messageWidth = Math.Max(80, Width - 120 - SystemInformation.VerticalScrollBarWidth);
                int spacing = Math.Max(34, Math.Min(48, (ClientSize.Height - 16) / 6));
                int total = 16;
                for (int i = 0; i < entries.Count; i++)
                {
                    int textHeight = TextRenderer.MeasureText(entries[i].Item2, Font, new Size(messageWidth, Int32.MaxValue), MessageFlags).Height;
                    heights[i] = Math.Max(spacing, textHeight + 12);
                    total += heights[i];
                }
                AutoScrollMinSize = new Size(0, total);
                if (follow && total > ClientSize.Height) AutoScrollPosition = new Point(0, total - ClientSize.Height);
                Invalidate();
            }
            finally { measuring = false; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int y = 8 + AutoScrollPosition.Y;
            using (var line = new Pen(Theme.Line, 1.5f))
            using (var dot = new SolidBrush(Theme.Green))
            using (var halo = new SolidBrush(Theme.Selected))
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                int height = heights[i];
                int center = y + 16;
                if (i + 1 < entries.Count) g.DrawLine(line, 12, center, 12, center + height);
                else g.FillEllipse(halo, 4, center - 8, 16, 16);
                g.FillEllipse(dot, 8, center - 4, 8, 8);
                TextRenderer.DrawText(g, entry.Item1, Font, new Rectangle(27, y + 5, 76, height), Theme.Muted, TextFormatFlags.Top | TextFormatFlags.Left);
                TextRenderer.DrawText(g, entry.Item2, Font, new Rectangle(112, y + 5, messageWidth, height), Theme.Ink, MessageFlags);
                y += height;
            }
        }
    }

    public sealed class PageDeck : Panel
    {
        readonly Panel header = new Panel(), content = new Panel();
        readonly List<Panel> pages = new List<Panel>();
        readonly List<DeckTab> buttons = new List<DeckTab>();
        int selected;
        public PageDeck()
        {
            BackColor = Color.White;
            content.Dock = DockStyle.Fill; content.Padding = new Padding(8, 12, 8, 6);
            header.Dock = DockStyle.Top;
            header.Height = 49;
            header.Paint += (sender, e) => { using(var pen = new Pen(Theme.Line)) e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1); };
            Controls.Add(content); Controls.Add(header);
        }
        public void AddPage(Panel page, string iconName = null)
        {
            int index = pages.Count;
            page.Dock = DockStyle.Fill; page.Visible = false;
            pages.Add(page); content.Controls.Add(page);
            var button = new DeckTab { Text = page.Text, IconName = iconName ?? (index == 0 ? "clock" : "globe"), Bounds = new Rectangle(index * 134, 0, 134, header.Height) };
            button.Click += (sender, e) => SelectedIndex = index;
            header.Controls.Add(button); buttons.Add(button);
            SelectedIndex = selected;
        }
        public Panel SelectedTab { get { return pages.Count == 0 ? null : pages[selected]; } set { SelectedIndex = pages.IndexOf(value); } }
        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                if(value < 0 || value >= pages.Count) return;
                selected = value;
                for(int i=0;i<pages.Count;i++) { pages[i].Visible=i==selected; buttons[i].Active=i==selected; buttons[i].Invalidate(); }
                pages[selected].BringToFront();
            }
        }
        sealed class DeckTab : Button
        {
            public string IconName;
            public bool Active;
            bool hover;
            public DeckTab()
            {
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.PageTab;
            }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(Theme.Surface);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var color = Active || hover ? Theme.Green : Theme.Muted;
                using (var font = Theme.Font(16, Active))
                {
                    int textWidth = TextRenderer.MeasureText(Text, font).Width;
                    int left = (Width - textWidth - 26) / 2;
                    Icons.Draw(g, IconName, new RectangleF(left, 13, 20, 20), color);
                    TextRenderer.DrawText(g, Text, font, new Rectangle(left + 26, 0, textWidth + 2, Height - 4), color,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                }
                using (var pen = new Pen(Theme.Line)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
                if (Active)
                    using (var pen = new Pen(Theme.Accent, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawLine(pen, Width / 2 - 24, Height - 3, Width / 2 + 24, Height - 3);
                if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,new Rectangle(3,3,Width-6,Height-9));
            }
        }
    }

    // Icon paths are compiled as resources and rendered offline.
    // 来源：Ant Design Icons（MIT）。它的绘图网格是 viewBox="64 64 896 896"，
    // 即 1024 网格四周各留 64 边距，所以缩放时要把原点减掉 64。
    public static class Icons
    {
        const float ViewBoxSize = 896F;
        const float ViewBoxOrigin = 64F;
        static readonly Dictionary<string, GraphicsPath> cache = new Dictionary<string, GraphicsPath>();
        public static void Draw(Graphics graphics, string name, RectangleF bounds, Color color)
        {
            if (String.IsNullOrEmpty(name)) return;
            GraphicsPath path;
            if (!cache.TryGetValue(name, out path))
            {
                using (var stream = typeof(Icons).Assembly.GetManifestResourceStream("CampusConnect.icons." + name + ".path"))
                {
                    if (stream == null) return;
                    using (var reader = new StreamReader(stream)) path = SvgPath.Parse(reader.ReadToEnd());
                }
                cache.Add(name, path);
            }
            float sx = bounds.Width / ViewBoxSize, sy = bounds.Height / ViewBoxSize;
            var state = graphics.Save();
            graphics.TranslateTransform(bounds.X - ViewBoxOrigin * sx, bounds.Y - ViewBoxOrigin * sy);
            graphics.ScaleTransform(sx, sy);
            using (var brush = new SolidBrush(color)) graphics.FillPath(brush, path);
            graphics.Restore(state);
        }
    }
    static class SvgPath
    {
        // SVG 允许圆弧的两个标志位不写分隔符（如 "a8 8 0 00-11.3 0"），而路径里的负数
        // 同样不带分隔，正则预分词无法区分。这里按字符扫描：标志位固定是单个 '0'/'1'。
        sealed class Scan
        {
            readonly string text;
            int at;
            public Scan(string text) { this.text = text; }
            public bool End { get { return at >= text.Length; } }
            void Skip() { while (at < text.Length && (Char.IsWhiteSpace(text[at]) || text[at] == ',')) at++; }
            public char PeekCommand()
            {
                Skip();
                return at < text.Length && Char.IsLetter(text[at]) ? text[at] : '\0';
            }
            public char Command() { return text[at++]; }
            public double Number()
            {
                Skip();
                int start = at;
                if (at < text.Length && (text[at] == '-' || text[at] == '+')) at++;
                while (at < text.Length && Char.IsDigit(text[at])) at++;
                if (at < text.Length && text[at] == '.') { at++; while (at < text.Length && Char.IsDigit(text[at])) at++; }
                if (at < text.Length && (text[at] == 'e' || text[at] == 'E'))
                {
                    int save = at;
                    at++;
                    if (at < text.Length && (text[at] == '-' || text[at] == '+')) at++;
                    if (at < text.Length && Char.IsDigit(text[at])) { while (at < text.Length && Char.IsDigit(text[at])) at++; }
                    else at = save;
                }
                if (at == start) throw new InvalidDataException("Unexpected SVG path data at offset " + start + ".");
                return Double.Parse(text.Substring(start, at - start), CultureInfo.InvariantCulture);
            }
            public bool Flag()
            {
                Skip();
                if (at >= text.Length) throw new InvalidDataException("Truncated SVG arc flags.");
                char flag = text[at++];
                if (flag != '0' && flag != '1') throw new InvalidDataException("Invalid SVG arc flag: " + flag);
                return flag == '1';
            }
        }
        public static GraphicsPath Parse(string data)
        {
            var scan = new Scan(data);
            var path = new GraphicsPath(FillMode.Winding);
            char command = 'M', previous = ' ';
            double x = 0, y = 0, sx = 0, sy = 0, cx = 0, cy = 0;
            while (!scan.End)
            {
                char next = scan.PeekCommand();
                if (next != '\0') command = scan.Command();
                bool relative = Char.IsLower(command);
                char op = Char.ToUpperInvariant(command);
                double ox = relative ? x : 0, oy = relative ? y : 0;
                double nx, ny, a, b, c, d;
                switch (op)
                {
                    case 'M': x = scan.Number()+ox; y = scan.Number()+oy; sx=x; sy=y; path.StartFigure(); command=relative?'l':'L'; break;
                    case 'L': nx=scan.Number()+ox; ny=scan.Number()+oy; path.AddLine((float)x,(float)y,(float)nx,(float)ny); x=nx;y=ny; break;
                    case 'H': nx=scan.Number()+ox; path.AddLine((float)x,(float)y,(float)nx,(float)y);x=nx;break;
                    case 'V': ny=scan.Number()+oy; path.AddLine((float)x,(float)y,(float)x,(float)ny);y=ny;break;
                    case 'C': a=scan.Number()+ox;b=scan.Number()+oy;c=scan.Number()+ox;d=scan.Number()+oy;nx=scan.Number()+ox;ny=scan.Number()+oy;path.AddBezier((float)x,(float)y,(float)a,(float)b,(float)c,(float)d,(float)nx,(float)ny);cx=c;cy=d;x=nx;y=ny;break;
                    case 'S': a=(previous=='C'||previous=='S')?2*x-cx:x;b=(previous=='C'||previous=='S')?2*y-cy:y;c=scan.Number()+ox;d=scan.Number()+oy;nx=scan.Number()+ox;ny=scan.Number()+oy;path.AddBezier((float)x,(float)y,(float)a,(float)b,(float)c,(float)d,(float)nx,(float)ny);cx=c;cy=d;x=nx;y=ny;break;
                    case 'Q': case 'T':
                        a=op=='Q'?scan.Number()+ox:(previous=='Q'||previous=='T'?2*x-cx:x);b=op=='Q'?scan.Number()+oy:(previous=='Q'||previous=='T'?2*y-cy:y);nx=scan.Number()+ox;ny=scan.Number()+oy;
                        path.AddBezier((float)x,(float)y,(float)(x+2*(a-x)/3),(float)(y+2*(b-y)/3),(float)(nx+2*(a-nx)/3),(float)(ny+2*(b-ny)/3),(float)nx,(float)ny);cx=a;cy=b;x=nx;y=ny;break;
                    case 'A':
                        a=scan.Number();b=scan.Number();c=scan.Number();bool large=scan.Flag(),sweep=scan.Flag();nx=scan.Number()+ox;ny=scan.Number()+oy;Arc(path,x,y,a,b,c,large,sweep,nx,ny);x=nx;y=ny;break;
                    case 'Z': path.CloseFigure();x=sx;y=sy;command='M';break;
                    default: throw new InvalidDataException("Unsupported SVG path command: "+op);
                }
                previous=op;
            }
            return path;
        }
        static void Arc(GraphicsPath path,double x,double y,double rx,double ry,double rotation,bool large,bool sweep,double nx,double ny)
        {
            rx=Math.Abs(rx);ry=Math.Abs(ry);
            if (rx==0||ry==0) {path.AddLine((float)x,(float)y,(float)nx,(float)ny);return;}
            if (Math.Abs(x-nx)+Math.Abs(y-ny)<.000001) return;
            double phi=rotation*Math.PI/180,cos=Math.Cos(phi),sin=Math.Sin(phi);
            double px=cos*(x-nx)/2+sin*(y-ny)/2,py=-sin*(x-nx)/2+cos*(y-ny)/2;
            double scale=px*px/(rx*rx)+py*py/(ry*ry);
            if(scale>1) {rx*=Math.Sqrt(scale);ry*=Math.Sqrt(scale);}
            double factor=(large==sweep?-1:1)*Math.Sqrt(Math.Max(0,(rx*rx*ry*ry-rx*rx*py*py-ry*ry*px*px)/(rx*rx*py*py+ry*ry*px*px)));
            double centerX=factor*rx*py/ry,centerY=-factor*ry*px/rx;
            double cx=cos*centerX-sin*centerY+(x+nx)/2,cy=sin*centerX+cos*centerY+(y+ny)/2;
            double start=Math.Atan2((py-centerY)/ry,(px-centerX)/rx),end=Math.Atan2((-py-centerY)/ry,(-px-centerX)/rx),delta=end-start;
            if(sweep&&delta<0)delta+=2*Math.PI;if(!sweep&&delta>0)delta-=2*Math.PI;
            int segments=(int)Math.Ceiling(Math.Abs(delta)/(Math.PI/2));
            Func<double,double,PointF> point=(u,v)=>new PointF((float)(cx+rx*cos*u-ry*sin*v),(float)(cy+rx*sin*u+ry*cos*v));
            for(int i=0;i<segments;i++)
            {
                double t=start+delta*i/segments,t2=start+delta*(i+1)/segments,k=4.0/3*Math.Tan((t2-t)/4);
                path.AddBezier(point(Math.Cos(t),Math.Sin(t)),point(Math.Cos(t)-k*Math.Sin(t),Math.Sin(t)+k*Math.Cos(t)),point(Math.Cos(t2)+k*Math.Sin(t2),Math.Sin(t2)-k*Math.Cos(t2)),point(Math.Cos(t2),Math.Sin(t2)));
            }
        }
    }
}
