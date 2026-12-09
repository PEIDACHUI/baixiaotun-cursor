using System.Drawing;
using System.Linq;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;

namespace CursorGen;

internal sealed class Sprite
{
    public required Bitmap Img;
    public required Bitmap Halo;
    public int W => Img.Width;
    public int H => Img.Height;
}

internal sealed record SkinDef(string Key, string Name, Color Accent, Dictionary<string, string> Poses, double Motion = 1.0);

internal sealed record StateDef(string Key, string Display, string Pose, string Glyph, int HotX, int HotY, int Rate = 5);

/// <summary>一个状态的“表演”：浮沉/缩放/旋转/位移的幅度与频率，单位是像素和度。</summary>
internal sealed record Motion(
    double Bob = 0, double BobHz = 1,
    double Rot = 0, double RotHz = 1,
    double Sx = 0, double Sy = 0, double ScaleHz = 1,
    double ShiftX = 0, double ShiftY = 0, double ShiftHz = 1, double ShiftYPhase = 0);

internal static class Program
{
    private const int Frames = 12;
    private const int Rate = 5;           // 1/60 秒为单位，5 ≈ 83ms

    // 绘制倍率：1 = 指针用的 64×64，放大后可用于海报级导出（所有坐标都按 64 空间设计）
    private static int S = 1;
    private static int Size => 64 * S;
    private static int CharHeight => 50 * S;   // 留出旋转余量

    private static readonly Color InkColor = Color.FromArgb(58, 42, 30);
    private static readonly Color Paper = Color.FromArgb(255, 253, 248);

    private static readonly StateDef[] States =
    {
        new("Arrow",       "普通选择",     "idle",  "arrow",     3,  3),
        new("Help",        "帮助选择",     "happy", "help",      3,  3),
        new("AppStarting", "后台处理中",   "type",  "progress",  3,  3, 4),
        new("Wait",        "忙碌",         "type",  "wait",      16, 16, 3),
        new("Crosshair",   "精确选择",     "idle",  "cross",     16, 16),
        new("IBeam",       "文本选择",     "type",  "ibeam",     16, 16),
        new("NWPen",       "手写",         "type",  "pen",       5,  27),
        new("No",          "不可用",       "happy", "no",        16, 16),
        new("SizeNS",      "垂直调整",     "idle",  "sizeNS",    16, 16),
        new("SizeWE",      "水平调整",     "idle",  "sizeWE",    16, 16),
        new("SizeNWSE",    "左上/右下调整", "idle",  "sizeNWSE",  16, 16),
        new("SizeNESW",    "右上/左下调整", "idle",  "sizeNESW",  16, 16),
        new("SizeAll",     "四向移动",     "idle",  "sizeAll",   16, 16),
        new("UpArrow",     "备用选择",     "idle",  "up",        16, 3),
        new("Hand",        "链接选择",     "happy", "hand",      12, 4),
    };

