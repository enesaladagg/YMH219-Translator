using System.ComponentModel;
using System.Diagnostics;
using Translator.Services;
using Translator.UI.Controls;

namespace Translator.UI.Pages;

/// <summary>Tema ve davranış tercihleri, kısayollar ve servis bilgisi.</summary>
[DesignerCategory("Code")]
internal sealed class AyarlarSayfasi : Sayfa
{
    private readonly Anahtar _koyu = new() { Text = "Koyu tema", Width = 260 };
    private readonly Anahtar _otomatik = new() { Text = "Yazarken otomatik çevir", Width = 260 };
    private readonly List<(Label Etiket, bool Soluk)> _etiketler = [];
    private readonly FlowLayoutPanel _liste;

    public AyarlarSayfasi(Servisler servisler, IAnaPencere pencere) : base(servisler, pencere)
    {
        _liste = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
        };

        var klasor = new Buton { Text = "Veri klasörünü aç", Simge = Simgeler.Klasor, Size = new Size(190, 36) };
        klasor.Click += (_, _) => KlasoruAc();

        _liste.Controls.AddRange(
        [
            Yazi("Ayarlar", Tema.Baslik),
            _koyu,
            _otomatik,
            Yazi("Kısayollar", Tema.Kalin, ust: 18),
            Yazi("Ctrl+Enter  Çevir veya ara\nCtrl+Shift+S  Dilleri değiştir\nCtrl+Shift+C  Çeviriyi kopyala\n"
                + "Ctrl+1 … Ctrl+5  Sayfalar arası geçiş\nEsc  İsteği veya okumayı durdur", Tema.Govde, soluk: true),
            Yazi("Servisler", Tema.Kalin, ust: 18),
            Yazi("Çeviri: MyMemory (anahtarsız, tek istekte 500 karakter, günlük ücretsiz kota).\n"
                + "Sözlük: dictionaryapi.dev (İngilizce).\nSeslendirme: Windows'ta kurulu sesler.\n"
                + "Yazdığınız metin çeviri için bu servislere gönderilir.", Tema.Govde, soluk: true),
            klasor,
            Yazi("Hakkında", Tema.Kalin, ust: 18),
            Yazi($"Çeviri Stüdyosu {Surum}  ·  YMH 219 Nesne Tabanlı Programlama\nEnes ALADAĞ  ·  250541128", Tema.Govde, soluk: true),
        ]);
        Controls.Add(_liste);
        _liste.HandleCreated += (_, _) => Tema.PencereTemasi(_liste);

        _koyu.Checked = servisler.Ayar.Ayarlar.KoyuTema;
        _otomatik.Checked = servisler.Ayar.Ayarlar.OtomatikCeviri;
        _koyu.CheckedChanged += (_, _) => TemaDegisti?.Invoke(this, _koyu.Checked);
        _otomatik.CheckedChanged += (_, _) => servisler.Ayar.Ayarlar.OtomatikCeviri = _otomatik.Checked;
    }

    public event EventHandler<bool>? TemaDegisti;

    private static string Surum =>
        typeof(AyarlarSayfasi).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "";

    public override void Acildi() => _otomatik.Checked = Servisler.Ayar.Ayarlar.OtomatikCeviri;

    private Label Yazi(string metin, Font yaziTipi, bool soluk = false, int ust = 0)
    {
        var etiket = new Label
        {
            Text = metin,
            Font = yaziTipi,
            AutoSize = true,
            UseMnemonic = false,
            Margin = new Padding(3, ust, 3, 10),
        };
        _etiketler.Add((etiket, soluk));
        return etiket;
    }

    private void KlasoruAc()
    {
        var yol = Path.GetDirectoryName(UygulamaKlasoru.Yol("gecmis.json"))!;
        try
        {
            Directory.CreateDirectory(yol);
            Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception)
        {
            Pencere.Bildir("Klasör açılamadı.", BildirimTuru.Hata);
        }
    }

    public override void TemaUygula()
    {
        base.TemaUygula();
        foreach (Control c in Controls) c.BackColor = Tema.Zemin;
        foreach (var (etiket, soluk) in _etiketler) etiket.ForeColor = soluk ? Tema.Soluk : Tema.Yazi;
        Tema.PencereTemasi(_liste);
    }
}
