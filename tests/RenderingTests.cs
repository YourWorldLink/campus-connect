using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using CampusConnect;

static class RenderingTests
{
    sealed class ProbeButton : ActionButton
    {
        // A checkbox can receive a foreground-only paint with a reused buffer.
        public void CheckSwitchPaint(ToggleSwitch toggle)
        {
            using (var bitmap = new Bitmap(toggle.Width, toggle.Height))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var args = new PaintEventArgs(graphics, toggle.ClientRectangle))
            {
                graphics.Clear(Color.Magenta);
                InvokePaint(toggle, args);
                foreach (var point in new[] { new Point(12, 3), new Point(200, 20), new Point(85, toggle.Height - 3) })
                    if (bitmap.GetPixel(point.X, point.Y).ToArgb() != Theme.Surface.ToArgb())
                        throw new Exception("Startup switch retained previous control pixels at " + point);
            }
        }

        public void State(string state)
        {
            Enabled = state != "disabled";
            Selected = state == "selected";
            OnMouseLeave(EventArgs.Empty);
            OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, 10, 10, 0));
            if (state == "hover" || state == "pressed") OnMouseEnter(EventArgs.Empty);
            if (state == "pressed") OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, 10, 10, 0));
        }
        public Bitmap PaintOverStalePixels()
        {
            var bitmap = new Bitmap(Width, Height);
            using (var graphics = Graphics.FromImage(bitmap))
            using (var args = new PaintEventArgs(graphics, ClientRectangle))
            {
                graphics.Clear(Color.Magenta);
                OnPaintBackground(args);
                OnPaint(args);
            }
            return bitmap;
        }
    }
    static void CheckLightColors(Control expected, Control actual)
    {
        if (expected.GetType() != actual.GetType() || expected.Controls.Count != actual.Controls.Count ||
            expected.BackColor.ToArgb() != actual.BackColor.ToArgb() || expected.ForeColor.ToArgb() != actual.ForeColor.ToArgb())
            throw new Exception("Restored light theme differs from a fresh launch on " + actual.GetType().Name);
        for (int i = 0; i < expected.Controls.Count; i++)
            CheckLightColors(expected.Controls[i], actual.Controls[i]);
    }

    static void CheckThemeSwitch()
    {
        // Screenshot mode constructs the real UI with example settings; no form needs to be shown.
        using (var light = new MainForm(true, "example.png", false, false))
        using (var restored = new MainForm(true, "example.png", false, true))
        {
            var apply = typeof(MainForm).GetMethod("ApplyAppearance", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int cycle = 0; cycle < 2; cycle++)
            {
                if (restored.Controls[0].BackColor.ToArgb() == light.Controls[0].BackColor.ToArgb())
                    throw new Exception("Dark layout did not change color.");
                apply.Invoke(restored, new object[] { false });
                CheckLightColors(light, restored);
                if (cycle == 0) apply.Invoke(restored, new object[] { true });
            }
        }
    }

    static void CheckTimeline()
    {
        using (var host = new Form { ClientSize = new Size(520, 232), ShowInTaskbar = false, Opacity = 0 })
        using (var timeline = new TimelineLog { Dock = DockStyle.Fill })
        {
            host.Controls.Add(timeline);
            host.Show();
            for (int i = 0; i < 6; i++) timeline.Add("08:00:00", "Wi-Fi 连接步骤完成，检查当前网络。");
            if (timeline.VerticalScroll.Visible)
                throw new Exception("The compact log clips an ordinary six-step connection.");

            timeline.Add("08:01:00", "请检查配置并重试。" + new string('示', 80));
            if (!timeline.VerticalScroll.Visible ||
                timeline.ClientSize.Height - timeline.AutoScrollPosition.Y < timeline.AutoScrollMinSize.Height - 2)
                throw new Exception("The latest wrapped entry was not brought into view.");
            timeline.AutoScrollPosition = Point.Empty;
            timeline.Add("08:02:00", "正在重试。");
            if (timeline.AutoScrollPosition.Y != 0)
                throw new Exception("New messages interrupted the user reading older entries.");
        }
    }

    [STAThread]
    static int Main()
    {
        try
        {
            Application.EnableVisualStyles();
            int checks = 0;
            using (var host = new Form { Size = new Size(440, 300), BackColor = Theme.Canvas, ShowInTaskbar = false, Opacity = 0 })
            using (var parent = new HeroCard { Bounds = new Rectangle(10, 10, 400, 230) })
            using (var button = new ProbeButton { Text = "连接", IconName = "wifi", Location = new Point(30, 40) })
            {
                host.Controls.Add(parent);
                // An asymmetric parent drawing detects incorrect background offsets.
                parent.Paint += (s, e) => { using (var brush = new SolidBrush(Color.LightBlue)) e.Graphics.FillRectangle(brush, 25, 35, 65, 35); };
                host.Show(); Application.DoEvents();
                using (var background = new Bitmap(parent.Width, parent.Height))
                {
                    parent.DrawToBitmap(background, parent.ClientRectangle);
                    parent.Controls.Add(button); button.CreateControl();
                    foreach (bool pill in new[] { false, true })
                    foreach (bool primary in new[] { false, true })
                    foreach (var size in new[] { new Size(60, 77), new Size(148, 43), new Size(210, 55) })
                    foreach (string state in new[] { "normal", "hover", "pressed", "disabled", "selected" })
                    {
                        button.Pill = pill; button.Primary = primary; button.Size = size; button.State(state);
                        using (var painted = button.PaintOverStalePixels())
                        using (var native = new Bitmap(button.Width, button.Height))
                        {
                            button.DrawToBitmap(native, button.ClientRectangle);
                            foreach (var point in new[] { new Point(0, 0), new Point(size.Width - 1, 0), new Point(0, size.Height - 1), new Point(size.Width - 1, size.Height - 1), new Point(1, 1) })
                            {
                                var expected = background.GetPixel(button.Left + point.X, button.Top + point.Y);
                                if (painted.GetPixel(point.X, point.Y).ToArgb() != expected.ToArgb() || native.GetPixel(point.X, point.Y).ToArgb() != expected.ToArgb())
                                    throw new Exception("Rounded corner retained stale pixels: " + state + ", pill=" + pill + ", primary=" + primary + ", size=" + size + ", point=" + point + ", expected=" + expected + ", paint=" + painted.GetPixel(point.X, point.Y) + ", native=" + native.GetPixel(point.X, point.Y));
                            }
                            // The button must remain visibly painted inside its shape.
                            if (painted.GetPixel(size.Width / 2, size.Height - 5).ToArgb() == Color.Magenta.ToArgb()) throw new Exception("Button interior was not repainted.");
                            checks++;
                        }
                    }
                }
            }
            Console.WriteLine("PASS " + checks + " rendering states: rounded/ pill, primary/ secondary, hover/ press/ disabled/ selected, resized, custom parent artwork and WM_PRINT");
            CheckThemeSwitch();
            Console.WriteLine("PASS dark startup and repeated theme switches restore all light control colors");
            CheckTimeline();
            Console.WriteLine("PASS compact timeline layout, latest record visibility and manual scrolling");
            using (var probe = new ProbeButton())
            using (var toggle = new ToggleSwitch { Size = new Size(356, 42), Text = "开机时自动启动本工具" })
            {
                foreach (bool dark in new[] { false, true, false })
                {
                    Theme.Dark = dark;
                    foreach (bool enabled in new[] { true, false })
                    foreach (bool active in new[] { true, false })
                    {
                        toggle.Enabled = enabled;
                        toggle.Checked = active;
                        probe.CheckSwitchPaint(toggle);
                    }
                }
            }
            Console.WriteLine("PASS switch clears stale text in both themes, enabled and disabled");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine(ex); return 1; }
    }
}
