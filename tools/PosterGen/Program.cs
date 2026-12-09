using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace PosterGen;

internal static class Program
{
    const int W = 1080, H = 1440;

    static Color C(string hex) => ColorTranslator.FromHtml(hex);

    static readonly Color Ink = C("#3A2412");
    static readonly Color Bg = C("#3B2210");
    static readonly Color Cream = C("#FFF7E6");
    static readonly Color Cream2 = C("#FFE9C4");
    static readonly Color Orange = C("#E9630F");
    static readonly Color OrangeHi = C("#F79420");
    static readonly Color Red = C("#C4322B");
    static readonly Color Green = C("#6FAE58");
    static readonly Color GreenDeep = C("#3F7A32");

    static string PoseDir = "";
    static string SkinLabel = "蓝色冲锋衣 · 小豚鼠";
    static string SkinTag = "2.4 双形象";
    static string CharPath = "";

    static readonly (string File, string Label)[] States =
    {
        ("Arrow", "普通选择"), ("Help", "帮助选择"), ("AppStarting", "后台处理中"),
        ("Wait", "忙碌"), ("Crosshair", "精确选择"), ("IBeam", "文本选择"),
        ("NWPen", "手写"), ("No", "不可用"), ("SizeNS", "垂直调整"),
        ("SizeWE", "水平调整"), ("SizeNWSE", "左上/右下调整"), ("SizeNESW", "右上/左下调整"),
        ("SizeAll", "四向移动"), ("UpArrow", "备用选择"), ("Hand", "链接选择"),
    };

    static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : @"C:\Users\钉哥\Doubao\chats\2026-12-06\new-chat-1\白小豚指针";
        if (args.Length > 0 && args[0] == "--cut") return Cut(args);
        PoseDir = Path.Combine(root, "posters", "_states", "cut");
        string skin = "blue";
        for (int i = 1; i < args.Length - 1; i++) if (args[i] == "--skin") skin = args[i + 1];
        if (skin == "tjb")
        {
            PoseDir = Path.Combine(root, "posters", "_states", "tbj".Replace("tbj", "tjb_cut"));
            CharPath = @"C:\Users\钉哥\Desktop\白小豚桌宠1.0版\白小豚桌宠1.0版-Windows\app\skins\tjb\tjb-happy.png";
            SkinLabel = "黑橙 TJB · 电竞小豚";
            SkinTag = "2.4 双形象";
        }
        else
        {
            CharPath = @"C:\Users\钉哥\Desktop\白小豚桌宠1.0版\白小豚桌宠1.0版-Windows\app\skins\tjb\blue-happy.png";
        }
        string outPath = Path.Combine(root, "posters", skin == "tjb" ? "黑橙TJB-15状态海报.png" : "蓝色冲锋衣-15状态海报.png");

