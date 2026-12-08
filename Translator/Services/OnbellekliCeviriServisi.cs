using Translator.Models;

namespace Translator.Services;

/// <summary>
/// Başka bir çeviri servisini sarar (Decorator deseni): aynı istek tekrar gelirse
/// ağa çıkmadan cevap verir, böylece günlük kota korunur.
/// </summary>
public sealed class OnbellekliCeviriServisi(ICeviriServisi asil, int kapasite = 200) : ICeviriServisi
{
    private readonly Dictionary<(string, string, string), CeviriSonucu> _kayitlar = [];
    private readonly Queue<(string, string, string)> _sira = new();

    public async Task<CeviriSonucu> CevirAsync(
        string metin,
        string kaynakKod,
        string hedefKod,
        IProgress<double>? ilerleme = null,
        CancellationToken iptal = default)
    {
        var anahtar = (metin.Trim(), kaynakKod, hedefKod);
        if (_kayitlar.TryGetValue(anahtar, out var hazir))
        {
            ilerleme?.Report(1);
            return hazir;
        }

        var sonuc = await asil.CevirAsync(metin, kaynakKod, hedefKod, ilerleme, iptal);
        if (_kayitlar.TryAdd(anahtar, sonuc))
        {
            _sira.Enqueue(anahtar);
            if (_sira.Count > kapasite) _kayitlar.Remove(_sira.Dequeue());
        }

        return sonuc;
    }
}
