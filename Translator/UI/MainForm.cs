using System.ComponentModel;
using System.Net.NetworkInformation;
using Translator.Models;
using Translator.UI.Controls;
using Translator.UI.Pages;

namespace Translator.UI;

/// <summary>Ana pencere: gezinme, sayfalar, bildirimler ve klavye kısayolları.</summary>
[DesignerCategory("Code")]
internal sealed class MainForm : Form, IAnaPencere
{
    private readonly Servisler _servisler;
    private readonly KenarCubugu _kenar = new(
    [
        (Simgeler.Ceviri, "Çeviri"),
        (Simgeler.Sozluk, "Sözlük"),
        (Simgeler.Gecmis, "Geçmiş"),
        (Simgeler.Yildiz, "Favoriler"),
        (Simgeler.Ayarlar, "Ayarlar"),
    ]);
    private readonly CevrimdisiSeridi _serit = new();
    private readonly Bildirim _bildirim = new();
    private readonly Sayfa[] _sayfalar;

    public MainForm(Servisler servisler)
    {
        _servisler = servisler;
        Tema.Koyu = servisler.Ayar.Ayarlar.KoyuTema;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Çeviri Stüdyosu";
        Font = Tema.Govde;
        ClientSize = new Size(1000, 600);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;

        Ceviri = new CeviriSayfasi(servisler, this);
        Sozluk = new SozlukSayfasi(servisler, this);
        var gecmis = new GecmisSayfasi(servisler, this, yalnizFavoriler: false);
        var favoriler = new GecmisSayfasi(servisler, this, yalnizFavoriler: true);
        var ayarlar = new AyarlarSayfasi(servisler, this);
        _sayfalar = [Ceviri, Sozluk, gecmis, favoriler, ayarlar];

        // Yerleşim sondan başa yapılır: önce kenar çubuğu, sonra şerit, kalan alan sayfalar.
        var icerik = new Panel { Dock = DockStyle.Fill };
        foreach (var sayfa in _sayfalar)
        {
            sayfa.Visible = sayfa == Ceviri;
            icerik.Controls.Add(sayfa);
        }

        var sag = new Panel { Dock = DockStyle.Fill };
        sag.Controls.Add(icerik);
        sag.Controls.Add(_serit);
        Controls.Add(sag);
        Controls.Add(_kenar);
        Controls.Add(_bildirim);
        ResumeLayout(false);
        PerformLayout();

        _kenar.SecimDegisti += (_, sira) => SayfaDegistir(sira);
        gecmis.KayitAcildi += KayitAc;
        favoriler.KayitAcildi += KayitAc;
        ayarlar.TemaDegisti += (_, koyu) => TemaDegistir(koyu);
        _serit.TekrarDene += (_, _) => TekrarDene();
        servisler.Gecmis.KayitBasarisiz += (_, _) => Bildir("Geçmiş dosyaya yazılamadı.", BildirimTuru.Hata);

        NetworkChange.NetworkAvailabilityChanged += AgDegisti;
        BackColor = Tema.Zemin;
        Tema.Uygula(this);
    }

    internal CeviriSayfasi Ceviri { get; }

    internal SozlukSayfasi Sozluk { get; }

    internal void Goster(int sira) => _kenar.Secili = sira;

    /// <summary>Sözlükteyken sözlük aramasını, diğer sayfalarda çeviriyi yeniden dener.</summary>
    private void TekrarDene()
    {
        if (_sayfalar[_kenar.Secili] != Sozluk) Goster(0);
        _sayfalar[_kenar.Secili].Calistir();
    }

    private void SayfaDegistir(int sira)
    {
        _servisler.Seslendirme.Durdur();
        for (var i = 0; i < _sayfalar.Length; i++) _sayfalar[i].Visible = i == sira;
        _sayfalar[sira].Acildi();
    }

    private void KayitAc(object? sender, GecmisKaydi kayit)
    {
        Goster(0);
        Ceviri.Yukle(kayit);
    }

    internal void TemaDegistir(bool koyu)
    {
        Tema.Koyu = koyu;
        _servisler.Ayar.Ayarlar.KoyuTema = koyu;
        BackColor = Tema.Zemin;
        Tema.Uygula(this);
        Tema.BaslikCubugu(this);
        Refresh();
    }

    public void Bildir(string mesaj, BildirimTuru tur = BildirimTuru.Basari) => _bildirim.Goster(mesaj, tur);

    public void BaglantiDurumu(bool bagli) => _serit.Acik = !bagli;

    private void AgDegisti(object? sender, NetworkAvailabilityEventArgs e)
    {
        // Bu olay arayüz iş parçacığında gelmez.
        if (IsHandleCreated && !IsDisposed) BeginInvoke(() => BaglantiDurumu(e.IsAvailable));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var sayfa = _sayfalar[_kenar.Secili];
        switch (keyData)
        {
            case Keys.Control | Keys.Enter:
                sayfa.Calistir();
                return true;
            case Keys.Escape:
                sayfa.Vazgec();
                return true;
            case Keys.Control | Keys.Shift | Keys.S when sayfa == Ceviri:
                Ceviri.DilleriDegistir();
                return true;
            case Keys.Control | Keys.Shift | Keys.C when sayfa == Ceviri:
                Ceviri.CiktiyiKopyala();
                return true;
            case >= (Keys.Control | Keys.D1) and <= (Keys.Control | Keys.D5):
                Goster(keyData - (Keys.Control | Keys.D1));
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    /// <summary>Kayıtlı konum ekranlardan birinin içindeyse oraya açılır; ekran çıkarıldıysa ortaya.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var ayar = _servisler.Ayar.Ayarlar;
        if (ayar.Pencere is [var x, var y, var en, var boy])
        {
            var alan = new Rectangle(x, y, Math.Max(en, MinimumSize.Width), Math.Max(boy, MinimumSize.Height));
            if (Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(alan)))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = alan;
            }
        }

        if (ayar.TamEkran) WindowState = FormWindowState.Maximized;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Tema.Uygula(this);
        Tema.BaslikCubugu(this);
        Ceviri.Acildi();
        if (!NetworkInterface.GetIsNetworkAvailable()) BaglantiDurumu(false);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        NetworkChange.NetworkAvailabilityChanged -= AgDegisti;
        var sinir = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _servisler.Ayar.Ayarlar.Pencere = [sinir.X, sinir.Y, sinir.Width, sinir.Height];
        _servisler.Ayar.Ayarlar.TamEkran = WindowState == FormWindowState.Maximized;
        _servisler.Ayar.Kaydet();
        _servisler.Seslendirme.Dispose();
        base.OnFormClosed(e);
    }
}
