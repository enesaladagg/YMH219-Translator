using System.Net;
using System.Text;
using System.Text.Json;
using Translator.Models;

namespace Translator.Services;

/// <summary>
/// MyMemory web servisi (anahtarsız) ile çeviri. HTTP isteği, JSON çözümleme,
/// uzun metni parçalama ve hata ayrımı bu sınıfta kapsüllenir.
/// </summary>
public sealed class CeviriServisi(HttpClient istemci) : ICeviriServisi
{
    public const int AzamiKarakter = 5000;
    private const string Adres = "https://api.mymemory.translated.net/get";

    public async Task<CeviriSonucu> CevirAsync(
        string metin,
        string kaynakKod,
        string hedefKod,
        IProgress<double>? ilerleme = null,
        CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new CeviriHatasi(HataTuru.Girdi, "Çevrilecek bir metin yazın.");
        if (metin.Length > AzamiKarakter)
            throw new CeviriHatasi(HataTuru.Girdi, $"Metin en fazla {AzamiKarakter} karakter olabilir.");
        if (kaynakKod != DilKatalogu.Otomatik && DilKatalogu.AyniDil(kaynakKod, hedefKod))
            throw new CeviriHatasi(HataTuru.Girdi, "Kaynak ve hedef dil aynı olamaz.");

        var parcalar = MetinBolucu.Bol(metin.Trim());
        var cikti = new StringBuilder();
        var kaynak = kaynakKod;
        double eslesmeToplami = 0;
        var cevrilen = 0;
        IReadOnlyList<string> alternatifler = [];

        for (var i = 0; i < parcalar.Count; i++)
        {
            var parca = parcalar[i];
            if (parca.Metin.Length > 0)
            {
                var sonuc = await SatirlariKoruyarakCevirAsync(parca.Metin, kaynak, hedefKod, iptal);
                cikti.Append(sonuc.Metin);
                eslesmeToplami += sonuc.Eslesme;
                cevrilen++;
                // Algılanan dili sonraki parçalarda da kullan.
                kaynak = sonuc.KaynakKod;
                if (parcalar.Count == 1) alternatifler = sonuc.Alternatifler;
            }

            cikti.Append(parca.Ayrac == "\n" ? Environment.NewLine : parca.Ayrac);
            ilerleme?.Report((i + 1d) / parcalar.Count);
        }

        return new CeviriSonucu(cikti.ToString().ReplaceLineEndings(), kaynak, hedefKod, eslesmeToplami / Math.Max(1, cevrilen), alternatifler);
    }

    /// <summary>
    /// Servis çok satırlı parçada satırları genelde korur. Korumazsa satırlar tek tek
    /// çevrilir; böylece kullanıcının paragraf düzeni bozulmaz.
    /// </summary>
    private async Task<CeviriSonucu> SatirlariKoruyarakCevirAsync(string metin, string kaynak, string hedef, CancellationToken iptal)
    {
        var toplu = await ParcaCevirAsync(metin, kaynak, hedef, iptal);
        var satirlar = metin.Split('\n');
        if (satirlar.Length == toplu.Metin.Split('\n').Length) return toplu;

        var cevrilen = new List<string>(satirlar.Length);
        foreach (var satir in satirlar)
        {
            cevrilen.Add(string.IsNullOrWhiteSpace(satir)
                ? ""
                : (await ParcaCevirAsync(satir.Trim(), toplu.KaynakKod, hedef, iptal)).Metin);
        }

        return toplu with { Metin = string.Join('\n', cevrilen) };
    }

    private async Task<CeviriSonucu> ParcaCevirAsync(string metin, string kaynak, string hedef, CancellationToken iptal)
    {
        var adres = $"{Adres}?q={Uri.EscapeDataString(metin)}&langpair={Uri.EscapeDataString($"{kaynak}|{hedef}")}";
        using var belge = await WebIstemcisi.JsonOkuAsync(istemci, adres, iptal)
            ?? throw new CeviriHatasi(HataTuru.Servis, "Çeviri servisi bulunamadı.");
        return Cozumle(belge.RootElement, metin, kaynak, hedef);
    }

