using Translator.Services;
using static Translator.Tests.Denetim;

namespace Translator.Tests;

/// <summary>Gerçek servislerle deneme (<c>--canli</c>); internet ve kota gerektirir.</summary>
internal static class CanliTestler
{
    public static async Task CalistirAsync()
    {
        using var istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        var ceviri = new CeviriServisi(istemci);

        await Test("Canlı: İngilizceden Türkçeye çeviri", async () =>
        {
            var sonuc = await ceviri.CevirAsync("Good morning", "en", "tr");
            Console.WriteLine($"    {sonuc.Metin}");
        });
        await Test("Canlı: dil algılama", async () =>
        {
            var sonuc = await ceviri.CevirAsync("Bonjour tout le monde", DilKatalogu.Otomatik, "tr");
            Console.WriteLine($"    {sonuc.KaynakKod}: {sonuc.Metin}");
        });
        await Test("Canlı: 500 karakteri aşan metin", async () =>
        {
            var metin = string.Join(" ", Enumerable.Range(1, 30).Select(i => $"Today is day number {i}."));
            var sonuc = await ceviri.CevirAsync(metin, "en", "tr");
            Dogru(sonuc.Metin.Length > 300, sonuc.Metin);
        });
        await Test("Canlı: sözlük", async () =>
        {
            var girdi = await new SozlukServisi(istemci).AraAsync("book");
            Dogru(girdi?.Anlamlar.Count > 0, "anlam yok");
        });
        await Test("Seslendirme: Türkçe ve İngilizce", async () =>
        {
            using var ses = new SeslendirmeServisi();
            await ses.OkuAsync("Merhaba", "tr");
            await ses.OkuAsync("Hello", "en");
        });
    }
}
