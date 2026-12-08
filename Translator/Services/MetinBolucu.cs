namespace Translator.Services;

/// <summary>Çevrilecek bir parça ve ondan sonra eklenecek ayraç (boşluk veya satır sonu).</summary>
public sealed record MetinParcasi(string Metin, string Ayrac);

/// <summary>
/// MyMemory tek istekte en fazla 500 karakter kabul eder. Uzun metin satır ve cümle
/// sınırlarından bölünür; ayraçlar saklandığı için paragraf düzeni korunur.
/// </summary>
public static class MetinBolucu
{
    public static IReadOnlyList<MetinParcasi> Bol(string metin, int sinir = 500)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sinir, 1);
        var parcalar = new List<MetinParcasi>();
        var satirlar = metin.Replace("\r\n", "\n").Split('\n');

        for (var i = 0; i < satirlar.Length; i++)
        {
            var kalan = satirlar[i].Trim();
            while (kalan.Length > sinir)
            {
                var kesim = KesimNoktasi(kalan, sinir);
                var bas = kalan[..kesim].TrimEnd();
                var devam = kalan[kesim..].TrimStart();
                var bosluklu = bas.Length + devam.Length < kalan.Length;
                parcalar.Add(new MetinParcasi(bas, bosluklu ? " " : ""));
                kalan = devam;
            }

            parcalar.Add(new MetinParcasi(kalan, i < satirlar.Length - 1 ? "\n" : ""));
        }

        return parcalar;
    }

    /// <summary>Önce cümle sonu, yoksa boşluk, o da yoksa sınırın kendisi.</summary>
    private static int KesimNoktasi(string metin, int sinir)
    {
        for (var i = sinir - 1; i > 0; i--)
            if (metin[i] is '.' or '!' or '?' or '…' or '。' && (i + 1 == metin.Length || char.IsWhiteSpace(metin[i + 1]) || metin[i] == '。'))
                return i + 1;

        var bosluk = metin.LastIndexOf(' ', sinir);
        if (bosluk > 0) return bosluk;

        // Emoji gibi iki char'lık karakterleri ortadan bölme.
        return sinir > 1 && char.IsHighSurrogate(metin[sinir - 1]) ? sinir - 1 : sinir;
    }
}