    /// <summary>逐状态的动作编排：对着原版的动作语义来，但由我们自己画。</summary>
    private static Motion MotionFor(string key) => key switch
    {
        // 普通选择：轻轻呼吸，偶尔眨眼
        "Arrow" => new(Bob: 1.2, BobHz: 1),

        // 帮助选择：歪头（来回摆），像是在问“怎么了”
        "Help" => new(Bob: 0.6, BobHz: 1, Rot: 3.4, RotHz: 1, ShiftX: 0.9, ShiftHz: 1),

        // 后台处理中：手不停敲，身体小幅快颤
        "AppStarting" => new(Bob: 1.5, BobHz: 3, Rot: 2.0, RotHz: 3, Sx: 0.015, Sy: 0.02, ScaleHz: 3),

        // 忙碌：快速上下蹿，带挤压回弹
        "Wait" => new(Bob: 2.4, BobHz: 3, Sx: -0.035, Sy: 0.045, ScaleHz: 3),

        // 精确选择：凑近看清楚（缓慢放大），末尾眨一下
        "Crosshair" => new(Bob: 0.6, BobHz: 1, Sx: 0.04, Sy: 0.035, ScaleHz: 1),

        // 文本选择：左右小幅点头，手在敲键盘
        "IBeam" => new(Bob: 0.5, BobHz: 1, ShiftX: 1.0, ShiftHz: 4),

        // 手写：握笔的手来回划，边写边点头
        "NWPen" => new(Bob: 0.4, BobHz: 1, Rot: 3.2, RotHz: 4, ShiftX: 0.9, ShiftHz: 4),

        // 不可用：摇头（左右摆得大一点，频率慢）
        "No" => new(Rot: 3.8, RotHz: 1, ShiftX: 1.3, ShiftHz: 2),

        // 垂直调整：纵向拉伸，横向略收
        "SizeNS" => new(Sy: 0.09, Sx: -0.035, ScaleHz: 1),

        // 水平调整：横向拉伸，纵向略收
        "SizeWE" => new(Sx: 0.09, Sy: -0.035, ScaleHz: 1),

        // 左上/右下：沿对角线斜靠
        "SizeNWSE" => new(Rot: -3.4, RotHz: 1, Sy: 0.03, ScaleHz: 1),

        // 右上/左下：反方向斜靠
        "SizeNESW" => new(Rot: 3.4, RotHz: 1, Sy: 0.03, ScaleHz: 1),

        // 四向移动：绕小圈晃，像是在四处张望
        "SizeAll" => new(ShiftX: 1.7, ShiftY: 1.7, ShiftHz: 1, ShiftYPhase: Math.PI / 2, Rot: 2.5, RotHz: 1),

        // 备用选择：向上蹦（正弦取正，落下时压一下）
        "UpArrow" => new(ShiftY: -3.2, ShiftHz: 1, Sx: -0.02, Sy: 0.03, ScaleHz: 2),

        // 链接选择：挥手（绕脚底左右摇摆，幅度大、频率快）
        "Hand" => new(Bob: 1.2, BobHz: 2, Rot: 3.6, RotHz: 2, ShiftX: 1.6, ShiftHz: 2),

        _ => new(Bob: 0.8),
    };

    /// <summary>逐状态的姿态序列：同一套动作里换表情，做出“在做这件事”的感觉。</summary>
    private static string PoseFor(string key, int t) => key switch
    {
        "Arrow" => t is 6 or 7 ? "blink" : t is 9 or 10 ? "happy" : "idle",
        "Help" => t is 0 or 1 ? "happy" : t == 8 ? "blink" : "idle",
        "AppStarting" => t % 3 == 0 ? "type" : "idle",
        "Wait" => t % 2 == 0 ? "type" : "idle",
        "Crosshair" => t is 9 or 10 ? "blink" : "idle",
        "IBeam" => t is 5 or 11 ? "idle" : "type",
        "NWPen" => t is 4 or 10 ? "idle" : "type",
        "No" => t is 7 or 8 ? "blink" : "happy",
        "SizeNS" => t is 3 or 9 ? "happy" : "idle",
        "SizeWE" => t is 3 or 9 ? "happy" : "idle",
        "SizeNWSE" => t is 6 ? "blink" : "idle",
        "SizeNESW" => t is 6 ? "blink" : "idle",
        "SizeAll" => t % 4 == 0 ? "happy" : t == 6 ? "blink" : "idle",
        "UpArrow" => t is 3 or 4 ? "happy" : "idle",
        "Hand" => t is 0 or 6 ? "idle" : "happy",
        _ => "idle",
    };

    private static string DefaultSkinDir =>
        @"C:\Users\钉哥\Desktop\白小豚桌宠1.0版\白小豚桌宠1.0版-Windows\app\skins\tjb";

    private static SkinDef[] BuildSkins(string skinDir) => new[]
    {
        new SkinDef("tjb", "黑橙 TJB", Color.FromArgb(240, 140, 46), new Dictionary<string, string>
        {
            ["idle"] = Path.Combine(skinDir, "tjb-idle.png"),
            ["blink"] = Path.Combine(skinDir, "tjb-blink.png"),
            ["happy"] = Path.Combine(skinDir, "tjb-happy.png"),
            ["type"] = Path.Combine(skinDir, "tjb-type.png"),
        }),
        new SkinDef("blue", "蓝色冲锋衣", Color.FromArgb(103, 158, 214), new Dictionary<string, string>
        {
            ["idle"] = Path.Combine(skinDir, "blue-idle.png"),
            ["blink"] = Path.Combine(skinDir, "blue-blink.png"),
            ["happy"] = Path.Combine(skinDir, "blue-happy.png"),
            ["type"] = Path.Combine(skinDir, "blue-type.png"),
        }, 1.45),   // 蓝色这版动作放大一档，表情切换也更勤
    };