    private static CeviriSonucu Cozumle(JsonElement kok, string metin, string kaynak, string hedef)
    {
        if (kok.ValueKind != JsonValueKind.Object || !kok.TryGetProperty("responseData", out var veri))
            throw new CeviriHatasi(HataTuru.Servis, "Servisten beklenmeyen bir cevap geldi.");

        if (kok.TryGetProperty("quotaFinished", out var kota) && kota.ValueKind == JsonValueKind.True)
            throw new CeviriHatasi(HataTuru.Kota, "Günlük ücretsiz çeviri kotası doldu. Yarın tekrar deneyin.");

        // Servis durum kodunu bazen sayı (200), bazen metin ("403") olarak gönderiyor.
        var durum = kok.TryGetProperty("responseStatus", out var d)
            ? d.ValueKind == JsonValueKind.Number ? d.GetInt32() : int.TryParse(d.GetString(), out var n) ? n : 0
            : 0;

        var ceviri = veri.ValueKind == JsonValueKind.Object && veri.TryGetProperty("translatedText", out var t)
            ? t.GetString()
            : null;

        if (durum != 200)
        {
            var ayrinti = kok.TryGetProperty("responseDetails", out var a) ? a.ToString() : "";
            if (ayrinti.Contains("DISTINCT LANGUAGES", StringComparison.OrdinalIgnoreCase))
                throw new CeviriHatasi(HataTuru.AyniDil, "Metin zaten hedef dilde görünüyor. Başka bir hedef dil seçin.");
            if (durum == 429)
                throw new CeviriHatasi(HataTuru.Kota, "Günlük ücretsiz çeviri kotası doldu. Yarın tekrar deneyin.");
            throw new CeviriHatasi(HataTuru.Servis, $"Çeviri yapılamadı: {(ayrinti.Length > 0 ? ayrinti : "servis hatası")}");
        }

        if (string.IsNullOrWhiteSpace(ceviri))
            throw new CeviriHatasi(HataTuru.Servis, "Servis bu metin için bir çeviri döndürmedi.");

        var algilanan = kaynak == DilKatalogu.Otomatik
            && veri.TryGetProperty("detectedLanguage", out var al) && al.ValueKind == JsonValueKind.String
            ? al.GetString()!
            : kaynak;
        var eslesme = veri.TryGetProperty("match", out var m) && m.ValueKind == JsonValueKind.Number ? m.GetDouble() : 0;
        ceviri = FazlaTirnagiSil(WebUtility.HtmlDecode(ceviri), metin);

        return new CeviriSonucu(ceviri, algilanan, hedef, Math.Clamp(eslesme, 0, 1), Alternatifler(kok, metin, ceviri));
    }

    /// <summary>Çeviri belleği bazen metinde olmayan tırnaklarla cevap verir.</summary>
    private static string FazlaTirnagiSil(string ceviri, string metin)
    {
        var sade = ceviri.Trim();
        var sarili = sade.Length > 1 && sade[0] is '"' or '“' && sade[^1] is '"' or '”'
            && sade.AsSpan(1, sade.Length - 2).IndexOfAny("\"“”") < 0;
        return sarili && metin.IndexOfAny(['"', '“', '”']) < 0 ? sade[1..^1] : ceviri;
    }

    /// <summary>Servisin çeviri belleğinde aynı ifadeye verilmiş diğer karşılıklar.</summary>
    private static IReadOnlyList<string> Alternatifler(JsonElement kok, string metin, string ceviri)
    {
        if (!kok.TryGetProperty("matches", out var liste) || liste.ValueKind != JsonValueKind.Array) return [];

        var aranan = Sadelestir(metin);
        return liste.EnumerateArray()
            .Where(e => e.TryGetProperty("segment", out var s) && Sadelestir(s.ToString()) == aranan)
            .Select(e => e.TryGetProperty("translation", out var c) ? WebUtility.HtmlDecode(c.ToString()).Trim() : "")
            .Where(c => c.Length > 0 && !string.Equals(c, ceviri, StringComparison.CurrentCultureIgnoreCase))
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Take(5)
            .ToList();
    }

    private static string Sadelestir(string metin) => metin.Trim().TrimEnd('.', '!', '?').ToLowerInvariant();
}
