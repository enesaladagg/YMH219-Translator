using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Translator.UI.Controls;

/// <summary>Çeviri beklenirken görünen, üzerinden ışık geçen iskelet satırlar.</summary>
[DesignerCategory("Code")]
internal sealed class Iskelet : Control
{
    private readonly Animator _animator;
    private float _faz;

    public Iskelet()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        Visible = false;
        Dock = DockStyle.Fill;
        _animator = new Animator(this, () =>
        {
            _faz = (_faz + 0.018f) % 1f;
            return true;
        });
    }

    public void Goster()
    {
        Visible = true;
        BringToFront();
        _animator.Baslat();
    }

    public void Gizle()
    {
        _animator.Durdur();
        Visible = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var zemin = Parent?.BackColor ?? Tema.KartIkincil;
        g.Clear(zemin);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var taban = Tema.Karistir(zemin, Tema.Soluk, 0.18f);
        var parlak = Tema.Karistir(zemin, Tema.Vurgu, 0.55f);
        var isik = (int)(_faz * (Width * 2)) - Width / 2;
        float[] oranlar = [0.92f, 0.78f, 0.85f, 0.5f];

        for (var i = 0; i < oranlar.Length; i++)
        {
            var alan = new RectangleF(0, Tema.Px(this, 8 + i * 28), Math.Max(10, Width * oranlar[i]), Tema.Px(this, 14));
            using var yol = Tema.Yuvarlak(alan, alan.Height / 2);
            using var firca = new SolidBrush(taban);
            g.FillPath(firca, yol);

            var bant = new Rectangle(isik, 0, Math.Max(2, Width / 3), Math.Max(1, Height));
            using var gecis = new LinearGradientBrush(bant, taban, taban, LinearGradientMode.Horizontal)
            {
                InterpolationColors = new ColorBlend { Colors = [taban, parlak, taban], Positions = [0, 0.5f, 1] },
            };
            var durum = g.Save();
            g.SetClip(yol);
            g.FillRectangle(gecis, bant);
            g.Restore(durum);
        }
    }
}

public enum BildirimTuru
{
    Basari,
    Bilgi,
    Hata,
}

/// <summary>Sağ altta, Çevir butonunu kapatmayacak yükseklikte açılan kısa bildirim.</summary>
[DesignerCategory("Code")]
internal sealed class Bildirim : Control
{
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 15 };
    private BildirimTuru _tur;
    private int _kare;

    public Bildirim()
    {
        DoubleBuffered = true;
        Visible = false;
        Font = Tema.Kalin;
        _zamanlayici.Tick += (_, _) =>
        {
            if (Parent is not { } ust) return;
            _kare++;
            var kapaniyor = _kare > 170;
            var hedef = kapaniyor ? ust.ClientSize.Height + 2 : ust.ClientSize.Height - Height - Tema.Px(this, 76);
            var fark = hedef - Top;
            if (fark != 0) Top += Math.Sign(fark) * Math.Max(1, Math.Abs(fark) / 5);
            else if (kapaniyor)
            {
                _zamanlayici.Stop();
                Visible = false;
            }
        };
    }

    public void Goster(string mesaj, BildirimTuru tur = BildirimTuru.Basari)
    {
        if (Parent is not { } ust) return;
        Text = mesaj;
        _tur = tur;
        _kare = 0;

        var olcu = TextRenderer.MeasureText(mesaj, Font, new Size(Tema.Px(this, 360), 0), TextFormatFlags.WordBreak);
        Size = new Size(olcu.Width + Tema.Px(this, 44), olcu.Height + Tema.Px(this, 24));
        Location = new Point(ust.ClientSize.Width - Width - Tema.Px(this, 18), ust.ClientSize.Height);
        using (var yol = Tema.Yuvarlak(new RectangleF(0, 0, Width, Height), Tema.Px(this, 10)))
            Region = new Region(yol);

        Visible = true;
        BringToFront();
        Invalidate();
        _zamanlayici.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Koyu ? Color.FromArgb(0x2C, 0x33, 0x45) : Color.FromArgb(0x25, 0x2A, 0x3A));
        var renk = _tur switch
        {
            BildirimTuru.Basari => Color.FromArgb(0x3F, 0xCF, 0x8E),
            BildirimTuru.Hata => Color.FromArgb(0xFF, 0x6B, 0x7A),
            _ => Color.FromArgb(0x7C, 0x6C, 0xF6),
        };
        using (var firca = new SolidBrush(renk))
            g.FillRectangle(firca, 0, 0, Tema.Px(this, 6), Height);
        TextRenderer.DrawText(g, Text, Font, Rectangle.FromLTRB(Tema.Px(this, 18), 0, Width - Tema.Px(this, 8), Height),
            Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _zamanlayici.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Bağlantı yokken üstten inen uyarı şeridi.</summary>
[DesignerCategory("Code")]
internal sealed class CevrimdisiSeridi : Panel, ITemali
{
    private const int Yukseklik = 46;
    private readonly Animator _animator;
    private readonly Label _mesaj;
    private readonly Label _simge;
    private float _aciklik;
    private bool _acik;

    public CevrimdisiSeridi()
    {
        Dock = DockStyle.Top;
        Height = 0;
        Padding = new Padding(20, 6, 20, 6);

        _mesaj = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Tema.Kalin,
            Text = "Çevrimdışı görünüyorsunuz. Çeviri ve sözlük için internet gerekir.",
        };
        _simge = new Label
        {
            Dock = DockStyle.Left,
            Width = 30,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Tema.Simge,
            Text = Simgeler.Uyari,
        };
        var tekrar = new Buton { Dock = DockStyle.Right, Text = "Tekrar dene", Width = 110 };
        tekrar.Click += (_, _) => TekrarDene?.Invoke(this, EventArgs.Empty);
        Controls.AddRange([_mesaj, _simge, tekrar]);

        _animator = new Animator(this, () =>
        {
            var bitti = Animator.Yaklas(ref _aciklik, _acik ? 1 : 0);
            Height = (int)(Tema.Px(this, Yukseklik) * _aciklik);
            return !bitti;
        });
        TemaUygula();
    }

    public event EventHandler? TekrarDene;

    public bool Acik
    {
        get => _acik;
        set
        {
            if (_acik == value) return;
            _acik = value;
            _animator.Baslat();
        }
    }

    public void TemaUygula()
    {
        BackColor = Tema.Karistir(Tema.Zemin, Tema.Tehlike, 0.16f);
        if (_mesaj is null) return;
        _mesaj.ForeColor = Tema.Yazi;
        _simge.ForeColor = Tema.Tehlike;
    }
}

/// <summary>Uzun metin parça parça çevrilirken dolan ince çizgi.</summary>
[DesignerCategory("Code")]
internal sealed class IlerlemeCizgisi : Control, ITemali
{
    private readonly Animator _animator;
    private float _gorunen, _hedef;

    public IlerlemeCizgisi()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        Height = 3;
        _animator = new Animator(this, () => !Animator.Yaklas(ref _gorunen, _hedef));
    }

    public void Ayarla(double oran)
    {
        _hedef = (float)Math.Clamp(oran, 0, 1);
        if (_hedef == 0)
        {
            _gorunen = 0;
            Invalidate();
        }
        else _animator.Baslat();
    }

    public void TemaUygula() => Invalidate();

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Zemin);
        using var firca = new SolidBrush(Tema.Vurgu);
        e.Graphics.FillRectangle(firca, 0, 0, Width * _gorunen, Height);
    }
}
