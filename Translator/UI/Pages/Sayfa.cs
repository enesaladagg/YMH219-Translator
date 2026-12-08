using System.ComponentModel;
using System.Runtime.InteropServices;
using Translator.Services;
using Translator.UI.Controls;

namespace Translator.UI.Pages;

/// <summary>Bütün sayfaların temel sınıfı: ortak yerleşim ve işlemler.</summary>
[DesignerCategory("Code")]
internal abstract class Sayfa : Panel, ITemali
{
    protected Sayfa(Servisler servisler, IAnaPencere pencere)
    {
        Servisler = servisler;
        Pencere = pencere;
        Dock = DockStyle.Fill;
        Padding = new Padding(22, 16, 22, 16);
        DoubleBuffered = true;
        BackColor = Tema.Zemin;
    }

    protected Servisler Servisler { get; }

    protected IAnaPencere Pencere { get; }

    public virtual void TemaUygula() => BackColor = Tema.Zemin;

    /// <summary>Sayfa görünür olduğunda çağrılır.</summary>
    public virtual void Acildi() { }

    /// <summary>Ctrl+Enter.</summary>
    public virtual void Calistir() { }

    /// <summary>Esc.</summary>
    public virtual void Vazgec() => Servisler.Seslendirme.Durdur();

    protected void Kopyala(string metin)
    {
        if (metin.Length == 0) return;
        try
        {
            Clipboard.SetText(metin);
            Pencere.Bildir("Panoya kopyalandı.");
        }
        catch (ExternalException)
        {
            Pencere.Bildir("Pano şu anda kullanılamıyor. Tekrar deneyin.", BildirimTuru.Hata);
        }
    }

    /// <summary>Okuma sürüyorsa durdurur, değilse metni okur.</summary>
    protected async void Seslendir(string metin, string dilKodu)
    {
        if (Servisler.Seslendirme.Konusuyor)
        {
            Servisler.Seslendirme.Durdur();
            return;
        }

        if (string.IsNullOrWhiteSpace(metin)) return;
        try
        {
            await Servisler.Seslendirme.OkuAsync(metin, dilKodu);
        }
        catch (CeviriHatasi ex)
        {
            Pencere.Bildir(ex.Message, BildirimTuru.Hata);
        }
    }

    protected static TableLayoutPanel Izgara(int sutun, int satir) => new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = sutun,
        RowCount = satir,
        Margin = Padding.Empty,
    };

    protected static FlowLayoutPanel Sira(DockStyle konum, FlowDirection yon = FlowDirection.LeftToRight) => new()
    {
        Dock = konum,
        FlowDirection = yon,
        WrapContents = false,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Margin = Padding.Empty,
    };

    protected static Buton SimgeButonu(string simge, string ipucu, ToolTip ipuclari, Action tikla)
    {
        var buton = new Buton
        {
            Simge = simge,
            Tur = ButonTuru.Sade,
            Size = new Size(34, 32),
            Margin = new Padding(0, 0, 4, 0),
            AccessibleName = ipucu,
        };
        buton.Click += (_, _) => tikla();
        ipuclari.SetToolTip(buton, ipucu);
        return buton;
    }
}
