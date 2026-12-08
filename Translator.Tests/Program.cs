using Translator.Services;

namespace Translator.Tests;

/// <summary>Ek paket gerektirmeyen küçük test düzeneği.</summary>
internal static class Denetim
{
    public static int Gecen { get; private set; }
    public static int Kalan { get; private set; }

    public static async Task Test(string ad, Func<Task> govde)
    {
        try
        {
            await govde();
            Gecen++;
            Console.WriteLine($"[GEÇTİ] {ad}");
        }
        catch (Exception ex)
        {
            Kalan++;
            Console.WriteLine($"[KALDI] {ad}: {ex.Message}");
        }
    }

    public static void Dogru(bool kosul, string mesaj)
    {
        if (!kosul) throw new InvalidOperationException(mesaj);
    }

    public static void Esit<T>(T beklenen, T gelen) =>
        Dogru(Equals(beklenen, gelen), $"beklenen '{beklenen}', gelen '{gelen}'");

    public static async Task Hata(HataTuru tur, Func<Task> islem)
    {
        try
        {
            await islem();
        }
        catch (CeviriHatasi ex)
        {
            Esit(tur, ex.Tur);
            return;
        }

        Dogru(false, $"{tur} hatası bekleniyordu");
    }
}

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var klasor = Directory.CreateTempSubdirectory("ymh219-test-").FullName;
        try
        {
            var ekran = Array.IndexOf(args, "--ekran");
            if (ekran >= 0 && ekran + 1 < args.Length)
            {
                EkranGoruntuleri.Calistir(args[ekran + 1], klasor);
                return 0;
            }

            ServisTestleri.CalistirAsync(klasor).GetAwaiter().GetResult();
            ArayuzTestleri.Calistir(klasor);
            if (args.Contains("--canli"))
            {
                // Form açıldıktan sonra kalan eşitleme bağlamından bağımsız çalıştır.
                Task.Run(CanliTestler.CalistirAsync).GetAwaiter().GetResult();
            }
        }
        finally
        {
            Directory.Delete(klasor, recursive: true);
        }

        Console.WriteLine($"\n{Denetim.Gecen} geçti, {Denetim.Kalan} kaldı.");
        return Denetim.Kalan == 0 ? 0 : 1;
    }
}
