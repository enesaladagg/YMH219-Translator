using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Translator.UI.Controls;

public enum ButonTuru
{
    Birincil,
    Ikincil,
    Sade,
}

/// <summary>Üzerine gelince rengi yumuşakça değişen yuvarlak köşeli buton.</summary>
[DesignerCategory("Code")]
internal class Buton : Button, ITemali
{
    private readonly Animator _animator;
    private float _uzerinde;
    private bool _icinde;
    private string _simge = "";

    public Buton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Size = new Size(110, 36);
        Margin = new Padding(3);
        Font = Tema.Kalin;
        _animator = new Animator(this, () => !Animator.Yaklas(ref _uzerinde, _icinde ? 1 : 0));
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ButonTuru Tur { get; set; } = ButonTuru.Ikincil;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Simge
    {
        get => _simge;
        set { _simge = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? SimgeRengi { get; set; }

    /// <summary>Simgenin dönme açısı (dil değiştirme animasyonu).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    protected float Aci { get; set; }

    public void TemaUygula() => Invalidate();

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _icinde = true;
        _animator.Baslat();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _icinde = false;
        _animator.Baslat();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.Zemin);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var arkaPlan = Parent?.BackColor ?? Tema.Zemin;
        var (dolgu, yazi) = Tur switch
        {
            ButonTuru.Birincil => (Tema.Karistir(Tema.Vurgu, Color.White, _uzerinde * 0.15f), Color.White),
            ButonTuru.Ikincil => (Tema.Karistir(Tema.KartIkincil, Tema.VurguYumusak, _uzerinde), Tema.Yazi),
            _ => (Tema.Karistir(arkaPlan, Tema.VurguYumusak, _uzerinde), Tema.Karistir(Tema.Soluk, Tema.Yazi, _uzerinde)),
        };
        if (!Enabled)
        {
            dolgu = Tema.Karistir(dolgu, arkaPlan, 0.5f);
            yazi = Tema.Karistir(yazi, arkaPlan, 0.55f);
        }

        var alan = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        using (var yol = Tema.Yuvarlak(alan, Tema.Px(this, 9)))
        using (var firca = new SolidBrush(dolgu))
        {
            g.FillPath(firca, yol);
            if (Focused && ShowFocusCues)
            {
                using var kalem = new Pen(Tema.Vurgu, Tema.Px(this, 2));
                g.DrawPath(kalem, yol);
            }
        }

        const TextFormatFlags Orta = TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter
            | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        var simgeRengi = SimgeRengi ?? yazi;

        if (Text.Length == 0)
        {
            using var firca = new SolidBrush(simgeRengi);
            using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.TranslateTransform(Width / 2f, Height / 2f);
            g.RotateTransform(Aci);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.DrawString(_simge, Tema.Simge, firca, new PointF(0, Tema.Px(this, 1)), bicim);
            g.ResetTransform();
            return;
        }

        if (_simge.Length == 0)
        {
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, yazi, Orta);
            return;
        }

        var yaziBoyu = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        var simgeBoyu = Tema.Px(this, 18);
        var bosluk = Tema.Px(this, 7);
        var sol = (Width - yaziBoyu - simgeBoyu - bosluk) / 2;
        TextRenderer.DrawText(g, _simge, Tema.Simge, new Rectangle(sol, 0, simgeBoyu, Height), simgeRengi, Orta);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(sol + simgeBoyu + bosluk, 0, yaziBoyu + 2, Height), yazi, Orta);
    }
}

/// <summary>Tıklanınca simgesi yarım tur dönen dil değiştirme butonu.</summary>
[DesignerCategory("Code")]
internal sealed class DonenButon : Buton
{
    private readonly Animator _donus;
    private float _kalan;

    public DonenButon()
    {
        Simge = Simgeler.Degistir;
        _donus = new Animator(this, () =>
        {
            var bitti = Animator.Yaklas(ref _kalan, 0, 0.16f);
            Aci = _kalan;
            return !bitti;
        });
    }

    protected override void OnClick(EventArgs e)
    {
        _kalan = 180;
        _donus.Baslat();
        base.OnClick(e);
    }
}
