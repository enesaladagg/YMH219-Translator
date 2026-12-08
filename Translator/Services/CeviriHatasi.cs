namespace Translator.Services;

public enum HataTuru
{
    Girdi,
    AyniDil,
    Baglanti,
    ZamanAsimi,
    Kota,
    Servis,
}

/// <summary>Kullanıcıya doğrudan gösterilebilecek, Türkçe açıklamalı servis hatası.</summary>
public sealed class CeviriHatasi(HataTuru tur, string mesaj, Exception? neden = null)
    : Exception(mesaj, neden)
{
    public HataTuru Tur { get; } = tur;
}
