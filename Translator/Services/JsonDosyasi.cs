using System.Text.Encodings.Web;
using System.Text.Json;

namespace Translator.Services;

/// <summary>JSON dosyası okuma ve güvenli yazma.</summary>
internal static class JsonDosyasi
{
    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Dosya yoksa null döner. Bozuk dosya ".bozuk" adıyla saklanır, uygulama açılmaya devam eder.</summary>
    public static T? Oku<T>(string yol) where T : class
    {
        try
        {
            return File.Exists(yol) ? JsonSerializer.Deserialize<T>(File.ReadAllText(yol), Secenekler) : null;
        }
        catch (JsonException)
        {
            try { File.Move(yol, yol + ".bozuk", overwrite: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Önce geçici dosyaya yazar; yarım kalan yazma asıl dosyayı bozmaz.</summary>
    public static bool Yaz<T>(string yol, T veri)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(yol))!);
            var gecici = yol + ".tmp";
            File.WriteAllText(gecici, JsonSerializer.Serialize(veri, Secenekler));
            File.Move(gecici, yol, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