        using var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        DrawBackground(g);
        DrawHeader(g);
        DrawPanel(g);
        DrawGrid(g);
        DrawFooter(g);
        DrawDecor(g);

        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
        bmp.Save(outPath, ImageFormat.Png);
        Console.WriteLine("海报: " + outPath);
        return 0;
    }

    // ---------------- 基础图形 ----------------

    static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
        p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
        p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
        p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>手绘感的歪歪扭扭椭圆</summary>
    static GraphicsPath Blob(float cx, float cy, float rx, float ry, int seed, float amp = 0.06f, int n = 28)
    {
        var rnd = new Random(seed);
        var pts = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            double a = i * Math.PI * 2 / n;
            float k = 1f + (float)((rnd.NextDouble() - 0.5) * 2 * amp)
                         + (float)(Math.Sin(a * 3 + seed) * amp * 0.6);
            pts[i] = new PointF(cx + (float)Math.Cos(a) * rx * k, cy + (float)Math.Sin(a) * ry * k);
        }
        var p = new GraphicsPath();
        p.AddClosedCurve(pts, 0.4f);
        return p;
    }

    /// <summary>波浪边的云朵/爆炸形底衬</summary>
    static GraphicsPath Scallop(float cx, float cy, float rx, float ry, int bumps, float amp)
    {
        var pts = new List<PointF>();
        int total = bumps * 4;
        for (int i = 0; i < total; i++)
        {
            double a = i * Math.PI * 2 / total;
            float k = 1f + amp * (float)Math.Sin(a * bumps);
            pts.Add(new PointF(cx + (float)Math.Cos(a) * rx * k, cy + (float)Math.Sin(a) * ry * k));
        }
        var p = new GraphicsPath();
        p.AddClosedCurve(pts.ToArray(), 0.25f);
        return p;
    }

    static void FillInk(Graphics g, GraphicsPath p, Color fill, float outline = 9f, Color? ink = null)
    {
        var po = ink ?? Ink;
        using (var pen = new Pen(po, outline) { LineJoin = LineJoin.Round })
            g.DrawPath(pen, p);
        using var b = new SolidBrush(fill);
        g.FillPath(b, p);
    }

    /// <summary>粗描边文字：奶油字 + 深棕描边</summary>
    static void StrokeText(Graphics g, string text, Font f, Color fill, float x, float y,
                           float outline = 10f, Color? ink = null, float rot = 0f)
    {
        var st = g.Save();
        if (Math.Abs(rot) > 0.01f) { g.TranslateTransform(x, y); g.RotateTransform(rot); g.TranslateTransform(-x, -y); }
        using var p = new GraphicsPath();
        p.AddString(text, f.FontFamily, (int)f.Style, f.Size, new PointF(x, y), StringFormat.GenericTypographic);
        using (var pen = new Pen(ink ?? Ink, outline * 2) { LineJoin = LineJoin.Round })
            g.DrawPath(pen, p);
        using var b = new SolidBrush(fill);
        g.FillPath(b, p);
        g.Restore(st);
    }

    static float TextWidth(Graphics g, string text, Font f) => g.MeasureString(text, f, int.MaxValue, StringFormat.GenericTypographic).Width;

    static void Checker(Graphics g, RectangleF r, float cell, float angle, Color a, Color b)
    {
        var st = g.Save();
        g.TranslateTransform(r.X + r.Width / 2, r.Y + r.Height / 2);
        g.RotateTransform(angle);
        g.TranslateTransform(-r.Width / 2, -r.Height / 2);
        var local = new RectangleF(0, 0, r.Width, r.Height);
        g.SetClip(local);
        using var bb = new SolidBrush(b);
        g.FillRectangle(bb, local);
        using var ba = new SolidBrush(a);
        int cols = (int)Math.Ceiling(r.Width / cell);
        int rows = (int)Math.Ceiling(r.Height / cell);
        for (int i = 0; i < cols; i++)
            for (int j = 0; j < rows; j++)
                if (((i + j) & 1) == 0) g.FillRectangle(ba, i * cell, j * cell, cell, cell);
        g.Restore(st);
    }

    static void Star(Graphics g, float cx, float cy, float r, Color fill, float rot = 0)
    {
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double a = Math.PI * 2 * i / 10 - Math.PI / 2 + rot;
            float rr = (i % 2 == 0) ? r : r * 0.44f;
            pts[i] = new PointF(cx + (float)Math.Cos(a) * rr, cy + (float)Math.Sin(a) * rr);
        }
        using var p = new GraphicsPath();
        p.AddPolygon(pts);
        FillInk(g, p, fill, 6f);
    }

    static void Bolt(Graphics g, float cx, float cy, float s, Color fill)
    {
        var pts = new[]
        {
            new PointF(cx + 0.1f * s, cy - 0.55f * s), new PointF(cx + 0.45f * s, cy - 0.55f * s),
            new PointF(cx + 0.16f * s, cy - 0.05f * s), new PointF(cx + 0.42f * s, cy - 0.05f * s),
            new PointF(cx - 0.06f * s, cy + 0.6f * s), new PointF(cx + 0.04f * s, cy + 0.02f * s),
            new PointF(cx - 0.22f * s, cy + 0.02f * s),
        };
        using var p = new GraphicsPath();
        p.AddPolygon(pts);
        FillInk(g, p, fill, 6f);
    }

    static void Cucumber(Graphics g, float cx, float cy, float r, float rot = 0)
    {
        var st = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(rot);
        using (var outer = new GraphicsPath())
        {
            outer.AddEllipse(-r, -r, r * 2, r * 2);
            FillInk(g, outer, C("#7FBE63"), 7f);
        }
        using (var inner = new GraphicsPath())
        {
            inner.AddEllipse(-r * 0.74f, -r * 0.74f, r * 1.48f, r * 1.48f);
            using var b = new SolidBrush(C("#CDE6A6"));
            g.FillPath(b, inner);
            using var pen = new Pen(C("#5E9A45"), 3f);
            g.DrawPath(pen, inner);
        }
        using var seed = new SolidBrush(C("#F2F7D8"));
        for (int i = 0; i < 6; i++)
        {
            double a = i * Math.PI / 3 + rot * 0.02;
            float sx = (float)Math.Cos(a) * r * 0.4f, sy = (float)Math.Sin(a) * r * 0.4f;
            g.FillEllipse(seed, sx - r * 0.11f, sy - r * 0.07f, r * 0.22f, r * 0.14f);
        }
        g.Restore(st);
    }

    static void Tomato(Graphics g, float cx, float cy, float r)
    {
        using (var body = new GraphicsPath())
        {
            body.AddEllipse(cx - r, cy - r * 0.92f, r * 2, r * 1.84f);
            FillInk(g, body, C("#D8412F"), 7f);
        }
        using (var hi = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
            g.FillEllipse(hi, cx - r * 0.55f, cy - r * 0.62f, r * 0.5f, r * 0.32f);
        using var leaf = new SolidBrush(C("#5C8F3D"));
        var pts = new[]
        {
            new PointF(cx, cy - r * 1.14f), new PointF(cx + r * 0.5f, cy - r * 0.98f),
            new PointF(cx + r * 0.1f, cy - r * 0.82f), new PointF(cx, cy - r * 0.9f),
            new PointF(cx - r * 0.1f, cy - r * 0.82f), new PointF(cx - r * 0.5f, cy - r * 0.98f),
        };
        g.FillPolygon(leaf, pts);
    }

    // ---------------- 贴纸化角色 ----------------

    static Bitmap Silhouette(Bitmap src)
    {
        var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        var d = src.LockBits(new Rectangle(0, 0, src.Width, src.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var o = dst.LockBits(new Rectangle(0, 0, dst.Width, dst.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[d.Stride * src.Height];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, buf, 0, buf.Length);
            var outBuf = new byte[o.Stride * dst.Height];
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                {
                    byte a = buf[y * d.Stride + x * 4 + 3];
                    if (a < 40) continue;
                    int i = y * o.Stride + x * 4;
                    outBuf[i] = 255; outBuf[i + 1] = 255; outBuf[i + 2] = 255; outBuf[i + 3] = 255;
                }
            System.Runtime.InteropServices.Marshal.Copy(outBuf, 0, o.Scan0, outBuf.Length);
        }
        finally { src.UnlockBits(d); dst.UnlockBits(o); }
        return dst;
    }

    static void DrawSticker(Graphics g, Bitmap img, Rectangle dest, int outline = 7)
    {
        using var sil = Silhouette(img);
        for (int i = 0; i < 16; i++)
        {
            double a = i * Math.PI * 2 / 16;
            int dx = (int)Math.Round(Math.Cos(a) * outline);
            int dy = (int)Math.Round(Math.Sin(a) * outline);
            g.DrawImage(sil, dest.X + dx, dest.Y + dy, dest.Width, dest.Height);
        }
        g.DrawImage(img, dest);
    }

    // ---------------- 版面 ----------------

    static void DrawBackground(Graphics g)
    {
        g.Clear(Bg);

        // 橙色笔触
        var strokes = new (float cx, float cy, float rx, float ry, int seed, float rot)[]
        {
            (140, 130, 260, 120, 1, -28), (620, 60, 300, 90, 2, 12), (980, 240, 200, 300, 3, -18),
            (120, 620, 200, 320, 4, 8), (960, 760, 210, 300, 5, 14), (300, 1170, 320, 140, 6, -10),
            (760, 1150, 280, 120, 7, 9), (520, 300, 240, 90, 8, -6),
        };
        foreach (var s in strokes)
        {
            var st = g.Save();
            g.TranslateTransform(s.cx, s.cy);
            g.RotateTransform(s.rot);
            using var p = Blob(0, 0, s.rx, s.ry, s.seed, 0.09f);
            using (var b = new SolidBrush(Orange)) g.FillPath(b, p);
            using var inner = Blob(0, 0, s.rx * 0.55f, s.ry * 0.5f, s.seed + 40, 0.12f);
            using (var b2 = new SolidBrush(OrangeHi)) g.FillPath(b2, inner);
            g.Restore(st);
        }

        // 深色笔触压一下
        var darks = new (float cx, float cy, float rx, float ry, int seed, float rot)[]
        {
            (980, 60, 220, 100, 11, 20), (60, 1010, 240, 110, 12, -14), (1060, 1350, 220, 130, 13, 8),
        };
        foreach (var s in darks)
        {
            var st = g.Save();
            g.TranslateTransform(s.cx, s.cy);
            g.RotateTransform(s.rot);
            using var p = Blob(0, 0, s.rx, s.ry, s.seed, 0.12f);
            using (var b = new SolidBrush(C("#2A170B"))) g.FillPath(b, p);
            g.Restore(st);
        }

        // 格纹缎带
        Checker(g, new RectangleF(760, -30, 320, 96), 32, -32f, Color.White, Color.FromArgb(30, 30, 30));
        Checker(g, new RectangleF(-40, 980, 300, 74), 26, 14f, Color.White, Color.FromArgb(30, 30, 30));
        Checker(g, new RectangleF(820, 1300, 300, 78), 27, -12f, Color.White, Color.FromArgb(30, 30, 30));
    }

    static void DrawHeader(Graphics g)
    {
        // 标题底衬（奶油色爆炸云）
        using (var cloud = Scallop(300, 150, 300, 130, 14, 0.055f))
            FillInk(g, cloud, Cream, 10f);

        using var fTitle = new Font("Microsoft YaHei UI", 128f, FontStyle.Bold, GraphicsUnit.Pixel);
        StrokeText(g, "白小豚", fTitle, Cream2, 96, 30, 14f);

        // 副标题缎带（宽度跟着文字走）
        using var fSub = new Font("Microsoft YaHei UI", 40f, FontStyle.Bold, GraphicsUnit.Pixel);
        string sub = "Windows 鼠标指针";
        float subW = TextWidth(g, sub, fSub);
        var ribbon = new RectangleF(150, 196, subW + 76, 78);
        using (var p = RoundRect(ribbon, 12))
            FillInk(g, p, Ink, 6f, Ink);
        var st = g.Save();
        g.TranslateTransform(ribbon.X + ribbon.Width / 2, ribbon.Y + ribbon.Height / 2);
        g.RotateTransform(-3.2f);
        g.TranslateTransform(-(ribbon.X + ribbon.Width / 2), -(ribbon.Y + ribbon.Height / 2));
        using (var b = new SolidBrush(Cream))
            g.DrawString(sub, fSub, b, ribbon.X + 38, ribbon.Y + 14);
        g.Restore(st);

        // 右上角圆形徽标：展示一个指针状态
        var badge = new RectangleF(830, 40, 200, 200);
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(badge);
            FillInk(g, p, Cream, 8f);
        }
        using (var pen = new Pen(Orange, 5f) { DashStyle = DashStyle.Dash })
            g.DrawEllipse(pen, badge.X + 12, badge.Y + 12, badge.Width - 24, badge.Height - 24);

        using var pose = LoadState("Hand");
        DrawSticker(g, pose, new Rectangle(868, 74, 124, 124), 5);

        using var fl = new Font("Microsoft YaHei UI", 20f, FontStyle.Bold, GraphicsUnit.Pixel);
        string tag = SkinTag;
        float tagW = TextWidth(g, tag, fl);
        var tagRect = new RectangleF(badge.X + (badge.Width - tagW - 34) / 2, badge.Y + 142, tagW + 34, 40);
        using (var tp = RoundRect(tagRect, 20))
            FillInk(g, tp, Orange, 5f);
        using (var b = new SolidBrush(Cream))
            g.DrawString(tag, fl, b, tagRect.X + 17, tagRect.Y + 6);
    }

    static void DrawPanel(Graphics g)
    {
        var panel = new RectangleF(34, 300, 1012, 700);
        using var p = RoundRect(panel, 46);
        FillInk(g, p, Cream, 10f);

        // 内侧虚线（缝线感）
        using (var pen = new Pen(Color.FromArgb(215, Orange), 4f) { DashStyle = DashStyle.Dash, DashPattern = new[] { 9f, 7f } })
            g.DrawPath(pen, RoundRect(new RectangleF(panel.X + 16, panel.Y + 16, panel.Width - 32, panel.Height - 32), 36));

        // 顶部小缎带
        var ribbon = new RectangleF(268, 318, 544, 74);
        using (var p2 = RoundRect(ribbon, 34))
            FillInk(g, p2, Orange, 7f);
        using (var f = new Font("Microsoft YaHei UI", 38f, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            string s = "动态款 | 15 个循环指针状态";
            float tw = TextWidth(g, s, f);
            using var b = new SolidBrush(Cream);
            g.DrawString(s, f, b, ribbon.X + (ribbon.Width - tw) / 2, ribbon.Y + 12);
        }
        Star(g, 226, 355, 26, C("#F5C24A"));
        Star(g, 856, 355, 26, C("#F5C24A"));
    }

    static void DrawGrid(Graphics g)
    {
        using var fLabel = new Font("Microsoft YaHei UI", 22f, FontStyle.Bold, GraphicsUnit.Pixel);
        int cellW = 200, top = 400, cellH = 194;
        const int boxW = 190, boxH = 138;

        for (int i = 0; i < States.Length; i++)
        {
            int col = i % 5, row = i / 5;
            float cx = 40 + col * cellW + cellW / 2f;
            float cellTop = top + row * cellH;

            using var img = LoadState(States[i].File);
            double k = Math.Min(boxW / (double)img.Width, boxH / (double)img.Height);
            int w = Math.Max(1, (int)(img.Width * k)), h = Math.Max(1, (int)(img.Height * k));
            var dest = new Rectangle((int)(cx - w / 2f), (int)(cellTop + (boxH - h) / 2f), w, h);
            DrawSticker(g, img, dest, 5);

            float tw = TextWidth(g, States[i].Label, fLabel);
            using var b = new SolidBrush(Ink);
            g.DrawString(States[i].Label, fLabel, b, cx - tw / 2, cellTop + boxH + 6);
        }
    }

    static void DrawFooter(Graphics g)
    {
        // 红色横幅（宽度跟着文字走）
        using var fBand = new Font("Microsoft YaHei UI", 38f, FontStyle.Bold, GraphicsUnit.Pixel);
        string bandText = "免安装 · 免管理员 · 一键还原";
        float bandW = TextWidth(g, bandText, fBand) + 96;
        var band = new RectangleF((W - bandW) / 2, 1032, bandW, 78);
        using (var p = RoundRect(band, 16))
            FillInk(g, p, Red, 8f);
        using (var b = new SolidBrush(Cream))
            g.DrawString(bandText, fBand, b, band.X + 48, band.Y + 16);
        Bolt(g, band.X - 44, 1070, 62, C("#F5C24A"));
        Bolt(g, band.Right + 44, 1070, 62, C("#F5C24A"));

        // 底部面板
        var panel = new RectangleF(34, 1128, 1012, 274);
        using (var p = RoundRect(panel, 40))
            FillInk(g, p, Cream, 10f);
        using (var pen = new Pen(Color.FromArgb(215, Orange), 4f) { DashStyle = DashStyle.Dash, DashPattern = new[] { 9f, 7f } })
            g.DrawPath(pen, RoundRect(new RectangleF(panel.X + 16, panel.Y + 16, panel.Width - 32, panel.Height - 32), 30));

        using var ch = new Bitmap(CharPath);
        DrawSticker(g, ch, new Rectangle(76, 1150, 226, 232), 6);

        using var fBig = new Font("Microsoft YaHei UI", 34f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var fItem = new Font("Microsoft YaHei UI", 26f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var inkB = new SolidBrush(Ink);

        g.DrawString(SkinLabel, fBig, inkB, 330, 1156);

        string[] items =
        {
            "15 种状态，每个状态都有自己的动作",
            "12 帧循环动画，看着像真在动",
            "装完立刻生效，不用重启电脑",
            "随时一键还原，退回原来的指针",
        };
        for (int i = 0; i < items.Length; i++)
        {
            float y = 1218 + i * 44;
            using (var b = new SolidBrush(Orange)) g.FillEllipse(b, 332, y + 12, 13, 13);
            g.DrawString(items[i], fItem, inkB, 362, y);
        }
    }

    static void DrawDecor(Graphics g)
    {
        // 星星
        Star(g, 646, 92, 30, C("#F5C24A"), 0.2f);
        Star(g, 88, 300, 22, C("#8FD06F"));
        Star(g, 1012, 962, 24, C("#F5C24A"), 0.4f);

        // 闪电（避开格子与小图）
        Bolt(g, 706, 34, 70, C("#8FD06F"));
        Bolt(g, 26, 1002, 56, C("#F5C24A"));
        Bolt(g, 1054, 1404, 54, C("#8FD06F"));

        // 蔬菜贴纸：都压在外框与页边，别碰文字
        Cucumber(g, 8, 640, 46, -18);
        Cucumber(g, 1072, 700, 48, 12);
        Cucumber(g, 1042, 985, 40, 30);
        Tomato(g, 1040, 330, 42);
        Tomato(g, 10, 1180, 38);
        Tomato(g, 1050, 1120, 34);
        Cucumber(g, 24, 1398, 44, 8);
    }

    static Bitmap LoadState(string key) => new(Path.Combine(PoseDir, key + ".png"));

    // ---------------- 白底抠图 ----------------

    /// <summary>从四边泛洪去掉纯白背景，边缘做半透明羽化，避免残留白边</summary>
    static Bitmap RemoveWhite(Bitmap src)
    {
        int w = src.Width, h = src.Height;
        var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst)) g.DrawImage(src, 0, 0, w, h);

        var data = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            var buf = new byte[stride * h];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            bool white(int x, int y)
            {
                int i = y * stride + x * 4;
                return Math.Min(buf[i + 2], Math.Min(buf[i + 1], buf[i])) >= 236;
            }

            var seen = new bool[w * h];
            var q = new Queue<int>();
            for (int x = 0; x < w; x++) { q.Enqueue(x); q.Enqueue((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { q.Enqueue(y * w); q.Enqueue(y * w + w - 1); }

            while (q.Count > 0)
            {
                int idx = q.Dequeue();
                int x = idx % w, y = idx / w;
                if (seen[idx]) continue;
                seen[idx] = true;
                if (!white(x, y)) continue;
                int i = y * stride + x * 4;
                buf[i + 3] = 0;
                if (x > 0 && !seen[idx - 1]) q.Enqueue(idx - 1);
                if (x < w - 1 && !seen[idx + 1]) q.Enqueue(idx + 1);
                if (y > 0 && !seen[idx - w]) q.Enqueue(idx - w);
                if (y < h - 1 && !seen[idx + w]) q.Enqueue(idx + w);
            }

            // 边缘羽化：与透明区相邻的像素，按白度降 alpha
            var alphaCopy = new byte[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    alphaCopy[y * w + x] = buf[y * stride + x * 4 + 3];

            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int idx = y * w + x;
                    if (alphaCopy[idx] == 0) continue;
                    bool near = alphaCopy[idx - 1] == 0 || alphaCopy[idx + 1] == 0
                             || alphaCopy[idx - w] == 0 || alphaCopy[idx + w] == 0;
                    if (!near) continue;
                    int i = y * stride + x * 4;
                    int whiteness = Math.Min(buf[i + 2], Math.Min(buf[i + 1], buf[i]));
                    if (whiteness <= 200) continue;
                    int a = Math.Max(0, (int)((236 - whiteness) * 7.0));
                    buf[i + 3] = (byte)Math.Min(255, a);
                }

            System.Runtime.InteropServices.Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally { dst.UnlockBits(data); }
        return dst;
    }

    static Bitmap Trim(Bitmap src)
    {
        int minX = src.Width, minY = src.Height, maxX = -1, maxY = -1;
        var data = src.LockBits(new Rectangle(0, 0, src.Width, src.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[data.Stride * src.Height];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    if (buf[y * data.Stride + x * 4 + 3] > 16)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
        }
        finally { src.UnlockBits(data); }

        if (maxX < 0) return src;
        // 留一点边，方便贴纸描边
        int pad = 8;
        minX = Math.Max(0, minX - pad); minY = Math.Max(0, minY - pad);
        maxX = Math.Min(src.Width - 1, maxX + pad); maxY = Math.Min(src.Height - 1, maxY + pad);

        var dst = new Bitmap(maxX - minX + 1, maxY - minY + 1, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst))
            g.DrawImage(src, new Rectangle(0, 0, dst.Width, dst.Height),
                        new Rectangle(minX, minY, dst.Width, dst.Height), GraphicsUnit.Pixel);
        return dst;
    }

    static int Cut(string[] args)
    {
        string srcDir = args[1], dstDir = args[2];
        Directory.CreateDirectory(dstDir);
        foreach (var f in Directory.GetFiles(srcDir, "*.png"))
        {
            using var bmp = new Bitmap(f);
            using var cut = RemoveWhite(bmp);
            using var trim = Trim(cut);
            string outPath = Path.Combine(dstDir, Path.GetFileName(f));
            trim.Save(outPath, ImageFormat.Png);
            Console.WriteLine($"{Path.GetFileName(f)}  {trim.Width}x{trim.Height}");
        }
        return 0;
    }
}


