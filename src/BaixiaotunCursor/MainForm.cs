using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Baixiaotun;

public sealed class MainForm : Form
{
    private const int Cols = 5, Rows = 3;

    private readonly List<CursorCard> _cards = new();
    private readonly List<SkinChip> _chips = new();
    private readonly System.Windows.Forms.Timer _anim = new() { Interval = 90 };
    private readonly System.Windows.Forms.Timer _toastTimer = new() { Interval = 2600 };

    private RoundedButton _btnInstall = null!, _btnRestore = null!, _btnUninstall = null!, _btnClose = null!;
    private Label _status = null!, _dot = null!, _toast = null!;
    private Bitmap? _logo;
    private string _skin = CursorPack.Default.Key;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private float S => DeviceDpi / 96f;

    public MainForm()
    {
        Text = "白小豚指针";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        ClientSize = new Size(1040, 762);
        MinimumSize = new Size(920, 700);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        BuildUi();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int round = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int));
        }
        catch { }
    }

    private void BuildUi()
    {
        try { Installer.ExtractAssets(); } catch { }

        _skin = Installer.InstalledSkin() ?? CursorPack.Default.Key;

        foreach (var def in CursorPack.All)
        {
            var card = new CursorCard(def, LoadFrames(_skin, def));
            _cards.Add(card);
            Controls.Add(card);
        }

        foreach (var skin in CursorPack.Skins)
        {
            var chip = new SkinChip(skin.Key, skin.Name, BuildChipThumb(skin.Key))
            {
                Selected = skin.Key == _skin,
            };
            chip.Click += (_, _) => SelectSkin(chip.SkinKey);
            _chips.Add(chip);
            Controls.Add(chip);
        }

        _logo = BuildChipThumb(_skin, 96);

        _dot = new Label
        {
            Text = "●",
            AutoSize = true,
            Font = Theme.F(13f),
            ForeColor = Theme.Sub,
            BackColor = Theme.Bg,
        };

        _status = new Label
        {
            Text = "未安装",
            AutoSize = true,
            Font = Theme.F(10.5f, FontStyle.Bold),
            ForeColor = Theme.Ink,
            BackColor = Theme.Bg,
        };

        _btnInstall = new RoundedButton { Text = "一键安装", Kind = RoundedButton.Style.Primary, Radius = 26 };
        _btnRestore = new RoundedButton { Text = "还原原指针", Kind = RoundedButton.Style.Outline, Radius = 26 };
        _btnUninstall = new RoundedButton { Text = "卸载清理", Kind = RoundedButton.Style.Ghost, Radius = 26, Font = Theme.F(10f) };
        _btnClose = new RoundedButton { Text = "✕", Kind = RoundedButton.Style.Ghost, Radius = 19, Font = Theme.F(12f) };

        _btnInstall.Click += (_, _) => DoInstall();
        _btnRestore.Click += (_, _) => DoRestore();
        _btnUninstall.Click += (_, _) => DoUninstall();
        _btnClose.Click += (_, _) => Close();

        Controls.Add(_dot);
        Controls.Add(_status);
        Controls.Add(_btnInstall);
        Controls.Add(_btnRestore);
        Controls.Add(_btnUninstall);
        Controls.Add(_btnClose);

        _toast = new Label
        {
            AutoSize = false,
            Visible = false,
            BackColor = Theme.Ink,
            ForeColor = Color.White,
            Font = Theme.F(10.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
        };
        Controls.Add(_toast);
        _toast.BringToFront();

        _anim.Tick += (_, _) => { foreach (var c in _cards) c.Advance(); };
        _anim.Start();
        _toastTimer.Tick += (_, _) => { _toast.Visible = false; _toastTimer.Stop(); };

        UpdateStatus();
    }

    private static Bitmap[] LoadFrames(string skin, CursorDef def)
    {
        try { return CursorPack.LoadFrames(Path.Combine(Installer.CursorDirFor(skin), def.Res), skin + "_" + def.Key); }
        catch { return Array.Empty<Bitmap>(); }
    }

    /// <summary>取某个形象的首帧，裁出头部做小头像。</summary>
    private static Bitmap? BuildChipThumb(string skin, int size = 64)
    {
        try
        {
            var frames = LoadFrames(skin, CursorPack.All[0]);
            if (frames.Length == 0) return null;
            var src = frames[0];
            var crop = new Rectangle(30, 9, 28, 28);
            var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(0, 0, size, size), crop, GraphicsUnit.Pixel);
            }
            return bmp;
        }
        catch { return null; }
    }

    private void SelectSkin(string skin)
    {
        if (skin == _skin) return;
        _skin = skin;
        foreach (var chip in _chips) chip.Selected = chip.SkinKey == skin;
        foreach (var card in _cards) card.SetFrames(LoadFrames(skin, card.Def));
        _logo = BuildChipThumb(skin, 96);
        Invalidate();
        UpdateStatus();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutUi();
    }

    private void LayoutUi()
    {
        if (_cards.Count == 0) return;
        float s = S;

        int pad = (int)(58 * s);
        int gap = (int)(14 * s);
        int headerH = (int)(128 * s);
        int footerH = (int)(96 * s);

        int cardW = (ClientSize.Width - pad * 2 - gap * (Cols - 1)) / Cols;
        int cardH = (ClientSize.Height - headerH - footerH - (int)(8 * s) - gap * (Rows - 1)) / Rows;

        for (int i = 0; i < _cards.Count; i++)
        {
            int col = i % Cols, row = i / Cols;
            _cards[i].SetBounds(pad + col * (cardW + gap), headerH + row * (cardH + gap), cardW, cardH);
        }

        int btnH = (int)(52 * s);
        int btnY = ClientSize.Height - footerH + (footerH - btnH) / 2;
        int installW = (int)(176 * s);
        int restoreW = (int)(146 * s);
        int uninstallW = (int)(106 * s);
        int bgap = (int)(12 * s);

        _btnInstall.SetBounds(ClientSize.Width - pad - installW, btnY, installW, btnH);
        _btnRestore.SetBounds(_btnInstall.Left - bgap - restoreW, btnY, restoreW, btnH);
        _btnUninstall.SetBounds(_btnRestore.Left - bgap - uninstallW, btnY, uninstallW, btnH);

        _dot.Location = new Point(pad - (int)(4 * s), btnY + btnH / 2 - (int)(14 * s));
        _status.Location = new Point(pad + (int)(18 * s), btnY + btnH / 2 - (int)(12 * s));

        var close = (int)(38 * s);
        _btnClose.SetBounds(ClientSize.Width - (int)(26 * s) - close, (int)(22 * s), close, close);

        int chipH = (int)(40 * s);
        int chipW = (int)(134 * s);
        int chipGap = (int)(8 * s);
        int chipRight = _btnClose.Left - (int)(14 * s);
        int chipY = (int)(36 * s);
        for (int i = _chips.Count - 1; i >= 0; i--)
        {
            _chips[i].SetBounds(chipRight - chipW, chipY, chipW, chipH);
            chipRight -= chipW + chipGap;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        float s = S;
        using (var b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, ClientRectangle);

        // 外框
        using (var p = new Pen(Color.FromArgb(240, 222, 202), 1f))
            g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

        // 左上装饰
        using (var b = new SolidBrush(Theme.CreamDeep))
            g.FillEllipse(b, (int)(-70 * s), (int)(-90 * s), (int)(260 * s), (int)(260 * s));

        int pad = (int)(58 * s);
        int logo = (int)(58 * s);
        var logoRect = new Rectangle(pad, (int)(36 * s), logo, logo);
        using (var b = new SolidBrush(Theme.CardBg)) g.FillEllipse(b, logoRect);
        using (var p = new Pen(Theme.CardBorder, 1.4f)) g.DrawEllipse(p, logoRect);
        if (_logo is not null)
        {
            using var clip = new GraphicsPath();
            clip.AddEllipse(new RectangleF(logoRect.X + 2, logoRect.Y + 2, logo - 4, logo - 4));
            var st = g.Save();
            g.SetClip(clip);
            g.DrawImage(_logo, new RectangleF(logoRect.X + 2, logoRect.Y + 2, logo - 4, logo - 4));
            g.Restore(st);
        }

        int textX = pad + logo + (int)(16 * s);
        TextRenderer.DrawText(g, "白小豚指针", Theme.F(23f, FontStyle.Bold),
            new Point(textX, (int)(34 * s)), Theme.Ink, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "Windows 鼠标动态指针 · 15 种状态自动循环", Theme.F(10.5f),
            new Point(textX, (int)(76 * s)), Theme.Sub, TextFormatFlags.NoPadding);
    }

    private void UpdateStatus()
    {
        var installed = Installer.InstalledSkin();
        bool on = installed is not null;
        _dot.ForeColor = on ? Theme.Ok : Theme.Sub;
        if (on)
        {
            var name = CursorPack.Skins.FirstOrDefault(x => x.Key == installed)?.Name ?? installed;
            _status.Text = "已安装 · " + name;
        }
        else
        {
            _status.Text = "未安装 · 点「一键安装」即生效";
        }
        _btnRestore.Enabled = true;
    }

    private void DoInstall()
    {
        try
        {
            Installer.Install(_skin);
            UpdateStatus();
            var name = CursorPack.Skins.First(x => x.Key == _skin).Name;
            ShowToast($"装好了：{name}，动一下鼠标看看");
        }
        catch (Exception ex)
        {
            ShowToast("安装失败：" + ex.Message, true);
        }
    }

    private void DoRestore()
    {
        try
        {
            Installer.Restore();
            UpdateStatus();
            ShowToast("已还原为你原来的指针");
        }
        catch (Exception ex)
        {
            ShowToast("还原失败：" + ex.Message, true);
        }
    }

    private void DoUninstall()
    {
        var r = MessageBox.Show(this, "会先还原指针，再删掉释放出来的素材文件。确定吗？",
            "卸载白小豚指针", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (r != DialogResult.Yes) return;
        try
        {
            Installer.Uninstall();
            UpdateStatus();
            ShowToast("已卸载并还原");
        }
        catch (Exception ex)
        {
            ShowToast("卸载失败：" + ex.Message, true);
        }
    }

    private void ShowToast(string text, bool error = false)
    {
        float s = S;
        _toast.Font = Theme.F(10.5f, FontStyle.Bold);
        var size = TextRenderer.MeasureText(text, _toast.Font);
        int w = size.Width + (int)(44 * s);
        int h = (int)(44 * s);
        int x = (ClientSize.Width - w) / 2;
        int y = ClientSize.Height - (int)(96 * s) - h - (int)(16 * s);
        _toast.SetBounds(x, y, w, h);
        _toast.Text = text;
        _toast.BackColor = error ? Color.FromArgb(196, 84, 74) : Theme.Ink;
        using (var p = Theme.Round(new RectangleF(0, 0, w, h), h / 2f))
            _toast.Region = new Region(p);
        _toast.Visible = true;
        _toast.BringToFront();
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && e.Y < (int)(100 * S))
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1 /*WM_NCLBUTTONDOWN*/, (IntPtr)2 /*HTCAPTION*/, IntPtr.Zero);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Close();
        base.OnKeyDown(e);
    }
}