using Translator.Services;
using Translator.UI.Controls;

namespace Translator.UI;

/// <summary>Sayfaların ortak kullandığı servisler. Dışarıdan verildiği için test sırasında değiştirilebilir.</summary>
internal sealed record Servisler(
    ICeviriServisi Ceviri,
    SozlukServisi Sozluk,
    SeslendirmeServisi Seslendirme,
    GecmisDeposu Gecmis,
    AyarDeposu Ayar);

/// <summary>Sayfaların ana pencereden istediği ortak geri bildirimler.</summary>
internal interface IAnaPencere
{
    void Bildir(string mesaj, BildirimTuru tur = BildirimTuru.Basari);

    void BaglantiDurumu(bool bagli);
}
