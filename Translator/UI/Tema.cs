using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Translator.UI;

/// <summary>Temadan etkilenen kontroller renklerini bu metotta yeniler.</summary>
internal interface ITemali
{
    void TemaUygula();
}

/// <summary>Açık/koyu renk paleti, yazı tipleri ve ortak çizim yardımcıları.</summary>
internal static class Tema
{
    public static bool Koyu { get; set; } = true;

    public static Color Zemin => Sec(0x11141B, 0xF4F5F9);
    public static Color Kenar => Sec(0x161A23, 0xFFFFFF);
    public static Color Kart => Sec(0x1A1F2A, 0xFFFFFF);
    public static Color KartIkincil => Sec(0x202636, 0xEEF0FB);
    public static Color Cizgi => Sec(0x2B3242, 0xDDE0EA);
    public static Color Yazi => Sec(0xE8EAF2, 0x1C2030);
    public static Color Soluk => Sec(0x8B93A7, 0x6A7287);
    public static Color Vurgu => Sec(0x7C6CF6, 0x5B49E0);
    public static Color VurguYumusak => Sec(0x2A2754, 0xE4E0FD);
    public static Color Basari => Sec(0x3FCF8E, 0x15915C);
    public static Color Tehlike => Sec(0xFF6B7A, 0xC9303F);
    public static Color Altin => Sec(0xF5C451, 0xC58A07);

    public static readonly Font Govde = new("Segoe UI", 10F);
    public static readonly Font Kucuk = new("Segoe UI", 8.5F);
    public static readonly Font Kalin = new("Segoe UI Semibold", 10F);
    public static readonly Font Baslik = new("Segoe UI Semibold", 16F);
    public static readonly Font Metin = new("Segoe UI", 13F);
    public static readonly Font Simge = new("Segoe MDL2 Assets", 12F);
    public static readonly Font BuyukSimge = new("Segoe MDL2 Assets", 15F);

    private static Color Sec(int koyu, int acik) => Color.FromArgb(unchecked((int)0xFF000000) | (Koyu ? koyu : acik));

    /// <summary>96 DPI'ya göre verilen ölçüyü ekranın ölçeğine çevirir.</summary>
    public static int Px(Control kontrol, float deger) => (int)Math.Round(deger * kontrol.DeviceDpi / 96f);

    public static Color Karistir(Color a, Color b, float oran) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * oran),
        (int)(a.G + (b.G - a.G) * oran),
        (int)(a.B + (b.B - a.B) * oran));

    public static GraphicsPath Yuvarlak(RectangleF alan, float yaricap)
    {
        var cap = Math.Max(1, Math.Min(yaricap * 2, Math.Min(alan.Width, alan.Height)));
        var yol = new GraphicsPath();
        yol.AddArc(alan.X, alan.Y, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap, alan.Y, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap, alan.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(alan.X, alan.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    /// <summary>Temayı kontrol ağacının tamamına uygular.</summary>
    public static void Uygula(Control kok)
    {
        (kok as ITemali)?.TemaUygula();
        foreach (Control alt in kok.Controls) Uygula(alt);
        kok.Invalidate();
    }

    /// <summary>Standart Windows kontrollerinin kaydırma çubuklarını temaya uydurur.</summary>
    public static void PencereTemasi(Control kontrol, string koyuAd = "DarkMode_Explorer")
    {
        if (kontrol.IsHandleCreated) SetWindowTheme(kontrol.Handle, Koyu ? koyuAd : "Explorer", null);
    }

    public static void BaslikCubugu(Form form)
    {
        if (!form.IsHandleCreated) return;
        var koyu = Koyu ? 1 : 0;
        _ = DwmSetWindowAttribute(form.Handle, 20, ref koyu, sizeof(int));
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr pencere, string? uygulama, string? kimlik);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr pencere, int oznitelik, ref int deger, int boyut);
}
