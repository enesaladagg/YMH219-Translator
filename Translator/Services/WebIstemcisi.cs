using System.Net;
using System.Text.Json;

namespace Translator.Services;

/// <summary>
/// HttpClient ile JSON okuma ve ağ hatalarını <see cref="CeviriHatasi"/> türüne çevirme.
/// Çeviri ve sözlük servisleri bunu ortak kullanır.
/// </summary>
internal static class WebIstemcisi
{
    /// <returns>Cevap gövdesi; kaynak bulunamadıysa (404) null.</returns>
    public static async Task<JsonDocument?> JsonOkuAsync(HttpClient istemci, string adres, CancellationToken iptal)
    {
        try
        {
            using var cevap = await istemci.GetAsync(adres, iptal);
            if (cevap.StatusCode == HttpStatusCode.NotFound) return null;
            if (cevap.StatusCode == HttpStatusCode.TooManyRequests)
                throw new CeviriHatasi(HataTuru.Kota, "Servisin ücretsiz kullanım sınırı doldu. Daha sonra tekrar deneyin.");
            if (!cevap.IsSuccessStatusCode)
                throw new CeviriHatasi(HataTuru.Servis, $"Servis şu anda cevap veremiyor (HTTP {(int)cevap.StatusCode}).");

            await using var akis = await cevap.Content.ReadAsStreamAsync(iptal);
            return await JsonDocument.ParseAsync(akis, cancellationToken: iptal);
        }
        catch (HttpRequestException ex)
        {
            throw new CeviriHatasi(HataTuru.Baglanti, "İnternet bağlantısı kurulamadı. Bağlantınızı kontrol edip tekrar deneyin.", ex);
        }
        catch (IOException ex)
        {
            throw new CeviriHatasi(HataTuru.Baglanti, "Bağlantı yarıda kesildi. Tekrar deneyin.", ex);
        }
        catch (OperationCanceledException ex) when (!iptal.IsCancellationRequested)
        {
            // Kullanıcı iptal etmediyse sebep HttpClient'ın zaman aşımıdır.
            throw new CeviriHatasi(HataTuru.ZamanAsimi, "Servis zamanında cevap vermedi. Tekrar deneyin.", ex);
        }
        catch (JsonException ex)
        {
            throw new CeviriHatasi(HataTuru.Servis, "Servisten beklenmeyen bir cevap geldi.", ex);
        }
    }
}
