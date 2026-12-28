using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CampusConnect
{
    public sealed partial class MainForm
    {
        readonly Label accountValue = new Label(), networkValue = new Label(), recentValue = new Label();
        readonly ActionButton navConnect = new ActionButton(), navSettings = new ActionButton(), navAbout = new ActionButton();
        readonly WindowButton minimizeButton = new WindowButton { Kind = WindowButton.Glyph.Minimize, AccessibleName = "最小化到系统托盘" };
        readonly WindowButton maximizeButton = new WindowButton { Kind = WindowButton.Glyph.Maximize, AccessibleName = "最大化" };
        readonly WindowButton closeButton = new WindowButton { Kind = WindowButton.Glyph.Close, AccessibleName = "关闭" };
        readonly IconView revealPassword = new IconView { IconName = "eye", IconColor = Muted, Width = 24, Height = 24, Cursor = Cursors.Hand, AccessibleName = "显示或隐藏密码", TabStop = false };
        bool passwordShown;
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        Label UiLabel(string text, float size, bool bold = false)
        {
            return new Label { Text = text, Font = Theme.Font(size, bold), ForeColor = Ink, BackColor = Color.Transparent, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty };
        }
        void BuildUi()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);
            var header = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            root.Controls.Add(header, 0, 0);
            var logo = new IconView { Disc = true, Bounds = new Rectangle(4, 10, 42, 42) };
            var title = UiLabel("校园网一键连接", 23, true);
            title.Bounds = new Rectangle(56, 6, 198, 50);
            header.Controls.Add(logo);
            header.Controls.Add(title);
            MouseEventHandler drag = (sender, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); } };
            header.MouseDown += drag; title.MouseDown += drag; logo.MouseDown += drag;
            header.DoubleClick += (sender, e) => ToggleMaximize();
            var windowButtons = new FlowLayoutPanel { WrapContents = false, Size = new Size(138, 34), Margin = Padding.Empty };
            header.Controls.Add(windowButtons);
            header.Resize += (sender, e) => windowButtons.Location = new Point(header.Width - 146, 6);
            foreach (var button in new[] { minimizeButton, maximizeButton, closeButton })
            {
                button.Size = new Size(46, 34);
                button.Margin = Padding.Empty;
                windowButtons.Controls.Add(button);
            }
            minimizeButton.Click += (sender, e) => MinimizeToTray();
            maximizeButton.Click += (sender, e) => ToggleMaximize();
            var windowTips = new ToolTip();
            windowTips.SetToolTip(minimizeButton, "最小化到系统托盘");
            windowTips.SetToolTip(closeButton, "关闭");
            Action syncMaximize = () => { bool maximized = WindowState == FormWindowState.Maximized; maximizeButton.Kind = maximized ? WindowButton.Glyph.Restore : WindowButton.Glyph.Maximize; maximizeButton.AccessibleName = maximized ? "还原" : "最大化"; windowTips.SetToolTip(maximizeButton, maximizeButton.AccessibleName); maximizeButton.Invalidate(); };
            Resize += (sender, e) => syncMaximize();
            FormClosed += (sender, e) => windowTips.Dispose();
            syncMaximize();
            closeButton.Click += (sender, e) => Close();
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.Controls.Add(body, 0, 1);
            var navigation = new FlowLayoutPanel { Location = new Point(268, 12), Size = new Size(420, 40), WrapContents = false, BackColor = Color.Transparent };
            header.Controls.Add(navigation);
            Navigation(navConnect, "主页", "wifi", true); Navigation(navSettings, "设置", "settings", false); Navigation(navAbout, "关于", "info", false);
            navigation.Controls.Add(navConnect); navigation.Controls.Add(navSettings); navigation.Controls.Add(navAbout);
            navConnect.Click += (sender, e) => { tabs.SelectedTab = logTab; SelectNav(navConnect); ssid.Focus(); };
            navSettings.Click += (sender, e) => { if (!busy) { settingsOpen = true; try { SelectNav(navSettings); ShowAdvanced(); } finally { settingsOpen = false; SelectNav(navConnect); } } };
            navAbout.Click += (sender, e) => { SelectNav(navAbout); ShowAbout(); SelectNav(navConnect); };
            var shortcut = new ActionButton { AccessibleName = "创建桌面快捷方式" };
            Navigation(shortcut, "桌面图标", "link", false);
            shortcut.Width = 116;
            shortcut.Click += (sender, e) => { try { Program.CreateShortcut(); WriteLog("桌面快捷方式已创建。"); } catch (Exception ex) { ShowFailure(ex); } };
            navigation.Controls.Add(shortcut);
            var config = new Card { Raised = true, Radius = 16, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
            body.Controls.Add(config, 0, 0);
            var form = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 0, BackColor = Color.White, Margin = Padding.Empty };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            config.Controls.Add(form);
            var configTitle = UiLabel("连接配置", 22, true);
            configTitle.Dock = DockStyle.Fill;
            AddRow(form, configTitle, 38);
            AddGap(form, 3);
            fields.Dock = DockStyle.Fill;
            fields.Margin = Padding.Empty;
            fields.AutoScroll = true;
            form.RowStyles.Add(new RowStyle(SizeType.Percent, 92));
            form.Controls.Add(fields, 0, form.RowCount++);
            var inputs = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 0, Margin = Padding.Empty };
            inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            fields.Controls.Add(inputs);
            ConfigField(inputs, "Wi-Fi 名称（SSID）", ssid, null, "wifi");
            var current = new ActionButton { Text = "使用当前 Wi-Fi", Dock = DockStyle.Fill, Margin = new Padding(0, 7, 4, 1), Font = Theme.Font(14) };
            current.Click += (sender, e) =>
            {
                var networks = Wifi.ConnectedSsids();
                if (networks.Count > 0) ssid.Text = networks[0];
                else MessageBox.Show(this, "当前未连接 Wi-Fi，请先在 Windows 中连接并保存校园 Wi-Fi。", Text);
            };
            var search = new ActionButton { Text = "搜索附近", IconName = "wifi", Dock = DockStyle.Fill, Margin = new Padding(4, 7, 0, 1), Font = Theme.Font(14) };
            search.Click += async (sender, e) => { if (tabs.SelectedTab == nearbyTab) await ScanNearbyAsync(); else tabs.SelectedTab = nearbyTab; };
            var networkActions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            networkActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            networkActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            networkActions.Controls.Add(current, 0, 0);
            networkActions.Controls.Add(search, 1, 0);
            AddRow(inputs, networkActions, 44);
            AddGap(inputs);
            ConfigField(inputs, "校园网认证网址", url, null, "globe");
            AddGap(inputs);
            ConfigField(inputs, "校园网账号", username, null, "user");
            AddGap(inputs);
            ConfigField(inputs, "校园网密码", password, revealPassword, "lock");
            AddGap(inputs);
            password.UseSystemPasswordChar = true;
            revealPassword.Click += (sender, e) =>
            {
                passwordShown = !passwordShown;
                password.UseSystemPasswordChar = !passwordShown;
                revealPassword.IconName = passwordShown ? "eye-off" : "eye";
                revealPassword.IconColor = passwordShown ? Teal : Muted;
                revealPassword.Invalidate();
                password.Focus();
            };
            revealPassword.MouseEnter += (sender, e) => { if (!passwordShown) { revealPassword.IconColor = Ink; revealPassword.Invalidate(); } };
            revealPassword.MouseLeave += (sender, e) => { if (!passwordShown) { revealPassword.IconColor = Muted; revealPassword.Invalidate(); } };
            var divider = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            divider.Paint += (sender, e) =>
            {
                using (var pen = new Pen(Theme.Line)) e.Graphics.DrawLine(pen, 0, 0, divider.Width, 0);
            };
            AddRow(inputs, divider, 8);
            auto.Text = "下次打开程序时自动连接";
            startWithWindows.Text = "开机时自动启动本工具";
            AddRow(inputs, auto, 42);
            AddRow(inputs, startWithWindows, 42);
            int requiredHeight = 0;
            foreach (RowStyle style in inputs.RowStyles)
                if (style.SizeType == SizeType.Absolute) requiredHeight += (int)style.Height;
            inputs.MinimumSize = new Size(0, requiredHeight);
            startWithWindows.CheckedChanged += (sender, e) => SyncStartupEntry();
            AddGap(form, 5);
            ConfigureAction(save, "保存配置", "save", false, 158);
            save.Font = Theme.Font(16, true);
            save.Dock = DockStyle.Fill;
            save.Margin = Padding.Empty;
            AddRow(form, save, 44);

            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent, Margin = Padding.Empty };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 208));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 106));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.Controls.Add(content, 1, 0);
            var hero = new HeroCard { Dock = DockStyle.Fill, Margin = Padding.Empty };
            content.Controls.Add(hero, 0, 0);
            status.Text = "等待连接";
            status.Font = Theme.Font(32, true);
            status.ForeColor = Color.White;
            status.BackColor = Color.Transparent;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.AutoEllipsis = true;
            detail.Font = Theme.Font(16);
            detail.ForeColor = Color.White;
            detail.BackColor = Color.Transparent;
            detail.TextAlign = ContentAlignment.TopLeft;
            detail.AutoEllipsis = true;
            ConfigureAction(connect, "连接网络", "wifi", true, 156);
            connect.Font = Theme.Font(16, true);
            ConfigureAction(cancel, "取消连接", "", false, 116);
            cancel.Visible = false;
            hero.Controls.AddRange(new Control[] { status, detail, connect, cancel });
            hero.Resize += (sender, e) =>
            {
                int inset = hero.Width < 740 ? 26 : 36;
                int top = Math.Max(18, (hero.Height - 153) / 2);
                int textWidth = Math.Max(260, hero.Width / 2 - inset - 6);
                status.Bounds = new Rectangle(inset - 4, top, textWidth, 46);
                detail.Bounds = new Rectangle(inset - 2, top + 51, textWidth, 48);
                connect.Location = new Point(inset, top + 105);
                cancel.Location = connect.Location;
            };

            var summary = new Card { Dock = DockStyle.Fill, Raised = true, Radius = 16, Margin = new Padding(0, 8, 0, 0), Padding = new Padding(14, 7, 14, 11) };
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty, BackColor = Color.White };
            metrics.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            Metric(metrics, 0, "user", "账号状态", "未认证", accountValue);
            Metric(metrics, 1, "globe", "网络类型", "校园网", networkValue);
            Metric(metrics, 2, "clock", "最近连接", "暂无记录", recentValue);
            summary.Controls.Add(metrics);
            content.Controls.Add(summary, 0, 1);

            Action fitWorkspace = () =>
            {
                int gutter = Math.Max(18, (root.ClientSize.Width - 1440) / 2);
                int top = Math.Max(6, (root.ClientSize.Height - 854) / 2);
                bool narrow = root.ClientSize.Width < 1190;
                root.Padding = new Padding(0, 0, 0, top + 12);
                bool shortWindow = root.ClientSize.Height < 718;
                int headerHeight = shortWindow ? 62 : 74;
                root.RowStyles[0].Height = headerHeight + top;
                body.Margin = new Padding(gutter, 0, gutter, 0);
                body.ColumnStyles[0].Width = Math.Max(342, Math.Min(426, (root.ClientSize.Width - gutter * 2) * 32 / 100));
                logo.Location = new Point(gutter + 4, top + 10);
                title.Location = new Point(gutter + 56, top + 6);
                navigation.Location = new Point(gutter + (int)body.ColumnStyles[0].Width + 4, top + 12);
                windowButtons.Location = new Point(header.Width - 146, 6);
                int side = narrow ? 22 : 30;
                config.Padding = shortWindow ? new Padding(side, 9, side, 16) : new Padding(side, 18, side, 28);
                int workspaceHeight = root.ClientSize.Height - 2 * top - headerHeight - 12;
                content.RowStyles[0].Height = Math.Max(192, Math.Min(248, workspaceHeight * .32f));
                content.RowStyles[1].Height = workspaceHeight < 680 ? 104 : 114;
            };
            root.SizeChanged += (sender, e) => fitWorkspace();
            fitWorkspace();

            var history = new Card { Dock = DockStyle.Fill, Raised = true, Radius = 16, Margin = new Padding(0, 8, 0, 0), Padding = new Padding(22, 10, 22, 14) };
            tabs.Dock = DockStyle.Fill;
            log.Dock = DockStyle.Fill; logTab.Controls.Add(log);
            browserTab.BackColor = Color.White;
            var placeholder = UiLabel("连接时将自动加载学校认证页面。\n\n如需验证码或选择运营商，可在此完成。", 14); placeholder.ForeColor = Muted; placeholder.Dock = DockStyle.Fill; placeholder.Padding = new Padding(22); browserTab.Controls.Add(placeholder);
            BuildNearbyPage();
            tabs.AddPage(nearbyTab, "wifi"); tabs.AddPage(logTab, "clock"); tabs.AddPage(browserTab, "globe"); tabs.SelectedTab = logTab;
            nearbyTab.VisibleChanged += async (sender, e) => { if (nearbyTab.Visible && !nearbyLoaded) await ScanNearbyAsync(); };
            history.Controls.Add(tabs); content.Controls.Add(history, 0, 2);

            save.Click += (sender, e) =>
            {
                try
                {
                    SaveCurrent(false);
                    WriteLog("配置已保存，密码已使用 Windows 加密。");
                }
                catch (Exception ex) { ShowFailure(ex); }
            };
            cancel.Click += (sender, e) => { if (operation != null) operation.Cancel(); }; connect.Click += async (sender, e) => await ConnectAsync();
            AcceptButton = connect;
        }
        void Navigation(ActionButton button, string text, string icon, bool selected)
        {
            button.Text = text; button.IconName = icon; button.Navigation = true; button.Selected = selected; button.Size = new Size(88, 38); button.Margin = new Padding(0, 0, 6, 0);
        }
        void SelectNav(ActionButton selected)
        {
            foreach (var button in new[] { navConnect, navSettings, navAbout }) { button.Selected = button == selected; button.Invalidate(); }
        }
        void ConfigureAction(ActionButton button, string text, string icon, bool primary, int width)
        {
            button.Text = text; button.IconName = icon; button.Primary = primary; button.Size = new Size(width, 43); button.Margin = new Padding(10, 0, 0, 0);
        }
        static void AddGap(TableLayoutPanel panel, int share = 1)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, share));
            panel.RowCount++;
        }

        void ConfigField(TableLayoutPanel form, string caption, TextBox box, Control trailing = null, string symbol = null)
        {
            var label = UiLabel(caption, 15, true);
            label.Dock = DockStyle.Fill;
            AddRow(form, label, 33);
            var holder = new Card
            {
                Dock = DockStyle.Fill, Fill = Theme.LightInset, Input = true,
                Padding = new Padding(symbol == null ? 12 : 40, 11, trailing == null ? 11 : 42, 9), Margin = Padding.Empty
            };
            box.AccessibleName = caption;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = holder.Fill;
            box.Font = Theme.Font(16);
            box.Dock = DockStyle.Fill;
            box.GotFocus += (sender, e) => holder.Invalidate();
            box.LostFocus += (sender, e) => holder.Invalidate();
            holder.Controls.Add(box);
            if (symbol != null)
            {
                var icon = new IconView { IconName = symbol, IconColor = Muted, Bounds = new Rectangle(12, 13, 18, 18) };
                icon.Click += (sender, e) => box.Focus();
                holder.Controls.Add(icon);
            }
            if (trailing != null)
            {
                holder.Controls.Add(trailing);
                trailing.BringToFront();
                EventHandler place = (sender, e) => trailing.Bounds = new Rectangle(holder.Width - 35, 11, 22, 22);
                holder.Resize += place;
                place(holder, EventArgs.Empty);
            }
            AddRow(form, holder, 44);
        }

        void Metric(TableLayoutPanel grid, int column, string icon, string caption, string value, Label output)
        {
            var cell = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            if (column > 0) cell.Paint += (sender, e) =>
            {
                using (var pen = new Pen(Theme.Line)) e.Graphics.DrawLine(pen, 0, 16, 0, cell.Height - 16);
            };
            var symbol = new Card { Radius = 13, Fill = Theme.Selected, Border = Theme.Selected, Size = new Size(42, 42) };
            symbol.Controls.Add(new IconView { IconName = icon, Bounds = new Rectangle(10, 10, 22, 22) });
            var label = UiLabel(caption, 14);
            label.ForeColor = Muted;
            output.Text = value;
            output.Font = Theme.Font(output == recentValue ? 16 : 18, true);
            output.ForeColor = Ink;
            output.BackColor = Color.Transparent;
            output.TextAlign = ContentAlignment.MiddleLeft;
            cell.Controls.AddRange(new Control[] { symbol, label, output });
            cell.Resize += (sender, e) =>
            {
                int left = cell.Width < 242 ? 10 : 22;
                int center = cell.Height / 2;
                symbol.Location = new Point(left, center - 21);
                int x = symbol.Right + 10;
                int width = Math.Max(1, cell.Width - x - 3);
                label.Bounds = new Rectangle(x, center - 26, width, 23);
                output.Bounds = new Rectangle(x, center - 3, width, 30);
            };
            grid.Controls.Add(cell, column, 0);
        }
        void ToggleMaximize() { WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; }
        // The registry is authoritative: only a real difference (on/off, or a stale
        // path left by an upgrade) triggers a write, so loading the state is quiet.
        void SyncStartupEntry()
        {
            if (!String.IsNullOrEmpty(screenshot) || syncingStartup) return;
            bool wanted = startWithWindows.Checked;
            syncingStartup = true;
            try
            {
                if (!(wanted ? Startup.IsCurrent() : !Startup.IsEnabled()))
                {
                    Startup.SetEnabled(wanted);
                    WriteLog(wanted ? "已设置开机自动启动。" : "已取消开机自动启动。");
                }
                if (wanted && Startup.IsDisabledByWindows())
                {
                    WriteLog("Windows 启动应用设置已禁用本工具，请在系统设置中启用。");
                    MessageBox.Show(this, "Windows 已禁用本工具的启动项。请打开 Windows 设置 → 应用 → 启动，启用“校园网一键连接”。", "开机自启动", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                ShowFailure(ex);
                try { startWithWindows.Checked = Startup.IsEnabled(); }
                catch (Exception) { }
            }
            finally { syncingStartup = false; }
        }
        void ShowAbout()
        {
            using (var dialog = new Form { Text = "关于校园网一键连接", Size = new Size(500, 310), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = Color.White, Font = Theme.Font(14) })
            {
                var title = UiLabel("校园网 · 一键连接", 23, true); title.Bounds = new Rectangle(26, 24, 420, 40); dialog.Controls.Add(title);
                var body = UiLabel("版本 " + BuildInfo.Version + " · Windows 桌面版\n\n连接已保存的校园 Wi-Fi，自动完成深澜认证。\n密码由 Windows 当前用户加密保存在本机。\n\n界面图标来自 Ant Design Icons（MIT 许可）", 13); body.Bounds = new Rectangle(26, 77, 430, 150); dialog.Controls.Add(body);
                var close = new ActionButton { Text = "知道了", Primary = true, Bounds = new Rectangle(340, 226, 112, 35), DialogResult = DialogResult.OK }; dialog.Controls.Add(close); dialog.AcceptButton = close;
                if (Theme.Dark) ApplyColors(dialog, true);
                dialog.ShowDialog(this);
                ForgetColors(dialog);
            }
        }
    }
}
