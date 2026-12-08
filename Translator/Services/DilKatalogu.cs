using Translator.Models;

namespace Translator.Services;

/// <summary>Uygulamada sunulan hazır dil listesi.</summary>
public static class DilKatalogu
{
    /// <summary>Servisin kaynak dili kendisinin bulmasını istediğimiz özel kod.</summary>
    public const string Otomatik = "Autodetect";

    public static readonly Dil OtomatikAlgila = new(Otomatik, "Dili algıla");

    public static IReadOnlyList<Dil> Diller { get; } =
    [
        new("tr", "Türkçe"),
        new("en", "İngilizce"),
        new("de", "Almanca"),
        new("fr", "Fransızca"),
        new("es", "İspanyolca"),
        new("it", "İtalyanca"),
        new("pt", "Portekizce"),
        new("ru", "Rusça"),
        new("ar", "Arapça"),
        new("az", "Azerice"),
        new("nl", "Felemenkçe"),
        new("el", "Yunanca"),
        new("pl", "Lehçe"),
        new("uk", "Ukraynaca"),
        new("ja", "Japonca"),
        new("ko", "Korece"),
        new("zh-CN", "Çince"),
    ];

    /// <summary>"en-GB" gibi bölge ekli kodları da tanır; bilinmiyorsa kodu aynen döndürür.</summary>
    public static string Ad(string kod)
    {
        if (kod == Otomatik) return OtomatikAlgila.Ad;
        var dil = Diller.FirstOrDefault(d => AyniDil(d.Kod, kod));
        return dil?.Ad ?? kod.ToUpperInvariant();
    }

    public static bool AyniDil(string a, string b) =>
        string.Equals(a.Split('-')[0], b.Split('-')[0], StringComparison.OrdinalIgnoreCase);
}
