using Translator.Models;

namespace Translator.Services;

public sealed class AyarDeposu
{
    private readonly string _yol;

    public AyarDeposu(string yol)
    {
        _yol = yol;
        Ayarlar = JsonDosyasi.Oku<Ayarlar>(yol) ?? new Ayarlar();
    }

    public Ayarlar Ayarlar { get; }

    public void Kaydet() => JsonDosyasi.Yaz(_yol, Ayarlar);
}
