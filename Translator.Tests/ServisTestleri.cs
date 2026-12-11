using System.Net;
using Translator.Models;
using Translator.Services;
using static Translator.Tests.Denetim;

namespace Translator.Tests;

internal static class ServisTestleri
{
    private static CeviriServisi Servis(SahteSunucu sunucu) => new(new HttpClient(sunucu));

    public static async Task CalistirAsync(string klasor)
    {
        await Test("Metin bölücü: kısa metin tek parça", () =>
        {
            Esit(1, MetinBolucu.Bol("Merhaba").Count);
            return Task.CompletedTask;
        });

        await Test("Metin bölücü: sınır aşılmaz, metin ve satırlar korunur", () =>
        {
            var metin = "Birinci cümle burada. İkinci cümle de burada!\n\nYeni paragraf " + new string('a', 40);
            var parcalar = MetinBolucu.Bol(metin, 25);
            Dogru(parcalar.All(p => p.Metin.Length <= 25), "parça sınırı aştı");
            Esit(metin, string.Concat(parcalar.Select(p => p.Metin + p.Ayrac)));
            return Task.CompletedTask;
        });

        await Test("Metin bölücü: önce satır sonundan, sonra cümle sonundan bölünür", () =>
        {
            var parcalar = MetinBolucu.Bol("Kısa satır.\nİkinci satır burada. Üçüncü cümle.", 30);
            Esit("Kısa satır.", parcalar[0].Metin);
            Esit("\n", parcalar[0].Ayrac);
            Esit("İkinci satır burada.", parcalar[1].Metin);
            return Task.CompletedTask;
        });

        await Test("Metin bölücü: Windows satır sonu ve emoji bozulmaz", () =>
        {
            var parcalar = MetinBolucu.Bol("a\r\nb", 500);
            Esit("a\nb", parcalar[0].Metin);

            var emoji = new string('x', 9) + "😀" + new string('y', 9);
            parcalar = MetinBolucu.Bol(emoji, 10);
            Dogru(parcalar.All(p => !p.Metin.EndsWith('\uD83D')), "emoji ortadan bölündü");
            Esit(emoji, string.Concat(parcalar.Select(p => p.Metin + p.Ayrac)));
            return Task.CompletedTask;
        });

        await Test("Dil kataloğu: bölge kodları ve bilinmeyen kodlar", () =>
        {
            Esit("İngilizce", DilKatalogu.Ad("en-GB"));
            Esit("Türkçe", DilKatalogu.Ad("TR"));
            Esit("XX", DilKatalogu.Ad("xx"));
            Dogru(DilKatalogu.AyniDil("zh-CN", "zh"), "zh-CN ile zh aynı dil sayılmadı");
            return Task.CompletedTask;
        });

        await Test("Çeviri: JSON çözülür, algılanan dil ve HTML karakterleri okunur", async () =>
        {
            var sonuc = await Servis(SahteSunucu.Sabit(SahteSunucu.Ceviri("Ali&#39;nin evi", "en")))
                .CevirAsync("Ali's house", DilKatalogu.Otomatik, "tr");
            Esit("Ali'nin evi", sonuc.Metin);
            Esit("en", sonuc.KaynakKod);
        });

        await Test("Çeviri: uzun metin birden çok istekle çevrilir", async () =>
        {
            var sunucu = SahteSunucu.Sabit(SahteSunucu.Ceviri("tamam"));
            await Servis(sunucu).CevirAsync(string.Join(" ", Enumerable.Repeat("This is a sentence.", 60)), "en", "tr");
            Esit(3, sunucu.IstekSayisi);
        });

        await Test("Çeviri: kısa satırlar tek istekte gider, satır korunmazsa tek tek çevrilir", async () =>
        {
            var koruyan = SahteSunucu.Sabit(SahteSunucu.Ceviri("bir\niki\nüç"));
            var sonuc = await Servis(koruyan).CevirAsync("one\ntwo\nthree", "en", "tr");
            Esit(1, koruyan.IstekSayisi);
            Esit(3, sonuc.Metin.Split(Environment.NewLine).Length);

            var bozan = SahteSunucu.Sabit(SahteSunucu.Ceviri("tek satır"));
            sonuc = await Servis(bozan).CevirAsync("one\ntwo\nthree", "en", "tr");
            Esit(4, bozan.IstekSayisi);
            Esit(3, sonuc.Metin.Split(Environment.NewLine).Length);
        });

        await Test("Çeviri: servisin eklediği fazladan tırnaklar silinir", async () =>
        {
            var servis = Servis(SahteSunucu.Sabit(SahteSunucu.Ceviri("“Merhaba”")));
            Esit("Merhaba", (await servis.CevirAsync("Hello", "en", "tr")).Metin);
            Esit("“Merhaba”", (await servis.CevirAsync("“Hello”", "en", "tr")).Metin);
        });

        await Test("Girdi hataları istek göndermeden yakalanır", async () =>
        {
            var sunucu = SahteSunucu.Sabit(SahteSunucu.Ceviri("x"));
            await Hata(HataTuru.Girdi, () => Servis(sunucu).CevirAsync("   ", "en", "tr"));
            await Hata(HataTuru.Girdi, () => Servis(sunucu).CevirAsync("a", "tr", "tr"));
            await Hata(HataTuru.Girdi, () => Servis(sunucu).CevirAsync(new string('a', 5001), "en", "tr"));
            Esit(0, sunucu.IstekSayisi);
        });

        await Test("Ağ ve servis hataları doğru türe çevrilir", async () =>
        {
            Task Cevir(SahteSunucu s) => Servis(s).CevirAsync("hello", "en", "tr");
            await Hata(HataTuru.Baglanti, () => Cevir(SahteSunucu.Hata(new HttpRequestException("ağ yok"))));
            await Hata(HataTuru.ZamanAsimi, () => Cevir(SahteSunucu.Hata(new TaskCanceledException())));
            await Hata(HataTuru.Servis, () => Cevir(SahteSunucu.Sabit("", HttpStatusCode.InternalServerError)));
            await Hata(HataTuru.Servis, () => Cevir(SahteSunucu.Sabit("<html>bozuk</html>")));
            await Hata(HataTuru.Kota, () => Cevir(SahteSunucu.Sabit("", HttpStatusCode.TooManyRequests)));
            await Hata(HataTuru.Kota, () => Cevir(SahteSunucu.Sabit(
                """{"responseData":{"translatedText":"x"},"quotaFinished":true,"responseStatus":200}""")));
            await Hata(HataTuru.AyniDil, () => Cevir(SahteSunucu.Sabit(
                """{"responseData":{"translatedText":"x"},"responseDetails":"PLEASE SELECT TWO DISTINCT LANGUAGES","responseStatus":"403"}""")));
        });

        await Test("Kullanıcı iptali hata sayılmaz", async () =>
        {
            using var iptal = new CancellationTokenSource();
            iptal.Cancel();
            try
            {
                await Servis(SahteSunucu.Sabit(SahteSunucu.Ceviri("x"))).CevirAsync("hello", "en", "tr", iptal: iptal.Token);
                Dogru(false, "iptal edilmedi");
            }
            catch (OperationCanceledException) { }
        });

        await Test("Önbellek aynı isteği ikinci kez göndermez", async () =>
        {
            var sunucu = SahteSunucu.Sabit(SahteSunucu.Ceviri("merhaba"));
            var servis = new OnbellekliCeviriServisi(Servis(sunucu));
            await servis.CevirAsync("hello", "en", "tr");
            await servis.CevirAsync(" hello ", "en", "tr");
            Esit(1, sunucu.IstekSayisi);
        });

        await Test("Geçmiş: tekrar eklenmez, favori korunur, dosyadan geri okunur", () =>
        {
            var yol = Path.Combine(klasor, "gecmis.json");
            var depo = new GecmisDeposu(yol, kapasite: 3);
            var favori = depo.Ekle("bir", Sonuc("one"));
            depo.FavoriDegistir(favori);
            depo.Ekle("iki", Sonuc("two"));
            depo.Ekle("iki", Sonuc("two"));
            Esit(2, depo.Kayitlar.Count);
            depo.Ekle("üç", Sonuc("three"));
            depo.Ekle("dört", Sonuc("four"));
            Esit(3, depo.Kayitlar.Count);
            Dogru(depo.Kayitlar.Any(k => k.Kaynak == "bir"), "favori silindi");
            depo.Temizle();
            var okunan = new GecmisDeposu(yol);
            Esit(1, okunan.Kayitlar.Count);
            Dogru(okunan.Kayitlar[0].Favori, "favori bilgisi kayboldu");
            Esit(1, okunan.Ara("ONE", yalnizFavoriler: true).Count);
            return Task.CompletedTask;
        });

        await Test("Geçmiş: bozuk dosya uygulamayı düşürmez", () =>
        {
            var yol = Path.Combine(klasor, "bozuk.json");
            File.WriteAllText(yol, "{ yarım");
            Esit(0, new GecmisDeposu(yol).Kayitlar.Count);
            Dogru(File.Exists(yol + ".bozuk"), "bozuk dosya saklanmadı");
            return Task.CompletedTask;
        });

        await Test("CSV: tırnak ve formül karakterleri güvenli yazılır", () =>
        {
            var yol = Path.Combine(klasor, "cikti.csv");
            CsvAktarici.Yaz(yol, [new GecmisKaydi { Kaynak = "=1+1", Ceviri = "a \"b\"; c", KaynakKod = "en", HedefKod = "tr" }]);
            var metin = File.ReadAllText(yol);
            Dogru(metin.Contains("\"'=1+1\""), "formül korunmadı");
            Dogru(metin.Contains("\"a \"\"b\"\"; c\""), "tırnak kaçışı yok");
            return Task.CompletedTask;
        });

        await Test("Sözlük: tanımlar çözülür, bulunamayan kelime null döner", async () =>
        {
            const string Govde = """[{"word":"book","phonetics":[{"text":"/bʊk/"}],"meanings":[{"partOfSpeech":"noun","definitions":[{"definition":"Pages."}],"synonyms":["volume"]}]}]""";
            var girdi = await new SozlukServisi(new HttpClient(SahteSunucu.Sabit(Govde))).AraAsync("book");
            Esit("/bʊk/", girdi!.Okunus);
            Esit("Pages.", girdi.Anlamlar[0].Tanimlar[0].Aciklama);
            var yok = await new SozlukServisi(new HttpClient(SahteSunucu.Sabit("{}", HttpStatusCode.NotFound))).AraAsync("zzzz");
            Dogru(yok is null, "null bekleniyordu");
        });
    }

    private static CeviriSonucu Sonuc(string metin) => new(metin, "tr", "en", 1, []);
}
