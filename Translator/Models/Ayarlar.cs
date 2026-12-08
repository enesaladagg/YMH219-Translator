namespace Translator.Models;

/// <summary>Uygulama kapanınca hatırlanan tercihler.</summary>
public sealed class Ayarlar
{
    public bool KoyuTema { get; set; } = true;
    public bool OtomatikCeviri { get; set; }
    public string KaynakDil { get; set; } = "Autodetect";
    public string HedefDil { get; set; } = "tr";
}
