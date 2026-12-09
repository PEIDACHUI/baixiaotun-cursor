using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;

namespace CursorPreview;

internal static class Program
{
    const int Base = 64;          // 设计坐标系（所有坐标、动作参数都按 64 空间写）
    const int S = 4;              // 输出倍率：64 → 256×256 帧，4 倍超采样，缩放不再糊
    const int Size = Base * S;
    const int Frames = 12;

    static readonly Color Ink = Color.FromArgb(58, 42, 30);
    static readonly Color Paper = Color.FromArgb(255, 253, 248);

    // UseGlyph：道具在 64px 下太小，改用清晰矢量符号；否则直接用原画里的道具
    static readonly (string Key, string Label, bool UseGlyph, int CharH, int HotX, int HotY)[] States =
    {
        ("Arrow", "普通选择", false, 52, 7, 12), ("Help", "帮助选择", false, 56, 26, 14), ("AppStarting", "后台处理中", true, 44, 3, 3),
        ("Wait", "忙碌", false, 56, 16, 16), ("Crosshair", "精确选择", true, 46, 13, 15), ("IBeam", "文本选择", true, 44, 12, 17),
        ("NWPen", "手写", false, 56, 14, 40), ("No", "不可用", false, 56, 16, 16), ("SizeNS", "垂直调整", true, 42, 12, 17),
        ("SizeWE", "水平调整", false, 54, 16, 16), ("SizeNWSE", "左上/右下调整", false, 54, 16, 16), ("SizeNESW", "右上/左下调整", false, 54, 16, 16),
        ("SizeAll", "四向移动", true, 42, 12, 16), ("UpArrow", "备用选择", true, 40, 10, 14), ("Hand", "链接选择", false, 56, 18, 28),
    };

    record Motion(double Bob = 0, double BobHz = 1, double Rot = 0, double RotHz = 1,
                  double Sx = 0, double Sy = 0, double ScaleHz = 1,
                  double ShiftX = 0, double ShiftY = 0, double ShiftHz = 1, double ShiftYPhase = 0);

    static Motion MotionFor(string key) => key switch
    {
        "Arrow" => new(Bob: 1.2),
        "Help" => new(Bob: 0.6, Rot: 3.4, ShiftX: 0.9),
        "AppStarting" => new(Bob: 1.5, BobHz: 3, Rot: 2.0, RotHz: 3),
        "Wait" => new(Bob: 2.4, BobHz: 3, Sx: -0.035, Sy: 0.045, ScaleHz: 3),
        "Crosshair" => new(Bob: 0.6, Sx: 0.04, Sy: 0.035),
        "IBeam" => new(Bob: 0.5, ShiftX: 1.0, ShiftHz: 4),
        "NWPen" => new(Bob: 0.4, Rot: 3.2, RotHz: 4, ShiftX: 0.9, ShiftHz: 4),
        "No" => new(Rot: 3.8, ShiftX: 1.3, ShiftHz: 2),
        "SizeNS" => new(Sy: 0.09, Sx: -0.035),
        "SizeWE" => new(Sx: 0.09, Sy: -0.035),
        "SizeNWSE" => new(Rot: -3.4, Sy: 0.03),
        "SizeNESW" => new(Rot: 3.4, Sy: 0.03),
        "SizeAll" => new(ShiftX: 1.7, ShiftY: 1.7, ShiftYPhase: Math.PI / 2, Rot: 2.5),
        "UpArrow" => new(ShiftY: -3.2, Sx: -0.02, Sy: 0.03, ScaleHz: 2),
        "Hand" => new(Bob: 1.2, BobHz: 2, Rot: 3.6, RotHz: 2, ShiftX: 1.6, ShiftHz: 2),
        _ => new(Bob: 0.8),
    };

    static string BaseDir = "";
    static string SkinKey = "blue";
    static readonly Dictionary<string, Bitmap> Src = new();

