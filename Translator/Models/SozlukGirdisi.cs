namespace Translator.Models;

public sealed record SozlukTanimi(string Aciklama, string? Ornek);

public sealed record SozlukAnlami(
    string Tur,
    IReadOnlyList<SozlukTanimi> Tanimlar,
    IReadOnlyList<string> EsAnlamlilar);

/// <summary>İngilizce bir kelimenin sözlük bilgisi.</summary>
public sealed record SozlukGirdisi(string Kelime, string? Okunus, IReadOnlyList<SozlukAnlami> Anlamlar);
