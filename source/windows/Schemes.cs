using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

/// One complete static pointer set from the Cursor Stack styles folder.
sealed class CursorScheme
{
    public string Id = "", Name = "", Tagline = "", Description = "", Hint = "";
    public string Accent = "#4F79C8", AccentSoft = "#E8F0FD", Preview = null, Pointer = null;
    public double Order = 100;
    public Dictionary<string, string> Roles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

sealed class SchemeConfig
{
    public int version = 1;
    public string preset = "catfish";
    public int size = 40;
    public bool autoApply = false;
}

/// The static cursor half of the merged app. It reads the same style folders and config.json
/// as Cursor Studio and writes the same per-user cursor settings; it never changes the pet.
static class Schemes
{
    public const int MinSize = 16, MaxSize = 96;
    const string AutoRunName = "CursorStudioAutoApply";
    const uint SPI_SETCURSORS = 0x0057, SPI_GETCURSORSIZE = 0x2028, SPI_SETCURSORSIZE = 0x2029;
    const uint SPIF_UPDATEINIFILE = 0x0001, SPIF_SENDCHANGE = 0x0002;
    static readonly RegistryValueOptions DoNotExpand = RegistryValueOptions.DoNotExpandEnvironmentNames;

    public static readonly string Root = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    public static readonly string StylesRoot = Path.Combine(Root, "styles");
    public static readonly string ConfigPath = Path.Combine(Root, "config.json");

    public static readonly string[] RoleOrder =
    {
        "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No",
        "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand", "Pin", "Person"
    };

    static readonly Dictionary<string, string> FallbackRoles = new Dictionary<string, string>
    {
        { "Arrow", @"%SystemRoot%\Cursors\aero_arrow.cur" },
        { "Help", @"%SystemRoot%\Cursors\aero_helpsel.cur" },
        { "AppStarting", @"%SystemRoot%\Cursors\aero_working.ani" },
        { "Wait", @"%SystemRoot%\Cursors\aero_busy.ani" },
        { "Crosshair", @"%SystemRoot%\Cursors\cross_r.cur" },
        { "IBeam", @"%SystemRoot%\Cursors\beam_r.cur" },
        { "NWPen", @"%SystemRoot%\Cursors\aero_pen.cur" },
        { "No", @"%SystemRoot%\Cursors\aero_unavail.cur" },
        { "SizeNS", @"%SystemRoot%\Cursors\aero_ns.cur" },
        { "SizeWE", @"%SystemRoot%\Cursors\aero_ew.cur" },
        { "SizeNWSE", @"%SystemRoot%\Cursors\aero_nwse.cur" },
        { "SizeNESW", @"%SystemRoot%\Cursors\aero_nesw.cur" },
        { "SizeAll", @"%SystemRoot%\Cursors\aero_move.cur" },
        { "UpArrow", @"%SystemRoot%\Cursors\aero_up.cur" },
        { "Hand", @"%SystemRoot%\Cursors\aero_link.cur" },
        { "Pin", @"%SystemRoot%\Cursors\aero_pin.cur" },
        { "Person", @"%SystemRoot%\Cursors\aero_person.cur" }
    };

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SystemParametersInfo(uint action, uint param, IntPtr value, uint flags);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SystemParametersInfo(uint action, uint param, ref uint value, uint flags);

    static string Text(IDictionary<string, object> d, string key, string empty = "")
    {
        return d.TryGetValue(key, out var value) && value != null ? Convert.ToString(value, CultureInfo.InvariantCulture) : empty;
    }

    static string Color(string value, string fallback)
    {
        return Regex.IsMatch(value ?? "", "^#[0-9a-fA-F]{6}$") ? value : fallback;
    }

    static string FullPath(string baseFolder, string raw)
    {
        var expanded = Environment.ExpandEnvironmentVariables((raw ?? "").Trim().Trim('"'));
        if (!Path.IsPathRooted(expanded)) expanded = Path.Combine(baseFolder, expanded);
        return Path.GetFullPath(expanded);
    }

