using System.Drawing.Drawing2D;

namespace Baixiaotun;

public static class Theme
{
    public static readonly Color Bg = Color.FromArgb(255, 246, 236);
    public static readonly Color CardBg = Color.White;
    public static readonly Color CardBorder = Color.FromArgb(241, 223, 201);
    public static readonly Color Ink = Color.FromArgb(122, 74, 34);
    public static readonly Color Sub = Color.FromArgb(169, 133, 106);
    public static readonly Color Primary = Color.FromArgb(240, 140, 46);
    public static readonly Color PrimaryHover = Color.FromArgb(246, 156, 66);
    public static readonly Color PrimaryDown = Color.FromArgb(224, 124, 34);
    public static readonly Color Cream = Color.FromArgb(255, 249, 240);
    public static readonly Color CreamDeep = Color.FromArgb(255, 243, 228);
    public static readonly Color Ok = Color.FromArgb(96, 176, 116);

    public static Font F(float size, FontStyle style = FontStyle.Regular)
        => new("Microsoft YaHei UI", size, style, GraphicsUnit.Point);

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

public sealed class RoundedButton : Control
{
    public enum Style { Primary, Outline, Ghost }

    public Style Kind { get; set; } = Style.Primary;
    public int Radius { get; set; } = 24;

    private bool _hover, _down;

    public RoundedButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Font = Theme.F(11f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        BackColor = Theme.Bg;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Round(r, Radius);

        Color fill, text;
        switch (Kind)
        {
            case Style.Primary:
                fill = !Enabled ? Color.FromArgb(244, 205, 168)
                     : _down ? Theme.PrimaryDown
                     : _hover ? Theme.PrimaryHover : Theme.Primary;
                text = Color.White;
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                break;

            case Style.Outline:
                fill = _hover ? Theme.CreamDeep : Theme.CardBg;
                text = Theme.Ink;
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var p = new Pen(Color.FromArgb(232, 199, 168), 1.4f)) g.DrawPath(p, path);
                break;

            default:
                fill = _hover ? Theme.CreamDeep : BackColor;
                text = _hover ? Theme.Ink : Color.FromArgb(163, 128, 100);
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                break;
        }

        TextRenderer.DrawText(g, Text, Font, Rectangle.Round(r), text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>形象切换胶囊。</summary>
public sealed class SkinChip : Control
{
    public string SkinKey { get; }
    private readonly Bitmap? _thumb;
    private bool _selected, _hover;

    public bool Selected
    {
        get => _selected;
        set { if (_selected != value) { _selected = value; Invalidate(); } }
    }

    public SkinChip(string key, string text, Bitmap? thumb)
    {
        SkinKey = key;
        _thumb = thumb;
        Text = text;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Font = Theme.F(9.5f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        BackColor = Theme.Bg;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(BackColor);

        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Round(r, Height / 2f);
        using (var b = new SolidBrush(_selected ? Color.FromArgb(255, 240, 222)
                                       : _hover ? Theme.CreamDeep : Theme.CardBg))
            g.FillPath(b, path);
        using (var p = new Pen(_selected ? Theme.Primary : Theme.CardBorder, _selected ? 1.8f : 1f))
            g.DrawPath(p, path);

        float pad = 5f;
        float d = Height - pad * 2 - 2;
        var thumbRect = new RectangleF(pad + 1, (Height - d) / 2f, d, d);
        using (var clip = new GraphicsPath())
        {
            clip.AddEllipse(thumbRect);
            var st = g.Save();
            g.SetClip(clip);
            using (var bg = new SolidBrush(Theme.Cream)) g.FillEllipse(bg, thumbRect);
            if (_thumb is not null) g.DrawImage(_thumb, thumbRect);
            g.Restore(st);
        }
        using (var p = new Pen(Color.FromArgb(235, 216, 196), 1f)) g.DrawEllipse(p, thumbRect);

        var textRect = new Rectangle((int)(thumbRect.Right + 7), 0, Width - (int)(thumbRect.Right + 7) - 8, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, _selected ? Theme.Primary : Theme.Ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>一个指针状态的卡片：上面循环播放动画，下面写中文名。</summary>
public sealed class CursorCard : Control
{
    public CursorDef Def { get; }
    private Bitmap[] _frames;
    private int _index;
    private bool _hover;

    public CursorCard(CursorDef def, Bitmap[] frames)
    {
        Def = def;
        _frames = frames;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Bg;
    }

    public void SetFrames(Bitmap[] frames)
    {
        _frames = frames;
        _index = 0;
        Invalidate();
    }

    public void Advance()
    {
        if (_frames.Length <= 1) return;
        _index = (_index + 1) % _frames.Length;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(BackColor);

        var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.Round(outer, 16);
        using (var b = new SolidBrush(_hover ? Color.FromArgb(255, 253, 249) : Theme.CardBg))
            g.FillPath(b, path);
        using (var p = new Pen(_hover ? Theme.Primary : Theme.CardBorder, _hover ? 1.6f : 1f))
            g.DrawPath(p, path);

        // 预览底：先给底部文字留出固定高度，剩下的做动画区
        float pad = Math.Min(Width, Height) * 0.07f;
        float textH = Math.Max(20f, Height * 0.155f);
        float side = Math.Min(Width - pad * 2, Height - pad * 2 - textH);
        float boxX = (Width - side) / 2f;
        var box = new RectangleF(boxX, pad, side, side);
        using (var boxPath = Theme.Round(box, 14))
        {
            using var bb = new SolidBrush(_hover ? Theme.CreamDeep : Theme.Cream);
            g.FillPath(bb, boxPath);
        }

        if (_frames.Length > 0)
        {
            var img = _frames[_index % _frames.Length];
            float target = side * 0.88f;
            float x = box.X + (box.Width - target) / 2;
            float y = box.Y + (box.Height - target) / 2;
            g.DrawImage(img, x, y, target, target);
        }

        var textRect = new Rectangle(0, (int)(box.Bottom + 1), Width, (int)textH);
        TextRenderer.DrawText(g, Def.Display, Theme.F(10f, FontStyle.Bold), textRect, Theme.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}