    static int Main(string[] args)
    {
        BaseDir = args.Length > 0 ? args[0] : @"C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针";
        string cutDir = Path.Combine(BaseDir, "posters", "_states", "cut");
        string tag = "";
        for (int i = 1; i < args.Length - 1; i++)
        {
            if (args[i] == "--cut") cutDir = args[i + 1];
            if (args[i] == "--tag") tag = args[i + 1];
        }
        SkinKey = tag.Length > 0 ? tag : "blue";
        string prefix = tag.Length > 0 ? tag + "-" : "";
        string c64Dir = Path.Combine(BaseDir, "posters", "_states", "c64" + (tag.Length > 0 ? "_" + tag : ""));
        Directory.CreateDirectory(c64Dir);

        foreach (var s in States) Src[s.Key] = MakeSprite(Path.Combine(cutDir, s.Key + ".png"), s.CharH * S);

        // TJB 的原画里道具占的比例更大，个别高瘦构图的角色会被压小，单独放大一点
        if (SkinKey == "tjb")
        {
            var bump = new Dictionary<string, int>
            {
                ["SizeNS"] = 58, ["SizeAll"] = 54, ["SizeWE"] = 52,
                ["SizeNWSE"] = 52, ["SizeNESW"] = 52, ["Crosshair"] = 52, ["IBeam"] = 50,
            };
            foreach (var kv in bump) Src[kv.Key] = MakeSprite(Path.Combine(cutDir, kv.Key + ".png"), kv.Value * S);
        }

        foreach (var s in States)
        {
            using var bmp = Render(s.Key, 0);
            bmp.Save(Path.Combine(c64Dir, s.Key + ".png"), ImageFormat.Png);
        }

        SaveCompare(Path.Combine(BaseDir, "posters", prefix + "64px-新旧对比.png"), c64Dir);
        SaveStrip(Path.Combine(BaseDir, "posters", prefix + "64px-动作预览条纹.png"));

        if (args.Length >= 3 && args[1] == "--ani") ExportAni(args[2]);
        Console.WriteLine("done");
        return 0;
    }

    // ---------- 打包 ANI ----------

    static void ExportAni(string outDir)
    {
        Directory.CreateDirectory(outDir);
        foreach (var s in States)
        {
            int rate = s.Key switch { "AppStarting" => 4, "Wait" => 3, _ => 5 };
            var chunks = new List<byte[]>();
            for (int t = 0; t < Frames; t++)
            {
                using var bmp = Render(s.Key, t);
                chunks.Add(ToCursorBytes(bmp, s.HotX * S, s.HotY * S));
            }
            var ani = BuildAni(chunks, rate);
            File.WriteAllBytes(Path.Combine(outDir, s.Key + ".ani"), ani);
            Console.WriteLine($"{s.Key}.ani  {ani.Length / 1024} KB");
        }
    }

    static byte[] ToCursorBytes(Bitmap bmp, int hotX, int hotY)
    {
        int w = bmp.Width, h = bmp.Height;
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);

        int stride = ((w + 31) / 32) * 4;
        int maskSize = stride * h;
        int xorSize = w * h * 4;

