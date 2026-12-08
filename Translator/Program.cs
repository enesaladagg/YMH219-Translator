using Translator.Services;
using Translator.UI;

namespace Translator;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Beklenmeyen bir hata olsa bile uygulama kapanmasın.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MessageBox.Show(
            "Beklenmeyen bir hata oluştu:\n" + e.Exception.Message, "Çeviri Stüdyosu",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);

        // HttpClient uygulama boyunca tek tane kullanılır.
        using var istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        istemci.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0");

        var servisler = new Servisler(
            new OnbellekliCeviriServisi(new CeviriServisi(istemci)),
            new SozlukServisi(istemci),
            new SeslendirmeServisi(),
            new GecmisDeposu(UygulamaKlasoru.Yol("gecmis.json")),
            new AyarDeposu(UygulamaKlasoru.Yol("ayarlar.json")));

        Application.Run(new MainForm(servisler));
    }
}
