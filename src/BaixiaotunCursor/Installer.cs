using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;

namespace Baixiaotun;

public static class Installer
{
    public const string SchemeName = "白小豚指针";
    private const string RegPath = @"Control Panel\Cursors";
    private const uint SPI_SETCURSORS = 0x0057;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, IntPtr data, uint flags);

    public static string DataDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BaixiaotunCursor");

    public static string CursorsRoot => Path.Combine(DataDir, "cursors");
    public static string CursorDirFor(string skin) => Path.Combine(CursorsRoot, skin);
    public static string BackupFile => Path.Combine(DataDir, "backup.json");

    /// <summary>把两套形象的内嵌 .ani 释放到本地数据目录。</summary>
    public static void ExtractAssets()
    {
        Directory.CreateDirectory(CursorsRoot);

        // 清掉旧版本留在根目录的扁平 .ani，避免残留和混淆
        try
        {
            foreach (var old in Directory.GetFiles(CursorsRoot, "*.ani", SearchOption.TopDirectoryOnly))
                File.Delete(old);
        }
        catch { }

        foreach (var skin in CursorPack.Skins)
        {
            var dir = CursorDirFor(skin.Key);
            Directory.CreateDirectory(dir);
            foreach (var def in CursorPack.All)
            {
                var target = Path.Combine(dir, def.Res);
                using var s = CursorPack.OpenResource(skin.Key, def.Res);
                if (s is null) continue;
                using var fs = File.Create(target);   // 每次都覆盖，避免旧版同尺寸文件残留
                s.CopyTo(fs);
            }
        }
    }

    public static void Install(string skin)
    {
        ExtractAssets();
        BackupOnce();

        using var key = Registry.CurrentUser.CreateSubKey(RegPath, true);
        if (key is null) throw new InvalidOperationException("无法写入指针注册表，可能被杀毒软件拦截。");

        var dir = CursorDirFor(skin);
        foreach (var def in CursorPack.All)
            key.SetValue(def.Reg, Path.Combine(dir, def.Res), RegistryValueKind.ExpandString);
        key.SetValue("", SchemeName, RegistryValueKind.ExpandString);

        Apply();
    }

    /// <summary>第一次安装前把系统原有方案存下来，只存一次，之后不覆盖。</summary>
    private static void BackupOnce()
    {
        if (File.Exists(BackupFile)) return;
        Directory.CreateDirectory(DataDir);
        var map = new Dictionary<string, string?>();
        using (var key = Registry.CurrentUser.OpenSubKey(RegPath, false))
        {
            if (key is not null)
            {
                foreach (var def in CursorPack.All)
                    map[def.Reg] = key.GetValue(def.Reg) as string;
                map[""] = key.GetValue("") as string;
            }
        }
        File.WriteAllText(BackupFile, JsonSerializer.Serialize(map, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static bool HasBackup => File.Exists(BackupFile);

    /// <summary>当前装着哪套形象；没装我们这套就返回 null。</summary>
    public static string? InstalledSkin()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RegPath, false);
        if (key is null) return null;
        var arrow = key.GetValue("Arrow") as string;
        if (string.IsNullOrEmpty(arrow)) return null;
        foreach (var skin in CursorPack.Skins)
        {
            var dir = CursorDirFor(skin.Key);
            if (arrow.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) return skin.Key;
        }
        return null;
    }

    /// <summary>还原成安装前的指针方案。</summary>
    public static void Restore()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(RegPath, true))
        {
            if (key is null) throw new InvalidOperationException("无法打开指针注册表。");

            if (File.Exists(BackupFile))
            {
                var map = JsonSerializer.Deserialize<Dictionary<string, string?>>(File.ReadAllText(BackupFile))
                          ?? new Dictionary<string, string?>();
                foreach (var def in CursorPack.All)
                {
                    if (map.TryGetValue(def.Reg, out var v) && !string.IsNullOrWhiteSpace(v))
                        key.SetValue(def.Reg, v, RegistryValueKind.ExpandString);
                    else
                        key.DeleteValue(def.Reg, false);
                }
                if (map.TryGetValue("", out var name) && !string.IsNullOrWhiteSpace(name))
                    key.SetValue("", name, RegistryValueKind.ExpandString);
                else
                    key.DeleteValue("", false);
            }
            else
            {
                RestoreSystemDefaults(key);
            }
        }
        Apply();
    }

    /// <summary>即使没有备份，也能一键回到 Windows 默认指针。</summary>
    public static void RestoreSystemDefaults(RegistryKey key)
    {
        foreach (var def in CursorPack.All)
            key.SetValue(def.Reg, "%SystemRoot%\\Cursors\\" + def.DefaultFile, RegistryValueKind.ExpandString);
        key.SetValue("", "Windows 默认", RegistryValueKind.ExpandString);
    }

    /// <summary>卸载：还原指针并清掉释放出来的文件。</summary>
    public static void Uninstall()
    {
        Restore();
        try
        {
            if (Directory.Exists(CursorsRoot))
            {
                foreach (var f in Directory.GetFiles(CursorsRoot, "*", SearchOption.AllDirectories))
                {
                    try { File.Delete(f); } catch { }
                }
                foreach (var d in Directory.GetDirectories(CursorsRoot))
                {
                    try { Directory.Delete(d, true); } catch { }
                }
            }
        }
        catch { }
    }

    private static void Apply()
    {
        // 让系统立刻重新读注册表里的指针，不用注销或重启
        SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
    }
}