    /// <summary>海报用：把指定形象的 15 个状态各导出一张高分辨率 PNG（--pose S outDir skinKey frame）。</summary>
    private static int PoseExport(string[] args)
    {
        S = int.Parse(args[1]);
        string outDir = args[2];
        string skinKey = args[3];
        int frame = args.Length > 4 ? int.Parse(args[4]) : 3;

        var skin = BuildSkins(DefaultSkinDir).First(s => s.Key == skinKey);
        var sprites = skin.Poses.ToDictionary(kv => kv.Key, kv => MakeSprite(kv.Value, CharHeight));
        Directory.CreateDirectory(outDir);

        foreach (var st in States)
        {
            using var f = RenderFrame(st, skin, sprites, frame);
            f.Save(Path.Combine(outDir, st.Key + ".png"), ImageFormat.Png);
            Console.WriteLine($"{skinKey}/{st.Key}.png  {Size}px  {st.Display}");
        }
        return 0;
    }

    private static int Main(string[] args)
    {
        if (args.Length > 1 && args[0] == "--s") { S = int.Parse(args[1]); args = args.Skip(2).ToArray(); }
        if (args.Length > 0 && args[0] == "--pose") return PoseExport(args);

        string skinDir = args.Length > 0 ? args[0] : DefaultSkinDir;
        string outRoot = args.Length > 1 ? args[1]
            : @"C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针\src\BaixiaotunCursor\assets\cursors";
        string? sheetPath = args.Length > 2 ? args[2] : null;

        var skins = BuildSkins(skinDir);

        var sheetRows = new List<(string Label, List<Bitmap> Frames)>();
        var spritesCache = new Dictionary<string, Dictionary<string, Sprite>>();
        var spritesForPrev = new Dictionary<string, Dictionary<string, Sprite>>();

        foreach (var skin in skins)
        {
            var sprites = new Dictionary<string, Sprite>();
            foreach (var kv in skin.Poses)
            {
                if (!File.Exists(kv.Value)) { Console.WriteLine($"缺少素材: {kv.Value}"); return 2; }
                sprites[kv.Key] = MakeSprite(kv.Value, CharHeight);
            }

            string skinOut = Path.Combine(outRoot, skin.Key);
            Directory.CreateDirectory(skinOut);

            foreach (var state in States)
            {
                var frames = new List<Bitmap>();
                for (int t = 0; t < Frames; t++)
                    frames.Add(RenderFrame(state, skin, sprites, t));

                var chunks = frames.Select(f => ToCursorBytes(f, state.HotX * S, state.HotY * S)).ToList();
                var ani = BuildAni(chunks, state.Rate);
                File.WriteAllBytes(Path.Combine(skinOut, state.Key + ".ani"), ani);
                Console.WriteLine($"{skin.Key}/{state.Key}.ani  {ani.Length / 1024} KB  {frames.Count} 帧");

                if (sheetPath is not null) sheetRows.Add(($"{skin.Key} · {state.Display}", frames));
                else foreach (var f in frames) f.Dispose();
            }

            spritesCache[skin.Key] = sprites;
            if (sheetPath is not null) spritesForPrev[skin.Key] = sprites;
        }

        if (sheetPath is not null) SaveSheet(sheetRows, sheetPath);
        if (args.Length > 3) SaveZoom(args[3], skins, States, spritesCache);
        return 0;
    }

    // ---------- 角色素材 ----------

    private static Sprite MakeSprite(string path, int targetH)
    {
        using var src = new Bitmap(path);
        var box = AlphaBounds(src);
        int w = Math.Max(1, (int)Math.Round(box.Width * (double)targetH / box.Height));

        // 先裁到内容边界，再逐级减半，最后一步双三次，避免大比例缩放糊掉
        var current = new Bitmap(box.Width, box.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(current))
            g.DrawImage(src, new Rectangle(0, 0, box.Width, box.Height), box, GraphicsUnit.Pixel);

        while (current.Width / 2 >= w && current.Height / 2 >= targetH)
        {
            var half = new Bitmap(Math.Max(1, current.Width / 2), Math.Max(1, current.Height / 2), PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(half))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(current, new Rectangle(0, 0, half.Width, half.Height));
            }
            current.Dispose();
            current = half;
        }

        var bmp = new Bitmap(w, targetH, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImage(current, new Rectangle(0, 0, w, targetH));
        }
        current.Dispose();

