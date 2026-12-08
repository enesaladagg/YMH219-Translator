namespace Translator.Services;

/// <summary>Çevrilecek bir parça ve ondan sonra eklenecek ayraç (boşluk veya satır sonu).</summary>
public sealed record MetinParcasi(string Metin, string Ayrac);

/// <summary>
/// MyMemory tek istekte en fazla 500 karakter kabul eder. Uzun metin mümkün olduğunca büyük
/// parçalara bölünür (önce satır sonundan, sonra cümle sonundan); ayraçlar saklandığı için
/// paragraf düzeni korunur.
/// </summary>
public static class MetinBolucu
{
    public static IReadOnlyList<MetinParcasi> Bol(string metin, int sinir = 500)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sinir, 1);
        var parcalar = new List<MetinParcasi>();
        var kalan = metin.ReplaceLineEndings("\n").Trim();

        while (kalan.Length > sinir)
        {
            var kesim = KesimNoktasi(kalan, sinir);
            var bas = kalan[..kesim].TrimEnd();
            var devam = kalan[kesim..].TrimStart();
            var ayrac = kalan[bas.Length..(kalan.Length - devam.Length)];
            parcalar.Add(new MetinParcasi(bas, ayrac));
            kalan = devam;
        }

        parcalar.Add(new MetinParcasi(kalan, ""));
        return parcalar;
    }

    /// <summary>Satır sonu, yoksa cümle sonu, yoksa boşluk, o da yoksa sınırın kendisi.</summary>
    private static int KesimNoktasi(string metin, int sinir)
    {
        var satir = metin.LastIndexOf('\n', sinir);
        if (satir > 0) return satir;

        for (var i = sinir - 1; i > 0; i--)
            if (metin[i] is '.' or '!' or '?' or '…' or '。' && (char.IsWhiteSpace(metin[i + 1]) || metin[i] == '。'))
                return i + 1;

        var bosluk = metin.LastIndexOf(' ', sinir);
        if (bosluk > 0) return bosluk;

        // Emoji gibi iki char'lık karakterleri ortadan bölme.
        return sinir > 1 && char.IsHighSurrogate(metin[sinir - 1]) ? sinir - 1 : sinir;
    }
}
