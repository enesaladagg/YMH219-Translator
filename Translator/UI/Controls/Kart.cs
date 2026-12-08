using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Translator.UI.Controls;

/// <summary>
/// Yuvarlak köşeli panel. İçindeki kontroller <see cref="Control.BackColor"/> değerini
/// kartın dolgu renginden alır.
/// </summary>
[DesignerCategory("Code")]
internal sealed class Kart : Panel, ITemali
{
    private bool _vurgulu;

    public Kart()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        Padding = new Padding(14, 12, 14, 10);
        BackColor = Tema.Kart;
    }

    /// <summary>Çıktı kartı gibi ikincil renkle doldurulan kart.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Vurgulu
    {
        get => _vurgulu;
        set { _vurgulu = value; TemaUygula(); }
    }

    public void TemaUygula() => BackColor = _vurgulu ? Tema.KartIkincil : Tema.Kart;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.Zemin);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var yol = Tema.Yuvarlak(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Tema.Px(this, 14));
        using var firca = new SolidBrush(BackColor);
        using var kalem = new Pen(Tema.Cizgi);
        g.FillPath(firca, yol);
        g.DrawPath(kalem, yol);
    }
}
