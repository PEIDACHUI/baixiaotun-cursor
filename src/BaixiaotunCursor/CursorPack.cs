using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Baixiaotun;

/// <summary>一个系统指针角色。Key = 注册表值名，Display = 中文名，Res = 内嵌资源文件名。</summary>
public sealed record CursorDef(string Key, string Display, string Reg, string Res, string DefaultFile);

/// <summary>一套形象。</summary>
public sealed record SkinInfo(string Key, string Name);

public static class CursorPack
{
    public static readonly SkinInfo[] Skins =
    {
        new("tjb", "黑橙 TJB"),
        new("blue", "蓝色冲锋衣"),
    };

    public static SkinInfo Default => Skins[0];

    public static readonly CursorDef[] All =
    {
        new("Arrow",       "普通选择",     "Arrow",       "Arrow.ani",       "aero_arrow.cur"),
        new("Help",        "帮助选择",     "Help",        "Help.ani",        "aero_helpsel.cur"),
        new("AppStarting", "后台处理中",   "AppStarting", "AppStarting.ani", "aero_working.ani"),
        new("Wait",        "忙碌",         "Wait",        "Wait.ani",        "aero_busy.ani"),
        new("Crosshair",   "精确选择",     "Crosshair",   "Crosshair.ani",   "cross_r.cur"),
        new("IBeam",       "文本选择",     "IBeam",       "IBeam.ani",       "beam_r.cur"),
        new("NWPen",       "手写",         "NWPen",       "NWPen.ani",       "pen_r.cur"),
        new("No",          "不可用",       "No",          "No.ani",          "aero_unavail.cur"),
        new("SizeNS",      "垂直调整",     "SizeNS",      "SizeNS.ani",      "aero_ns.cur"),
        new("SizeWE",      "水平调整",     "SizeWE",      "SizeWE.ani",      "aero_ew.cur"),
        new("SizeNWSE",    "左上/右下调整", "SizeNWSE",    "SizeNWSE.ani",    "aero_nwse.cur"),
        new("SizeNESW",    "右上/左下调整", "SizeNESW",    "SizeNESW.ani",    "aero_nesw.cur"),
        new("SizeAll",     "四向移动",     "SizeAll",     "SizeAll.ani",     "aero_move.cur"),
        new("UpArrow",     "备用选择",     "UpArrow",     "UpArrow.ani",     "aero_up.cur"),
        new("Hand",        "链接选择",     "Hand",        "Hand.ani",        "aero_link.cur"),
    };

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadImage(IntPtr hinst, string name, uint type, int cx, int cy, uint load);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyCursor(IntPtr hCursor);

    public static Stream? OpenResource(string skin, string res)
    {
        var asm = Assembly.GetExecutingAssembly();
        string suffix = $".{skin}.{res}";
        string? hit = null;
        foreach (var n in asm.GetManifestResourceNames())
        {
            if (n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) { hit = n; break; }
        }
        return hit is null ? null : asm.GetManifestResourceStream(hit);
    }

    /// <summary>从 .ani 里取出所有 icon 块的原始字节（每个是一份完整的 .cur 文件）。</summary>
    public static List<byte[]> ReadFrames(string aniPath)
    {
        var result = new List<byte[]>();
        var b = File.ReadAllBytes(aniPath);
        int off = 12;
        while (off + 8 <= b.Length)
        {
            string id = Encoding.ASCII.GetString(b, off, 4);
            long size = BitConverter.ToUInt32(b, off + 4);
            if (id == "LIST" && off + 12 <= b.Length &&
                Encoding.ASCII.GetString(b, off + 8, 4) == "fram")
            {
                int p = off + 12;
                int end = (int)Math.Min(b.Length, off + 8 + size);
                while (p + 8 <= end)
                {
                    string sid = Encoding.ASCII.GetString(b, p, 4);
                    long ssz = BitConverter.ToUInt32(b, p + 4);
                    if (sid == "icon" && ssz > 0 && p + 8 + ssz <= b.Length)
                    {
                        var chunk = new byte[ssz];
                        Array.Copy(b, p + 8, chunk, 0, (int)ssz);
                        result.Add(chunk);
                    }
                    if (ssz <= 0) break;
                    p += 8 + (int)ssz + ((int)ssz % 2);
                }
            }
            if (size <= 0 || size > b.Length) break;
            off += 8 + (int)size + ((int)size % 2);
        }
        return result;
    }

    /// <summary>把 .ani 拆成一组位图帧，供界面预览使用。</summary>
    public static Bitmap[] LoadFrames(string aniPath, string key)
    {
        if (!File.Exists(aniPath)) return Array.Empty<Bitmap>();
        var chunks = ReadFrames(aniPath);
        var dir = Path.Combine(Path.GetTempPath(), "BaixiaotunCursor", "frames");
        Directory.CreateDirectory(dir);
        var list = new List<Bitmap>(chunks.Count);
        for (int i = 0; i < chunks.Count; i++)
        {
            var file = Path.Combine(dir, $"{key}_{i}.cur");
            try
            {
                File.WriteAllBytes(file, chunks[i]);
                var h = LoadImage(IntPtr.Zero, file, 2u, 0, 0, 0x10); // IMAGE_CURSOR | LR_LOADFROMFILE
                if (h == IntPtr.Zero) continue;
                using (var ico = Icon.FromHandle(h))
                {
                    var bmp = ico.ToBitmap();
                    list.Add(bmp);
                }
                DestroyCursor(h);
            }
            catch { /* 单帧失败不影响整体 */ }
        }
        return list.ToArray();
    }
}