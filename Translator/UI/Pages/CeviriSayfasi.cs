using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Translator.Models;
using Translator.Services;
using Translator.UI.Controls;

namespace Translator.UI.Pages;

/// <summary>Ana çeviri ekranı.</summary>
[DesignerCategory("Code")]
internal sealed class CeviriSayfasi : Sayfa
{
    private readonly ToolTip _ipuclari = new();
    private readonly Secici _kaynakDil = new() { Anchor = AnchorStyles.Right, MinimumSize = new Size(190, 0), AccessibleName = "Kaynak dil" };
    private readonly Secici _hedefDil = new() { Anchor = AnchorStyles.Left, MinimumSize = new Size(190, 0), AccessibleName = "Hedef dil" };
    private readonly MetinKutusu _giris = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        AcceptsReturn = true,
        MaxLength = CeviriServisi.AzamiKarakter,
        PlaceholderText = "Çevrilecek metni yazın…",
        AccessibleName = "Çevrilecek metin",
    };
    private readonly MetinKutusu _cikti = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        ReadOnly = true,
        AccessibleName = "Çeviri",
    };
    private readonly Iskelet _iskelet = new();
    private readonly Label _sayac = Etiket(ContentAlignment.MiddleRight);
    private readonly Label _eslesme = Etiket(ContentAlignment.MiddleRight);
    private readonly Label _alternatif = Etiket(ContentAlignment.MiddleLeft);
    private readonly Label _durum = Etiket(ContentAlignment.MiddleLeft);
    private readonly IlerlemeCizgisi _ilerleme = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly Buton _cevir = new() { Text = "Çevir", Simge = Simgeler.Ceviri, Tur = ButonTuru.Birincil, Size = new Size(130, 40) };
    private readonly Buton _iptalButonu = new() { Text = "İptal", Size = new Size(90, 40), Visible = false };
    private readonly Anahtar _otomatik = new() { Text = "Yazarken çevir", Size = new Size(160, 40) };
    private readonly Buton _favori;
    private readonly System.Windows.Forms.Timer _gecikme = new() { Interval = 900 };
    private readonly System.Windows.Forms.Timer _kayitGecikmesi = new() { Interval = 2500 };
    private readonly Animator _belirme;

    private CancellationTokenSource? _iptal;
    private CeviriSonucu? _sonuc;
    private string _sonKaynak = "";
    private float _gorunurluk = 1;
    private bool _hataGosteriliyor;

    public CeviriSayfasi(Servisler servisler, IAnaPencere pencere) : base(servisler, pencere)
    {
        _favori = SimgeButonu(Simgeler.Yildiz, "Favorilere ekle", _ipuclari, FavoriDegistir);
        _belirme = new Animator(_cikti, () =>
        {
            var bitti = Animator.Yaklas(ref _gorunurluk, 1, 0.12f);
            CiktiRengi();
            return !bitti;
        });

        DilleriDoldur();
        Yerlestir();
        Bagla();
        SayaciGuncelle();
    }

    private static Label Etiket(ContentAlignment hizalama) => new()
    {
        Dock = DockStyle.Fill,
        TextAlign = hizalama,
        Font = Tema.Kucuk,
        AutoEllipsis = true,
        UseMnemonic = false,
    };

    private string KaynakKod => ((Dil)_kaynakDil.SelectedItem!).Kod;

    private string HedefKod => ((Dil)_hedefDil.SelectedItem!).Kod;

    private void DilleriDoldur()
    {
        _kaynakDil.Items.Add(DilKatalogu.OtomatikAlgila);
        foreach (var dil in DilKatalogu.Diller)
        {
            _kaynakDil.Items.Add(dil);
            _hedefDil.Items.Add(dil);
        }

        var ayar = Servisler.Ayar.Ayarlar;
        Sec(_kaynakDil, ayar.KaynakDil, 0);
        Sec(_hedefDil, ayar.HedefDil, 0);
        _otomatik.Checked = ayar.OtomatikCeviri;
    }

    private static void Sec(ComboBox kutu, string kod, int yedek)
    {
        var sira = kutu.Items.Cast<Dil>().ToList().FindIndex(d => DilKatalogu.AyniDil(d.Kod, kod));
        kutu.SelectedIndex = sira >= 0 ? sira : yedek;
    }

    private void Yerlestir()
    {
        var degistir = new DonenButon { Size = new Size(44, 34), Anchor = AnchorStyles.None, AccessibleName = "Dilleri değiştir" };
        degistir.Click += (_, _) => DilleriDegistir();
        _ipuclari.SetToolTip(degistir, "Dilleri değiştir (Ctrl+Shift+S)");

        var diller = Izgara(3, 1);
        diller.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        diller.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        diller.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        diller.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        diller.Controls.Add(_kaynakDil, 0, 0);
        diller.Controls.Add(degistir, 1, 0);
        diller.Controls.Add(_hedefDil, 2, 0);

        var girisAraclari = Sira(DockStyle.Fill);
        girisAraclari.Controls.AddRange(
        [
            SimgeButonu(Simgeler.Ses, "Metni dinle", _ipuclari, () => Seslendir(_giris.Text, OkumaDili())),
            SimgeButonu(Simgeler.Yapistir, "Panodan yapıştır", _ipuclari, Yapistir),
            SimgeButonu(Simgeler.Temizle, "Temizle", _ipuclari, Sifirla),
        ]);

        var ciktiAraclari = Sira(DockStyle.Fill);
        ciktiAraclari.Controls.AddRange(
        [
            SimgeButonu(Simgeler.Ses, "Çeviriyi dinle", _ipuclari, () => Seslendir(_sonuc?.Metin ?? "", _sonuc?.HedefKod ?? HedefKod)),
            SimgeButonu(Simgeler.Kopyala, "Çeviriyi kopyala (Ctrl+Shift+C)", _ipuclari, CiktiyiKopyala),
            _favori,
        ]);

        var ciktiAlani = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        ciktiAlani.Controls.Add(_cikti);
        ciktiAlani.Controls.Add(_iskelet);

        var girisKarti = KartKur(_giris, girisAraclari, _sayac, null);
        girisKarti.Margin = new Padding(0, 0, 7, 0);
        var ciktiKarti = KartKur(ciktiAlani, ciktiAraclari, _eslesme, _alternatif);
        ciktiKarti.Vurgulu = true;
        ciktiKarti.Margin = new Padding(7, 0, 0, 0);

        var kartlar = Izgara(2, 1);
        kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        kartlar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kartlar.Controls.Add(girisKarti, 0, 0);
        kartlar.Controls.Add(ciktiKarti, 1, 0);

        var eylemler = Sira(DockStyle.Fill, FlowDirection.RightToLeft);
        eylemler.Controls.AddRange([_cevir, _iptalButonu, _otomatik]);

        var alt = Izgara(2, 1);
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        alt.Controls.Add(_durum, 0, 0);
        alt.Controls.Add(eylemler, 1, 0);

        var kok = Izgara(1, 4);
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        kok.Controls.Add(diller, 0, 0);
        kok.Controls.Add(kartlar, 0, 1);
        kok.Controls.Add(_ilerleme, 0, 2);
        kok.Controls.Add(alt, 0, 3);
        Controls.Add(kok);
    }

    private static Kart KartKur(Control icerik, Control araclar, Label sagBilgi, Label? ustBilgi)
    {
        var kart = new Kart { Dock = DockStyle.Fill };
        var izgara = Izgara(2, 3);
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, ustBilgi is null ? 0 : 24));
        izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        icerik.Margin = Padding.Empty;
        izgara.Controls.Add(icerik, 0, 0);
        izgara.SetColumnSpan(icerik, 2);
        if (ustBilgi is not null)
        {
            izgara.Controls.Add(ustBilgi, 0, 1);
            izgara.SetColumnSpan(ustBilgi, 2);
        }

        izgara.Controls.Add(araclar, 0, 2);
        izgara.Controls.Add(sagBilgi, 1, 2);
        kart.Controls.Add(izgara);
        return kart;
    }

    private void Bagla()
    {
        _cevir.Click += async (_, _) => await CevirAsync(gecmiseEkle: true);
        _iptalButonu.Click += (_, _) => _iptal?.Cancel();
        _gecikme.Tick += async (_, _) => await CevirAsync(gecmiseEkle: false);

        _kayitGecikmesi.Tick += (_, _) => BekleyenKaydiEkle();

        _giris.TextChanged += (_, _) =>
        {
            SayaciGuncelle();
            _kayitGecikmesi.Stop();
            if (_giris.TextLength == 0) SonucuTemizle();
            else OtomatikPlanla();
        };
        _kaynakDil.SelectionChangeCommitted += async (_, _) => await DilSecildiAsync();
        _hedefDil.SelectionChangeCommitted += async (_, _) => await DilSecildiAsync();
        _otomatik.CheckedChanged += (_, _) =>
        {
            Servisler.Ayar.Ayarlar.OtomatikCeviri = _otomatik.Checked;
            OtomatikPlanla();
        };
        _kaynakDil.SelectedIndexChanged += (_, _) => Servisler.Ayar.Ayarlar.KaynakDil = KaynakKod;
        _hedefDil.SelectedIndexChanged += (_, _) => Servisler.Ayar.Ayarlar.HedefDil = HedefKod;
        Servisler.Gecmis.Degisti += (_, _) => FavoriSimgesi();
    }

    /// <summary>Ekranda bir çeviri veya hata varken dil değişirse yeni dille hemen yeniden çevirir.</summary>
    private Task DilSecildiAsync()
    {
        if (_sonuc is not null || _hataGosteriliyor || _iptal is not null)
            return CevirAsync(gecmiseEkle: !_otomatik.Checked);

        OtomatikPlanla();
        return Task.CompletedTask;
    }

    /// <summary>Yazma durduktan kısa süre sonra çevirir; her tuşta istek göndermez.</summary>
    private void OtomatikPlanla()
    {
        _gecikme.Stop();
        if (_otomatik.Checked && !string.IsNullOrWhiteSpace(_giris.Text)) _gecikme.Start();
    }

    public override void Calistir()
    {
        if (_cevir.Enabled) _cevir.PerformClick();
    }

    public override void Vazgec()
    {
        _iptal?.Cancel();
        base.Vazgec();
    }

    public override void Acildi()
    {
        _otomatik.Checked = Servisler.Ayar.Ayarlar.OtomatikCeviri;
        _giris.Focus();
        _giris.Select(_giris.TextLength, 0);
    }

    /// <summary>
    /// Çeviriyi asenkron yapar; beklerken arayüz çalışmaya devam eder.
    /// Yeni istek gelirse eskisi iptal edilir ve sonucu ekrana yazılmaz.
    /// </summary>
    internal async Task CevirAsync(bool gecmiseEkle)
    {
        _gecikme.Stop();
        _kayitGecikmesi.Stop();
        var metin = _giris.Text;
        if (string.IsNullOrWhiteSpace(metin))
        {
            if (gecmiseEkle) Durum("Önce çevrilecek bir metin yazın.", Tema.Tehlike);
            return;
        }

        _iptal?.Cancel();
        var iptal = _iptal = new CancellationTokenSource();
        Mesgul(true);
        var sure = Stopwatch.StartNew();
        var ilerleme = new Progress<double>(oran =>
        {
            if (_iptal == iptal) _ilerleme.Ayarla(oran);
        });

        try
        {
            var kaynak = KaynakKod;
            var hedef = HedefKod;
            var yonCevrildi = false;
            CeviriSonucu sonuc;
            try
            {
                sonuc = await Servisler.Ceviri.CevirAsync(metin, kaynak, hedef, ilerleme, iptal.Token);
            }
            catch (CeviriHatasi ex) when (ex.Tur == HataTuru.AyniDil && kaynak == DilKatalogu.Otomatik && _iptal == iptal)
            {
                // Metin zaten hedef dilde (ör. Türkçe yazıp hedefi Türkçe bırakmak): yönü ters çevir.
                var yeniHedef = hedef == "tr" ? "en" : "tr";
                sonuc = await Servisler.Ceviri.CevirAsync(metin, hedef, yeniHedef, ilerleme, iptal.Token);
                yonCevrildi = true;
            }

            if (_iptal != iptal) return;

            if (yonCevrildi) Sec(_hedefDil, sonuc.HedefKod, 0);
            SonucuGoster(metin, sonuc);
            if (gecmiseEkle) Servisler.Gecmis.Ekle(metin, sonuc);
            else _kayitGecikmesi.Start();
            Pencere.BaglantiDurumu(true);

            var bilgi = yonCevrildi
                ? $"Metin zaten {DilKatalogu.Ad(sonuc.KaynakKod)}, hedef {DilKatalogu.Ad(sonuc.HedefKod)} yapıldı · "
                : kaynak == DilKatalogu.Otomatik ? $"Algılanan dil: {DilKatalogu.Ad(sonuc.KaynakKod)} · " : "";
            Durum($"{bilgi}{sure.Elapsed.TotalSeconds:0.0} sn", Tema.Basari);
        }
        catch (OperationCanceledException)
        {
            if (_iptal == iptal) Durum("Çeviri iptal edildi.", Tema.Soluk);
        }
        catch (CeviriHatasi ex)
        {
            if (_iptal == iptal) HataGoster(ex);
        }
        finally
        {
            if (_iptal == iptal)
            {
                _iptal = null;
                Mesgul(false);
            }
        }
    }

    private void Mesgul(bool mesgul)
    {
        _iptalButonu.Visible = mesgul;
        _cevir.Enabled = !mesgul;
        _ilerleme.Ayarla(0);
        if (mesgul)
        {
            _iskelet.Goster();
            Durum("Çevriliyor…", Tema.Soluk);
        }
        else _iskelet.Gizle();
    }

    private void SonucuGoster(string kaynak, CeviriSonucu sonuc)
    {
        _sonuc = sonuc;
        _sonKaynak = kaynak;
        _hataGosteriliyor = false;
        _cikti.Text = sonuc.Metin;
        _eslesme.Text = $"Eşleşme %{sonuc.Eslesme * 100:0}";
        _alternatif.Text = sonuc.Alternatifler.Count > 0 ? "Diğer: " + string.Join(", ", sonuc.Alternatifler) : "";
        _ipuclari.SetToolTip(_alternatif, _alternatif.Text);
        FavoriSimgesi();
        Belir();
    }

    private void HataGoster(CeviriHatasi hata)
    {
        _sonuc = null;
        _hataGosteriliyor = true;
        _cikti.Text = hata.Message;
        _eslesme.Text = "";
        _alternatif.Text = "";
        FavoriSimgesi();
        Belir();
        Durum(hata.Tur == HataTuru.Girdi ? "Girdiyi kontrol edin." : "Çeviri yapılamadı.", Tema.Tehlike);
        if (hata.Tur is HataTuru.Baglanti or HataTuru.ZamanAsimi) Pencere.BaglantiDurumu(false);
    }

    private void Belir()
    {
        _gorunurluk = 0;
        CiktiRengi();
        _belirme.Baslat();
    }

    private void CiktiRengi() => _cikti.ForeColor =
        Tema.Karistir(_cikti.BackColor, _hataGosteriliyor ? Tema.Tehlike : Tema.Yazi, _gorunurluk);

    private void Durum(string mesaj, Color renk)
    {
        _durum.Text = mesaj;
        _durum.ForeColor = renk;
    }

    /// <summary>Sınıra yaklaşınca sayaç sarıya, sınırda kırmızıya döner.</summary>
    private void SayaciGuncelle()
    {
        var oran = (double)_giris.TextLength / CeviriServisi.AzamiKarakter;
        _sayac.Text = $"{_giris.TextLength} / {CeviriServisi.AzamiKarakter}";
        _sayac.ForeColor = oran >= 1 ? Tema.Tehlike : oran >= 0.9 ? Tema.Altin : Tema.Soluk;
        _ipuclari.SetToolTip(_sayac, oran >= 1 ? "Karakter sınırına ulaşıldı; fazlası yazılamaz." : "");
    }

    private string OkumaDili() =>
        KaynakKod != DilKatalogu.Otomatik ? KaynakKod
        : _sonuc?.KaynakKod ?? (HedefKod == "tr" ? "en" : "tr");

    internal void DilleriDegistir()
    {
        _kayitGecikmesi.Stop();
        var eskiHedef = HedefKod;
        var yeniHedef = KaynakKod != DilKatalogu.Otomatik ? KaynakKod
            : _sonuc?.KaynakKod ?? (eskiHedef == "tr" ? "en" : "tr");
        var onceki = _sonuc;
        var eskiGiris = _sonKaynak;

        _iptal?.Cancel();
        Sec(_kaynakDil, eskiHedef, 0);
        Sec(_hedefDil, yeniHedef, 0);

        Durum("", Tema.Soluk);

        // Çeviri yeni girdi olur; eski girdi çıktıda görünür.
        if (onceki is not null)
        {
            _giris.Text = onceki.Metin;
            SonucuGoster(onceki.Metin, new CeviriSonucu(eskiGiris, eskiHedef, yeniHedef, onceki.Eslesme, []));
        }

        OtomatikPlanla();
    }

    private void Yapistir()
    {
        try
        {
            if (!Clipboard.ContainsText()) return;
            var metin = Clipboard.GetText().ReplaceLineEndings();
            if (metin.Length > CeviriServisi.AzamiKarakter)
            {
                metin = metin[..CeviriServisi.AzamiKarakter];
                Pencere.Bildir($"Metin ilk {CeviriServisi.AzamiKarakter} karaktere kısaltıldı.", BildirimTuru.Bilgi);
            }

            _giris.Text = metin;
            _giris.Focus();
        }
        catch (ExternalException)
        {
            Pencere.Bildir("Pano şu anda kullanılamıyor. Tekrar deneyin.", BildirimTuru.Hata);
        }
    }

    private void Sifirla()
    {
        _giris.Clear();
        SonucuTemizle();
        _giris.Focus();
    }

    /// <summary>Giriş boşaldığında eski çeviri ekranda kalmaz.</summary>
    private void SonucuTemizle()
    {
        _iptal?.Cancel();
        _gecikme.Stop();
        _kayitGecikmesi.Stop();
        _cikti.Clear();
        _sonuc = null;
        _hataGosteriliyor = false;
        _eslesme.Text = _alternatif.Text = _durum.Text = "";
        FavoriSimgesi();
    }

    /// <summary>"Yazarken çevir" sonucu, kullanıcı yazmayı bitirince geçmişe eklenir.</summary>
    private void BekleyenKaydiEkle()
    {
        if (!_kayitGecikmesi.Enabled) return;
        _kayitGecikmesi.Stop();
        if (_sonuc is not null && _giris.Text == _sonKaynak) Servisler.Gecmis.Ekle(_sonKaynak, _sonuc);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) BekleyenKaydiEkle();
    }

    internal void CiktiyiKopyala() => Kopyala(_sonuc?.Metin ?? "");

    private void FavoriDegistir()
    {
        if (_sonuc is null)
        {
            Pencere.Bildir("Önce bir çeviri yapın.", BildirimTuru.Bilgi);
            return;
        }

        var kayit = Servisler.Gecmis.Bul(_sonKaynak, _sonuc.KaynakKod, _sonuc.HedefKod)
            ?? Servisler.Gecmis.Ekle(_sonKaynak, _sonuc);
        Servisler.Gecmis.FavoriDegistir(kayit);
        Pencere.Bildir(kayit.Favori ? "Favorilere eklendi." : "Favorilerden çıkarıldı.");
    }

    private void FavoriSimgesi()
    {
        var favori = _sonuc is not null
            && Servisler.Gecmis.Bul(_sonKaynak, _sonuc.KaynakKod, _sonuc.HedefKod)?.Favori == true;
        _favori.SimgeRengi = favori ? Tema.Altin : null;
        _favori.Simge = favori ? Simgeler.DoluYildiz : Simgeler.Yildiz;
    }

    /// <summary>Geçmişten seçilen kaydı çeviri ekranına taşır.</summary>
    internal void Yukle(GecmisKaydi kayit)
    {
        _iptal?.Cancel();
        Sec(_kaynakDil, kayit.KaynakKod, 0);
        Sec(_hedefDil, kayit.HedefKod, 0);
        _giris.Text = kayit.Kaynak;
        _gecikme.Stop();
        SonucuGoster(kayit.Kaynak, new CeviriSonucu(kayit.Ceviri, kayit.KaynakKod, kayit.HedefKod, 1, []));
        _eslesme.Text = "Geçmişten";
        Durum("", Tema.Soluk);
    }

    internal string CiktiMetni => _cikti.Text;

    /// <summary>Giriş kutusunu dışarıdan doldurur (ekran görüntüsü ve denemeler için).</summary>
    internal void GirisMetni(string metin) => _giris.Text = metin;

    public override void TemaUygula()
    {
        base.TemaUygula();
        _eslesme.ForeColor = _alternatif.ForeColor = _durum.ForeColor = Tema.Soluk;
        SayaciGuncelle();
        // Çıktı kutusunun rengi, kart rengi güncellendikten sonra ayarlanır.
        if (IsHandleCreated) BeginInvoke(() =>
        {
            CiktiRengi();
            FavoriSimgesi();
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iptal?.Cancel();
            _gecikme.Dispose();
            _kayitGecikmesi.Dispose();
            _ipuclari.Dispose();
        }

        base.Dispose(disposing);
    }
}
