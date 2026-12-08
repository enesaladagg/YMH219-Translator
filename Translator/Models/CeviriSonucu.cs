namespace Translator.Models;

/// <summary>Bir çeviri isteğinin sonucu.</summary>
/// <param name="Metin">Çevrilen metin.</param>
/// <param name="KaynakKod">Kullanılan kaynak dil (otomatik seçildiyse algılanan dil).</param>
/// <param name="HedefKod">Hedef dil.</param>
/// <param name="Eslesme">Servisin bildirdiği eşleşme oranı (0-1).</param>
/// <param name="Alternatifler">Kısa metinlerde servisin önerdiği diğer karşılıklar.</param>
public sealed record CeviriSonucu(
    string Metin,
    string KaynakKod,
    string HedefKod,
    double Eslesme,
    IReadOnlyList<string> Alternatifler);
