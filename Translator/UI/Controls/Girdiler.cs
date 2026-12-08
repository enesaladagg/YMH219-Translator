using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Translator.UI.Controls;

/// <summary>
/// Kenarlıksız, bulunduğu kartın rengini alan metin kutusu.
/// Kaydırma çubuğu yalnızca metin sığmadığında görünür.
/// </summary>
[DesignerCategory("Code")]
internal sealed class MetinKutusu : TextBox, ITemali
{
    [DllImport("user32.dll")]
    private static extern bool ShowScrollBar(IntPtr pencere, int cubuk, bool goster);

    public MetinKutusu()
    {
        BorderStyle = BorderStyle.None;
        Font = Tema.Metin;
        Dock = DockStyle.Fill;
    }

    public void TemaUygula()
    {
        BackColor = Parent is { } ust ? ust.BackColor : Tema.Kart;
        ForeColor = Tema.Yazi;
        Tema.PencereTemasi(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        TemaUygula();
        KaydirmaCubugu();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        KaydirmaCubugu();
    }

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        KaydirmaCubugu();
    }

    private bool _olculuyor;

    /// <summary>
    /// Yalnızca LF ile ayrılmış metin (web sayfaları, bazı editörler) kutuda tek satıra
    /// yapışmasın diye yapıştırırken satır sonları Windows biçimine çevrilir.
    /// </summary>
    protected override void WndProc(ref Message m)
    {
        const int WmPaste = 0x0302;
        if (m.Msg == WmPaste && Multiline && !ReadOnly)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    Paste(Clipboard.GetText().ReplaceLineEndings());
                    return;
                }
            }
            catch (ExternalException)
            {
                // Pano meşgul: Windows'un kendi yapıştırmasına bırak.
            }
        }

        base.WndProc(ref m);
    }

    private void KaydirmaCubugu()
    {
        // Çubuğu gizlemek alanı değiştirip bu metodu yeniden tetikleyebilir.
        if (_olculuyor || !Multiline || !IsHandleCreated) return;
        _olculuyor = true;
        var satir = GetLineFromCharIndex(TextLength) + 1;
        ShowScrollBar(Handle, 1, satir * Font.Height > ClientSize.Height);
        _olculuyor = false;
    }
}

/// <summary>Temaya uyan açılır liste.</summary>
[DesignerCategory("Code")]
internal sealed class Secici : ComboBox, ITemali
{
    private const int WmPaint = 0x000F;

    public Secici()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        Font = Tema.Kalin;
        ItemHeight = 28;
        MaxDropDownItems = 12;
        Width = 190;
        Cursor = Cursors.Hand;
    }

    public void TemaUygula()
    {
        BackColor = Tema.Kart;
        ForeColor = Tema.Yazi;
        Tema.PencereTemasi(this, "DarkMode_CFD");
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ItemHeight = Tema.Px(this, 28);
        TemaUygula();
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var secili = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
        using var firca = new SolidBrush(secili ? Tema.VurguYumusak : Tema.Kart);
        e.Graphics.FillRectangle(firca, e.Bounds);
        var alan = Rectangle.FromLTRB(e.Bounds.Left + Tema.Px(this, 8), e.Bounds.Top, e.Bounds.Right, e.Bounds.Bottom);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, alan, Tema.Yazi,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != WmPaint) return;

        // Windows'un açık renkli kenarlığı ve ok kutusu yerine kendi çizimimiz.
        using var g = Graphics.FromHwnd(Handle);
        var okGenisligi = Tema.Px(this, 28);
        using (var zemin = new SolidBrush(Tema.Kart))
            g.FillRectangle(zemin, Width - okGenisligi, 1, okGenisligi - 1, Height - 2);
        TextRenderer.DrawText(g, "", Oklar,
            new Rectangle(Width - okGenisligi, 0, okGenisligi, Height), Tema.Soluk,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        using var kalem = new Pen(Focused ? Tema.Vurgu : Tema.Cizgi);
        g.DrawRectangle(kalem, 0, 0, Width - 1, Height - 1);
    }

    private static readonly Font Oklar = new("Segoe MDL2 Assets", 8F);
}

/// <summary>Kayan düğmeli aç/kapa anahtarı.</summary>
[DesignerCategory("Code")]
internal sealed class Anahtar : CheckBox, ITemali
{
    private readonly Animator _animator;
    private float _konum;

    public Anahtar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AutoSize = false;
        Font = Tema.Govde;
        Size = new Size(190, 28);
        Cursor = Cursors.Hand;
        _animator = new Animator(this, () => !Animator.Yaklas(ref _konum, Checked ? 1 : 0, 0.3f));
    }

    public void TemaUygula() => Invalidate();

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        if (IsHandleCreated) _animator.Baslat();
        else _konum = Checked ? 1 : 0;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.Zemin);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        int en = Tema.Px(this, 38), boy = Tema.Px(this, 20), ust = (Height - boy) / 2;
        using (var yol = Tema.Yuvarlak(new RectangleF(1, ust, en, boy), boy / 2f))
        using (var firca = new SolidBrush(Tema.Karistir(Tema.Cizgi, Tema.Vurgu, _konum)))
            g.FillPath(firca, yol);

        var pay = Tema.Px(this, 3);
        var cap = boy - 2 * pay;
        g.FillEllipse(Brushes.White, 1 + pay + (en - cap - 2 * pay) * _konum, ust + pay, cap, cap);

        var sol = en + Tema.Px(this, 10);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(sol, 0, Width - sol, Height),
            Focused && ShowFocusCues ? Tema.Vurgu : Tema.Yazi,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
    }
}
