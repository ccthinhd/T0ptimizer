using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace T0ptimizer
{
    enum RestartKind { None, Explorer, Reboot }

    static class Lang
    {
        public static string Code = "en";
        public static bool IsVi { get { return Code == "vi"; } }
        public static string S(string en, string vi) { return IsVi ? vi : en; }
    }

    class Tweak
    {
        public string Cat, NameEn, DescEn, NameVi, DescVi;
        public string Name { get { return Lang.IsVi ? NameVi : NameEn; } }
        public string Desc { get { return Lang.IsVi ? DescVi : DescEn; } }
        public RestartKind Restart;
        public bool Risky, Rec, Win11;
        public Func<bool> Check;
        public Action On, Off;

        public Tweak R() { Rec = true; return this; }
        public Tweak Ex() { Restart = RestartKind.Explorer; return this; }
        public Tweak Boot() { Restart = RestartKind.Reboot; return this; }
        public Tweak Warn() { Risky = true; return this; }
        public Tweak W11() { Win11 = true; return this; }

        public bool SafeCheck()
        {
            try { return Check(); } catch { return false; }
        }
    }

    class RV
    {
        public string Hive, Path, Name;
        public object OnV, OffV;
        public RegistryValueKind Kind;
    }

    static class Native
    {
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

        [DllImport("kernel32.dll")]
        public static extern ulong GetTickCount64();

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHEmptyRecycleBin(IntPtr hwnd, string root, uint flags);

        [StructLayout(LayoutKind.Sequential)]
        public class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX m);

        public static void Broadcast()
        {
            try
            {
                IntPtr r;
                SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 300, out r);
                SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, "Policy", 2, 300, out r);
                SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, "WindowsThemeElement", 2, 300, out r);
            }
            catch { }
        }
    }

    static class Reg
    {
        public const string AppKey = @"Software\T0ptimizer";
        public const string LegacyAppKey = @"Software\WinOptimizerVN";

        static RegistryKey Base(string hive)
        {
            var view = Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default;
            return RegistryKey.OpenBaseKey(hive == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, view);
        }

        public static object Get(string hive, string path, string name)
        {
            try
            {
                using (var b = Base(hive))
                using (var k = b.OpenSubKey(path))
                    return k == null ? null : k.GetValue(name);
            }
            catch { return null; }
        }

        public static void Set(string hive, string path, string name, object v, RegistryValueKind kind)
        {
            using (var b = Base(hive))
            {
                if (v == null)
                {
                    using (var k = b.OpenSubKey(path, true))
                        if (k != null) k.DeleteValue(name, false);
                }
                else
                {
                    using (var k = b.CreateSubKey(path))
                        k.SetValue(name, v, kind);
                }
            }
        }

        public static bool KeyExists(string hive, string path)
        {
            using (var b = Base(hive))
            using (var k = b.OpenSubKey(path))
                return k != null;
        }

        public static void DeleteKey(string hive, string path)
        {
            using (var b = Base(hive))
                b.DeleteSubKeyTree(path, false);
        }

        public static string[] SubKeys(string hive, string path)
        {
            using (var b = Base(hive))
            using (var k = b.OpenSubKey(path))
                return k == null ? new string[0] : k.GetSubKeyNames();
        }

        public static bool Match(object actual, object expected)
        {
            if (expected == null) return actual == null;
            if (actual == null) return false;
            if (actual is int && expected is int) return (int)actual == (int)expected;
            return string.Equals(actual.ToString(), expected.ToString(), StringComparison.OrdinalIgnoreCase);
        }
    }

    static class Sys
    {
        public static string WinDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.Windows); } }

        public static string Run(string file, string args)
        {
            int code;
            return Run(file, args, out code);
        }

        public static string Run(string file, string args, out int code)
        {
            var psi = new ProcessStartInfo(file, args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                code = p.ExitCode;
                return o ?? "";
            }
        }

        public static int Code(string file, string args)
        {
            int c;
            Run(file, args, out c);
            return c;
        }

        public static string PS(string cmd)
        {
            return Run("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + cmd.Replace("\"", "\\\"") + "\"");
        }

        public static int ServiceStart(string name)
        {
            object v = Reg.Get("HKLM", @"SYSTEM\CurrentControlSet\Services\" + name, "Start");
            return v is int ? (int)v : -1;
        }

        public static void RestartExplorer()
        {
            foreach (var p in Process.GetProcessesByName("explorer"))
            {
                try { p.Kill(); p.WaitForExit(3000); } catch { }
            }
            System.Threading.Thread.Sleep(1800);
            if (Process.GetProcessesByName("explorer").Length == 0)
                Process.Start(Path.Combine(WinDir, "explorer.exe"));
        }

        public static long CleanDir(string dir, string pattern = "*")
        {
            long freed = 0;
            try
            {
                if (!Directory.Exists(dir)) return 0;
                foreach (var f in Directory.GetFiles(dir, pattern))
                {
                    try
                    {
                        var fi = new FileInfo(f);
                        long len = fi.Length;
                        fi.Attributes = FileAttributes.Normal;
                        fi.Delete();
                        freed += len;
                    }
                    catch { }
                }
                if (pattern != "*") return freed;
                foreach (var d in Directory.GetDirectories(dir))
                {
                    try
                    {
                        var di = new DirectoryInfo(d);
                        if ((di.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        freed += CleanDir(d);
                        di.Delete(false);
                    }
                    catch { }
                }
            }
            catch { }
            return freed;
        }

        public static string FmtBytes(double b)
        {
            if (b >= 1073741824) return (b / 1073741824).ToString("0.0#") + " GB";
            if (b >= 1048576) return (b / 1048576).ToString("0.0") + " MB";
            return (b / 1024).ToString("0") + " KB";
        }

        public static string Norm(string s)
        {
            s = (s ?? "").ToLowerInvariant().Replace('đ', 'd');
            var f = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char ch in f)
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return sb.ToString();
        }

        public static string OsName()
        {
            const string K = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
            string name = (Reg.Get("HKLM", K, "ProductName") as string) ?? "Windows";
            string build = (Reg.Get("HKLM", K, "CurrentBuild") as string) ?? "";
            string dv = (Reg.Get("HKLM", K, "DisplayVersion") as string) ?? (Reg.Get("HKLM", K, "ReleaseId") as string) ?? "";
            int b;
            if (int.TryParse(build, out b) && b >= 22000) name = name.Replace("Windows 10", "Windows 11");
            return (name + " " + dv).Trim();
        }

        public static string Build()
        {
            return (Reg.Get("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuild") as string) ?? "?";
        }

        public static bool IsWin11()
        {
            int b;
            return int.TryParse(Reg.Get("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuild") as string, out b) && b >= 22000;
        }

        public static string CreateRestorePoint()
        {
            try
            {
                Reg.Set("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore", "SystemRestorePointCreationFrequency", 0, RegistryValueKind.DWord);
            }
            catch { }
            string drive = Path.GetPathRoot(Environment.SystemDirectory);
            string o = PS("try { Enable-ComputerRestore -Drive '" + drive + "' -ErrorAction SilentlyContinue; Checkpoint-Computer -Description 'T0ptimizer' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; 'OK' } catch { 'ERR ' + $_.Exception.Message }");
            if (o.Contains("OK")) return Lang.S("System restore point created successfully.", "Đã tạo điểm khôi phục hệ thống thành công.");
            return Lang.S("Error: could not create restore point. ", "Lỗi: không tạo được điểm khôi phục. ") + o.Replace("ERR", "").Trim();
        }
    }

    static class Catalog
    {
        const string CU = "HKCU", LM = "HKLM";
        const string ADV = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        const string CDM = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        const string PERS = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        const string MMSP = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        const string SRCH = @"Software\Microsoft\Windows\CurrentVersion\Search";
        const string SYSPOL = @"SOFTWARE\Policies\Microsoft\Windows\System";
        const string IFS = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";

        static RV Dw(string h, string p, string n, object on, object off)
        {
            return new RV { Hive = h, Path = p, Name = n, OnV = on, OffV = off, Kind = RegistryValueKind.DWord };
        }

        static RV Sz(string h, string p, string n, object on, object off)
        {
            return new RV { Hive = h, Path = p, Name = n, OnV = on, OffV = off, Kind = RegistryValueKind.String };
        }

        static Tweak RT(string cat, string nameEn, string descEn, string nameVi, string descVi, params RV[] vals)
        {
            var t = new Tweak { Cat = cat, NameEn = nameEn, DescEn = descEn, NameVi = nameVi, DescVi = descVi };
            t.Check = () => vals.All(v => Reg.Match(Reg.Get(v.Hive, v.Path, v.Name), v.OnV));
            t.On = () => { foreach (var v in vals) Reg.Set(v.Hive, v.Path, v.Name, v.OnV, v.Kind); };
            t.Off = () => { foreach (var v in vals) Reg.Set(v.Hive, v.Path, v.Name, v.OffV, v.Kind); };
            return t;
        }

        // services: "Name|defaultStartType"
        static Tweak SV(string cat, string nameEn, string descEn, string nameVi, string descVi, params string[] svcs)
        {
            var t = new Tweak { Cat = cat, NameEn = nameEn, DescEn = descEn, NameVi = nameVi, DescVi = descVi };
            t.Check = () =>
            {
                var existing = svcs.Select(s => s.Split('|')[0]).Where(n => Sys.ServiceStart(n) != -1).ToList();
                return existing.Count > 0 && existing.All(n => Sys.ServiceStart(n) == 4);
            };
            t.On = () =>
            {
                foreach (var s in svcs)
                {
                    string n = s.Split('|')[0];
                    if (Sys.ServiceStart(n) == -1) continue;
                    Sys.Code("sc.exe", "stop " + n);
                    if (Sys.Code("sc.exe", "config " + n + " start= disabled") != 0)
                        throw new Exception(Lang.S("Could not modify service ", "Không thể thay đổi dịch vụ ") + n + ".");
                }
            };
            t.Off = () =>
            {
                foreach (var s in svcs)
                {
                    var parts = s.Split('|');
                    if (Sys.ServiceStart(parts[0]) == -1) continue;
                    Sys.Code("sc.exe", "config " + parts[0] + " start= " + parts[1]);
                    if (parts[1] != "demand") Sys.Code("sc.exe", "start " + parts[0]);
                }
            };
            return t;
        }

        static Tweak PowerPlan()
        {
            const string HP = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
            const string HP2 = "3ff9831b-6f80-4830-8178-736cd4229e7b";
            const string BAL = "381b4222-f694-41f0-9685-ff5bb260df2e";
            var t = new Tweak
            {
                Cat = "perf",
                NameEn = "High Performance Power Plan",
                DescEn = "Keeps your CPU ready at higher clock speeds instead of slowing down to save power. Feels snappier, with slightly higher power use and heat.",
                NameVi = "Gói nguồn Hiệu năng cao (High Performance)",
                DescVi = "CPU luôn sẵn sàng chạy ở xung nhịp cao, không bị hạ tốc để tiết kiệm điện. Máy phản hồi nhanh hơn nhưng tốn điện và nóng hơn một chút."
            };
            t.Check = () =>
            {
                string o = Sys.Run("powercfg.exe", "/getactivescheme").ToLowerInvariant();
                return o.Contains(HP) || o.Contains(HP2);
            };
            t.On = () =>
            {
                if (Sys.Code("powercfg.exe", "/setactive " + HP) == 0) return;
                if (Sys.Code("powercfg.exe", "/setactive " + HP2) == 0) return;
                Sys.Code("powercfg.exe", "-duplicatescheme " + HP + " " + HP2);
                if (Sys.Code("powercfg.exe", "/setactive " + HP2) != 0)
                    throw new Exception(Lang.S("This PC does not support the High Performance power plan.", "Máy tính này không hỗ trợ gói nguồn High Performance."));
            };
            t.Off = () => { Sys.Code("powercfg.exe", "/setactive " + BAL); };
            return t;
        }

        static Tweak Hibernate()
        {
            var t = new Tweak
            {
                Cat = "adv",
                NameEn = "Disable Hibernation",
                DescEn = "Deletes hiberfil.sys to free several GB on your C: drive. Disables both Hibernate and Fast Startup.",
                NameVi = "Tắt chế độ ngủ đông (Hibernate)",
                DescVi = "Xóa tệp hiberfil.sys, giải phóng vài GB ổ C. Bạn sẽ không dùng được chế độ Hibernate và Fast Startup."
            };
            t.Check = () => Reg.Match(Reg.Get(LM, @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled"), 0);
            t.On = () => { Sys.Code("powercfg.exe", "/hibernate off"); };
            t.Off = () => { Sys.Code("powercfg.exe", "/hibernate on"); };
            return t;
        }

        static Tweak Dns()
        {
            var t = new Tweak
            {
                Cat = "net",
                NameEn = "Use Cloudflare DNS (1.1.1.1)",
                DescEn = "Switches active adapters to Cloudflare DNS, which is often faster and more private than ISP DNS. Turn off to revert to automatic DNS.",
                NameVi = "Dùng DNS Cloudflare (1.1.1.1)",
                DescVi = "Đổi máy chủ phân giải tên miền sang Cloudflare — thường nhanh và riêng tư hơn DNS của nhà mạng. Tắt để quay lại DNS tự động."
            };
            t.Check = () => Reg.Match(Reg.Get(CU, Reg.AppKey, "DnsCloudflare"), 1) || Reg.Match(Reg.Get(CU, Reg.LegacyAppKey, "DnsCloudflare"), 1);
            t.On = () =>
            {
                Sys.PS("Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | ForEach-Object { Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ServerAddresses ('1.1.1.1','1.0.0.1','2606:4700:4700::1111','2606:4700:4700::1001') }");
                Sys.Code("ipconfig.exe", "/flushdns");
                Reg.Set(CU, Reg.AppKey, "DnsCloudflare", 1, RegistryValueKind.DWord);
            };
            t.Off = () =>
            {
                Sys.PS("Get-NetAdapter | ForEach-Object { Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ResetServerAddresses }");
                Sys.Code("ipconfig.exe", "/flushdns");
                Reg.Set(CU, Reg.AppKey, "DnsCloudflare", null, RegistryValueKind.DWord);
                Reg.Set(CU, Reg.LegacyAppKey, "DnsCloudflare", null, RegistryValueKind.DWord);
            };
            return t;
        }

        static Tweak Nagle()
        {
            var t = new Tweak
            {
                Cat = "net",
                NameEn = "Disable Nagle's Algorithm (Lower Ping)",
                DescEn = "Sends small network packets immediately instead of bundling them. May reduce latency (ping) in some online games.",
                NameVi = "Tắt thuật toán Nagle (giảm ping)",
                DescVi = "Gửi gói tin ngay lập tức thay vì gom lại rồi mới gửi. Có thể giảm độ trễ (ping) trong một số game online."
            };
            t.Check = () =>
            {
                var keys = Reg.SubKeys(LM, IFS);
                var active = keys.Where(k =>
                {
                    var d = Reg.Get(LM, IFS + "\\" + k, "DhcpIPAddress") as string;
                    var ip = Reg.Get(LM, IFS + "\\" + k, "IPAddress") as string[];
                    return (!string.IsNullOrEmpty(d) && d != "0.0.0.0") || (ip != null && ip.Length > 0 && ip[0] != "0.0.0.0");
                }).ToList();
                if (active.Count == 0) return false;
                return active.All(k => Reg.Match(Reg.Get(LM, IFS + "\\" + k, "TcpAckFrequency"), 1) && Reg.Match(Reg.Get(LM, IFS + "\\" + k, "TCPNoDelay"), 1));
            };
            t.On = () =>
            {
                foreach (var k in Reg.SubKeys(LM, IFS))
                {
                    Reg.Set(LM, IFS + "\\" + k, "TcpAckFrequency", 1, RegistryValueKind.DWord);
                    Reg.Set(LM, IFS + "\\" + k, "TCPNoDelay", 1, RegistryValueKind.DWord);
                }
            };
            t.Off = () =>
            {
                foreach (var k in Reg.SubKeys(LM, IFS))
                {
                    Reg.Set(LM, IFS + "\\" + k, "TcpAckFrequency", null, RegistryValueKind.DWord);
                    Reg.Set(LM, IFS + "\\" + k, "TCPNoDelay", null, RegistryValueKind.DWord);
                }
            };
            return t.Boot();
        }

        static Tweak ClassicMenu()
        {
            const string K = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
            var t = new Tweak
            {
                Cat = "ui",
                NameEn = "Classic Context Menu",
                DescEn = "Restores the full Windows 10 right-click menu so you no longer need to click \"Show more options\".",
                NameVi = "Menu chuột phải kiểu cổ điển",
                DescVi = "Khôi phục menu chuột phải đầy đủ như Windows 10, không cần bấm thêm \"Show more options\" nữa."
            };
            t.Check = () => Reg.KeyExists(CU, K + @"\InprocServer32");
            t.On = () => Reg.Set(CU, K + @"\InprocServer32", "", "", RegistryValueKind.String);
            t.Off = () => Reg.DeleteKey(CU, K);
            return t.W11().Ex();
        }

        public static List<Tweak> Build()
        {
            var L = new List<Tweak>();

            // ===================== BASIC / CƠ BẢN =====================
            L.Add(RT("basic",
                "Show file extensions",
                "Displays file extensions like .exe, .jpg, and .pdf after file names. Helps you spot disguised files (e.g., photo.jpg.exe).",
                "Hiện đuôi mở rộng của tệp",
                "Hiển thị phần đuôi như .exe, .jpg, .pdf ở cuối tên tệp. Giúp bạn biết chính xác loại tệp và tránh bị lừa bởi tệp giả mạo (ví dụ: anh.jpg.exe).",
                Dw(CU, ADV, "HideFileExt", 0, 1)).R().Ex());
            L.Add(RT("basic",
                "Show hidden files and folders",
                "Makes hidden files and folders visible in File Explorer. Useful when looking for app data or cleaning up manually.",
                "Hiện tệp và thư mục ẩn",
                "Cho phép nhìn thấy các tệp/thư mục bị ẩn. Hữu ích khi cần tìm dữ liệu của ứng dụng hoặc dọn dẹp thủ công.",
                Dw(CU, ADV, "Hidden", 1, 2)).Ex());
            L.Add(RT("basic",
                "Open File Explorer to \"This PC\"",
                "Opens File Explorer straight to your drives instead of Quick Access / Home.",
                "Mở File Explorer tại \"This PC\"",
                "Khi mở File Explorer sẽ hiện ngay danh sách ổ đĩa thay vì trang Truy cập nhanh / Home.",
                Dw(CU, ADV, "LaunchTo", 1, null)));
            L.Add(RT("basic",
                "Faster menu animations",
                "Lowers the submenu hover delay from 400 ms to 0 ms so menus feel noticeably quicker to open.",
                "Mở menu nhanh hơn",
                "Giảm độ trễ khi rê chuột vào menu con từ 400 ms xuống 0 ms, giúp thao tác có cảm giác nhanh nhạy hơn.",
                Sz(CU, @"Control Panel\Desktop", "MenuShowDelay", "0", "400")).R().Boot());
            L.Add(RT("basic",
                "Disable Sticky Keys prompt",
                "Stops the Sticky Keys popup from appearing when you press Shift 5 times in a row — handy while gaming.",
                "Tắt hộp thoại Sticky Keys",
                "Ngăn cửa sổ Sticky Keys bật lên khi bạn lỡ nhấn phím Shift 5 lần liên tiếp — rất hay gặp khi đang chơi game.",
                Sz(CU, @"Control Panel\Accessibility\StickyKeys", "Flags", "506", "510")).R());
            L.Add(RT("basic",
                "Disable Windows suggestions and ads",
                "Hides app suggestions and promotional tips in Start, Settings, and the lock screen for a cleaner desktop.",
                "Tắt gợi ý và quảng cáo của Windows",
                "Ẩn các \"gợi ý\" ứng dụng trong menu Start, Cài đặt và màn hình khóa. Windows gọn gàng hơn, ít bị làm phiền hơn.",
                Dw(CU, CDM, "SystemPaneSuggestionsEnabled", 0, 1), Dw(CU, CDM, "SubscribedContent-338388Enabled", 0, 1),
                Dw(CU, CDM, "SubscribedContent-338389Enabled", 0, 1), Dw(CU, CDM, "SubscribedContent-353694Enabled", 0, 1),
                Dw(CU, CDM, "SubscribedContent-353696Enabled", 0, 1), Dw(CU, CDM, "SoftLandingEnabled", 0, 1),
                Dw(CU, CDM, "RotatingLockScreenOverlayEnabled", 0, 1)).R());
            L.Add(RT("basic",
                "Block automatic promo app installs",
                "Prevents Windows from silently downloading sponsored apps and games (Candy Crush, TikTok, etc.) you never asked for.",
                "Chặn tự động cài ứng dụng quảng cáo",
                "Ngăn Windows tự tải về các ứng dụng/trò chơi được quảng cáo (Candy Crush, TikTok...) mà bạn không hề yêu cầu.",
                Dw(CU, CDM, "SilentInstalledAppsEnabled", 0, 1), Dw(CU, CDM, "PreInstalledAppsEnabled", 0, 1),
                Dw(CU, CDM, "OemPreInstalledAppsEnabled", 0, 1),
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1, null)).R());
            L.Add(RT("basic",
                "Auto-close hung apps on shutdown",
                "Automatically closes unresponsive apps when shutting down instead of making you wait and click \"Shut down anyway\".",
                "Tự đóng ứng dụng bị treo khi tắt máy",
                "Khi tắt máy, Windows tự đóng các ứng dụng không phản hồi thay vì bắt bạn chờ và bấm \"Shut down anyway\".",
                Sz(CU, @"Control Panel\Desktop", "AutoEndTasks", "1", null)).R());
            L.Add(RT("basic",
                "Disable \"Finish setting up\" reminder",
                "Hides the \"Let's finish setting up your device\" nag screen that pops up after Windows updates.",
                "Tắt nhắc nhở \"Hoàn tất thiết lập thiết bị\"",
                "Ẩn màn hình \"Let's finish setting up your device\" hay xuất hiện sau mỗi lần cập nhật Windows.",
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", 0, null)).R());
            L.Add(RT("basic",
                "Enable Windows Dark Mode",
                "Switches Windows and supported apps to a dark color theme that is easier on the eyes at night.",
                "Bật chế độ tối cho Windows",
                "Chuyển giao diện Windows và các ứng dụng hỗ trợ sang nền tối, dịu mắt hơn khi dùng máy vào ban đêm.",
                Dw(CU, PERS, "AppsUseLightTheme", 0, 1), Dw(CU, PERS, "SystemUsesLightTheme", 0, 1)));

            // ===================== PERFORMANCE / HIỆU NĂNG =====================
            L.Add(PowerPlan());
            L.Add(RT("perf",
                "Enable Game Mode",
                "Prioritizes CPU and GPU resources for games and limits background updates while you play.",
                "Bật Game Mode",
                "Khi chơi game, Windows ưu tiên CPU/GPU cho trò chơi và hạn chế các cập nhật, tác vụ chạy nền.",
                Dw(CU, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, 0)).R());
            L.Add(RT("perf",
                "Disable Game DVR background recording",
                "Game Bar can record gameplay in the background and lower FPS. Disable this if you do not use Windows game clips.",
                "Tắt ghi hình nền Game DVR",
                "Game Bar có thể âm thầm ghi lại gameplay khiến FPS giảm. Tắt nếu bạn không dùng tính năng quay clip của Windows.",
                Dw(CU, @"System\GameConfigStore", "GameDVR_Enabled", 0, 1),
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, 1),
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0, null)).R());
            L.Add(RT("perf",
                "Hardware-accelerated GPU scheduling (HAGS)",
                "Lets your GPU manage its own memory to reduce latency and boost FPS on modern cards (NVIDIA GTX 1000 / AMD RX 5000+).",
                "Lập lịch GPU tăng tốc phần cứng (HAGS)",
                "Cho card đồ họa tự quản lý bộ nhớ của nó, giúp giảm độ trễ và tăng FPS trên GPU đời mới (NVIDIA GTX 1000 / AMD RX 5000 trở lên).",
                Dw(LM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, 1)).Boot());
            L.Add(RT("perf",
                "Prioritize system resources for games",
                "Adjusts the multimedia scheduler to give more CPU time to games and less to background tasks.",
                "Ưu tiên tài nguyên cho game",
                "Điều chỉnh bộ lập lịch đa phương tiện để dành nhiều CPU hơn cho game, giảm phần dành cho tác vụ chạy nền.",
                Dw(LM, MMSP, "SystemResponsiveness", 10, 20),
                Dw(LM, MMSP + @"\Tasks\Games", "Priority", 6, 2),
                Sz(LM, MMSP + @"\Tasks\Games", "Scheduling Category", "High", "Medium")).Boot());
            L.Add(RT("perf",
                "Prioritize foreground apps",
                "Allocates more CPU time slices to the active window compared to background processes for snappier responsiveness.",
                "Ưu tiên cửa sổ đang sử dụng",
                "Cấp nhiều thời gian CPU hơn cho ứng dụng bạn đang dùng so với tiến trình chạy nền, giúp máy phản hồi nhanh hơn.",
                Dw(LM, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38, 2)));
            L.Add(RT("perf",
                "Reduce visual effects",
                "Turns off unnecessary window animations, shadows, and Aero Peek. Makes older or lower-end PCs feel noticeably smoother.",
                "Giảm hiệu ứng hình ảnh",
                "Tắt các hoạt ảnh và bóng đổ không cần thiết (thu phóng cửa sổ, hoạt ảnh thanh tác vụ, Aero Peek). Máy cấu hình yếu sẽ mượt hơn rõ rệt.",
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 3, null),
                Sz(CU, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", "1"),
                Dw(CU, ADV, "TaskbarAnimations", 0, 1), Dw(CU, ADV, "ListviewShadow", 0, 1),
                Dw(CU, @"Software\Microsoft\Windows\DWM", "EnableAeroPeek", 0, 1)).Boot());
            L.Add(RT("perf",
                "Disable background apps",
                "Stops Microsoft Store apps from running in the background when closed, saving RAM, CPU, and battery life.",
                "Tắt ứng dụng chạy nền",
                "Ngăn các ứng dụng Microsoft Store chạy ngầm khi bạn không dùng, giúp tiết kiệm RAM, CPU và pin.",
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, 0),
                Dw(CU, SRCH, "BackgroundAppGlobalToggle", 0, 1)));
            L.Add(RT("perf",
                "Remove startup app delay",
                "Windows artificially waits a few seconds after login before launching startup apps. This removes that wait.",
                "Bỏ độ trễ ứng dụng khởi động cùng Windows",
                "Windows cố tình chờ vài giây trước khi chạy các ứng dụng khởi động cùng máy. Tweak này bỏ khoảng chờ đó.",
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0, null),
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "WaitForIdleState", 0, null)).R());
            L.Add(RT("perf",
                "Disable Power Throttling",
                "Prevents Windows from throttling background apps to save power. Best for desktops; uses more battery on laptops.",
                "Tắt Power Throttling",
                "Ngăn Windows hạ hiệu năng ứng dụng chạy nền để tiết kiệm điện. Phù hợp PC để bàn; với laptop sẽ tốn pin hơn.",
                Dw(LM, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1, null)).Boot());
            L.Add(RT("perf",
                "Disable mouse acceleration",
                "Moves the pointer strictly in proportion to your hand movement (turns off Enhance pointer precision) for consistent gaming aim.",
                "Tắt tăng tốc chuột (Enhance pointer precision)",
                "Con trỏ di chuyển đúng theo khoảng cách tay bạn đẩy chuột, không bị Windows \"tăng tốc\". Giúp ngắm bắn chính xác hơn trong game.",
                Sz(CU, @"Control Panel\Mouse", "MouseSpeed", "0", "1"),
                Sz(CU, @"Control Panel\Mouse", "MouseThreshold1", "0", "6"),
                Sz(CU, @"Control Panel\Mouse", "MouseThreshold2", "0", "10")).Boot());

            // ===================== PRIVACY / QUYỀN RIÊNG TƯ =====================
            L.Add(RT("privacy",
                "Disable Telemetry data collection",
                "Reduces diagnostic and usage data sent from Windows to Microsoft down to the lowest allowed level.",
                "Tắt thu thập dữ liệu chẩn đoán (Telemetry)",
                "Giảm lượng dữ liệu sử dụng mà Windows gửi về Microsoft xuống mức tối thiểu cho phép.",
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0, null),
                Dw(LM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", 0, null)).R());
            L.Add(SV("privacy",
                "Disable tracking service (DiagTrack)",
                "Stops the \"Connected User Experiences and Telemetry\" service from running in the background to send diagnostic data.",
                "Tắt dịch vụ theo dõi (DiagTrack)",
                "Dừng dịch vụ \"Connected User Experiences and Telemetry\" luôn chạy nền để gửi dữ liệu chẩn đoán.",
                "DiagTrack|auto", "dmwappushservice|demand").R());
            L.Add(RT("privacy",
                "Disable Advertising ID",
                "Stops apps from using your unique advertising ID to track you and show targeted ads.",
                "Tắt ID quảng cáo",
                "Ngăn ứng dụng dùng mã định danh quảng cáo để theo dõi bạn và hiển thị quảng cáo theo sở thích.",
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0, 1)).R());
            L.Add(RT("privacy",
                "Disable Activity History",
                "Prevents Windows from recording and syncing the apps, files, and websites you open.",
                "Tắt lịch sử hoạt động",
                "Windows sẽ không ghi lại các ứng dụng, tệp và trang web bạn đã mở (Activity History).",
                Dw(LM, SYSPOL, "EnableActivityFeed", 0, null), Dw(LM, SYSPOL, "PublishUserActivities", 0, null),
                Dw(LM, SYSPOL, "UploadUserActivities", 0, null)).R());
            L.Add(RT("privacy",
                "Disable Bing web search in Start",
                "Keeps Start menu search local instead of sending your queries to Bing. Results appear faster and cleaner.",
                "Tắt tìm kiếm Bing trong menu Start",
                "Ô tìm kiếm chỉ tìm trên máy, không gửi từ khóa của bạn lên Bing. Kết quả hiện nhanh và gọn hơn.",
                Dw(CU, SRCH, "BingSearchEnabled", 0, null), Dw(CU, SRCH, "CortanaConsent", 0, null),
                Dw(CU, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, null)).R().Ex());
            L.Add(RT("privacy",
                "Disable tailored experiences",
                "Stops Microsoft from using your diagnostic data to serve personalized tips, ads, and recommendations.",
                "Tắt trải nghiệm \"dành riêng cho bạn\"",
                "Microsoft sẽ không dùng dữ liệu chẩn đoán để đưa ra mẹo, quảng cáo và gợi ý cá nhân hóa.",
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, 1)).R());
            L.Add(RT("privacy",
                "Disable feedback prompts",
                "Stops Windows from popping up requests asking you to rate or send feedback.",
                "Tắt yêu cầu đánh giá, phản hồi",
                "Windows sẽ không hiện cửa sổ hỏi ý kiến đánh giá (Feedback) của bạn nữa.",
                Dw(CU, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0, null),
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1, null)).R());
            L.Add(RT("privacy",
                "Disable location services",
                "Blocks Windows and apps from accessing your location. Note: Maps, Weather, and Find My Device won't detect location.",
                "Tắt dịch vụ vị trí",
                "Ngăn Windows và ứng dụng biết vị trí của bạn. Lưu ý: Bản đồ, Thời tiết, Tìm thiết bị sẽ không xác định được vị trí.",
                Sz(LM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Deny", "Allow")));
            L.Add(RT("privacy",
                "Disable Windows Copilot",
                "Hides and disables the built-in Copilot AI assistant across Windows.",
                "Tắt Windows Copilot",
                "Ẩn và vô hiệu hóa trợ lý AI Copilot tích hợp trong Windows.",
                Dw(CU, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1, null),
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1, null),
                Dw(CU, ADV, "ShowCopilotButton", 0, null)).W11().Ex());
            L.Add(RT("privacy",
                "Disable Windows Recall",
                "Prevents Windows from periodically taking screenshots for AI analysis (Recall on Copilot+ PCs).",
                "Tắt Windows Recall",
                "Ngăn Windows chụp ảnh màn hình định kỳ để AI phân tích (tính năng Recall trên các máy Copilot+ PC).",
                Dw(CU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1, null),
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1, null)).W11());
            L.Add(RT("privacy",
                "Disable online speech recognition",
                "Stops your voice data from being sent to Microsoft servers for speech recognition.",
                "Tắt nhận dạng giọng nói trực tuyến",
                "Giọng nói của bạn sẽ không được gửi lên máy chủ Microsoft để xử lý.",
                Dw(CU, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0, 1)));

            // ===================== NETWORK / MẠNG =====================
            L.Add(RT("net",
                "Disable Network Throttling",
                "Windows limits network packet processing during media playback by default. Removing this cap helps keep gaming and downloads steady.",
                "Tắt giới hạn mạng (Network Throttling)",
                "Windows mặc định giới hạn xử lý gói tin mạng khi đang phát nhạc/video. Gỡ giới hạn giúp tải file và chơi game online ổn định hơn.",
                Dw(LM, MMSP, "NetworkThrottlingIndex", unchecked((int)0xffffffff), 10)).Boot());
            L.Add(Dns());
            L.Add(Nagle());
            L.Add(RT("net",
                "Disable P2P update sharing",
                "Stops Windows Update Delivery Optimization from using your bandwidth to upload updates to other PCs.",
                "Tắt chia sẻ cập nhật P2P (Delivery Optimization)",
                "Ngăn Windows dùng băng thông Internet của bạn để gửi bản cập nhật cho các máy tính khác.",
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0, null)).R());
            L.Add(RT("net",
                "Remove QoS reserved bandwidth",
                "Allows applications to use full bandwidth instead of reserving a share for QoS. Usually a subtle improvement.",
                "Gỡ giới hạn băng thông dự trữ (QoS)",
                "Cho phép ứng dụng dùng toàn bộ băng thông thay vì để Windows dự trữ một phần cho QoS. Hiệu quả thường nhỏ.",
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\Psched", "NonBestEffortLimit", 0, null)));
            L.Add(RT("net",
                "Disable LLMNR protocol",
                "Turns off the legacy LAN name-resolution protocol often abused in spoofing attacks. Safer on public Wi-Fi.",
                "Tắt giao thức LLMNR",
                "Tắt giao thức phân giải tên cũ trong mạng LAN vốn hay bị lợi dụng để tấn công. Tăng bảo mật khi dùng Wi-Fi công cộng.",
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "EnableMulticast", 0, null)));

            // ===================== APPEARANCE / GIAO DIỆN =====================
            L.Add(ClassicMenu());
            L.Add(RT("ui",
                "Left-align taskbar",
                "Moves the Start button and taskbar icons back to the left edge like Windows 10.",
                "Căn trái thanh tác vụ",
                "Đưa nút Start và các biểu tượng trên thanh tác vụ về bên trái giống Windows 10.",
                Dw(CU, ADV, "TaskbarAl", 0, null)).W11());
            L.Add(RT("ui",
                "Hide Task View button",
                "Removes the Task View button for a tidier taskbar. You can still open it anytime with Win + Tab.",
                "Ẩn nút Task View",
                "Bỏ nút xem đa nhiệm (Task View) trên thanh tác vụ cho gọn. Vẫn mở được bằng phím Win + Tab.",
                Dw(CU, ADV, "ShowTaskViewButton", 0, 1)));
            L.Add(RT("ui",
                "Disable Widgets / News and interests",
                "Removes the news and weather panel from the taskbar. Saves RAM and avoids accidental popups on hover.",
                "Tắt Widgets / Tin tức và sở thích",
                "Gỡ bảng tin tức, thời tiết trên thanh tác vụ. Tiết kiệm RAM và tránh vô tình mở ra khi rê chuột.",
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0, null),
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", "EnableFeeds", 0, null)).Ex());
            L.Add(RT("ui",
                "Hide taskbar search box",
                "Hides the wide search bar on the taskbar. You can still search by pressing the Windows key and typing.",
                "Ẩn ô tìm kiếm trên thanh tác vụ",
                "Ẩn ô tìm kiếm lớn trên thanh tác vụ. Bạn vẫn tìm kiếm được bằng cách nhấn phím Windows rồi gõ.",
                Dw(CU, SRCH, "SearchboxTaskbarMode", 0, null)));
            L.Add(RT("ui",
                "Show seconds in taskbar clock",
                "Displays seconds alongside hours and minutes on the system tray clock (HH:mm:ss).",
                "Hiện giây trên đồng hồ",
                "Đồng hồ ở góc thanh tác vụ sẽ hiển thị cả giây (giờ:phút:giây).",
                Dw(CU, ADV, "ShowSecondsInSystemClock", 1, null)).Ex());
            L.Add(RT("ui",
                "Disable transparency effects",
                "Removes blur/glass effects on Start and the taskbar to reduce GPU load on older hardware.",
                "Tắt hiệu ứng trong suốt",
                "Bỏ hiệu ứng kính mờ ở menu Start và thanh tác vụ. Giảm tải cho card đồ họa trên máy yếu.",
                Dw(CU, PERS, "EnableTransparency", 0, 1)));
            L.Add(RT("ui",
                "Disable Aero Shake",
                "Prevents accidentally minimizing all other open windows when dragging and shaking a window.",
                "Tắt lắc cửa sổ để thu nhỏ (Aero Shake)",
                "Tránh việc vô tình thu nhỏ tất cả cửa sổ khác khi bạn kéo và lắc một cửa sổ.",
                Dw(CU, ADV, "DisallowShaking", 1, null)));
            L.Add(RT("ui",
                "Show full path in File Explorer",
                "Shows the complete folder path in the File Explorer title bar (e.g. C:\\Users\\You\\Documents).",
                "Hiện đường dẫn đầy đủ trong File Explorer",
                "Thanh tiêu đề File Explorer hiển thị đường dẫn đầy đủ của thư mục (ví dụ C:\\Users\\Ban\\Documents).",
                Dw(CU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\CabinetState", "FullPath", 1, 0)).Ex());
            L.Add(RT("ui",
                "Disable File Explorer ads",
                "Hides promotional banners for OneDrive and Microsoft 365 inside File Explorer.",
                "Tắt quảng cáo trong File Explorer",
                "Ẩn các thông báo quảng cáo OneDrive / Microsoft 365 xuất hiện trong File Explorer.",
                Dw(CU, ADV, "ShowSyncProviderNotifications", 0, 1)).R().Ex());

            // ===================== ADVANCED / NÂNG CAO =====================
            L.Add(SV("adv",
                "Disable SysMain (Superfetch)",
                "SysMain preloads apps into RAM. It offers little benefit on SSDs and can cause 100% disk usage on older HDDs.",
                "Tắt SysMain (Superfetch)",
                "SysMain nạp trước ứng dụng vào RAM. Trên SSD lợi ích rất nhỏ, còn trên HDD cũ có thể gây ổ đĩa chạy 100% liên tục.",
                "SysMain|auto"));
            L.Add(SV("adv",
                "Disable Windows Search indexing",
                "Stops background file indexing to reduce disk activity. Trade-off: searching for files becomes slower.",
                "Tắt Windows Search (lập chỉ mục tệp)",
                "Dừng dịch vụ lập chỉ mục tệp chạy nền để giảm tải ổ đĩa. Đổi lại, việc tìm kiếm tệp sẽ chậm hơn.",
                "WSearch|delayed-auto").Warn());
            L.Add(SV("adv",
                "Disable Print Spooler",
                "Only enable this if you do NOT use any printer (including the virtual \"Print to PDF\" printer).",
                "Tắt dịch vụ in (Print Spooler)",
                "Chỉ bật tweak này nếu bạn KHÔNG dùng máy in (kể cả máy in ảo \"Print to PDF\").",
                "Spooler|auto"));
            L.Add(SV("adv",
                "Disable rarely used services",
                "Disables Fax, Offline Maps Manager, and Retail Demo — services most users never need.",
                "Tắt các dịch vụ ít dùng",
                "Tắt dịch vụ Fax, Bản đồ ngoại tuyến và Demo bán lẻ — những thứ hầu hết người dùng không bao giờ cần.",
                "Fax|demand", "MapsBroker|delayed-auto", "RetailDemo|demand"));
            L.Add(Hibernate());
            L.Add(RT("adv",
                "Disable Fast Startup",
                "Fast Startup hibernates the kernel instead of doing a full shutdown, which can cause driver or dual-boot glitches. Turning it off ensures a clean boot.",
                "Tắt Fast Startup",
                "Fast Startup khiến máy \"ngủ đông\" thay vì tắt hẳn, đôi khi gây lỗi driver, cập nhật hoặc cài song song hệ điều hành. Tắt để máy tắt/mở sạch hoàn toàn.",
                Dw(LM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0, 1)).Boot());
            L.Add(RT("adv",
                "Exclude drivers from Windows Update",
                "Prevents Windows Update from overwriting GPU, audio, or chipset drivers you installed manually.",
                "Không tự cập nhật driver qua Windows Update",
                "Windows Update sẽ không tự thay thế driver (card đồ họa, âm thanh...) mà bạn đã cài thủ công.",
                Dw(LM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1, null)));
            L.Add(RT("adv",
                "Disable Windows Error Reporting",
                "Stops Windows from collecting and sending crash reports, saving a bit of CPU and disk space.",
                "Tắt báo cáo lỗi Windows",
                "Không thu thập và gửi báo cáo mỗi khi ứng dụng bị lỗi, tiết kiệm tài nguyên và dung lượng ổ đĩa.",
                Dw(LM, @"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1, null)));
            L.Add(RT("adv",
                "Disable automatic maintenance",
                "Stops Windows from running scheduled defrag, scans, and cleanup while idle, preventing unexpected slowdowns and fan noise.",
                "Tắt bảo trì tự động",
                "Ngăn Windows tự chạy chống phân mảnh, quét hệ thống... khi máy rảnh, tránh tình trạng máy bỗng dưng chậm và ồn.",
                Dw(LM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance", "MaintenanceDisabled", 1, null)).Warn());
            L.Add(RT("adv",
                "Disable NTFS last-access timestamps",
                "Stops Windows from updating the timestamp every time a file is read, slightly reducing disk writes.",
                "Tắt ghi thời gian truy cập tệp (NTFS)",
                "Windows không ghi lại thời điểm mỗi lần bạn mở tệp, giảm bớt số lần ghi lên ổ đĩa.",
                Dw(LM, @"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", unchecked((int)0x80000001), unchecked((int)0x80000002))).Boot());
            L.Add(RT("adv",
                "Disable Memory Integrity (Core Isolation)",
                "Can improve gaming FPS by 5–10%, but SIGNIFICANTLY lowers security against kernel-level malware. Only use if you understand the risk.",
                "Tắt Memory Integrity (Core Isolation)",
                "Có thể tăng 5–10% FPS trong game nhưng GIẢM BẢO MẬT đáng kể trước mã độc tấn công vào nhân hệ thống. Chỉ dùng khi bạn hiểu rõ rủi ro.",
                Dw(LM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0, 1)).Warn().Boot());

            return L;
        }
    }
}
