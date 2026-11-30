# OpenCV ile Yüz Algılama ve Tanıma

> Nesne Tabanlı Programlama (YMH 219) — Ek Uygulama Ödevi

OpenCvSharp kütüphanesi kullanılarak kameradan veya görüntü dosyasından alınan görüntüde yüzler **Haar Cascade** ile algılanır ve dikdörtgenle işaretlenir. Öğrencinin oluşturduğu küçük yerel örnek küme üzerinde **LBPH** (Local Binary Patterns Histograms) algoritması ile eğitilen model, algılanan yüzün etiketini ve güven skorunu gösterir.

> **Kapsam:** Yalnızca ders kapsamında, yerel ve gönüllü örneklerle kullanılmıştır. Yüz örnekleri GitHub'a **yüklenmez** (Belgeler klasöründe saklanır).

## Kullanılan Teknolojiler

- C# / .NET 8 (net8.0-windows), Windows Forms
- **OpenCvSharp4**, **OpenCvSharp4.runtime.win**, **OpenCvSharp4.Extensions** (NuGet)
- Haar Cascade (`haarcascade_frontalface_default.xml`) — yüz algılama
- `LBPHFaceRecognizer` (OpenCV face modülü) — yüz tanıma
- `VideoCapture` — kamera

## Kurulum ve Çalıştırma

1. Depoyu klonlayın: `git clone https://github.com/EnesUrek/YMH219-FaceRecognition.git`
2. `FaceRecognition.sln` dosyasını Visual Studio 2022 (veya üstü) ile açın. **.NET 8 SDK** ve *.NET masaüstü geliştirme* iş yükü gereklidir.
3. NuGet paketleri ilk derlemede otomatik geri yüklenir (Restore).
4. `F5` ile çalıştırın. Komut satırından: `dotnet run --project FaceRecognition`
5. Yüz algılama modeli `FaceRecognition/haarcascade_frontalface_default.xml` depoda hazırdır ve derlemede çıktı klasörüne kopyalanır (kaynak: https://github.com/opencv/opencv/tree/4.x/data/haarcascades). Dosya bulunamazsa uygulama indirmeyi önerir.
6. Etiket kutusuna bir isim yazıp kamerayı başlatın ve **Kameradan 10 Örnek Kaydet**'e basın (veya **Fotoğraflardan Örnek Ekle**). En az **2 farklı etiket** için tekrarlayın.
7. **Modeli Eğit**'e basın. Artık algılanan yüzün etiketi ve güven skoru gösterilir.

## Temel Özellikler

- **Kamera Başlat / Durdur** ve **Görüntü Seç** ile görüntü kaynağı seçimi
- Algılanan her yüz dikdörtgen ile işaretlenir (aynı karede birden fazla yüz desteklenir)
- Tahmin edilen etiket ve güven skoru hem görüntüde hem arayüzde gösterilir (tanınan: yeşil, bilinmeyen: kırmızı)
- Basit veri ekleme ekranı: kameradan seri örnek alma veya fotoğraflardan toplu örnek ekleme
- Algılanan yüzler etiket klasörlerine kaydedilir (`Belgeler/YMH219-FaceRecognition/dataset/<etiket>/`)
- Kamera veya model dosyası bulunamadığında kullanıcıya hata mesajı
- Uygulama açılışında örnek küme varsa model otomatik eğitilir

## Proje Yapısı (Sınıflar)

| Dosya / Sınıf | Görevi |
|---|---|
| `MainForm.cs` | Arayüz, kamera döngüsü (Timer), örnek ekleme ve eğitim işlemleri |
| `FaceDetector.cs` | Haar Cascade ile yüz algılama |
| `FaceRecognizerService.cs` | LBPH modeli ile eğitim ve tahmin, `RecognitionResult` |
| `FaceAnalyzer.cs` | Algılama + tanıma + görüntü üzerine çizim |
| `FaceDataset.cs` | Yerel örnek kümenin diskte yönetimi |
| `FacePreprocessor.cs` | Yüzü kesme, gri ton, 200x200, histogram eşitleme |
| `CameraService.cs` | `VideoCapture` ile kamera yönetimi |

## Ekran Görüntüleri

![Model eğitilmeden önce yüz algılama](screenshots/ekran1.png)

*Model eğitilmeden önce: kameradan yüz algılama (sarı çerçeve)*

![Eğitilmiş model ile yüz tanıma](screenshots/ekran2.png)

*Model eğitildikten sonra: yüzün etiketi ve güven oranıyla tanınması (yeşil çerçeve)*

## Bilinen Sınırlamalar / Geliştirme Notları

- LBPH basit bir yöntemdir; ışık ve açı değişimlerinden etkilenir. Her kişi için farklı açılardan 15–20 örnek önerilir.
- Güven yüzdesi LBPH mesafesinden türetilmiş yaklaşık bir değerdir (mesafe ≤ 80 ise tanınmış kabul edilir).
- OpenCV yazı fonksiyonu Türkçe karakterleri çizemediği için görüntü üzerinde etiketler ASCII olarak gösterilir.
- Uygulama yalnızca Windows'ta çalışır.

## Öğrenci

**Mahmut Enes Ürek** — Öğrenci No: **250541050**
