# OtoHasar v2.0

**OtoHasar**, araç fotoğrafları üzerinden **yerleşik C# ONNX Runtime (YOLO11)** ile otomatik hasar tespiti yapan, **SQLite** tabanlı **%100 bağımsız** bir C# WinForms masaüstü uygulamasıdır. **Python, .NET, SQL Server veya internet kurulumu gerekmeden** tek parça `OtoHasar.exe` olarak herhangi bir Windows 10/11 (x64) bilgisayarda doğrudan çalışır.

## Öne Çıkan Özellikler

- **Sıfır Kurulumlu Yerleşik Yapay Zeka (ONNX Runtime)**
  - Python, `pip`, `ultralytics` veya Pillow gerektirmez; `trained.onnx` modeli ve `onnxruntime.dll` doğrudan `OtoHasar.exe` içine gömülüdür.
  - Göçük (`dent`), Çizik (`scratch`), Çatlak / Kırık (`crack`), Cam Kırığı (`shattered_glass`), Kırık Far / Lamba (`broken_lamp`) ve Patlak / İnik Lastik (`flat_tire`) sınıflarını Türkçe etiket ve konum bilgisiyle tespit eder.
  - LetterBox ön-işleme, sınıf bazlı NMS, EXIF yönlendirme düzeltmesi, sürükle-bırak fotoğraf yükleme ve renk kodlu kutulama.
  - Hasar seviyesi sınıflandırması (`Hasarsız`, `Hafif Hasar`, `Orta Hasar`, `Ağır Hasar`).

- **Taşınabilir SQLite Veritabanı ve Güvenlik**
  - SQL Server bağımlılığı yoktur; `.exe` yanında otomatik `otohasar.db` oluşturur.
  - `WAL` modu, `PRAGMA foreign_keys = ON`, indeksler ve geriye dönük otomatik şema migrasyonu.
  - **PBKDF2-SHA256 (100.000 iterasyon)** tuzlu şifre karma güvenliği (eski düz metin kayıtlar otomatik yükseltilir).
  - Görseller `AnalizCiktilari/` klasörüne göreceli yollarla kaydedilir.

- **Modern Arayüz & Yönetim Konsolu**
  - **Ana Sayfa & Analiz:** KPI özet kartları, GDI+ hasar türü dağılım grafiği, hızlı araç ekleme ve anlık analiz.
  - **Analiz Geçmişi:** Parametreli güvenli arama, hasarlı/hasarsız filtresi, analiz notları ve orijinal/işlenmiş görsel karşılaştırması.
  - **Araçlarım:** Araç ekleme, düzenleme, silme ve doğrudan analiz ekranına geçiş.
  - **Profil & Güvenlik:** Ad soyad güncelleme ve güvenli şifre değiştirme.
  - **Yönetim Konsolu (Admin):** Filtrelenebilir işlem logları (CSV dışa aktarma), kullanıcı rol/şifre/silme yönetimi ve canlı sistem/AI motor sağlık kontrolü.

- **Ekspertiz Raporlama**
  - Tek parça, yüksek çözünürlüklü **PNG** görsel ekspertiz raporu (başlık, hasar seviyesi rozeti, bilgi kartları, yan yana görseller, güven çubuklu hasar tablosu ve notlar).
  - Ayrıca **TXT** ve RFC-4180 uyumlu **CSV** rapor dışa aktarımı.

## Proje Yapısı

```text
OtoHasar/
├── OtoHasar/
│   ├── Models/Modeller.cs           # Veri ve durum modelleri
│   ├── Services/
│   │   ├── SifreYardimcisi.cs       # PBKDF2-SHA256 şifreleme
│   │   ├── VeriDeposu.cs            # SQLite CRUD, arama ve istatistikler
│   │   ├── YoloServisi.cs           # Yerleşik C# ONNX Runtime YOLO motoru
│   │   ├── GorselServisi.cs         # EXIF, çizim, seviye hesabı ve güvenli dosya yönetimi
│   │   └── RaporServisi.cs          # PNG, TXT, CSV ve HTML rapor üretimi
│   ├── UI/
│   │   ├── Tema.cs                  # Kurumsal renk ve bileşen stilleri
│   │   ├── GirisForm.cs             # Giriş / kayıt penceresi
│   │   ├── GorselOnizlemeForm.cs    # Yakınlaştırmalı görsel önizleme
│   │   └── AdminKayitlarForm.cs     # Log, kullanıcı ve sistem durumu konsolu
│   ├── Veritabani.cs                # SQLite kurulum ve migrasyon
│   ├── Form1.cs                     # Ana uygulama ekranı
│   ├── Program.cs                   # Başlatma ve global hata yakalayıcı
│   ├── trained.onnx                 # Yerleşik ONNX hasar tespit modeli
│   └── trained.pt                   # Kaynak PyTorch eğitim modeli
└── OtoHasar.Tests/                  # Dış bağımlılıksız otomatik test paketi (8 test grubu)
```

## Derleme ve Test

```powershell
dotnet build OtoHasar.slnx -c Release
dotnet run --project OtoHasar.Tests\OtoHasar.Tests.csproj -c Release
```

## Taşınabilir Tek-Parça `OtoHasar.exe` Oluşturma

```powershell
dotnet publish OtoHasar\OtoHasar.csproj -p:PublishProfile=FolderProfile
```

Oluşan `OtoHasar.exe` dosyasını herhangi bir Windows 10/11 (x64) bilgisayara kopyalayıp **hiçbir ek kurulum yapmadan** çift tıklayarak çalıştırabilirsiniz.
