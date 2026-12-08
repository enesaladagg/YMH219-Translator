using Translator.Models;

namespace Translator.Services;

/// <summary>Çeviri geçmişini ve favorileri tutar, her değişiklikte JSON dosyasına kaydeder.</summary>
public sealed class GecmisDeposu
{
    private readonly string _yol;
    private readonly int _kapasite;
    private readonly List<GecmisKaydi> _kayitlar;

    public GecmisDeposu(string yol, int kapasite = 500)
    {
        _yol = yol;
        _kapasite = kapasite;
        _kayitlar = JsonDosyasi.Oku<List<GecmisKaydi>>(yol) ?? [];
    }

    /// <summary>En yeni kayıt en başta.</summary>
    public IReadOnlyList<GecmisKaydi> Kayitlar => _kayitlar;

    public event EventHandler? Degisti;

    /// <summary>Dosyaya yazılamadığında tetiklenir; kayıtlar bellekte durmaya devam eder.</summary>
    public event EventHandler? KayitBasarisiz;

    /// <summary>Aynı çeviri zaten varsa kopyalamaz, en başa taşır.</summary>
    public GecmisKaydi Ekle(string kaynak, CeviriSonucu sonuc)
    {
        kaynak = kaynak.Trim();
        var kayit = Bul(kaynak, sonuc.KaynakKod, sonuc.HedefKod);
        if (kayit is not null)
        {
            _kayitlar.Remove(kayit);
            kayit.Tarih = DateTime.Now;
            kayit.Ceviri = sonuc.Metin;
        }
        else
        {
            kayit = new GecmisKaydi
            {
                Kaynak = kaynak,
                Ceviri = sonuc.Metin,
                KaynakKod = sonuc.KaynakKod,
                HedefKod = sonuc.HedefKod,
            };
        }

        _kayitlar.Insert(0, kayit);

        // Yer açarken favorilere dokunma.
        for (var i = _kayitlar.Count - 1; i > 0 && _kayitlar.Count > _kapasite; i--)
            if (!_kayitlar[i].Favori) _kayitlar.RemoveAt(i);

        Kaydet();
        return kayit;
    }

    public GecmisKaydi? Bul(string kaynak, string kaynakKod, string hedefKod) => _kayitlar.FirstOrDefault(k =>
        k.Kaynak == kaynak.Trim() && k.KaynakKod == kaynakKod && k.HedefKod == hedefKod);

    public IReadOnlyList<GecmisKaydi> Ara(string aranan, bool yalnizFavoriler)
    {
        aranan = aranan.Trim();
        return _kayitlar
            .Where(k => !yalnizFavoriler || k.Favori)
            .Where(k => aranan.Length == 0
                || k.Kaynak.Contains(aranan, StringComparison.CurrentCultureIgnoreCase)
                || k.Ceviri.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }

    public void FavoriDegistir(GecmisKaydi kayit)
    {
        kayit.Favori = !kayit.Favori;
        Kaydet();
    }

    public void Sil(GecmisKaydi kayit)
    {
        if (_kayitlar.Remove(kayit)) Kaydet();
    }

    /// <summary>Favori olmayan kayıtları siler.</summary>
    public void Temizle()
    {
        if (_kayitlar.RemoveAll(k => !k.Favori) > 0) Kaydet();
    }

    private void Kaydet()
    {
        if (!JsonDosyasi.Yaz(_yol, _kayitlar)) KayitBasarisiz?.Invoke(this, EventArgs.Empty);
        Degisti?.Invoke(this, EventArgs.Empty);
    }
}
