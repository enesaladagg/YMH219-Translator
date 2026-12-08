using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Translator.Services;
using Translator.UI;

namespace Translator.Tests;

/// <summary>
/// README için ekran görüntüsü üretir: <c>--ekran docs/screenshots</c>.
/// Çeviriler gerçek servisten gelir; çevrimdışı görüntüsünde ağ hatası taklit edilir.
/// Kullanıcının kendi geçmişine dokunmaz.
/// </summary>
internal static class EkranGoruntuleri
{
    private sealed class AgKesici() : DelegatingHandler(new HttpClientHandler())
    {
        public bool Kesik { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal) =>
            Kesik ? throw new HttpRequestException("ağ yok") : base.SendAsync(istek, iptal);
    }

    public static void Calistir(string hedef, string klasor)
    {
        Directory.CreateDirectory(hedef);
        var kesici = new AgKesici();
        using var istemci = new HttpClient(kesici) { Timeout = TimeSpan.FromSeconds(20) };
        using var form = new MainForm(new Servisler(
            new CeviriServisi(istemci), new SozlukServisi(istemci), new SeslendirmeServisi(),
            new GecmisDeposu(Path.Combine(klasor, "gecmis.json")),
            new AyarDeposu(Path.Combine(klasor, "ayarlar.json"))));

        form.Shown += async (_, _) =>
        {
            async Task Cek(string ad)
            {
                await Task.Delay(900);
                Kaydet(form, Path.Combine(hedef, ad + ".png"));
            }

            async Task Cevir(string metin)
            {
                form.Ceviri.GirisMetni(metin);
                await form.Ceviri.CevirAsync(gecmiseEkle: true);
            }

            await Cevir("Where is the library?");
            await Cevir("I would like a cup of coffee, please.");
            await Cevir("Programming is the art of telling a computer what to do. The weather is lovely today.");
            await Cek("ceviri");

            form.Goster(1);
            await form.Sozluk.AraAsync("book");
            await Cek("sozluk");

            form.Goster(2);
            await Cek("gecmis");

            form.Goster(4);
            await Cek("ayarlar");

            form.TemaDegistir(false);
            form.Goster(0);
            await Cek("acik-tema");

            form.TemaDegistir(true);
            kesici.Kesik = true;
            await Cevir("See you tomorrow.");
            await Cek("cevrimdisi");

            form.Close();
        };

        form.TopMost = true;
        Application.Run(form);
    }

    private static void Kaydet(Form form, string yol)
    {
        GetWindowRect(form.Handle, out var tum);
        DwmGetWindowAttribute(form.Handle, 9, out var gorunen, Marshal.SizeOf<Kenarlar>());

        using var resim = new Bitmap(tum.Sag - tum.Sol, tum.Alt - tum.Ust);
        using (var g = Graphics.FromImage(resim))
        {
            var dc = g.GetHdc();
            PrintWindow(form.Handle, dc, 2);
            g.ReleaseHdc(dc);
        }

        // Windows'un pencere çevresindeki görünmez kenar payını kırp.
        var alan = Rectangle.FromLTRB(gorunen.Sol - tum.Sol, gorunen.Ust - tum.Ust, gorunen.Sag - tum.Sol, gorunen.Alt - tum.Ust);
        using var kirpilmis = resim.Clone(alan, resim.PixelFormat);
        kirpilmis.Save(yol, ImageFormat.Png);
        Console.WriteLine($"{yol} ({kirpilmis.Width}x{kirpilmis.Height}, DPI {form.DeviceDpi})");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Kenarlar
    {
        public int Sol, Ust, Sag, Alt;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr pencere, out Kenarlar alan);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr pencere, IntPtr dc, uint secenek);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr pencere, int oznitelik, out Kenarlar deger, int boyut);
}
