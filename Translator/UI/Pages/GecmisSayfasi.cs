using System.ComponentModel;
using Translator.Models;
using Translator.Services;
using Translator.UI.Controls;

namespace Translator.UI.Pages;

/// <summary>Geçmiş listesi; <c>yalnizFavoriler</c> ile favoriler ekranı olarak da kullanılır.</summary>
[DesignerCategory("Code")]
internal sealed class GecmisSayfasi : Sayfa
{
    private readonly bool _yalnizFavoriler;
    private readonly Label _baslik = new() { AutoSize = true, Font = Tema.Baslik, Anchor = AnchorStyles.Left };
    private readonly Label _bos = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = Tema.Govde };
    private readonly MetinKutusu _arama = new() { PlaceholderText = "Kayıtlarda ara…", AccessibleName = "Kayıtlarda ara" };
    private readonly ListBox _liste = new()
    {
        Dock = DockStyle.Fill,
        DrawMode = DrawMode.OwnerDrawFixed,
        BorderStyle = BorderStyle.None,
        IntegralHeight = false,
        AccessibleName = "Çeviri kayıtları",
    };

    public GecmisSayfasi(Servisler servisler, IAnaPencere pencere, bool yalnizFavoriler) : base(servisler, pencere)
    {
        _yalnizFavoriler = yalnizFavoriler;
        _baslik.Text = yalnizFavoriler ? "Favoriler" : "Geçmiş";
        _arama.Font = Tema.Govde;

        var aramaKarti = new Kart { Size = new Size(260, 34), Padding = new Padding(12, 7, 12, 4), Anchor = AnchorStyles.Right };
        aramaKarti.Controls.Add(_arama);

        var ust = Izgara(2, 1);
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ust.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ust.Controls.Add(_baslik, 0, 0);
        ust.Controls.Add(aramaKarti, 1, 0);

        var listeKarti = new Kart { Dock = DockStyle.Fill, Padding = new Padding(8), Margin = Padding.Empty };
        listeKarti.Controls.Add(_liste);
        listeKarti.Controls.Add(_bos);

        var eylemler = Sira(DockStyle.Fill);
        eylemler.Padding = new Padding(0, 8, 0, 0);
        eylemler.Controls.AddRange(
        [
            Eylem("Çeviride aç", Simgeler.Ac, 130, Ac),
            Eylem("Favori", Simgeler.Yildiz, 100, FavoriDegistir),
            Eylem("Kopyala", Simgeler.Kopyala, 110, () => { if (Secili is { } k) Kopyala(k.Ceviri); }),
            Eylem("Sil", Simgeler.Sil, 80, Sil),
            Eylem("CSV kaydet", Simgeler.Kaydet, 130, CsvKaydet),
        ]);
        if (!yalnizFavoriler) eylemler.Controls.Add(Eylem("Temizle", Simgeler.Temizle, 110, Temizle));

        var kok = Izgara(1, 3);
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        kok.Controls.Add(ust, 0, 0);
        kok.Controls.Add(listeKarti, 0, 1);
        kok.Controls.Add(eylemler, 0, 2);
        Controls.Add(kok);

        _arama.TextChanged += (_, _) => Yenile();
        _liste.DrawItem += SatirCiz;
        _liste.DoubleClick += (_, _) => Ac();
        _liste.Resize += (_, _) => _liste.Invalidate();
        _liste.HandleCreated += (_, _) =>
        {
            _liste.ItemHeight = Tema.Px(this, 64);
            Tema.PencereTemasi(_liste);
        };
        _liste.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete) Sil();
            else if (e.KeyCode == Keys.Enter) Ac();
        };
        Servisler.Gecmis.Degisti += (_, _) => Yenile();
        Yenile();
    }

    public event EventHandler<GecmisKaydi>? KayitAcildi;

    private GecmisKaydi? Secili => _liste.SelectedItem as GecmisKaydi;

    private static Buton Eylem(string ad, string simge, int en, Action tikla)
    {
        var buton = new Buton { Text = ad, Simge = simge, Size = new Size(en, 36), Margin = new Padding(0, 0, 8, 0) };
        buton.Click += (_, _) => tikla();
        return buton;
    }

    public override void Acildi()
    {
        Yenile();
        _liste.Focus();
    }

    private void Yenile()
    {
        var secili = Secili;
        var kayitlar = Servisler.Gecmis.Ara(_arama.Text, _yalnizFavoriler);

        _liste.BeginUpdate();
        _liste.Items.Clear();
        foreach (var kayit in kayitlar) _liste.Items.Add(kayit);
        if (secili is not null && _liste.Items.Contains(secili)) _liste.SelectedItem = secili;
        else if (_liste.Items.Count > 0) _liste.SelectedIndex = 0;
        _liste.EndUpdate();

        _liste.Visible = kayitlar.Count > 0;
        _bos.Visible = kayitlar.Count == 0;
        _bos.Text = _arama.Text.Length > 0 ? "Aramayla eşleşen kayıt yok."
            : _yalnizFavoriler ? "Çevirideki yıldıza basarak favori ekleyin."
            : "İlk çevirinizi yapın; burada listelenecek.";
    }

    private void SatirCiz(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _liste.Items.Count) return;
        var kayit = (GecmisKaydi)_liste.Items[e.Index];
        var g = e.Graphics;
        var secili = (e.State & DrawItemState.Selected) != 0;

        using (var firca = new SolidBrush(secili ? Tema.VurguYumusak : Tema.Kart))
            g.FillRectangle(firca, e.Bounds);
        using (var kalem = new Pen(Tema.Cizgi))
            g.DrawLine(kalem, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

        const TextFormatFlags Bicim = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        var sol = e.Bounds.Left + Tema.Px(this, 10);
        var en = e.Bounds.Width - Tema.Px(this, 48);
        var yarim = en / 2 - Tema.Px(this, 8);

        var bilgi = $"{DilKatalogu.Ad(kayit.KaynakKod)} → {DilKatalogu.Ad(kayit.HedefKod)}  ·  {kayit.Tarih:dd.MM.yyyy HH:mm}";
        TextRenderer.DrawText(g, bilgi, Tema.Kucuk,
            new Rectangle(sol, e.Bounds.Top + Tema.Px(this, 8), en, Tema.Px(this, 18)), Tema.Soluk, Bicim);
        var satirUstu = e.Bounds.Top + Tema.Px(this, 32);
        TextRenderer.DrawText(g, kayit.Kaynak.ReplaceLineEndings(" "), Tema.Govde,
            new Rectangle(sol, satirUstu, yarim, Tema.Px(this, 22)), Tema.Yazi, Bicim);
        TextRenderer.DrawText(g, kayit.Ceviri.ReplaceLineEndings(" "), Tema.Kalin,
            new Rectangle(sol + yarim + Tema.Px(this, 16), satirUstu, yarim, Tema.Px(this, 22)), Tema.Yazi, Bicim);

        if (kayit.Favori)
            TextRenderer.DrawText(g, Simgeler.DoluYildiz, Tema.Simge,
                new Rectangle(e.Bounds.Right - Tema.Px(this, 34), e.Bounds.Top, Tema.Px(this, 28), e.Bounds.Height), Tema.Altin,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
    }

    private void Ac()
    {
        if (Secili is { } kayit) KayitAcildi?.Invoke(this, kayit);
    }

    private void FavoriDegistir()
    {
        if (Secili is { } kayit) Servisler.Gecmis.FavoriDegistir(kayit);
    }

    private void Sil()
    {
        if (Secili is { } kayit) Servisler.Gecmis.Sil(kayit);
    }

    private void Temizle()
    {
        var onay = MessageBox.Show(this, "Favori olmayan bütün kayıtlar silinsin mi?", "Geçmişi temizle",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (onay == DialogResult.Yes) Servisler.Gecmis.Temizle();
    }

    private void CsvKaydet()
    {
        var kayitlar = _liste.Items.Cast<GecmisKaydi>().ToList();
        if (kayitlar.Count == 0)
        {
            Pencere.Bildir("Kaydedilecek kayıt yok.", BildirimTuru.Bilgi);
            return;
        }

        using var pencere = new SaveFileDialog
        {
            Filter = "CSV dosyası (*.csv)|*.csv",
            FileName = $"ceviriler-{DateTime.Now:yyyy-MM-dd}.csv",
        };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            CsvAktarici.Yaz(pencere.FileName, kayitlar);
            Pencere.Bildir($"{kayitlar.Count} kayıt dosyaya yazıldı.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Pencere.Bildir("Dosya yazılamadı. Başka bir programda açık olabilir.", BildirimTuru.Hata);
        }
    }

    public override void TemaUygula()
    {
        base.TemaUygula();
        foreach (Control c in Controls) c.BackColor = Tema.Zemin;
        _baslik.ForeColor = Tema.Yazi;
        _bos.ForeColor = Tema.Soluk;
        _liste.BackColor = Tema.Kart;
        Tema.PencereTemasi(_liste);
    }
}
