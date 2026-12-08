namespace Translator.Models;

/// <summary>Bir çeviri dili: servisin beklediği kod ve ekranda görünen ad.</summary>
public sealed record Dil(string Kod, string Ad)
{
    public override string ToString() => Ad;
}
