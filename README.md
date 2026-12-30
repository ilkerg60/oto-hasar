# OtoHasar v2.0

**OtoHasar**, araç fotoğrafları üzerinden **YOLOv8** modeliyle otomatik hasar tespiti yapan, **SQLite** tabanlı taşınabilir bir C# WinForms masaüstü uygulamasıdır. SQL Server veya .NET çalışma zamanı kurulumu olmadan tek parça `win-x64` çalıştırılabilir dosya olarak dağıtılabilir.

## Öne Çıkan Özellikler

- **Yapay Zeka Destekli Hasar Tespiti (YOLOv8)**
  - Göçük (`dent`), Çizik (`scratch`), Çatlak / Kırık (`crack`), Cam Kırığı (`shattered_glass`), Kırık Far / Lamba (`broken_lamp`) ve Patlak / İnik Lastik (`flat_tire`) sınıflarını Türkçe etiket ve konum bilgisiyle tespit eder.
  - Sürükle-bırak fotoğraf yükleme, EXIF yönlendirme düzeltmesi ve hasar türüne göre renk kodlu kutulama.
  - Hasar seviyesi sınıflandırması (`Hasarsız`, `Hafif Hasar`, `Orta Hasar`, `Ağır Hasar`).
  - `trained.pt` ve `yolo_analiz.py` tek parça `.exe` içine gömülüdür; ilk çalıştırmada otomatik hazırlanır.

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
  - **Yönetim Konsolu (Admin):** Filtrelenebilir işlem logları (CSV dışa aktarma), kullanıcı rol/şifre/silme yönetimi ve canlı sistem/YOLO sağlık kontrolü.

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
│   │   ├── YoloServisi.cs           # Gömülü kaynak çıkarımı ve Python/YOLO köprüsü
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
│   ├── yolo_analiz.py               # YOLOv8 çıkarım ve sağlık kontrolü betiği
│   └── trained.pt                   # Eğitilmiş hasar tespit modeli
└── OtoHasar.Tests/                  # Dış bağımlılıksız otomatik test paketi (8 test grubu)
```

## Gereksinimler ve Kurulum

### Geliştirme Ortamı
- .NET 10 SDK (Windows)
- Python 3.10+ (`ultralytics` ve `pillow` paketleri)

### Derleme ve Test
```powershell
dotnet build OtoHasar.slnx -c Release
dotnet run --project OtoHasar.Tests\OtoHasar.Tests.csproj -c Release
```

### Taşınabilir `win-x64` Paket Oluşturma
```powershell
dotnet publish OtoHasar\OtoHasar.csproj -p:PublishProfile=FolderProfile
```

### Başka Bir Bilgisayarda Çalıştırma
- `.NET` veya `SQL Server` kurulumu gerekmez; `OtoHasar.exe` doğrudan açılır.
- Yeni fotoğraf üzerinde canlı AI analizi yapılacaksa hedef bilgisayarda Python 3.10+ ile aşağıdaki paketlerin kurulu olması gerekir:
```powershell
pip install ultralytics pillow
```
