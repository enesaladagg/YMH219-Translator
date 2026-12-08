using System.ComponentModel;
using Translator.Models;
using Translator.Services;
using Translator.UI.Controls;

namespace Translator.UI.Pages;

/// <summary>
/// Çok dilli sözlük: kelimenin seçilen dildeki karşılıkları; kelime İngilizce ise
/// ayrıca okunuşu, türü, tanımları ve eş anlamlıları.
/// </summary>
[DesignerCategory("Code")]
internal sealed class SozlukSayfasi : Sayfa
{
    private readonly ToolTip _ipuclari = new();
    private readonly MetinKutusu _kelime = new() { PlaceholderText = "Bir kelime yazın…", MaxLength = 60, AccessibleName = "Kelime" };
    private readonly Secici _kelimeDili = new() { Width = 140, AccessibleName = "Kelimenin dili" };
    private readonly Secici _anlamDili = new() { Width = 140, AccessibleName = "Anlam dili" };
    private readonly Buton _ara = new() { Text = "Ara", Simge = Simgeler.Ara, Tur = ButonTuru.Birincil, Size = new Size(100, 38) };
    private readonly RichTextBox _sonucKutusu = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        BorderStyle = BorderStyle.None,
        ScrollBars = RichTextBoxScrollBars.Vertical,
        DetectUrls = false,
        AccessibleName = "Sözlük sonucu",
    };
    private readonly Iskelet _iskelet = new();
    private readonly Label _ok = new() { Text = "→", AutoSize = true, Font = Tema.Kalin };

    private CancellationTokenSource? _iptal;
    private string _arananKelime = "";
    private CeviriSonucu? _karsilik;
    private SozlukGirdisi? _girdi;
    private string? _not;

    public SozlukSayfasi(Servisler servisler, IAnaPencere pencere) : base(servisler, pencere)
    {
        foreach (var dil in DilKatalogu.Diller)
        {
            _kelimeDili.Items.Add(dil);
            _anlamDili.Items.Add(dil);
        }

        _kelimeDili.SelectedIndex = 1; // İngilizce
        _anlamDili.SelectedIndex = 0;  // Türkçe

        var kelimeKarti = new Kart { Dock = DockStyle.Fill, Padding = new Padding(12, 7, 12, 4), Margin = new Padding(0, 0, 10, 12) };
        kelimeKarti.Controls.Add(_kelime);

        var dinle = SimgeButonu(Simgeler.Ses, "Kelimeyi dinle", _ipuclari, () => Seslendir(_kelime.Text, SeciliKod(_kelimeDili)));
        dinle.Size = new Size(38, 38);


        var arama = Izgara(6, 1);
        arama.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 5; i++) arama.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        arama.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        dinle.Anchor = _kelimeDili.Anchor = _ok.Anchor = _anlamDili.Anchor = _ara.Anchor = AnchorStyles.Top;
        _kelimeDili.Margin = _anlamDili.Margin = new Padding(3, 4, 3, 3);
        _ok.Margin = new Padding(3, 10, 3, 3);
        _ara.Margin = new Padding(10, 0, 0, 0);
        arama.Controls.Add(kelimeKarti, 0, 0);
        arama.Controls.Add(dinle, 1, 0);
        arama.Controls.Add(_kelimeDili, 2, 0);
        arama.Controls.Add(_ok, 3, 0);
        arama.Controls.Add(_anlamDili, 4, 0);
        arama.Controls.Add(_ara, 5, 0);

        var sonucKarti = new Kart { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 12, 14), Margin = Padding.Empty };
        sonucKarti.Controls.Add(_sonucKutusu);
        sonucKarti.Controls.Add(_iskelet);

        var kok = Izgara(1, 2);
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.Controls.Add(arama, 0, 0);
        kok.Controls.Add(sonucKarti, 0, 1);
        Controls.Add(kok);

        _ara.Click += async (_, _) => await AraAsync();
        _kelime.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await AraAsync();
        };
        _sonucKutusu.HandleCreated += (_, _) => TemaUygula();
    }

    private static string SeciliKod(ComboBox kutu) => ((Dil)kutu.SelectedItem!).Kod;

    public override async void Calistir() => await AraAsync();

    public override void Vazgec()
    {
        _iptal?.Cancel();
        base.Vazgec();
    }

    public override void Acildi()
    {
        _kelime.Focus();
        Ciz();
    }

    internal Task AraAsync(string kelime)
    {
        _kelime.Text = kelime;
        return AraAsync();
    }

    private async Task AraAsync()
    {
        var kelime = _kelime.Text.Trim();
        var kaynak = SeciliKod(_kelimeDili);
        var hedef = SeciliKod(_anlamDili);

        _iptal?.Cancel();
        var iptal = _iptal = new CancellationTokenSource();
        (_arananKelime, _karsilik, _girdi, _not) = (kelime, null, null, null);
        _iskelet.Goster();
        _ara.Enabled = false;

        try
        {
            if (kelime.Length == 0) throw new CeviriHatasi(HataTuru.Girdi, "Aranacak bir kelime yazın.");

            // İki istek aynı anda yürür.
            var ceviri = DilKatalogu.AyniDil(kaynak, hedef)
                ? null
                : Servisler.Ceviri.CevirAsync(kelime, kaynak, hedef, iptal: iptal.Token);
            var sozluk = kaynak == "en" ? Servisler.Sozluk.AraAsync(kelime, iptal.Token) : null;

            CeviriHatasi? hata = null;
            CeviriSonucu? karsilik = null;
            SozlukGirdisi? girdi = null;
            if (ceviri is not null)
            {
                try { karsilik = await ceviri; }
                catch (CeviriHatasi ex) { hata = ex; }
            }

            if (sozluk is not null)
            {
                try { girdi = await sozluk; }
                catch (CeviriHatasi ex) { hata = ex; }
            }

            if (_iptal != iptal) return;
            (_karsilik, _girdi) = (karsilik, girdi);
            _not = hata?.Message
                ?? (kaynak != "en" ? "Tanım ve örnekler yalnızca İngilizce kelimeler için gösterilir."
                    : girdi is null ? "Bu kelime İngilizce sözlükte bulunamadı." : null);
            Pencere.BaglantiDurumu(hata?.Tur is not (HataTuru.Baglanti or HataTuru.ZamanAsimi));
        }
        catch (CeviriHatasi ex)
        {
            if (_iptal == iptal) _not = ex.Message;
        }
        catch (OperationCanceledException)
        {
            if (_iptal == iptal) _not = "Arama iptal edildi.";
        }
        finally
        {
            if (_iptal == iptal)
            {
                // Servis tanımadığı kelimeyi aynen geri gönderir; bunu karşılık gibi gösterme.
                if (kaynak == "en" && _girdi is null
                    && string.Equals(_karsilik?.Metin, kelime, StringComparison.OrdinalIgnoreCase))
                {
                    _karsilik = null;
                }

                _iptal = null;
                _iskelet.Gizle();
                _ara.Enabled = true;
                Ciz();
            }
        }
    }

    /// <summary>Sonucu başlık, tür ve tanımlar halinde biçimlendirerek yazar.</summary>
    private void Ciz()
    {
        _sonucKutusu.Clear();
        if (_arananKelime.Length == 0 && _not is null)
        {
            Yaz("Kelimenin karşılıklarını görmek için yazıp Enter'a basın.\n", Tema.Govde, Tema.Soluk);
            return;
        }

        if (_karsilik is not null || _girdi is not null)
        {
            Yaz(_girdi?.Kelime ?? _arananKelime, Tema.Baslik, Tema.Yazi);
            Yaz($"   {_girdi?.Okunus}\n", Tema.Metin, Tema.Soluk);
        }

        if (_karsilik is not null)
        {
            Yaz($"\n{DilKatalogu.Ad(_karsilik.HedefKod)}\n", Tema.Kalin, Tema.Vurgu);
            Yaz(string.Join(", ", _karsilik.Alternatifler.Prepend(_karsilik.Metin)) + "\n", Tema.Metin, Tema.Yazi);
        }

        foreach (var anlam in _girdi?.Anlamlar ?? [])
        {
            Yaz($"\n{TurAdi(anlam.Tur)}\n", Tema.Kalin, Tema.Vurgu);
            for (var i = 0; i < anlam.Tanimlar.Count; i++)
            {
                Yaz($"{i + 1}.  {anlam.Tanimlar[i].Aciklama}\n", Tema.Govde, Tema.Yazi);
                if (anlam.Tanimlar[i].Ornek is { } ornek) Yaz($"      “{ornek}”\n", Tema.Govde, Tema.Soluk);
            }

            if (anlam.EsAnlamlilar.Count > 0)
                Yaz($"Eş anlamlılar: {string.Join(", ", anlam.EsAnlamlilar)}\n", Tema.Kucuk, Tema.Soluk);
        }

        if (_not is not null)
            Yaz($"\n{_not}\n", Tema.Govde, _karsilik is null && _girdi is null ? Tema.Tehlike : Tema.Soluk);

        _sonucKutusu.Select(0, 0);
        _sonucKutusu.ScrollToCaret();
    }

    private static string TurAdi(string tur) => tur switch
    {
        "noun" => "İsim",
        "verb" => "Fiil",
        "adjective" => "Sıfat",
        "adverb" => "Zarf",
        "pronoun" => "Zamir",
        "preposition" => "Edat",
        "conjunction" => "Bağlaç",
        "interjection" => "Ünlem",
        _ => tur,
    };

    private void Yaz(string metin, Font yaziTipi, Color renk)
    {
        _sonucKutusu.Select(_sonucKutusu.TextLength, 0);
        _sonucKutusu.SelectionFont = yaziTipi;
        _sonucKutusu.SelectionColor = renk;
        _sonucKutusu.SelectedText = metin;
    }

    public override void TemaUygula()
    {
        base.TemaUygula();
        foreach (Control c in Controls) c.BackColor = Tema.Zemin;
        _ok.ForeColor = Tema.Soluk;
        if (!_sonucKutusu.IsHandleCreated) return;
        // Kart rengi bu metottan sonra güncellendiği için bir tur beklenir.
        _sonucKutusu.BeginInvoke(() =>
        {
            _sonucKutusu.BackColor = Tema.Kart;
            Tema.PencereTemasi(_sonucKutusu);
            Ciz();
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iptal?.Cancel();
            _ipuclari.Dispose();
        }

        base.Dispose(disposing);
    }
}
