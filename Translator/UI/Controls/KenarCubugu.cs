using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Translator.UI.Controls;

/// <summary>Sol gezinme çubuğu; seçim göstergesi öğeler arasında kayar.</summary>
[DesignerCategory("Code")]
internal sealed class KenarCubugu : Control, ITemali
{
    private const int OgeBoyu = 62;
    private const int UstBosluk = 12;

    private readonly (string Simge, string Ad)[] _ogeler;
    private readonly Animator _animator;
    private float _gosterge;
    private int _secili;
    private int _uzerinde = -1;

    public KenarCubugu((string Simge, string Ad)[] ogeler)
    {
        _ogeler = ogeler;
        DoubleBuffered = true;
        ResizeRedraw = true;
        Width = 88;
        Dock = DockStyle.Left;
        _animator = new Animator(this, () => !Animator.Yaklas(ref _gosterge, _secili));
    }

    public event EventHandler<int>? SecimDegisti;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Secili
    {
        get => _secili;
        set
        {
            if (value == _secili || value < 0 || value >= _ogeler.Length) return;
            _secili = value;
            _animator.Baslat();
            SecimDegisti?.Invoke(this, value);
        }
    }

    public void TemaUygula() => Invalidate();

    private int Sira(int y)
    {
        var sira = (y - Tema.Px(this, UstBosluk)) / Tema.Px(this, OgeBoyu);
        return y >= Tema.Px(this, UstBosluk) && sira < _ogeler.Length ? sira : -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var sira = Sira(e.Y);
        if (sira == _uzerinde) return;
        _uzerinde = sira;
        Cursor = sira >= 0 ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerinde = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (Sira(e.Y) is var sira and >= 0) Secili = sira;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Kenar);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var kalem = new Pen(Tema.Cizgi))
            g.DrawLine(kalem, Width - 1, 0, Width - 1, Height);

        int boy = Tema.Px(this, OgeBoyu), ust = Tema.Px(this, UstBosluk), pay = Tema.Px(this, 8);
        using (var yol = Tema.Yuvarlak(new RectangleF(pay, ust + _gosterge * boy + 2, Width - 2 * pay, boy - 4), Tema.Px(this, 12)))
        using (var firca = new SolidBrush(Tema.VurguYumusak))
            g.FillPath(firca, yol);

        const TextFormatFlags Orta = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        for (var i = 0; i < _ogeler.Length; i++)
        {
            var renk = i == _secili || i == _uzerinde ? Tema.Yazi : Tema.Soluk;
            var y = ust + i * boy;
            TextRenderer.DrawText(g, _ogeler[i].Simge, Tema.BuyukSimge,
                new Rectangle(0, y + Tema.Px(this, 8), Width, Tema.Px(this, 26)), i == _secili ? Tema.Vurgu : renk, Orta);
            TextRenderer.DrawText(g, _ogeler[i].Ad, Tema.Kucuk,
                new Rectangle(0, y + Tema.Px(this, 36), Width, Tema.Px(this, 18)), renk, Orta);
        }
    }
}
