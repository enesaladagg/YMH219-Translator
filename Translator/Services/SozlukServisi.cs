using System.Text.Json;
using Translator.Models;

namespace Translator.Services;

/// <summary>dictionaryapi.dev üzerinden İngilizce kelimelerin tanım, tür ve okunuş bilgisi.</summary>
public sealed class SozlukServisi(HttpClient istemci)
{
    private const string Adres = "https://api.dictionaryapi.dev/api/v2/entries/en/";

    /// <returns>Kelime sözlükte yoksa null.</returns>
    public async Task<SozlukGirdisi?> AraAsync(string kelime, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(kelime))
            throw new CeviriHatasi(HataTuru.Girdi, "Aranacak bir kelime yazın.");

        using var belge = await WebIstemcisi.JsonOkuAsync(
            istemci, Adres + Uri.EscapeDataString(kelime.Trim().ToLowerInvariant()), iptal);
        if (belge is null || belge.RootElement.ValueKind != JsonValueKind.Array) return null;

        var girdiler = belge.RootElement.EnumerateArray().ToList();
        if (girdiler.Count == 0) return null;

        var okunus = girdiler
            .SelectMany(g => Dizi(g, "phonetics").Select(p => Yazi(p, "text")).Prepend(Yazi(g, "phonetic")))
            .FirstOrDefault(o => !string.IsNullOrWhiteSpace(o));

        var anlamlar = girdiler
            .SelectMany(g => Dizi(g, "meanings"))
            .Select(a => new SozlukAnlami(
                Yazi(a, "partOfSpeech") ?? "",
                Dizi(a, "definitions")
                    .Select(t => new SozlukTanimi(Yazi(t, "definition") ?? "", Yazi(t, "example")))
                    .Where(t => t.Aciklama.Length > 0)
                    .Take(4)
                    .ToList(),
                Dizi(a, "synonyms").Select(e => e.ToString()).Take(6).ToList()))
            .Where(a => a.Tanimlar.Count > 0)
            .Take(5)
            .ToList();

        return new SozlukGirdisi(Yazi(girdiler[0], "word") ?? kelime.Trim(), okunus, anlamlar);
    }

    private static IEnumerable<JsonElement> Dizi(JsonElement oge, string ad) =>
        oge.TryGetProperty(ad, out var d) && d.ValueKind == JsonValueKind.Array ? d.EnumerateArray() : [];

    private static string? Yazi(JsonElement oge, string ad) =>
        oge.TryGetProperty(ad, out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;
}
