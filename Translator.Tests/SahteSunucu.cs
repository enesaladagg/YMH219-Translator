using System.Net;
using System.Text;
using System.Text.Json;

namespace Translator.Tests;

/// <summary>İnternete çıkmadan HttpClient'a istenen cevabı veren sahte sunucu.</summary>
internal sealed class SahteSunucu(Func<Uri, CancellationToken, Task<HttpResponseMessage>> cevapla) : HttpMessageHandler
{
    public int IstekSayisi { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
    {
        IstekSayisi++;
        return cevapla(istek.RequestUri!, iptal);
    }

    public static HttpResponseMessage Json(string govde, HttpStatusCode kod = HttpStatusCode.OK) =>
        new(kod) { Content = new StringContent(govde, Encoding.UTF8, "application/json") };

    public static string Ceviri(string metin, string? algilanan = null) => JsonSerializer.Serialize(new
    {
        responseData = new { translatedText = metin, match = 0.9, detectedLanguage = algilanan },
        responseStatus = 200,
    });

    public static SahteSunucu Sabit(string govde, HttpStatusCode kod = HttpStatusCode.OK) =>
        new((_, _) => Task.FromResult(Json(govde, kod)));

    public static SahteSunucu Hata(Exception hata) => new((_, _) => Task.FromException<HttpResponseMessage>(hata));
}
