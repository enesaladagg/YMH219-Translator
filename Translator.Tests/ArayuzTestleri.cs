using Translator.Services;
using Translator.UI;
using static Translator.Tests.Denetim;

namespace Translator.Tests;

/// <summary>Gerçek pencereyi sahte sunucuyla açıp temel akışları dener.</summary>
internal static class ArayuzTestleri
{
    public static void Calistir(string klasor)
    {
        var cevrimdisi = false;
        var ayniDil = false;
        var sunucu = new SahteSunucu(async (adres, iptal) =>
        {
            await Task.Delay(500, iptal);
            if (cevrimdisi) throw new HttpRequestException("ağ yok");
            if (ayniDil && adres.Query.Contains("Autodetect"))
                return SahteSunucu.Json("""{"responseData":{"translatedText":"x"},"responseDetails":"PLEASE SELECT TWO DISTINCT LANGUAGES","responseStatus":"403"}""");
            return SahteSunucu.Json(SahteSunucu.Ceviri("Merhaba dünya", "en"));
        });
        using var istemci = new HttpClient(sunucu);
        var gecmis = new GecmisDeposu(Path.Combine(klasor, "arayuz-gecmis.json"));
        using var form = new MainForm(new Servisler(
            new CeviriServisi(istemci), new SozlukServisi(istemci), new SeslendirmeServisi(), gecmis,
            new AyarDeposu(Path.Combine(klasor, "arayuz-ayar.json"))));

        form.Shown += async (_, _) =>
        {
            await Test("Arayüz: istek sürerken donmaz, sonuç gösterilir ve geçmişe girer", async () =>
            {
                var tik = 0;
                using var zamanlayici = new System.Windows.Forms.Timer { Interval = 50 };
                zamanlayici.Tick += (_, _) => tik++;
                zamanlayici.Start();
                form.Ceviri.GirisMetni("Hello world");
                await form.Ceviri.CevirAsync(gecmiseEkle: true);
                Dogru(tik >= 3, $"arayüz bekleme sırasında çalışmadı (tik={tik})");
                Esit("Merhaba dünya", form.Ceviri.CiktiMetni);
                Esit(1, gecmis.Kayitlar.Count);
            });

            await Test("Arayüz: bağlantı yokken mesaj gösterilir, uygulama kapanmaz", async () =>
            {
                cevrimdisi = true;
                form.Ceviri.GirisMetni("Good morning");
                await form.Ceviri.CevirAsync(gecmiseEkle: true);
                Dogru(form.Ceviri.CiktiMetni.StartsWith("İnternet bağlantısı"), form.Ceviri.CiktiMetni);
                Dogru(!form.IsDisposed && form.Visible, "pencere kapandı");
                Esit(1, gecmis.Kayitlar.Count);
                cevrimdisi = false;
            });

            await Test("Arayüz: yeni istek eskisinin yerini alır", async () =>
            {
                form.Ceviri.GirisMetni("first");
                var ilk = form.Ceviri.CevirAsync(gecmiseEkle: true);
                form.Ceviri.GirisMetni("second");
                await Task.WhenAll(ilk, form.Ceviri.CevirAsync(gecmiseEkle: true));
                Dogru(gecmis.Kayitlar.All(k => k.Kaynak != "first"), "iptal edilen istek kaydedildi");
            });

            await Test("Arayüz: sayfalar, tema ve dil değiştirme hatasız çalışır", async () =>
            {
                for (var sayfa = 1; sayfa < 5; sayfa++)
                {
                    form.Goster(sayfa);
                    await Task.Delay(60);
                }

                form.TemaDegistir(false);
                form.TemaDegistir(true);
                form.Goster(0);
                form.Ceviri.DilleriDegistir();
                await Task.Delay(200);
            });

            await Test("Arayüz: hedef dilde yazılan metinde yön ters çevrilir", async () =>
            {
                ayniDil = true;
                form.Ceviri.Yukle(new Models.GecmisKaydi { KaynakKod = DilKatalogu.Otomatik, HedefKod = "tr" });
                form.Ceviri.GirisMetni("Merhaba");
                await form.Ceviri.CevirAsync(gecmiseEkle: true);
                Esit("Merhaba dünya", form.Ceviri.CiktiMetni);
                Esit("en", gecmis.Kayitlar[0].HedefKod);
                Esit("tr", gecmis.Kayitlar[0].KaynakKod);
            });

            await Test("Arayüz: metin silinince eski çeviri de silinir", () =>
            {
                form.Ceviri.GirisMetni("");
                Esit("", form.Ceviri.CiktiMetni);
                return Task.CompletedTask;
            });

            form.Close();
        };

        Application.Run(form);
    }
}
