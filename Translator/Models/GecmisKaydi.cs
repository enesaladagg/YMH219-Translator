namespace Translator.Models;

/// <summary>Geçmişte saklanan tek bir çeviri.</summary>
public sealed class GecmisKaydi
{
    public Guid Kimlik { get; init; } = Guid.NewGuid();
    public DateTime Tarih { get; set; } = DateTime.Now;
    public string KaynakKod { get; init; } = "";
    public string HedefKod { get; init; } = "";
    public string Kaynak { get; init; } = "";
    public string Ceviri { get; set; } = "";
    public bool Favori { get; set; }
}
