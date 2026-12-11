# YMH219-Translator — Çeviri Stüdyosu

**Öğrenci:** Enes ALADAĞ  ·  **Öğrenci No:** 250541128

Bir çeviri web servisine bağlanan, çok dilli **sözlük ve çeviri** uygulaması (C# / .NET 8, Windows Forms).
İstekler `HttpClient` ile asenkron gönderilir, cevaplar `System.Text.Json` ile çözülür; istek sürerken arayüz donmaz.

![Çeviri ekranı](docs/screenshots/ceviri.png)

## Özellikler

- 17 dil ve kaynak dili otomatik algılama; metin zaten hedef dildeyse yön kendiliğinden ters çevrilir
- Asenkron çeviri, **iptal** desteği, bekleme animasyonu ve uzun metinde ilerleme çizgisi
- 5.000 karaktere kadar metin: 500 karakterlik parçalara cümle sınırından bölünür, paragraf düzeni korunur
- **Sözlük:** kelimenin seçilen dildeki karşılıkları; İngilizce kelimelerde okunuş, tür, tanım, örnek ve eş anlamlılar
- Çeviri **geçmişi** ve **favoriler**: arama, silme, dosyaya (JSON) otomatik kayıt, CSV dışa aktarma
- **Sesli okuma** (Windows'ta kurulu seslerle)
- İsteğe bağlı "yazarken çevir" (sonuç geçmişe de eklenir), aynı istek için önbellek
- Açık / koyu tema, klavye kısayolları, animasyonlu özel kontroller
- Pencere boyutu ve konumu hatırlanır; karakter sınırına yaklaşınca sayaç uyarır
- Anlaşılır Türkçe hata mesajları: bağlantı yok, zaman aşımı, kota, servis ve girdi hataları

## Ekran Görüntüleri

| Sözlük | Geçmiş |
|---|---|
| ![Sözlük](docs/screenshots/sozluk.png) | ![Geçmiş](docs/screenshots/gecmis.png) |

| Açık tema | Çevrimdışı hata mesajı |
|---|---|
| ![Açık tema](docs/screenshots/acik-tema.png) | ![Çevrimdışı](docs/screenshots/cevrimdisi.png) |

## Kullanılan Teknolojiler

| Teknoloji | Kullanım |
|---|---|
| .NET 8, Windows Forms | Uygulama ve arayüz |
| `HttpClient`, `async/await` | Web servisi çağrıları |
| `System.Text.Json` | JSON çözümleme ve geçmiş dosyası |
| `System.Speech` (NuGet 8.0.0) | Klasik Windows sesleri |
| Windows OneCore (WinRT) | Türkçe seslendirme |

**Servisler** (ikisi de anahtar gerektirmez, depoda gizli bilgi yoktur):

- Çeviri: [MyMemory](https://mymemory.translated.net/doc/spec.php)
- Sözlük: [Free Dictionary API](https://dictionaryapi.dev/)

## Kurulum ve Çalıştırma

Gereksinimler: Windows 10/11, .NET 8 SDK (veya .NET 8 destekli Visual Studio 2022), internet bağlantısı.

```
git clone https://github.com/enesaladagg/YMH219-Translator.git
cd YMH219-Translator
dotnet run --project Translator
```

Visual Studio ile: `YMH219-Translator.sln` dosyasını açın, başlangıç projesi `Translator` iken **F5**.

### Testler

```
dotnet run --project Translator.Tests              # servis ve arayüz testleri (internetsiz)
dotnet run --project Translator.Tests -- --canli   # gerçek servislerle ek denemeler
```

## Kullanım

| Kısayol | İşlem |
|---|---|
| `Ctrl+Enter` | Çevir / sözlükte ara |
| `Ctrl+Shift+S` | Dilleri değiştir |
| `Ctrl+Shift+C` | Çeviriyi kopyala |
| `Ctrl+1` … `Ctrl+5` | Sayfalar arası geçiş |
| `Esc` | İsteği veya okumayı durdur |

## Mimari

```
Translator/
  Models/     Dil, CeviriSonucu, GecmisKaydi, SozlukGirdisi, Ayarlar
  Services/   ICeviriServisi, CeviriServisi, OnbellekliCeviriServisi, MetinBolucu,
              SozlukServisi, SeslendirmeServisi, GecmisDeposu, AyarDeposu, CsvAktarici
  UI/         MainForm, Tema, Controls/, Pages/
Translator.Tests/   Ek paket gerektirmeyen testler
```

| Nesne tabanlı kavram | Projedeki yeri |
|---|---|
| Kapsülleme | `CeviriServisi`: HTTP, JSON, parçalama ve hata ayrımı tek sınıfta |
| Arayüz (interface) | `ICeviriServisi`: ekranlar hangi servisin kullanıldığını bilmez |
| Kalıtım ve çok biçimlilik | Bütün ekranlar `Sayfa` sınıfından türer; `Calistir`, `Vazgec`, `Acildi` ezilir |
| Decorator deseni | `OnbellekliCeviriServisi` başka bir servisi sarar |
| Olaylar (event) | `GecmisDeposu.Degisti` ile listeler kendini yeniler |
| Bağımlılığın dışarıdan verilmesi | `Program.cs` servisleri kurar; testler sahte sunucu verir |

## Sürüm Notları

| Sürüm | Değişiklik |
|---|---|
| 1.1.0 | Pencere konumu hatırlanıyor, karakter sınırı uyarısı, hakkında bölümü, ek testler |
| 1.0.1 | Kullanıcı denemesinde bulunan hatalar: hedef dilde yazılan metin, eski sonucun kalması, dil değişiminde yeniden çeviri, satır koruma |
| 1.0.0 | Çeviri, sözlük, geçmiş, favoriler, seslendirme, açık/koyu tema |

## Bilinen Sınırlamalar / Geliştirme Notları

- İnternet bağlantısı gerekir; çevrimdışıyken yalnızca geçmiş, favoriler ve seslendirme çalışır.
- MyMemory'nin günlük ücretsiz kotası vardır; kalitesi dile ve cümleye göre değişir.
- Tek kelimelerde servis beklenen anlam yerine başka bir anlamı öne çıkarabilir (diğer karşılıklar ayrıca listelenir).
- Tanım ve örnekler yalnızca İngilizce kelimeler içindir.
- Seslendirme, o dil için Windows'ta ses kuruluysa çalışır
  (Ayarlar › Saat ve dil › Konuşma).
- Yazdığınız metin çeviri için üçüncü taraf servise gönderilir; gizli bilgi yazmayın.
- Geçmiş ve ayarlar `%AppData%\YMH219-Translator` klasöründe tutulur.

---

**Ders:** YMH 219 – Nesne Tabanlı Programlama  ·  **Öğrenci:** Enes ALADAĞ  ·  **Öğrenci No:** 250541128
