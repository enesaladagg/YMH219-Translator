using System.Media;
using System.Speech.Synthesis;
using WinSynth = Windows.Media.SpeechSynthesis.SpeechSynthesizer;

namespace Translator.Services;

/// <summary>
/// Metni Windows'ta kurulu seslerle okur (çevrimdışı çalışır). Önce OneCore sesleri
/// (ör. Türkçe Tolga), yoksa klasik SAPI sesleri (ör. Zira) kullanılır.
/// </summary>
public sealed class SeslendirmeServisi : IDisposable
{
    private SoundPlayer? _oynatici;
    private CancellationTokenSource? _iptal;

    public bool Konusuyor => _iptal is not null;

    public event EventHandler? DurumDegisti;

    /// <summary>Okuma sürerken tekrar çağrılırsa öncekini durdurur.</summary>
    public async Task OkuAsync(string metin, string dilKodu)
    {
        Durdur();
        if (string.IsNullOrWhiteSpace(metin)) return;

        var iptal = _iptal = new CancellationTokenSource();
        DurumDegisti?.Invoke(this, EventArgs.Empty);
        try
        {
            var ses = await SentezleAsync(metin, dilKodu.Split('-')[0]);
            if (iptal.IsCancellationRequested) return;

            _oynatici = new SoundPlayer(new MemoryStream(ses));
            _oynatici.Play();
            await Task.Delay(Sure(ses), iptal.Token);
        }
        catch (OperationCanceledException)
        {
            // Kullanıcı durdurdu.
        }
        catch (Exception ex) when (ex is not CeviriHatasi)
        {
            throw new CeviriHatasi(HataTuru.Servis, "Metin seslendirilemedi. Ses aygıtınızı kontrol edin.", ex);
        }
        finally
        {
            if (_iptal == iptal) Durdur();
        }
    }

    public void Durdur()
    {
        if (_iptal is null) return;
        _iptal.Cancel();
        _iptal = null;
        _oynatici?.Stop();
        _oynatici?.Dispose();
        _oynatici = null;
        DurumDegisti?.Invoke(this, EventArgs.Empty);
    }

    private static async Task<byte[]> SentezleAsync(string metin, string dil)
    {
        var oneCore = WinSynth.AllVoices.FirstOrDefault(v => v.Language.StartsWith(dil, StringComparison.OrdinalIgnoreCase));
        if (oneCore is not null)
        {
            using var motor = new WinSynth { Voice = oneCore };
            using var akis = await motor.SynthesizeTextToStreamAsync(metin);
            using var bellek = new MemoryStream();
            await akis.AsStreamForRead().CopyToAsync(bellek);
            return bellek.ToArray();
        }

        return await Task.Run(() =>
        {
            using var motor = new SpeechSynthesizer();
            var sapi = motor.GetInstalledVoices()
                .FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == dil)
                ?? throw new CeviriHatasi(HataTuru.Girdi,
                    $"{DilKatalogu.Ad(dil)} için kurulu ses yok. Windows Ayarlar > Saat ve dil > Konuşma bölümünden ekleyebilirsiniz.");

            motor.SelectVoice(sapi.VoiceInfo.Name);
            using var bellek = new MemoryStream();
            motor.SetOutputToWaveStream(bellek);
            motor.Speak(metin);
            motor.SetOutputToNull();
            return bellek.ToArray();
        });
    }

    /// <summary>WAV başlığındaki saniyedeki bayt sayısından çalma süresi.</summary>
    private static TimeSpan Sure(byte[] wav)
    {
        var baytHizi = wav.Length > 44 ? BitConverter.ToInt32(wav, 28) : 0;
        return baytHizi > 0 ? TimeSpan.FromSeconds((wav.Length - 44d) / baytHizi + 0.2) : TimeSpan.Zero;
    }

    public void Dispose()
    {
        DurumDegisti = null;
        Durdur();
    }
}
