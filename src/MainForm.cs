using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("T0ptimizer")]
[assembly: System.Reflection.AssemblyProduct("T0ptimizer")]
[assembly: System.Reflection.AssemblyDescription("Windows 10/11 Optimization Utility")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 T0ptimizer")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace T0ptimizer
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) =>
                MessageBox.Show(e.Exception.Message, "T0ptimizer", MessageBoxButtons.OK, MessageBoxIcon.Error);

            if (args.Length > 0 && args[0] == "--selftest")
            {
                string log;
                try
                {
                    using (var f = new MainForm()) log = f.SelfTest();
                }
                catch (Exception ex) { log = "FAIL\r\n" + ex; }
                File.WriteAllText(args.Length > 1 ? args[1] : "selftest.log", log, Encoding.UTF8);
                return log.StartsWith("OK") ? 0 : 1;
            }

            Application.Run(new MainForm());
            return 0;
        }
    }

    class MainForm : Form
    {
        // key, glyph, titleEn, descEn, titleVi, descVi
        static readonly string[,] Pages =
        {
            { "home",    "\uE80F", "Overview",        "System information and quick actions",                                              "Tổng quan",         "Thông tin hệ thống và các thao tác nhanh" },
            { "basic",   "\uE73E", "Basic",           "Safe, everyday tweaks suitable for everyone",                                       "Cơ bản",            "Những tinh chỉnh an toàn, dễ hiểu cho mọi người dùng" },
            { "perf",    "\uE945", "Performance",     "Boost responsiveness and smoother gaming",                                          "Hiệu năng",         "Tăng tốc độ phản hồi và chơi game mượt hơn" },
            { "privacy", "\uE72E", "Privacy",         "Limit Windows data collection and built-in ads",                                    "Quyền riêng tư",    "Hạn chế Windows thu thập dữ liệu và hiển thị quảng cáo" },
            { "net",     "\uE774", "Network",         "Optimize Internet settings and reduce latency",                                     "Mạng",              "Tối ưu kết nối Internet và giảm độ trễ" },
            { "ui",      "\uE771", "Appearance",      "Customize taskbar, context menu, and File Explorer",                                "Giao diện",         "Tùy chỉnh thanh tác vụ, menu chuột phải và File Explorer" },
            { "adv",     "\uE90F", "Advanced",        "System services and deep options — for users who understand the trade-offs",        "Nâng cao",          "Dịch vụ hệ thống và tùy chọn chuyên sâu — dành cho người dùng đã hiểu rõ" },
            { "clean",   "\uE74D", "Cleanup & Tools", "Free up disk space and launch helpful repair utilities",                            "Dọn dẹp & Công cụ", "Giải phóng dung lượng ổ đĩa và các công cụ sửa lỗi hữu ích" },
        };

        readonly List<Tweak> tweaks;
        readonly List<NavButton> navs = new List<NavButton>();
        Panel side, main, header, statusBar, themeRow;
        DBFlow flow;
        Label lblTitle, lblSub, lblStatus, langLbl, langIcon, themeLbl, themeIcon, verLbl;
        LogoControl logo;
        SearchBox search;
        LangSelector langSel;
        ToggleSwitch themeSw;
        FlatBtn btnExplorer;
        string curPage = "home", lastPage = "home", pageDesc = "";
        bool suppressSearch, defaultStatus = true;

        public MainForm()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) UI.S = g.DpiX / 96f;
            UI.InitFonts();

            string savedLang = Reg.Get("HKCU", Reg.AppKey, "Lang") as string;
            Lang.Code = savedLang == "vi" ? "vi" : "en";

            string pref = Reg.Get("HKCU", Reg.AppKey, "Theme") as string;
            bool dark = pref != null ? pref == "dark" : !Reg.Match(Reg.Get("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme"), 1);
            Theme.Cur = dark ? Theme.Dark() : Theme.Light();
            tweaks = Catalog.Build();

            Text = "T0ptimizer — Windows 10 / 11 Optimizer";
            AutoScaleMode = AutoScaleMode.None;
            Font = UI.FBody;
            ClientSize = UI.Sz(1200, 760);
            MinimumSize = UI.Sz(980, 650);
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildLayout();
            ApplyTheme();
        }

        // ------------------------------------------------------------------ layout
        void BuildLayout()
        {
            side = new Panel { Dock = DockStyle.Left, Width = UI.Sc(252) };
            main = new Panel { Dock = DockStyle.Fill };
            Controls.Add(main);
            Controls.Add(side);

            // ---- sidebar
            logo = new LogoControl { Location = new Point(UI.Sc(18), UI.Sc(16)), Size = new Size(side.Width - UI.Sc(28), UI.Sc(50)) };
            side.Controls.Add(logo);
            side.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Cur.Border)) e.Graphics.DrawLine(pen, side.Width - 1, 0, side.Width - 1, side.Height);
            };

            int y = UI.Sc(80);
            for (int i = 0; i < Pages.GetLength(0); i++)
            {
                var nb = new NavButton
                {
                    Key = Pages[i, 0], Glyph = Pages[i, 1], Text = Pages[i, Lang.IsVi ? 4 : 2],
                    Location = new Point(UI.Sc(12), y), Size = new Size(side.Width - UI.Sc(24), UI.Sc(40))
                };
                nb.Click += (s, e) => NavTo(((NavButton)s).Key);
                navs.Add(nb);
                side.Controls.Add(nb);
                y += UI.Sc(44);
            }

            themeRow = new Panel { Dock = DockStyle.Bottom, Height = UI.Sc(142) };
            side.Controls.Add(themeRow);
            themeRow.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Cur.Border)) e.Graphics.DrawLine(pen, UI.Sc(16), 0, themeRow.Width - UI.Sc(16), 0);
            };

            langIcon = new Label { Font = UI.FIcon, Text = "\uE774", AutoSize = false, Size = UI.Sz(24, 22), TextAlign = ContentAlignment.MiddleCenter, Location = new Point(UI.Sc(18), UI.Sc(10)) };
            langLbl = new Label { Font = UI.FBody, AutoSize = true, Location = new Point(UI.Sc(46), UI.Sc(12)) };
            langSel = new LangSelector { Location = new Point(UI.Sc(16), UI.Sc(34)), Size = new Size(side.Width - UI.Sc(32), UI.Sc(30)) };
            langSel.Changed += (s, e) =>
            {
                try { Reg.Set("HKCU", Reg.AppKey, "Lang", Lang.Code, RegistryValueKind.String); } catch { }
                ApplyTheme();
            };

            themeIcon = new Label { Font = UI.FIcon, AutoSize = false, Size = UI.Sz(28, 26), TextAlign = ContentAlignment.MiddleCenter, Location = new Point(UI.Sc(16), UI.Sc(76)) };
            themeLbl = new Label { Font = UI.FNav, AutoSize = true, Location = new Point(UI.Sc(48), UI.Sc(78)) };
            themeSw = new ToggleSwitch { Size = UI.Sz(46, 24), Location = new Point(side.Width - UI.Sc(16) - UI.Sc(46), UI.Sc(77)) };
            themeSw.SetInstant(Theme.Cur.IsDark);
            themeSw.Toggled += (s, e) =>
            {
                Theme.Cur = themeSw.Checked ? Theme.Dark() : Theme.Light();
                try { Reg.Set("HKCU", Reg.AppKey, "Theme", themeSw.Checked ? "dark" : "light", RegistryValueKind.String); } catch { }
                ApplyTheme();
            };

            verLbl = new Label
            {
                Font = UI.FBody, AutoSize = true, Location = new Point(UI.Sc(18), UI.Sc(112))
            };

            themeRow.Controls.Add(langIcon);
            themeRow.Controls.Add(langLbl);
            themeRow.Controls.Add(langSel);
            themeRow.Controls.Add(themeIcon);
            themeRow.Controls.Add(themeLbl);
            themeRow.Controls.Add(themeSw);
            themeRow.Controls.Add(verLbl);

            // ---- main area
            flow = new DBFlow
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true,
                Padding = new Padding(UI.Sc(32), UI.Sc(4), UI.Sc(32), UI.Sc(24))
            };
            header = new Panel { Dock = DockStyle.Top, Height = UI.Sc(92) };
            statusBar = new Panel { Dock = DockStyle.Bottom, Height = UI.Sc(44) };
            main.Controls.Add(flow);
            main.Controls.Add(header);
            main.Controls.Add(statusBar);
            flow.Resize += (s, e) => ResizeCards();

            lblTitle = new Label { Font = UI.FPage, AutoSize = true, Location = new Point(UI.Sc(30), UI.Sc(16)), UseMnemonic = false };
            lblSub = new Label { Font = UI.FBody, AutoSize = true, Location = new Point(UI.Sc(33), UI.Sc(56)), UseMnemonic = false };
            search = new SearchBox { Size = UI.Sz(290, 38) };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            header.Controls.Add(search);
            search.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            header.Layout += (s, e) => search.Location = new Point(header.Width - search.Width - UI.Sc(32), UI.Sc(24));
            search.Box.TextChanged += (s, e) => OnSearch();

            lblStatus = new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = UI.FBody, AutoEllipsis = true,
                Padding = new Padding(UI.Sc(30), 0, UI.Sc(8), 0), UseMnemonic = false
            };
            btnExplorer = new FlatBtn { Size = UI.Sz(180, 30), Visible = false };
            btnExplorer.Click += async (s, e) =>
            {
                btnExplorer.Enabled = false;
                SetStatus(Lang.S("Restarting Windows Explorer...", "Đang khởi động lại Windows Explorer..."), null);
                await Task.Run(() => Sys.RestartExplorer());
                btnExplorer.Enabled = true;
                btnExplorer.Visible = false;
                SetStatus(Lang.S("Windows Explorer restarted.", "Đã khởi động lại Windows Explorer."), Theme.Cur.Ok);
            };
            statusBar.Controls.Add(lblStatus);
            statusBar.Controls.Add(btnExplorer);
            statusBar.Layout += (s, e) => btnExplorer.Location = new Point(statusBar.Width - btnExplorer.Width - UI.Sc(24), (statusBar.Height - btnExplorer.Height) / 2);
            btnExplorer.BringToFront();
            statusBar.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Cur.Border)) e.Graphics.DrawLine(pen, 0, 0, statusBar.Width, 0);
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SetDarkTitle(Theme.Cur.IsDark);
        }

        void SetDarkTitle(bool dark)
        {
            if (!IsHandleCreated) return;
            try
            {
                int v = dark ? 1 : 0;
                if (Native.DwmSetWindowAttribute(Handle, 20, ref v, 4) != 0)
                    Native.DwmSetWindowAttribute(Handle, 19, ref v, 4);
            }
            catch { }
        }

        void ApplyTheme()
        {
            var th = Theme.Cur;
            Text = Lang.S("T0ptimizer — Windows 10 / 11 Optimizer", "T0ptimizer — Tối ưu Windows 10 / 11");
            BackColor = th.Bg;
            side.BackColor = th.Side;
            themeRow.BackColor = th.Side;
            foreach (Control c in side.Controls) c.BackColor = th.Side;
            foreach (Control c in themeRow.Controls) c.BackColor = th.Side;
            main.BackColor = th.Bg;
            header.BackColor = th.Bg;
            flow.BackColor = th.Bg;
            statusBar.BackColor = th.Side;
            lblStatus.BackColor = th.Side;
            btnExplorer.BackColor = th.Side;
            btnExplorer.Text = Lang.S("Restart Explorer", "Khởi động lại Explorer");
            lblTitle.ForeColor = th.Text;
            lblSub.ForeColor = th.Sub;
            lblStatus.ForeColor = th.Sub;
            langIcon.ForeColor = th.Sub;
            langLbl.ForeColor = th.Sub;
            langLbl.Text = Lang.S("Language", "Ngôn ngữ");
            themeLbl.ForeColor = th.Text;
            themeLbl.Text = Lang.S("Dark mode", "Chế độ tối");
            themeIcon.ForeColor = th.Sub;
            themeIcon.Text = th.IsDark ? "\uE708" : "\uE706";
            if (themeSw.Checked != th.IsDark) themeSw.SetInstant(th.IsDark);
            verLbl.ForeColor = th.Sub;
            verLbl.Text = Lang.S("Version 1.0  •  ", "Phiên bản 1.0  •  ") + (Sys.IsWin11() ? "Windows 11" : "Windows 10");
            if (defaultStatus)
            {
                lblStatus.Text = Lang.S(
                    "Ready. Tip: create a system restore point before applying tweaks.",
                    "Sẵn sàng. Mẹo: hãy tạo điểm khôi phục hệ thống trước khi tối ưu.");
            }

            search.ApplyTheme();
            search.UpdateCue(Lang.S("Search tweaks...", "Tìm kiếm tweak..."));

            for (int i = 0; i < navs.Count; i++)
            {
                navs[i].Text = Pages[i, Lang.IsVi ? 4 : 2];
                navs[i].Invalidate();
            }
            langSel.Invalidate();
            logo.Invalidate();
            side.Invalidate(true);
            statusBar.Invalidate(true);
            SetDarkTitle(th.IsDark);
            if (curPage == "search") ShowSearch(search.Box.Text.Trim()); else ShowPage(curPage);
        }

        void SetStatus(string msg, Color? c)
        {
            defaultStatus = false;
            lblStatus.Text = msg;
            lblStatus.ForeColor = c ?? Theme.Cur.Sub;
        }

        // ------------------------------------------------------------------ pages
        void NavTo(string key)
        {
            if (search.Box.Text.Length > 0)
            {
                suppressSearch = true;
                search.Box.Text = "";
                suppressSearch = false;
            }
            ShowPage(key);
        }

        void ClearFlow()
        {
            flow.AutoScrollPosition = Point.Empty;
            var old = flow.Controls.Cast<Control>().ToList();
            flow.Controls.Clear();
            foreach (var c in old) c.Dispose();
        }

        void ShowPage(string key)
        {
            curPage = key;
            lastPage = key;
            int idx = 0;
            for (int i = 0; i < Pages.GetLength(0); i++) if (Pages[i, 0] == key) idx = i;
            foreach (var n in navs) { n.Selected = n.Key == key; n.Invalidate(); }
            lblTitle.Text = Pages[idx, Lang.IsVi ? 4 : 2];
            pageDesc = Pages[idx, Lang.IsVi ? 5 : 3];

            flow.SuspendLayout();
            ClearFlow();
            if (key == "home") BuildHome();
            else if (key == "clean") BuildClean();
            else foreach (var t in tweaks.Where(x => x.Cat == key)) AddTweakCard(t);
            ResizeCards();
            flow.ResumeLayout(true);
            UpdateSubtitle();
        }

        void OnSearch()
        {
            if (suppressSearch) return;
            string q = search.Box.Text.Trim();
            if (q.Length >= 2) ShowSearch(q);
            else if (curPage == "search") ShowPage(lastPage);
        }

        void ShowSearch(string q)
        {
            curPage = "search";
            foreach (var n in navs) { n.Selected = false; n.Invalidate(); }
            lblTitle.Text = Lang.S("Search results", "Kết quả tìm kiếm");
            string nq = Sys.Norm(q);
            var found = tweaks.Where(t => Sys.Norm(t.Name).Contains(nq) || Sys.Norm(t.Desc).Contains(nq)).ToList();
            pageDesc = Lang.S(
                "Found " + found.Count + " tweak(s) for \"" + q + "\"",
                "Tìm thấy " + found.Count + " tweak cho \"" + q + "\"");
            flow.SuspendLayout();
            ClearFlow();
            if (found.Count == 0)
                flow.Controls.Add(new SectionLabel(Lang.S(
                    "No matching tweaks found. Try another keyword.",
                    "Không tìm thấy tweak nào phù hợp. Hãy thử từ khóa khác.")));
            foreach (var t in found) AddTweakCard(t);
            ResizeCards();
            flow.ResumeLayout(true);
            UpdateSubtitle();
        }

        void UpdateSubtitle()
        {
            var cards = flow.Controls.OfType<TweakCard>().ToList();
            if (cards.Count > 0 && curPage != "search")
                lblSub.Text = pageDesc + Lang.S("      •      Enabled ", "      •      Đang bật ") + cards.Count(c => c.Switch.Checked) + "/" + cards.Count;
            else
                lblSub.Text = pageDesc;
        }

        void ResizeCards()
        {
            int w = flow.ClientSize.Width - flow.Padding.Horizontal - (flow.VerticalScroll.Visible ? 0 : SystemInformation.VerticalScrollBarWidth);
            if (w < UI.Sc(400)) w = UI.Sc(400);
            flow.SuspendLayout();
            foreach (Control c in flow.Controls)
            {
                var ic = c as ICard;
                if (ic != null) ic.SetWidth(w); else c.Width = w;
            }
            flow.ResumeLayout(true);
        }

        void AddTweakCard(Tweak t)
        {
            var card = new TweakCard(t);
            card.Switch.Toggled += (s, e) => ToggleTweak(card, card.Switch.Checked);
            flow.Controls.Add(card);
        }

        async void ToggleTweak(TweakCard card, bool target)
        {
            var t = card.Tweak;
            if (target && t.Risky)
            {
                string warnBody = Lang.IsVi
                    ? "\"" + t.Name + "\" là tùy chọn cần cân nhắc:\n\n" + t.Desc + "\n\nBạn có chắc muốn bật không?"
                    : "\"" + t.Name + "\" is a sensitive option:\n\n" + t.Desc + "\n\nAre you sure you want to enable it?";
                var r = MessageBox.Show(this, warnBody, Lang.S("Confirm", "Xác nhận"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) { card.Switch.Checked = false; return; }
            }
            card.Switch.Enabled = false;
            SetStatus((target ? Lang.S("Enabling: ", "Đang bật: ") : Lang.S("Disabling: ", "Đang tắt: ")) + t.Name + "...", null);
            string err = null;
            await Task.Run(() =>
            {
                try
                {
                    if (target) t.On(); else t.Off();
                    Native.Broadcast();
                }
                catch (UnauthorizedAccessException)
                {
                    err = Lang.S("Access denied. Please run T0ptimizer as Administrator.", "Không có quyền thay đổi. Hãy chạy ứng dụng bằng quyền Administrator.");
                }
                catch (System.Security.SecurityException)
                {
                    err = Lang.S("Access denied. Please run T0ptimizer as Administrator.", "Không có quyền thay đổi. Hãy chạy ứng dụng bằng quyền Administrator.");
                }
                catch (Exception ex) { err = ex.Message; }
            });
            if (card.IsDisposed)
            {
                SetStatus(
                    err == null ? Lang.S("Applied: ", "Đã áp dụng: ") + t.Name : Lang.S("Error: ", "Lỗi: ") + err,
                    err == null ? Theme.Cur.Ok : Theme.Cur.Danger);
                return;
            }
            card.Switch.Enabled = true;
            if (err != null)
            {
                card.Switch.Checked = !target;
                SetStatus(Lang.S("Failed to apply \"", "Lỗi khi áp dụng \"") + t.Name + "\": " + err, Theme.Cur.Danger);
                UpdateSubtitle();
                return;
            }
            string msg = (target ? Lang.S("✔ Enabled: ", "✔ Đã bật: ") : Lang.S("✔ Disabled: ", "✔ Đã tắt: ")) + t.Name;
            if (t.Restart == RestartKind.Explorer)
            {
                msg += Lang.S("  —  click \"Restart Explorer\" to apply changes.", "  —  bấm \"Khởi động lại Explorer\" để thấy thay đổi.");
                btnExplorer.Visible = true;
            }
            else if (t.Restart == RestartKind.Reboot)
            {
                msg += Lang.S("  —  restart your PC for this change to take effect.", "  —  thay đổi có hiệu lực sau khi khởi động lại máy.");
            }
            SetStatus(msg, Theme.Cur.Ok);
            UpdateSubtitle();
        }

        ActionCard AddAction(string glyph, string title, string desc, string btn, Func<string> work, string confirm = null, bool refresh = false)
        {
            var card = new ActionCard(glyph, title, desc, btn);
            card.Btn.Click += async (s, e) =>
            {
                if (confirm != null && MessageBox.Show(this, confirm, Lang.S("Confirm", "Xác nhận"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                string old = card.Btn.Text;
                card.Btn.Enabled = false;
                card.Btn.Text = Lang.S("Running...", "Đang chạy...");
                SetStatus(title + Lang.S(": running, please wait...", ": đang thực hiện, vui lòng chờ..."), null);
                string res = null;
                await Task.Run(() =>
                {
                    try { res = work(); }
                    catch (Exception ex) { res = Lang.S("Error: ", "Lỗi: ") + ex.Message; }
                });
                if (!card.IsDisposed) { card.Btn.Enabled = true; card.Btn.Text = old; }
                bool isErr = res != null && (res.StartsWith("Error") || res.StartsWith("Lỗi"));
                SetStatus(res, isErr ? Theme.Cur.Danger : Theme.Cur.Ok);
                if (refresh && curPage == "home") ShowPage("home");
            };
            flow.Controls.Add(card);
            return card;
        }

        void BuildHome()
        {
            flow.Controls.Add(new HeroCard(
                Lang.S("Welcome to T0ptimizer!", "Chào mừng đến với T0ptimizer!"),
                Lang.S(
                    "Toggle any tweak on or off — each item includes a plain-English explanation below it. " +
                    "Every change can be reverted anytime by flipping the switch back off. Create a restore point before you start.",
                    "Bật/tắt từng tweak bằng công tắc — mỗi tweak đều có giải thích ngắn gọn bên dưới. " +
                    "Mọi thay đổi đều có thể hoàn tác bằng cách tắt công tắc. Nên tạo điểm khôi phục trước khi bắt đầu.")));

            flow.Controls.Add(new SectionLabel(Lang.S("System information", "Thông tin hệ thống")));
            var sp = new StatsPanel();
            string unknown = Lang.S("Unknown", "Không xác định");
            string cpu = ((Reg.Get("HKLM", @"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString") as string) ?? unknown).Trim();
            var m = new Native.MEMORYSTATUSEX();
            string ram = unknown;
            if (Native.GlobalMemoryStatusEx(m))
                ram = string.Format(Lang.S("{0:0.0} GB  •  {1}% in use", "{0:0.0} GB  •  đang dùng {1}%"), m.ullTotalPhys / 1073741824.0, m.dwMemoryLoad);
            string disk = unknown;
            try
            {
                var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                disk = Lang.S("Free ", "Trống ") + Sys.FmtBytes(d.AvailableFreeSpace) + " / " + Sys.FmtBytes(d.TotalSize);
            }
            catch { }
            var up = TimeSpan.FromMilliseconds(Native.GetTickCount64());
            int on = tweaks.Count(t => t.SafeCheck());

            sp.Add(new StatTile("\uE770", Lang.S("Operating System  (build ", "Hệ điều hành  (build ") + Sys.Build() + ")", Sys.OsName()));
            sp.Add(new StatTile("\uE9D9", Lang.S("Processor (" + Environment.ProcessorCount + " threads)", "Bộ xử lý (" + Environment.ProcessorCount + " luồng)"), cpu));
            sp.Add(new StatTile("\uE7F4", Lang.S("Memory (RAM)", "Bộ nhớ RAM"), ram));
            sp.Add(new StatTile("\uEDA2", Lang.S("System Drive", "Ổ đĩa hệ thống"), disk));
            sp.Add(new StatTile("\uE823", Lang.S("Uptime", "Thời gian hoạt động"),
                string.Format(Lang.S("{0}d {1}h {2}m", "{0} ngày {1} giờ {2} phút"), up.Days, up.Hours, up.Minutes)));
            sp.Add(new StatTile("\uE73E", Lang.S("Enabled tweaks", "Tweak đang bật"), on + " / " + tweaks.Count));
            flow.Controls.Add(sp);

            flow.Controls.Add(new SectionLabel(Lang.S("Quick actions", "Thao tác nhanh")));
            AddAction("\uE81C",
                Lang.S("Create a system restore point", "Tạo điểm khôi phục hệ thống"),
                Lang.S("Saves your current Windows state. If anything goes wrong, you can roll back using System Restore.",
                       "Lưu lại trạng thái hiện tại của Windows. Nếu có sự cố, bạn có thể quay về thời điểm này qua System Restore."),
                Lang.S("Create now", "Tạo ngay"), Sys.CreateRestorePoint);
            AddAction("\uE945",
                Lang.S("Apply recommended tweaks", "Áp dụng các tweak khuyến nghị"),
                Lang.S("Enables all tweaks labeled \"Recommended\" in one click — safe defaults suitable for most PCs.",
                       "Bật một lần tất cả tweak có nhãn \"Khuyến nghị\" — an toàn, phù hợp với hầu hết mọi người."),
                Lang.S("Apply all", "Áp dụng"), () =>
                {
                    int n = 0, fail = 0;
                    foreach (var t in tweaks.Where(x => x.Rec))
                    {
                        try { if (!t.SafeCheck()) { t.On(); n++; } } catch { fail++; }
                    }
                    Native.Broadcast();
                    return Lang.S(
                        "Applied " + n + " recommended tweak(s)" + (fail > 0 ? " (" + fail + " failed)" : "") + ". Restart your PC for all changes to take effect.",
                        "Đã áp dụng " + n + " tweak khuyến nghị" + (fail > 0 ? " (" + fail + " lỗi)" : "") + ". Hãy khởi động lại máy để mọi thay đổi có hiệu lực.");
                }, Lang.S("Enable all recommended tweaks?", "Bật tất cả các tweak được khuyến nghị?"), true);
            AddAction("\uE7A7",
                Lang.S("Revert all tweaks", "Hoàn tác tất cả tweak"),
                Lang.S("Turns off every active tweak and restores settings back to Windows defaults.",
                       "Tắt toàn bộ tweak đang bật, đưa các thiết lập về mặc định của Windows."),
                Lang.S("Revert all", "Hoàn tác"), () =>
                {
                    int n = 0, fail = 0;
                    foreach (var t in tweaks)
                    {
                        try { if (t.SafeCheck()) { t.Off(); n++; } } catch { fail++; }
                    }
                    Native.Broadcast();
                    return Lang.S(
                        "Reverted " + n + " tweak(s)" + (fail > 0 ? " (" + fail + " failed)" : "") + ". Please restart your PC.",
                        "Đã hoàn tác " + n + " tweak" + (fail > 0 ? " (" + fail + " lỗi)" : "") + ". Hãy khởi động lại máy.");
                }, Lang.S("Disable all active tweaks and restore defaults?", "Tắt tất cả các tweak đang bật và đưa về mặc định?"), true).Btn.Secondary = true;
        }

        void BuildClean()
        {
            string win = Sys.WinDir;
            AddAction("\uE7C3",
                Lang.S("Clear temporary files", "Xóa tệp tạm"),
                Lang.S("Deletes temporary files inside your user and Windows Temp folders. Files currently in use are safely skipped.",
                       "Xóa các tệp tạm trong thư mục Temp của bạn và của Windows. An toàn — tệp đang được dùng sẽ tự bỏ qua."),
                Lang.S("Clean now", "Dọn ngay"), () =>
                {
                    long a = Sys.CleanDir(Path.GetTempPath()) + Sys.CleanDir(Path.Combine(win, "Temp"));
                    return Lang.S("Temporary files cleaned — freed ", "Đã dọn tệp tạm, giải phóng ") + Sys.FmtBytes(a) + ".";
                });
            AddAction("\uE74D",
                Lang.S("Empty Recycle Bin", "Làm trống Thùng rác"),
                Lang.S("Permanently deletes everything in the Recycle Bin across all drives.",
                       "Xóa vĩnh viễn mọi thứ trong Thùng rác trên tất cả các ổ đĩa."),
                Lang.S("Empty", "Làm trống"), () =>
                {
                    Native.SHEmptyRecycleBin(IntPtr.Zero, null, 0x7);
                    return Lang.S("Recycle Bin emptied.", "Đã làm trống Thùng rác.");
                }, Lang.S("Permanently delete all files in the Recycle Bin?", "Xóa vĩnh viễn toàn bộ tệp trong Thùng rác?"));
            AddAction("\uE895",
                Lang.S("Clear Windows Update cache", "Xóa bộ nhớ đệm Windows Update"),
                Lang.S("Removes downloaded update installers that have finished installing. Often frees hundreds of MB to several GB.",
                       "Xóa các bản cập nhật đã tải về và đã cài xong. Thường giải phóng từ vài trăm MB đến vài GB."),
                Lang.S("Clean now", "Dọn ngay"), () =>
                {
                    Sys.Code("net.exe", "stop wuauserv /y");
                    Sys.Code("net.exe", "stop bits /y");
                    long a = Sys.CleanDir(Path.Combine(win, @"SoftwareDistribution\Download"));
                    Sys.Code("net.exe", "start bits");
                    Sys.Code("net.exe", "start wuauserv");
                    return Lang.S("Windows Update cache cleared — freed ", "Đã xóa bộ nhớ đệm Windows Update, giải phóng ") + Sys.FmtBytes(a) + ".";
                });
            AddAction("\uE8B9",
                Lang.S("Clear thumbnail cache", "Xóa bộ nhớ đệm hình thu nhỏ"),
                Lang.S("Removes cached preview thumbnails. Useful when icons or image previews display incorrectly.",
                       "Xóa ảnh xem trước của tệp. Hữu ích khi hình thu nhỏ bị lỗi hoặc hiển thị sai."),
                Lang.S("Clean now", "Dọn ngay"), () =>
                {
                    long a = Sys.CleanDir(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer"), "thumbcache_*.db");
                    return Lang.S(
                        "Thumbnail cache cleared — freed " + Sys.FmtBytes(a) + " (files in use were skipped).",
                        "Đã xóa bộ nhớ đệm hình thu nhỏ, giải phóng " + Sys.FmtBytes(a) + " (một số tệp đang dùng được bỏ qua).");
                });
            AddAction("\uE774",
                Lang.S("Flush DNS cache", "Xóa bộ nhớ đệm DNS"),
                Lang.S("Refreshes cached website IP lookups. Helpful when a website fails to load or points to an old address.",
                       "Làm mới danh sách địa chỉ trang web đã lưu. Hữu ích khi không vào được một trang web nào đó."),
                Lang.S("Flush DNS", "Thực hiện"), () =>
                {
                    Sys.Code("ipconfig.exe", "/flushdns");
                    return Lang.S("DNS cache flushed.", "Đã xóa bộ nhớ đệm DNS.");
                });
            AddAction("\uE839",
                Lang.S("Reset network stack", "Đặt lại cấu hình mạng"),
                Lang.S("Resets Winsock and TCP/IP back to defaults. Use when your connection is unstable or stuck without Internet.",
                       "Đặt lại Winsock và TCP/IP về mặc định. Dùng khi mạng chập chờn, không vào được Internet dù đã kết nối."),
                Lang.S("Reset", "Đặt lại"), () =>
                {
                    Sys.Code("netsh.exe", "winsock reset");
                    Sys.Code("netsh.exe", "int ip reset");
                    Sys.Code("ipconfig.exe", "/flushdns");
                    return Lang.S("Network stack reset. Please restart your PC to finish.", "Đã đặt lại cấu hình mạng. Hãy khởi động lại máy để hoàn tất.");
                }, Lang.S("Reset network configuration? You will need to restart your PC afterward.", "Đặt lại cấu hình mạng? Bạn sẽ cần khởi động lại máy sau đó."));
            AddAction("\uE90F",
                Lang.S("Scan & repair system files (SFC)", "Kiểm tra và sửa tệp hệ thống (SFC)"),
                Lang.S("Opens Command Prompt to scan for corrupted Windows system files and repair them. Usually takes 5–15 minutes.",
                       "Mở cửa sổ quét các tệp hệ thống Windows bị hỏng và tự động sửa chữa. Quá trình mất khoảng 5–15 phút."),
                Lang.S("Open tool", "Mở công cụ"), () =>
                {
                    Process.Start(new ProcessStartInfo("cmd.exe", "/k sfc /scannow") { UseShellExecute = true });
                    return Lang.S("SFC window opened. Please wait for the scan to finish.", "Đã mở cửa sổ SFC. Vui lòng chờ quá trình quét hoàn tất.");
                });
            AddAction("\uEDA2",
                Lang.S("Disk Cleanup", "Dọn dẹp ổ đĩa (Disk Cleanup)"),
                Lang.S("Launches Windows' built-in Disk Cleanup tool to remove extra system files safely.",
                       "Mở công cụ dọn dẹp tích hợp của Windows để xóa thêm các tệp hệ thống không cần thiết."),
                Lang.S("Open tool", "Mở công cụ"), () =>
                {
                    Process.Start(new ProcessStartInfo("cleanmgr.exe") { UseShellExecute = true });
                    return Lang.S("Disk Cleanup opened.", "Đã mở Disk Cleanup.");
                });
            AddAction("\uE9D9",
                Lang.S("Manage startup apps", "Quản lý ứng dụng khởi động cùng Windows"),
                Lang.S("Opens Task Manager on the Startup tab so you can disable apps that slow down boot time.",
                       "Mở Task Manager ở thẻ Startup để tắt bớt ứng dụng tự chạy khi mở máy — cách hiệu quả nhất giúp máy khởi động nhanh."),
                Lang.S("Open tool", "Mở công cụ"), () =>
                {
                    Process.Start(new ProcessStartInfo("taskmgr.exe", "/0 /startup") { UseShellExecute = true });
                    return Lang.S("Task Manager opened.", "Đã mở Task Manager.");
                });
            AddAction("\uE777",
                Lang.S("Restart File Explorer", "Khởi động lại File Explorer"),
                Lang.S("Restarts the taskbar and File Explorer to apply appearance changes without rebooting your PC.",
                       "Khởi động lại thanh tác vụ và File Explorer để áp dụng các thay đổi giao diện mà không cần khởi động lại máy."),
                Lang.S("Restart", "Khởi động lại"), () =>
                {
                    Sys.RestartExplorer();
                    return Lang.S("Windows Explorer restarted.", "Đã khởi động lại Windows Explorer.");
                });
            AddAction("\uE81C",
                Lang.S("Create a system restore point", "Tạo điểm khôi phục hệ thống"),
                Lang.S("Saves your current Windows state so you can roll back if anything goes wrong.",
                       "Lưu lại trạng thái hiện tại của Windows để có thể quay lại nếu xảy ra sự cố."),
                Lang.S("Create now", "Tạo ngay"), Sys.CreateRestorePoint);
        }

        // ------------------------------------------------------------------ self test (dev only)
        public string SelfTest()
        {
            var sb = new StringBuilder();
            if (tweaks.Count != 59) return "FAIL: expected 59 tweaks, got " + tweaks.Count;
            foreach (var t in tweaks)
            {
                if (string.IsNullOrWhiteSpace(t.NameEn) || string.IsNullOrWhiteSpace(t.DescEn) ||
                    string.IsNullOrWhiteSpace(t.NameVi) || string.IsNullOrWhiteSpace(t.DescVi))
                    return "FAIL: missing localized text for tweak in cat=" + t.Cat;
            }

            var h = Handle;
            Show();
            foreach (string lc in new[] { "en", "vi" })
            {
                Lang.Code = lc;
                foreach (bool dark in new[] { true, false })
                {
                    Theme.Cur = dark ? Theme.Dark() : Theme.Light();
                    ApplyTheme();
                    for (int i = 0; i < Pages.GetLength(0); i++)
                    {
                        ShowPage(Pages[i, 0]);
                        Application.DoEvents();
                        sb.AppendLine(lc + " " + (dark ? "dark " : "light ") + Pages[i, 0] + ": " + flow.Controls.Count + " controls, sub=" + lblSub.Text);
                        bool save = (lc == "en" && dark && (Pages[i, 0] == "home" || Pages[i, 0] == "perf")) ||
                                    (lc == "en" && !dark && (Pages[i, 0] == "perf" || Pages[i, 0] == "basic")) ||
                                    (lc == "vi" && dark && (Pages[i, 0] == "home" || Pages[i, 0] == "basic")) ||
                                    (lc == "vi" && !dark && Pages[i, 0] == "clean");
                        if (save)
                        {
                            using (var bmp = new Bitmap(Width, Height))
                            {
                                DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
                                bmp.Save(Path.Combine(Environment.CurrentDirectory, "t0_" + lc + "_" + (dark ? "dark_" : "light_") + Pages[i, 0] + ".png"));
                            }
                        }
                    }
                }
            }

            Lang.Code = "en";
            ApplyTheme();
            search.Box.Text = "network";
            sb.AppendLine("search en 'network': " + flow.Controls.Count);
            if (flow.Controls.Count == 0) return "FAIL: empty en search";

            Lang.Code = "vi";
            ApplyTheme();
            search.Box.Text = "mang";
            sb.AppendLine("search vi 'mang': " + flow.Controls.Count);
            if (flow.Controls.Count == 0) return "FAIL: empty vi search";

            sb.AppendLine("tweaks count: " + tweaks.Count);
            Hide();
            return "OK\r\n" + sb;
        }
    }
}