        bw.Write((ushort)0);
        bw.Write((ushort)2);
        bw.Write((ushort)1);
        bw.Write((byte)w); bw.Write((byte)h);
        bw.Write((byte)0); bw.Write((byte)0);
        bw.Write((ushort)hotX); bw.Write((ushort)hotY);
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
                    if (buf[y * bits.Stride + x * 4 + 3] < 128)
                        mask[row * stride + (x >> 3)] |= (byte)(0x80 >> (x & 7));
            }
        }
        finally { bmp.UnlockBits(bits); }
        bw.Write(mask);

        bw.Flush();
        return ms.ToArray();
    }

    static byte[] BuildAni(List<byte[]> frames, int rate)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);

        bw.Write(Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(0);
        bw.Write(Encoding.ASCII.GetBytes("ACON"));

        bw.Write(Encoding.ASCII.GetBytes("anih"));
        bw.Write(36);
        bw.Write(36);
        bw.Write(frames.Count);
        bw.Write(frames.Count);
        bw.Write(0);
        bw.Write(0);
        bw.Write(0);
        bw.Write(0);
        bw.Write(rate);
        bw.Write(1);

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

    // ---------- 素材：缩放 + 深色描边 + 白描边 ----------

    static Bitmap MakeSprite(string path, int targetH)
    {
        using var src = new Bitmap(path);
        double k = targetH / (double)src.Height;
        if (src.Width * k > 58.0 * S) k = 58.0 * S / src.Width;
        int w = Math.Max(1, (int)Math.Round(src.Width * k));
        int h = Math.Max(1, (int)Math.Round(src.Height * k));

        var art = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(art))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImage(src, new Rectangle(0, 0, w, h));
        }

        // 描边厚度跟着倍率走：64 空间是 1px，128 输出就是 2px，视觉粗细不变
        var whiteSil = Dilate(Silhouette(art, Color.White), S);

        var outb = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(outb))
        {
            g.DrawImage(whiteSil, 0, 0);
            g.DrawImage(art, 0, 0);
        }
        art.Dispose(); whiteSil.Dispose();
        return outb;
    }

    // 以 8 邻域迭代膨胀，迭代 r 次 = 膨胀半径 r 像素；新长出来的像素填 color
    static Bitmap Dilate(Bitmap src, int r)
    {
        var color = src.GetPixel(0, 0);
        // 取一个真正有像素的颜色：扫描到第一个不透明的点
        for (int y = 0; y < src.Height && color.A == 0; y++)
            for (int x = 0; x < src.Width; x++)
                if (src.GetPixel(x, y).A > 0) { color = src.GetPixel(x, y); break; }

        var cur = new Bitmap(src);
        for (int pass = 0; pass < r; pass++)
        {
            var next = new Bitmap(cur.Width, cur.Height, PixelFormat.Format32bppArgb);
            int w = cur.Width, h = cur.Height;
            var sd = cur.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var dd = next.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var sbuf = new byte[sd.Stride * h];
            var dbuf = new byte[dd.Stride * h];
            System.Runtime.InteropServices.Marshal.Copy(sd.Scan0, sbuf, 0, sbuf.Length);

            bool On(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && sbuf[y * sd.Stride + x * 4 + 3] > 0;

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool hit = On(x, y) || On(x - 1, y) || On(x + 1, y) || On(x, y - 1) || On(x, y + 1)
                               || On(x - 1, y - 1) || On(x + 1, y - 1) || On(x - 1, y + 1) || On(x + 1, y + 1);
                    if (!hit) continue;
                    int o = y * dd.Stride + x * 4;
                    dbuf[o] = color.B; dbuf[o + 1] = color.G; dbuf[o + 2] = color.R; dbuf[o + 3] = 255;
                }

            System.Runtime.InteropServices.Marshal.Copy(dbuf, 0, dd.Scan0, dbuf.Length);
            cur.UnlockBits(sd); next.UnlockBits(dd);
            cur.Dispose();
            cur = next;
        }
        return cur;
    }

    static Bitmap Silhouette(Bitmap src, Color color)
    {
        var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
            {
                if (src.GetPixel(x, y).A > 100) dst.SetPixel(x, y, color);
            }
        return dst;
    }

    // ---------- 单帧 ----------

    static Bitmap Render(string key, int t)
    {
        var cfg = States.First(s => s.Key == key);
        var bmp = new Bitmap(Size, Size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        var img = Src[key];
        double phase = t / (double)Frames;
        var m = MotionFor(key);
        double tau = Math.PI * 2;

        double sx = 1 + m.Sx * Math.Sin(tau * m.ScaleHz * phase);
        double sy = 1 + m.Sy * Math.Sin(tau * m.ScaleHz * phase);
        double rot = m.Rot * Math.Sin(tau * m.RotHz * phase);
        double offX = m.ShiftX * Math.Sin(tau * m.ShiftHz * phase);
        double offY = m.Bob * Math.Sin(tau * m.BobHz * phase)
                    + m.ShiftY * Math.Sin(tau * m.ShiftHz * phase + m.ShiftYPhase);

        // 全部按 64 空间计算，绘制前整体乘 S —— 矢量符号和描边自动变成 2 倍像素，不再放大模糊
        float pivotX = (cfg.UseGlyph ? 45f : 34f) + (float)offX;
        float pivotY = 62f + (float)offY;
        float drawW = img.Width / (float)S;
        float drawH = img.Height / (float)S;
        float drawX = pivotX - drawW / 2f;
        float drawY = pivotY - drawH;

        var st = g.Save();
        g.ScaleTransform(S, S);
        g.TranslateTransform(pivotX, pivotY);
        g.RotateTransform((float)Math.Clamp(rot, -4.2, 4.2));
        g.ScaleTransform((float)sx, (float)sy);
        g.TranslateTransform(-pivotX, -pivotY);
        g.DrawImage(img, drawX, drawY, drawW, drawH);
        g.Restore(st);

        bool drawGlyph = cfg.UseGlyph;
        // TJB 原画里准星、上箭头已经画得很大，再叠矢量符号会重复
        if (SkinKey == "tjb" && (key == "Crosshair" || key == "UpArrow")) drawGlyph = false;
        if (drawGlyph) DrawGlyph(g, key, phase);
        return bmp;
    }

    static void DrawGlyph(Graphics g, string key, double phase)
    {
        switch (key)
        {
            case "AppStarting":
                DrawArrow(g, 2, 3, 0.78f, -4f);
                DrawProgress(g, 18f, 17f, 7.4f, (float)(phase * 360));
                break;
            case "Crosshair":
                DrawCrosshair(g, 13, 15);
                break;
            case "IBeam":
                DrawIBeam(g, 12, 17);
                break;
            case "SizeNS":
                DrawDoubleArrow(g, 12, 17, 0f, 1f + Pulse(phase));
                break;
            case "SizeAll":
                DrawDoubleArrow(g, 12, 16, 0f, 1f + Pulse(phase));
                DrawDoubleArrow(g, 12, 16, 90f, 1f + Pulse(phase));
                break;
            case "UpArrow":
                DrawUpArrow(g, 10, 14);
                break;
        }
    }

    static float Pulse(double phase) => (float)(Math.Sin(phase * Math.PI * 2) * 0.05);

    static void InkFill(Graphics g, GraphicsPath path, Color fill, float outline = 3.6f)
    {
        using (var pen = new Pen(Ink, outline) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
    }

    static void InkLine(Graphics g, PointF a, PointF b, Color color, float width)
    {
        using (var pen = new Pen(Ink, width + 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(pen, a, b);
        using (var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(pen, a, b);
    }

    static void DrawArrow(Graphics g, float x, float y, float scale, float rot)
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
        InkFill(g, p, Paper);
        g.Restore(st);
    }

    static void DrawProgress(Graphics g, float cx, float cy, float r, float angle)
    {
        var rect = new RectangleF(cx - r, cy - r, r * 2, r * 2);
        using (var pen = new Pen(Ink, 6.4f)) g.DrawEllipse(pen, rect);
        using (var pen = new Pen(Paper, 3.4f)) g.DrawEllipse(pen, rect);
        using (var pen = new Pen(Color.FromArgb(96, 176, 116), 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(pen, rect, angle, 105);
    }

    static void DrawCrosshair(Graphics g, float cx, float cy)
    {
        InkLine(g, new PointF(cx - 12, cy), new PointF(cx - 4, cy), Paper, 2.6f);
        InkLine(g, new PointF(cx + 4, cy), new PointF(cx + 12, cy), Paper, 2.6f);
        InkLine(g, new PointF(cx, cy - 12), new PointF(cx, cy - 4), Paper, 2.6f);
        InkLine(g, new PointF(cx, cy + 4), new PointF(cx, cy + 12), Paper, 2.6f);
    }

    static void DrawIBeam(Graphics g, float cx, float cy)
    {
        InkLine(g, new PointF(cx, cy - 12), new PointF(cx, cy + 12), Paper, 2.8f);
        InkLine(g, new PointF(cx - 6.5f, cy - 12), new PointF(cx + 6.5f, cy - 12), Paper, 2.8f);
        InkLine(g, new PointF(cx - 6.5f, cy + 12), new PointF(cx + 6.5f, cy + 12), Paper, 2.8f);
    }

    static void DrawDoubleArrow(Graphics g, float cx, float cy, float angle, float scale)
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
        InkFill(g, p, Paper, 3.4f);
        g.Restore(st);
    }

    static void DrawUpArrow(Graphics g, float cx, float cy)
    {
        var st = g.Save();
        g.TranslateTransform(cx, cy);
        using var p = new GraphicsPath();
        p.AddPolygon(new[]
        {
            new PointF(0f, -13f), new PointF(6.4f, -5.4f), new PointF(2.6f, -5.4f),
            new PointF(2.6f, 13f), new PointF(-2.6f, 13f), new PointF(-2.6f, -5.4f),
            new PointF(-6.4f, -5.4f)
        });
        InkFill(g, p, Paper, 3.6f);
        g.Restore(st);
    }

    // ---------- 输出 ----------

    static Bitmap LoadOldFrame(string key)
    {
        string ani = Path.Combine(BaseDir, "src", "BaixiaotunCursor", "assets", "cursors", SkinKey, key + ".ani");
        if (!File.Exists(ani)) return null;
        var b = File.ReadAllBytes(ani);
        byte[] chunk = null;
        int off = 12;
        while (off + 8 <= b.Length)
        {
            string id = Encoding.ASCII.GetString(b, off, 4);
            uint sz = BitConverter.ToUInt32(b, off + 4);
            if (id == "LIST")
            {
                int p = off + 12;
                while (p + 8 <= b.Length)
                {
                    string sid = Encoding.ASCII.GetString(b, p, 4);
                    uint ssz = BitConverter.ToUInt32(b, p + 4);
                    if (sid == "icon" && ssz > 0) { chunk = new byte[ssz]; Array.Copy(b, p + 8, chunk, 0, (int)ssz); break; }
                    if (ssz == 0) break;
                    p += 8 + (int)ssz + ((int)ssz % 2);
                }
            }
            if (chunk != null) break;
            if (sz == 0 || sz > b.Length) break;
            off += 8 + (int)sz + ((int)sz % 2);
        }
        if (chunk == null) return null;

        string tmp = Path.Combine(Path.GetTempPath(), "cp_" + key + ".cur");
        File.WriteAllBytes(tmp, chunk);
        IntPtr h = Native.LoadImage(IntPtr.Zero, tmp, 2, 0, 0, 0x10);
        if (h == IntPtr.Zero) return null;
        using var ico = Icon.FromHandle(h);
        return new Bitmap(ico.ToBitmap());
    }

    static void SaveCompare(string path, string c64Dir)
    {
        int cell = Size * 3;                 // 放大到 3 倍看细节，模拟把指针调大后的观感
        int rowH = cell + 24, colW = cell + 30;
        int w = 130 + colW * 2 + 150, h = rowH * States.Length + 46;

        using var sheet = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(sheet);
        g.Clear(Color.FromArgb(255, 248, 238));
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        using var f = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var fs = new Font("Microsoft YaHei UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var ink = new SolidBrush(Ink);

        g.DrawString("旧版 64px 放大", f, ink, 130, 8);
        g.DrawString("新版 128px 放大", f, ink, 130 + colW, 8);
        g.DrawString("新版 128px 实像素", f, ink, 130 + colW * 2, 8);

        for (int i = 0; i < States.Length; i++)
        {
            var s = States[i];
            int y = 36 + i * rowH;
            g.DrawString(s.Label, fs, ink, 8, y + cell / 2 - 8);

            using (var old = LoadOldFrame(s.Key))
                if (old != null) g.DrawImage(old, 130 + 16, y + 4, cell, cell);

            using (var nw = new Bitmap(Path.Combine(c64Dir, s.Key + ".png")))
            {
                g.DrawImage(nw, 130 + colW + 16, y + 4, cell, cell);
                g.DrawImage(nw, 130 + colW * 2 + 12, y + cell / 2 - Size / 2, Size, Size);
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        sheet.Save(path, ImageFormat.Png);
    }

    static void SaveStrip(string path)
    {
        var picks = new[] { "Arrow", "Wait", "Hand", "No" };
        int scale = 2, cell = Size * scale;
        using var sheet = new Bitmap(cell * Frames + 120, (cell + 20) * picks.Length + 20, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(sheet);
        g.Clear(Color.FromArgb(255, 248, 238));
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using var f = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var ink = new SolidBrush(Ink);

        for (int r = 0; r < picks.Length; r++)
        {
            g.DrawString(States.First(x => x.Key == picks[r]).Label, f, ink, 8, 14 + r * (cell + 20) + cell / 2);
            for (int t = 0; t < Frames; t++)
            {
                using var b = Render(picks[r], t);
                g.DrawImage(b, 110 + t * cell, 14 + r * (cell + 20), cell, cell);
            }
        }
        sheet.Save(path, ImageFormat.Png);
    }
}

internal static class Native
{
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    public static extern IntPtr LoadImage(IntPtr h, string n, uint t, int cx, int cy, uint ld);
}