        return new Sprite { Img = bmp, Halo = BuildHalo(bmp) };
    }

    private static Rectangle AlphaBounds(Bitmap bmp)
    {
        int minX = bmp.Width, minY = bmp.Height, maxX = -1, maxY = -1;
        var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[data.Stride * bmp.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (int y = 0; y < bmp.Height; y++)
            {
                int row = y * data.Stride;
                for (int x = 0; x < bmp.Width; x++)
                {
                    if (buf[row + x * 4 + 3] > 10)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
        }
        finally { bmp.UnlockBits(data); }

        if (maxX < 0) return new Rectangle(0, 0, bmp.Width, bmp.Height);
        return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    private static Bitmap BuildHalo(Bitmap src)
    {
        var halo = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        var data = src.LockBits(new Rectangle(0, 0, src.Width, src.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var dst = halo.LockBits(new Rectangle(0, 0, halo.Width, halo.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[data.Stride * src.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            var outBuf = new byte[dst.Stride * halo.Height];
            for (int y = 0; y < src.Height; y++)
            {
                for (int x = 0; x < src.Width; x++)
                {
                    byte a = buf[y * data.Stride + x * 4 + 3];
                    if (a < 60) continue;
                    int i = y * dst.Stride + x * 4;
                    outBuf[i + 0] = 255; outBuf[i + 1] = 255; outBuf[i + 2] = 255;
                    outBuf[i + 3] = (byte)Math.Min(150, (int)a);
                }
            }
            System.Runtime.InteropServices.Marshal.Copy(outBuf, 0, dst.Scan0, outBuf.Length);
        }
        finally { src.UnlockBits(data); halo.UnlockBits(dst); }
        return halo;
    }

    // ---------- 单帧绘制 ----------

    private static Bitmap RenderFrame(StateDef state, SkinDef skin, Dictionary<string, Sprite> sprites, int t)
    {
        var bmp = new Bitmap(Size, Size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        double phase = t / (double)Frames;

        // 姿态：按状态换表情
        string pose = PoseFor(state.Key, t);
        double act = skin.Motion;
        if (act > 1.2)
        {
            // 动作幅度大的形象：表情多换几次，看着更活泼
            if (pose == "idle" && t % 3 == 1) pose = "blink";
            else if (pose == "idle" && t % 3 == 2) pose = "happy";
        }
        if (!sprites.ContainsKey(pose)) pose = "idle";
        var sprite = sprites[pose];

        // 动作：按状态编排的浮沉 / 缩放 / 旋转 / 位移
        var m = MotionFor(state.Key);
        double tau = Math.PI * 2;
        double sxv = 1 + m.Sx * act * Math.Sin(tau * m.ScaleHz * phase);
        double syv = 1 + m.Sy * act * Math.Sin(tau * m.ScaleHz * phase);
        double rot = m.Rot * act * Math.Sin(tau * m.RotHz * phase);
        double offX = m.ShiftX * act * Math.Sin(tau * m.ShiftHz * phase);
        double offY = m.Bob * act * Math.Sin(tau * m.BobHz * phase)
                    + m.ShiftY * act * Math.Sin(tau * m.ShiftHz * phase + m.ShiftYPhase);

        // 幅度档位高的形象再加一层二倍频的小抖动，动作更“忙”
        double extra = Math.Max(0, act - 1);
        if (extra > 0)
        {
            offY += 0.7 * extra * Math.Sin(tau * 2 * m.BobHz * phase + Math.PI / 3);
            rot += 1.8 * extra * Math.Sin(tau * 2 * m.RotHz * phase + Math.PI / 4);
            offX += 0.5 * extra * Math.Sin(tau * 2 * m.ShiftHz * phase + Math.PI / 2);
        }

        int w = sprite.W, h = sprite.H;
        float pivotX = Size - 5 * S - w / 2f + (float)offX * S;   // 右边留余量给旋转
        float pivotY = Size - 2 * S + (float)offY * S;            // 以脚底为轴，重心稳一些
        float drawX = pivotX - w / 2f;
        float drawY = pivotY - h;

        var st = g.Save();
        g.TranslateTransform(pivotX, pivotY);
        g.RotateTransform((float)Math.Clamp(rot, -4.2, 4.2));
        g.ScaleTransform((float)sxv, (float)syv);
        g.TranslateTransform(-pivotX, -pivotY);

        for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
                if (ox != 0 || oy != 0)
                    g.DrawImage(sprite.Halo, drawX + ox * S, drawY + oy * S, w, h);
        g.DrawImage(sprite.Img, drawX, drawY, w, h);
        g.Restore(st);

        // 符号完全静止，跟原版一致：动的是形象本身
        var gs = g.Save();
        g.ScaleTransform(S, S);
        DrawGlyph(g, state.Glyph, skin.Accent, 0, 0, 0);
        g.Restore(gs);

        return bmp;
    }

    private static void DrawGlyph(Graphics g, string glyph, Color accent, double phase, int t, int dy)
    {
        switch (glyph)
        {
            case "arrow":
                DrawArrow(g, 1, 1 + dy, 1.0f, -2f);
                break;

            case "help":
                DrawArrow(g, 0, 0 + dy, 0.9f, -4f);
                DrawBadge(g, 21, 19 + dy, accent, "?");
                break;

            case "progress":
                DrawArrow(g, 0, 0 + dy, 0.9f, -4f);
                DrawProgress(g, 21f, 19f + dy, 8.0f, (float)(phase * 360));
                break;

            case "wait":
                DrawHourglass(g, 16, 16 + dy, phase);
                break;

            case "cross":
                DrawCrosshair(g, 16, 16 + dy);
                break;

            case "ibeam":
                DrawIBeam(g, 16, 16 + dy);
                break;

            case "pen":
                DrawPencil(g, 15f, 16f + dy, -45f + (float)(Math.Sin(phase * Math.PI * 2) * 3.0), accent);
                break;

            case "no":
                DrawNoEntry(g, 16, 16 + dy);
                break;

            case "sizeNS":
                DrawDoubleArrow(g, 16, 16 + dy, 0f, 1f + Pulse(phase));
                break;

            case "sizeWE":
                DrawDoubleArrow(g, 16, 16 + dy, 90f, 1f + Pulse(phase));
                break;

            case "sizeNWSE":
                DrawDoubleArrow(g, 16, 16 + dy, 45f, 1f + Pulse(phase));
                break;

            case "sizeNESW":
                DrawDoubleArrow(g, 16, 16 + dy, 135f, 1f + Pulse(phase));
                break;

            case "sizeAll":
                DrawDoubleArrow(g, 16, 16 + dy, 0f, 1f + Pulse(phase));
                DrawDoubleArrow(g, 16, 16 + dy, 90f, 1f + Pulse(phase));
                break;

            case "up":
                DrawUpArrow(g, 16, 15 + dy);
                break;

            case "hand":
                DrawLink(g, 15.5f, 15.5f + dy, (float)(Math.Sin(phase * Math.PI * 2) * 5.0), accent);
                break;
        }
    }

    private static float Pulse(double phase) => (float)(Math.Sin(phase * Math.PI * 2) * 0.05);

    // ---------- 图形 ----------

    private static void Ink(Graphics g, GraphicsPath path, Color fill, float outline = 3.6f)
    {
        using (var pen = new Pen(InkColor, outline) { LineJoin = LineJoin.Round })
            g.DrawPath(pen, path);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
    }

    private static void InkLine(Graphics g, PointF a, PointF b, Color color, float width)
    {
        using (var pen = new Pen(InkColor, width + 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLine(pen, a, b);
        using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLine(pen, a, b);
    }

    private static void DrawArrow(Graphics g, float x, float y, float scale, float rot)
    {
        var st = g.Save();
        g.TranslateTransform(x + 9f * scale, y + 9f * scale);
        g.RotateTransform(rot);
        g.ScaleTransform(scale, scale);
        g.TranslateTransform(-9f, -9f);

        using var p = new GraphicsPath();
        p.AddPolygon(new[]
        {
            new PointF(1.5f, 1.5f), new PointF(1.5f, 24f), new PointF(6.6f, 19.1f),
            new PointF(10.1f, 26.4f), new PointF(13.4f, 24.7f), new PointF(9.9f, 17.5f),
            new PointF(16.8f, 17.5f)
        });
        Ink(g, p, Paper);
        g.Restore(st);
    }

    private static void DrawBadge(Graphics g, float cx, float cy, Color accent, string text)
    {
        float r = 8.2f;
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(cx - r, cy - r, r * 2, r * 2);
            using (var pen = new Pen(InkColor, 3.4f)) g.DrawPath(pen, p);
            using var b = new SolidBrush(accent);
            g.FillPath(b, p);
        }
        using var font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold, GraphicsUnit.Pixel);
        var s = g.MeasureString(text, font);
        g.DrawString(text, font, Brushes.White, cx - s.Width / 2f + 0.5f, cy - s.Height / 2f + 0.5f);
    }

    private static void DrawProgress(Graphics g, float cx, float cy, float r, float angle)
    {
        var rect = new RectangleF(cx - r, cy - r, r * 2, r * 2);
        using (var pen = new Pen(InkColor, 6.6f)) g.DrawEllipse(pen, rect);
        using (var pen = new Pen(Color.FromArgb(255, 253, 248), 3.6f)) g.DrawEllipse(pen, rect);
        using (var pen = new Pen(Color.FromArgb(96, 176, 116), 3.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(pen, rect, angle, 105);
    }

    private static void DrawHourglass(Graphics g, float cx, float cy, double phase)
    {
        var st = g.Save();
        g.TranslateTransform(cx, cy);

        using var glass = new GraphicsPath();
        glass.AddPolygon(new[]
        {
            new PointF(-11f, -13f), new PointF(11f, -13f),
            new PointF(11f, -9.5f), new PointF(3.2f, -0.6f),
            new PointF(11f, 9.5f), new PointF(11f, 13f),
            new PointF(-11f, 13f), new PointF(-11f, 9.5f),
            new PointF(-3.2f, -0.6f), new PointF(-11f, -9.5f)
        });

        using (var white = new SolidBrush(Color.FromArgb(255, 255, 255)))
            g.FillPath(white, glass);

        // 沙子从上往下流：上半变少、下半变多
        float p = (float)phase;
        using (var sand = new SolidBrush(Color.FromArgb(240, 176, 88)))
        {
            var st2 = g.Save();
            g.SetClip(glass, CombineMode.Intersect);

            float topH = 9.4f * (1f - p);
            if (topH > 0.4f) g.FillRectangle(sand, -11f, -12.6f, 22f, topH);

            float botH = 9.4f * p;
            if (botH > 0.4f) g.FillRectangle(sand, -11f, 12.6f - botH, 22f, botH);

            if (p > 0.08f && p < 0.95f)
                g.FillRectangle(sand, -0.75f, -1.6f, 1.5f, 5.2f);

            g.Restore(st2);
        }

        using (var pen = new Pen(InkColor, 3.8f) { LineJoin = LineJoin.Round })
            g.DrawPath(pen, glass);
        using (var bar = new Pen(InkColor, 3.0f))
        {
            g.DrawLine(bar, -11.6f, -13.2f, 11.6f, -13.2f);
            g.DrawLine(bar, -11.6f, 13.2f, 11.6f, 13.2f);
        }
        g.Restore(st);
    }

    private static void DrawCrosshair(Graphics g, float cx, float cy)
    {
        InkLine(g, new PointF(cx - 13, cy), new PointF(cx - 4, cy), Paper, 2.6f);
        InkLine(g, new PointF(cx + 4, cy), new PointF(cx + 13, cy), Paper, 2.6f);
        InkLine(g, new PointF(cx, cy - 13), new PointF(cx, cy - 4), Paper, 2.6f);
        InkLine(g, new PointF(cx, cy + 4), new PointF(cx, cy + 13), Paper, 2.6f);
    }

    private static void DrawIBeam(Graphics g, float cx, float cy)
    {
        InkLine(g, new PointF(cx, cy - 12), new PointF(cx, cy + 12), Paper, 2.8f);
        InkLine(g, new PointF(cx - 6.5f, cy - 12), new PointF(cx + 6.5f, cy - 12), Paper, 2.8f);
        InkLine(g, new PointF(cx - 6.5f, cy + 12), new PointF(cx + 6.5f, cy + 12), Paper, 2.8f);
    }

    private static void DrawPencil(Graphics g, float cx, float cy, float angle, Color accent)
    {
        var st = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(angle);

        using (var body = new GraphicsPath())
        {
            body.AddPolygon(new[]
            {
                new PointF(-4.2f, -11f), new PointF(4.2f, -11f),
                new PointF(4.2f, 7f), new PointF(-4.2f, 7f)
            });
            Ink(g, body, Paper, 3.4f);
        }
        using (var band = new SolidBrush(accent))
            g.FillRectangle(band, -4.2f, -11f, 8.4f, 4.4f);
        using (var bandPen = new Pen(InkColor, 1.6f))
            g.DrawLine(bandPen, -4.2f, -6.6f, 4.2f, -6.6f);

        using (var tip = new GraphicsPath())
        {
            tip.AddPolygon(new[] { new PointF(-4.2f, 7f), new PointF(4.2f, 7f), new PointF(0f, 14f) });
            Ink(g, tip, Color.FromArgb(247, 218, 170), 3.2f);
        }
        using (var core = new SolidBrush(InkColor))
            g.FillPolygon(core, new[] { new PointF(-1.6f, 11.4f), new PointF(1.6f, 11.4f), new PointF(0f, 14f) });

        g.Restore(st);
    }

    private static void DrawNoEntry(Graphics g, float cx, float cy)
    {
        float r = 11.5f;
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(cx - r, cy - r, r * 2, r * 2);
            using (var pen = new Pen(InkColor, 3.6f)) g.DrawPath(pen, p);
            using var b = new SolidBrush(Color.FromArgb(214, 82, 74));
            g.FillPath(b, p);
        }
        using (var pen = new Pen(Color.White, 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLine(pen, cx - 6.4f, cy + 6.4f, cx + 6.4f, cy - 6.4f);
    }

    private static void DrawDoubleArrow(Graphics g, float cx, float cy, float angle, float scale)
    {
        var st = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(angle);
        g.ScaleTransform(scale, scale);

        using var p = new GraphicsPath();
        p.AddPolygon(new[]
        {
            new PointF(0f, -13f), new PointF(5.4f, -7.4f), new PointF(2.3f, -7.4f),
            new PointF(2.3f, 7.4f), new PointF(5.4f, 7.4f), new PointF(0f, 13f),
            new PointF(-5.4f, 7.4f), new PointF(-2.3f, 7.4f), new PointF(-2.3f, -7.4f),
            new PointF(-5.4f, -7.4f)
        });
        Ink(g, p, Paper, 3.4f);
        g.Restore(st);
    }

    private static void DrawUpArrow(Graphics g, float cx, float cy)
    {
        var st = g.Save();
        g.TranslateTransform(cx, cy);
        using var p = new GraphicsPath();
        p.AddPolygon(new[]
        {
            new PointF(0f, -12.5f), new PointF(6.4f, -5.4f), new PointF(2.6f, -5.4f),
            new PointF(2.6f, 12.5f), new PointF(-2.6f, 12.5f), new PointF(-2.6f, -5.4f),
            new PointF(-6.4f, -5.4f)
        });
        Ink(g, p, Paper, 3.6f);
        g.Restore(st);
    }

    private static void DrawLink(Graphics g, float cx, float cy, float angle, Color accent)
    {
        var st = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(-35 + angle);

        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -9.6f : 0.6f;
            using var p = new GraphicsPath();
            p.AddArc(x, -4.4f, 8.8f, 8.8f, 90, 180);
            p.AddArc(x + 5.4f, -4.4f, 8.8f, 8.8f, 270, 180);
            p.CloseFigure();
            using (var pen = new Pen(InkColor, 6.6f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
            using (var pen = new Pen(Color.FromArgb(255, 253, 248), 3.4f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
        }

        using (var b = new SolidBrush(accent))
        {
            g.FillRectangle(b, -1.6f, -5.0f, 3.2f, 10f);
            using var pen = new Pen(InkColor, 1.4f);
            g.DrawRectangle(pen, -1.6f, -5.0f, 3.2f, 10f);
        }
        g.Restore(st);
    }

    // ---------- 打包 ----------

    private static byte[] ToCursorBytes(Bitmap bmp, int hotX, int hotY)
    {
        int w = bmp.Width, h = bmp.Height;
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);

        int stride = ((w + 31) / 32) * 4;      // AND 掩码每行字节数
        int maskSize = stride * h;
        int xorSize = w * h * 4;

        bw.Write((ushort)0);                    // reserved
        bw.Write((ushort)2);                    // 2 = cursor
        bw.Write((ushort)1);                    // 1 个图像

        bw.Write((byte)w); bw.Write((byte)h);
        bw.Write((byte)0); bw.Write((byte)0);
        bw.Write((ushort)hotX); bw.Write((ushort)hotY);   // 热点
        bw.Write((uint)(40 + xorSize + maskSize));
        bw.Write((uint)22);

        bw.Write((uint)40);
        bw.Write(w);
        bw.Write(h * 2);
        bw.Write((ushort)1);
        bw.Write((ushort)32);
        bw.Write(0u);
        bw.Write((uint)xorSize);
        bw.Write(0); bw.Write(0); bw.Write(0u); bw.Write(0u);

        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[data.Stride * h];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (int y = h - 1; y >= 0; y--)
                bw.Write(buf, y * data.Stride, w * 4);
        }
        finally { bmp.UnlockBits(data); }

        var mask = new byte[maskSize];
        var bits = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[bits.Stride * h];
            System.Runtime.InteropServices.Marshal.Copy(bits.Scan0, buf, 0, buf.Length);
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y);
                for (int x = 0; x < w; x++)
                {
                    if (buf[y * bits.Stride + x * 4 + 3] < 128)
                        mask[row * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                }
            }
        }
        finally { bmp.UnlockBits(bits); }
        bw.Write(mask);

        bw.Flush();
        return ms.ToArray();
    }

    private static byte[] BuildAni(List<byte[]> frames, int rate)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);

        bw.Write(Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(0);                                  // 稍后回填
        bw.Write(Encoding.ASCII.GetBytes("ACON"));

        bw.Write(Encoding.ASCII.GetBytes("anih"));
        bw.Write(36);                                 // anih 数据长度
        bw.Write(36);                                 // cbSize（这个字段漏写会让整块错位）
        bw.Write(frames.Count);                       // nFrames
        bw.Write(frames.Count);                       // nSteps
        bw.Write(0);                                  // iWidth
        bw.Write(0);                                  // iHeight
        bw.Write(0);                                  // iBitCount
        bw.Write(0);                                  // nPlanes
        bw.Write(rate);                               // iDispRate（各状态节奏不同）
        bw.Write(1);                                  // bfAttributes: AF_ICON

        int listSize = 4 + frames.Sum(f => 8 + f.Length + (f.Length % 2));
        bw.Write(Encoding.ASCII.GetBytes("LIST"));
        bw.Write(listSize);
        bw.Write(Encoding.ASCII.GetBytes("fram"));
        foreach (var f in frames)
        {
            bw.Write(Encoding.ASCII.GetBytes("icon"));
            bw.Write(f.Length);
            bw.Write(f);
            if (f.Length % 2 == 1) bw.Write((byte)0);
        }

        bw.Flush();
        var bytes = ms.ToArray();
        BitConverter.GetBytes(bytes.Length - 8).CopyTo(bytes, 4);
        return bytes;
    }

    // ---------- 检查图 ----------

    private static void SaveZoom(string path, SkinDef[] skins, StateDef[] states, Dictionary<string, Dictionary<string, Sprite>> cache)
    {
        var skin = skins[0];
        var sprites = cache[skin.Key];
        int scale = 6, cell = Size * scale + 6, cols = 5;
        int rows = (states.Length + cols - 1) / cols;
        using var sheet = new Bitmap(cell * cols, cell * rows + 24, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(sheet);
        g.Clear(Color.FromArgb(58, 58, 58));
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using var font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel);

        for (int i = 0; i < states.Length; i++)
        {
            var state = states[i];
            using var frame = RenderFrame(state, skin, sprites, 0);
            int cx = (i % cols) * cell, cy = (i / cols) * cell + 20;
            g.DrawImage(frame, cx + 3, cy + 3, Size * scale, Size * scale);
            g.DrawString(state.Display, font, Brushes.White, cx + 6, cy - 16);
        }
        sheet.Save(path, ImageFormat.Png);
        Console.WriteLine("放大图: " + path);
    }

    private static void SaveSheet(List<(string Label, List<Bitmap> Frames)> rows, string path)
    {
        int scale = 3, cell = Size * scale + 8;
        int labelW = 190;
        using var sheet = new Bitmap(labelW + Frames * cell, rows.Count * cell, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(sheet);
        g.Clear(Color.FromArgb(255, 246, 236));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using var font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel);

        for (int r = 0; r < rows.Count; r++)
        {
            g.DrawString(rows[r].Label, font, Brushes.Black, 8, r * cell + cell / 2 - 8);
            for (int c = 0; c < rows[r].Frames.Count; c++)
            {
                var bmp = rows[r].Frames[c];
                var rect = new Rectangle(labelW + c * cell + 4, r * cell + 4, Size * scale, Size * scale);
                using (var bg = new SolidBrush(Color.FromArgb(255, 252, 246))) g.FillRectangle(bg, rect);
                using (var pen = new Pen(Color.FromArgb(235, 220, 200))) g.DrawRectangle(pen, rect);
                g.DrawImage(bmp, rect);
            }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        sheet.Save(path, ImageFormat.Png);
        Console.WriteLine("检查图: " + path);
        foreach (var row in rows) foreach (var f in row.Frames) f.Dispose();
    }
}
