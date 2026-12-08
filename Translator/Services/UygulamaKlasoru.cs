namespace Translator.Services;

/// <summary>Geçmiş ve ayarların tutulduğu yer: %AppData%\YMH219-Translator</summary>
public static class UygulamaKlasoru
{
    public static string Yol(string dosya) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-Translator", dosya);
}
