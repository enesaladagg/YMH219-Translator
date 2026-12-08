using System.Text;
using Translator.Models;

namespace Translator.Services;

/// <summary>Geçmişi Excel'de açılabilen CSV dosyasına yazar (noktalı virgül, UTF-8 BOM).</summary>
public static class CsvAktarici
{
    public static void Yaz(string yol, IEnumerable<GecmisKaydi> kayitlar)
    {
        var metin = new StringBuilder("Tarih;Kaynak dil;Hedef dil;Metin;Çeviri;Favori\r\n");
        foreach (var k in kayitlar)
        {
            metin.AppendJoin(';',
                k.Tarih.ToString("yyyy-MM-dd HH:mm"),
                Hucre(DilKatalogu.Ad(k.KaynakKod)),
                Hucre(DilKatalogu.Ad(k.HedefKod)),
                Hucre(k.Kaynak),
                Hucre(k.Ceviri),
                k.Favori ? "Evet" : "Hayır");
            metin.Append("\r\n");
        }

        File.WriteAllText(yol, metin.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string Hucre(string deger)
    {
        // Excel =, +, -, @ ile başlayan hücreyi formül sayar; başına ' koyarak metin kalmasını sağla.
        if (deger.Length > 0 && deger[0] is '=' or '+' or '-' or '@') deger = "'" + deger;
        return $"\"{deger.Replace("\"", "\"\"")}\"";
    }
}
