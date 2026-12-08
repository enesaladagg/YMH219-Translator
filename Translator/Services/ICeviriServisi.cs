using Translator.Models;

namespace Translator.Services;

/// <summary>
/// Arayüzün tanıdığı tek çeviri sözleşmesi. Başka bir servise geçmek için
/// bu arayüzü uygulayan yeni bir sınıf yazmak yeterlidir.
/// </summary>
public interface ICeviriServisi
{
    Task<CeviriSonucu> CevirAsync(
        string metin,
        string kaynakKod,
        string hedefKod,
        IProgress<double>? ilerleme = null,
        CancellationToken iptal = default);
}