    public static List<CursorScheme> LoadStyles()
    {
        var found = new List<CursorScheme>();
        if (!Directory.Exists(StylesRoot)) return found;
        var js = new JavaScriptSerializer();
        foreach (var dir in Directory.GetDirectories(StylesRoot).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var manifest = Path.Combine(dir, "style.json");
            if (!File.Exists(manifest)) continue;
            try
            {
                var m = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(manifest));
                if (m == null) continue;
                var name = Text(m, "name");
                if (string.IsNullOrWhiteSpace(name)) continue;
                var roles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (m.TryGetValue("roles", out var rolesValue) && rolesValue is IDictionary<string, object> configured)
                {
                    foreach (var pair in configured)
                    {
                        var raw = Convert.ToString(pair.Value, CultureInfo.InvariantCulture);
                        if (!string.IsNullOrWhiteSpace(raw)) roles[pair.Key] = FullPath(dir, raw);
                    }
                }
                foreach (var role in RoleOrder)
                {
                    if (!roles.ContainsKey(role) || string.IsNullOrWhiteSpace(roles[role]))
                        roles[role] = FullPath(Root, FallbackRoles[role]);
                }
                var previewName = Text(m, "preview");
                var preview = string.IsNullOrWhiteSpace(previewName) ? null : Path.GetFullPath(Path.Combine(dir, previewName));
                if (preview != null && !File.Exists(preview)) preview = null;
                var pointerName = Text(m, "pointer", "pointer.png");
                var pointer = Path.GetFullPath(Path.Combine(dir, pointerName));
                if (!File.Exists(pointer)) pointer = null;
                double order = 100;
                if (m.TryGetValue("order", out var orderValue) && orderValue != null)
                    double.TryParse(Convert.ToString(orderValue, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out order);
                found.Add(new CursorScheme
                {
                    Id = Path.GetFileName(dir),
                    Name = name,
                    Tagline = Text(m, "tagline"),
                    Description = Text(m, "description"),
                    Hint = Text(m, "hint", "把鼠标移到不同位置，立即体验效果。"),
                    Accent = Color(Text(m, "accent"), "#4F79C8"),
                    AccentSoft = Color(Text(m, "accentSoft"), "#E8F0FD"),
                    Preview = preview,
                    Pointer = pointer,
                    Order = order,
                    Roles = roles
                });
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                // A broken optional style must not stop the app or the other styles.
            }
        }
        return found.OrderBy(x => x.Order).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static SchemeConfig LoadConfig()
    {
        var cfg = new SchemeConfig();
        try
        {
            if (File.Exists(ConfigPath))
            {
                var js = new JavaScriptSerializer();
                cfg = js.Deserialize<SchemeConfig>(File.ReadAllText(ConfigPath)) ?? cfg;
            }
        }
        catch (Exception e) when (!(e is OutOfMemoryException)) { }
        cfg.preset = string.IsNullOrWhiteSpace(cfg.preset) ? "catfish" : cfg.preset;
        cfg.size = Math.Max(MinSize, Math.Min(MaxSize, cfg.size));
        return cfg;
    }

    public static void SaveConfig(SchemeConfig cfg)
    {
        cfg.size = Math.Max(MinSize, Math.Min(MaxSize, cfg.size));
        cfg.version = 1;
        File.WriteAllText(ConfigPath, new JavaScriptSerializer().Serialize(cfg));
    }

    public static int GetCursorSize()
    {
        uint value = 0;
        if (!SystemParametersInfo(SPI_GETCURSORSIZE, 0, ref value, 0)) throw new InvalidOperationException("无法读取 Windows 当前光标大小。");
        return (int)value;
    }

    static void SetCursorSize(int pixels)
    {
        if (pixels < MinSize || pixels > MaxSize) throw new ArgumentOutOfRangeException(nameof(pixels), "光标大小必须在 16–96 px 之间。");
        if (!SystemParametersInfo(SPI_SETCURSORSIZE, 0, (IntPtr)pixels, SPIF_UPDATEINIFILE))
            throw new InvalidOperationException("Windows 拒绝了光标大小 " + pixels + " px。");
        int actual = GetCursorSize();
        if (actual != pixels) throw new InvalidOperationException("光标大小读取回验失败：请求 " + pixels + " px，系统返回 " + actual + " px。");
    }

    public static void Apply(CursorScheme style, int pixels)
    {
        if (style == null) throw new ArgumentNullException(nameof(style));
        if (pixels < MinSize || pixels > MaxSize) throw new ArgumentOutOfRangeException(nameof(pixels), "光标大小必须在 16–96 px 之间。");
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var role in RoleOrder)
        {
            if (!style.Roles.TryGetValue(role, out var path) || string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new FileNotFoundException("样式「" + style.Name + "」缺少 " + role + " 的光标文件。");
            paths[role] = Path.GetFullPath(path);
        }

        int level = (int)Math.Round((pixels - 32) / 16.0, MidpointRounding.AwayFromZero) + 1;
        level = Math.Max(1, Math.Min(15, level));
        using (var accessibility = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Accessibility"))
        {
            if (accessibility == null) throw new InvalidOperationException("无法写入无障碍光标设置。");
            accessibility.SetValue("CursorSize", (uint)level, RegistryValueKind.DWord);
            accessibility.SetValue("CursorType", (uint)0, RegistryValueKind.DWord);
        }
        SetCursorSize(pixels);

        string schemeName = "光标小栈 · " + style.Name;
        using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
        {
            if (key == null) throw new InvalidOperationException("无法写入当前用户的光标配置。");
            using (var schemes = key.OpenSubKey("Schemes", true) ?? key.CreateSubKey("Schemes"))
            {
                if (schemes == null) throw new InvalidOperationException("无法写入光标方案列表。");
                schemes.SetValue(schemeName, string.Join(",", RoleOrder.Select(role => paths[role])), RegistryValueKind.ExpandString);
            }
            key.SetValue("", schemeName, RegistryValueKind.String);
            key.SetValue("Scheme Source", (uint)1, RegistryValueKind.DWord);
            foreach (var role in RoleOrder) key.SetValue(role, paths[role], RegistryValueKind.ExpandString);
            key.SetValue("precisionhair", paths["Crosshair"], RegistryValueKind.ExpandString);
            key.SetValue("CursorBaseSize", (uint)pixels, RegistryValueKind.DWord);
        }

        bool ok = SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_SENDCHANGE);
        if (!ok) ok = SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
        if (!ok) throw new InvalidOperationException("重新加载系统光标失败。");
    }

    public static string ActiveId(IEnumerable<CursorScheme> styles)
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
            {
                if (key == null) return null;
                foreach (var style in styles)
                {
                    bool all = true;
                    foreach (var role in RoleOrder)
                    {
                        var actual = key.GetValue(role, null, DoNotExpand) as string;
                        if (string.IsNullOrWhiteSpace(actual) || !style.Roles.TryGetValue(role, out var expected)) { all = false; break; }
                        string a, b;
                        try { a = FullPath(Root, actual); b = FullPath(Root, expected); } catch { all = false; break; }
                        if (!string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) { all = false; break; }
                    }
                    if (all) return style.Id;
                }
            }
        }
        catch (Exception e) when (!(e is OutOfMemoryException)) { }
        return null;
    }

    public static bool ApplySaved()
    {
        var cfg = LoadConfig();
        var style = LoadStyles().FirstOrDefault(x => x.Id == cfg.preset);
        if (style == null) return false;
        Apply(style, cfg.size);
        return true;
    }

    public static bool ApplyById(string id, int pixels)
    {
        var cfg = LoadConfig();
        var style = LoadStyles().FirstOrDefault(x => x.Id == id);
        if (style == null) return false;
        int size = pixels > 0 ? Math.Max(MinSize, Math.Min(MaxSize, pixels)) : cfg.size;
        Apply(style, size);
        cfg.preset = style.Id;
        cfg.size = size;
        SaveConfig(cfg);
        return true;
    }

    public static void SetAutoApply(bool enable)
    {
        using (var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
        {
            if (run == null) throw new InvalidOperationException("无法打开当前用户的启动项注册表。");
            if (enable) run.SetValue(AutoRunName, "\"" + Program.Exe + "\" --apply-saved", RegistryValueKind.String);
            else run.DeleteValue(AutoRunName, false);
        }
    }

    public static void SyncAutoApply()
    {
        try { SetAutoApply(LoadConfig().autoApply); }
        catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is IOException) { }
    }
}
