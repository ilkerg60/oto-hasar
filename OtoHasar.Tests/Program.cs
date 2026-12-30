using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using OtoHasar;
using OtoHasar.Models;
using OtoHasar.Services;
using OtoHasar.UI;

internal static class Program
{
    private static int _gecen;
    private static int _basarisiz;

    [STAThread]
    private static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("=== OtoHasar Otomatik Test Paketi ===\n");

        string geciciKlasor = Path.Combine(Path.GetTempPath(), "OtoHasar_Tests_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(geciciKlasor);

        try
        {
            Calistir("1. SifreYardimcisi PBKDF2 ve Eski Şifre Yükseltme", TestSifreYardimcisi);
            Calistir("2. Veritabani Sıfırdan Kurulum ve Eski Şema Migrasyonu", () => TestVeritabaniMigrasyon(geciciKlasor));
            Calistir("3. VeriDeposu CRUD, Güvenlik ve Arama Testleri", () => TestVeriDeposu(geciciKlasor));
            Calistir("4. GorselServisi Plaka, Seviye, Çizim, EXIF ve Güvenli Silme", () => TestGorselServisi(geciciKlasor));
            Calistir("5. RaporServisi HTML/XSS, CSV Kaçış ve TXT Rapor", () => TestRaporServisi(geciciKlasor));
            Calistir("6. YoloServisi + yolo_analiz.py Gerçek Entegrasyon Testi", () => TestYoloServisiAsync(geciciKlasor).GetAwaiter().GetResult());
            Calistir("7. WinForms STA Smoke Testi (Tüm Formlar)", () => TestWinFormsSmoke(geciciKlasor));
            Calistir("8. DataGridView Sütun Tipi ve Image Cast Regresyon Testi", () => TestDataGridViewSutunTipleri(geciciKlasor));
        }
        finally
        {
            try { SqliteConnection.ClearAllPools(); } catch { }
            try { Directory.Delete(geciciKlasor, true); } catch { }
        }

        Console.WriteLine($"\n=== SONUÇ: {_gecen} BAŞARILI, {_basarisiz} BAŞARISIZ ===");
        return _basarisiz == 0 ? 0 : 1;
    }

    private static void Calistir(string ad, Action test)
    {
        try
        {
            test();
            _gecen++;
            Console.WriteLine($"[PASS] {ad}");
        }
        catch (Exception ex)
        {
            _basarisiz++;
            Console.WriteLine($"[FAIL] {ad}");
            Console.WriteLine($"       -> {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void Dogrula(bool kosul, string mesaj)
    {
        if (!kosul) throw new InvalidOperationException(mesaj);
    }

    private static void TestSifreYardimcisi()
    {
        string hash1 = SifreYardimcisi.Hashle("gizli123");
        string hash2 = SifreYardimcisi.Hashle("gizli123");
        Dogrula(SifreYardimcisi.HashliMi(hash1), "Hash PBKDF2$ ön ekiyle başlamalı.");
        Dogrula(hash1 != hash2, "Rastgele salt nedeniyle aynı şifre farklı hash üretmeli.");
        Dogrula(SifreYardimcisi.Dogrula("gizli123", hash1, out bool yukselt1) && !yukselt1, "Doğru PBKDF2 şifresi geçmeli ve yükseltme istememeli.");
        Dogrula(!SifreYardimcisi.Dogrula("yanlis", hash1, out _), "Yanlış şifre reddedilmeli.");
        Dogrula(SifreYardimcisi.Dogrula("1234", "1234", out bool yukselt2) && yukselt2, "Düz metin şifre doğrulanıp yükseltme işaretlemeli.");
        Dogrula(!SifreYardimcisi.Dogrula("1234", "PBKDF2$bozuk$salt$hash", out _), "Bozuk hash reddedilmeli.");
    }

    private static void TestVeritabaniMigrasyon(string kok)
    {
        string dbYolu = Path.Combine(kok, "migrasyon", "otohasar.db");
        Directory.CreateDirectory(Path.GetDirectoryName(dbYolu)!);

        // Eski v1 şemasını düz metin şifreyle oluştur
        using (var con = new SqliteConnection($"Data Source={dbYolu}"))
        {
            con.Open();
            using var cmd = new SqliteCommand(@"
                CREATE TABLE KULLANICILAR (
                    KullaniciID INTEGER PRIMARY KEY AUTOINCREMENT,
                    AdSoyad TEXT NOT NULL,
                    KullaniciAdi TEXT NOT NULL UNIQUE,
                    Sifre TEXT NOT NULL,
                    Rol TEXT NOT NULL DEFAULT 'Kullanici'
                );
                CREATE TABLE ARACLAR (
                    AracID INTEGER PRIMARY KEY AUTOINCREMENT,
                    KullaniciID INTEGER NOT NULL,
                    Marka TEXT NOT NULL,
                    Model TEXT NOT NULL,
                    Plaka TEXT NOT NULL
                );
                CREATE TABLE ANALIZLER (
                    AnalizID INTEGER PRIMARY KEY AUTOINCREMENT,
                    KullaniciID INTEGER NOT NULL,
                    AracID INTEGER NOT NULL,
                    Tarih TEXT NOT NULL,
                    GorselYolu TEXT NOT NULL,
                    IslenmisGorselYolu TEXT,
                    ToplamHasar INTEGER NOT NULL DEFAULT 0
                );
                CREATE TABLE HASARLAR (
                    HasarID INTEGER PRIMARY KEY AUTOINCREMENT,
                    AnalizID INTEGER NOT NULL,
                    HasarTuru TEXT NOT NULL,
                    Konum TEXT,
                    GuvenOrani REAL NOT NULL,
                    X REAL, Y REAL, Genislik REAL, Yukseklik REAL
                );
                INSERT INTO KULLANICILAR (AdSoyad, KullaniciAdi, Sifre, Rol) VALUES ('Eski Admin', 'admin', '1234', 'Admin');
                INSERT INTO KULLANICILAR (AdSoyad, KullaniciAdi, Sifre, Rol) VALUES ('Eski Üye', 'ahmet', 'eski4321', 'Kullanici');
                INSERT INTO ARACLAR (KullaniciID, Marka, Model, Plaka) VALUES (2, 'Ford', 'Focus', '06 TST 01');
                INSERT INTO ANALIZLER (KullaniciID, AracID, Tarih, GorselYolu, ToplamHasar) VALUES (2, 1, '2026-01-01 10:00:00', 'eski.jpg', 1);
                INSERT INTO HASARLAR (AnalizID, HasarTuru, Konum, GuvenOrani) VALUES (1, 'Göçük', 'Sol Üst', 0.85);", con);
            cmd.ExecuteNonQuery();
        }

        // Migrasyonu çalıştır
        Veritabani.Baslat(dbYolu);

        var depo = new VeriDeposu();
        var (adminOk, _, admin) = depo.GirisDogrula("admin", "1234");
        Dogrula(adminOk && admin != null && admin.AdminMi, "Eski admin hesabı migrasyon sonrası çalışmalı.");

        var (uyeOk, _, uye) = depo.GirisDogrula("ahmet", "eski4321");
        Dogrula(uyeOk && uye != null && !uye.AdminMi, "Eski üye hesabı migrasyon sonrası çalışmalı.");

        // Tüm şifrelerin PBKDF2 hash'e yükseltildiğini doğrula
        using (var con = Veritabani.BaglantiAc())
        using (var cmd = new SqliteCommand("SELECT Sifre FROM KULLANICILAR;", con))
        using (var dr = cmd.ExecuteReader())
        {
            int adet = 0;
            while (dr.Read())
            {
                adet++;
                Dogrula(SifreYardimcisi.HashliMi(dr.GetString(0)), "Migrasyon sonrası tüm şifreler hashlenmiş olmalı.");
            }
            Dogrula(adet == 2, "Eski kullanıcı kayıtları korunmalı.");
        }

        var eskiAnaliz = depo.AnalizGetir(1);
        Dogrula(eskiAnaliz != null && eskiAnaliz.Plaka == "06 TST 01", "Eski analiz verisi kayıpsız korunmalı.");
    }

    private static void TestVeriDeposu(string kok)
    {
        string dbYolu = Path.Combine(kok, "depo", "otohasar.db");
        Veritabani.Baslat(dbYolu);
        var depo = new VeriDeposu();

        // Varsayılan admin
        var (admOk, _, admin) = depo.GirisDogrula("admin", "1234");
        Dogrula(admOk && admin != null && admin.AdminMi, "Varsayılan admin girişi çalışmalı.");

        // Yeni kullanıcı kaydı ve çift kayıt engeli
        var (kOk, _, kullanici) = depo.KullaniciKaydet("Ayşe Yılmaz", "ayse", "sifre123");
        Dogrula(kOk && kullanici != null, "Kullanıcı kaydı başarılı olmalı.");
        var (kTekrar, _, _) = depo.KullaniciKaydet("Başka", "AYSE", "sifre123");
        Dogrula(!kTekrar, "Büyük/küçük harf duyarsız çift kullanıcı engellenmeli.");

        // Profil & şifre güncelleme
        Dogrula(depo.AdSoyadGuncelle(kullanici!.KullaniciId, "Ayşe Demir").Basarili, "Ad soyad güncellenebilmeli.");
        Dogrula(depo.SifreDegistir(kullanici.KullaniciId, "sifre123", "yeni9999").Basarili, "Şifre değiştirilebilmeli.");
        Dogrula(!depo.GirisDogrula("ayse", "sifre123").Basarili, "Eski şifre artık reddedilmeli.");
        Dogrula(depo.GirisDogrula("ayse", "yeni9999").Basarili, "Yeni şifre kabul edilmeli.");

        // Admin korumaları
        Dogrula(!depo.KullaniciRolGuncelle(admin!.KullaniciId, "Kullanici", admin.KullaniciId).Basarili, "Son/kendi admin yetkisi düşürülememeli.");
        Dogrula(!depo.KullaniciSil(admin.KullaniciId, admin.KullaniciId).Sonuc.Basarili, "Admin kendini silememeli.");

        // Araç ekleme & analiz kaydı
        var (aracOk, aracId) = depo.AracEkle(kullanici.KullaniciId, "Toyota", "Corolla", "34 abc 123");
        Dogrula(aracOk.Basarili && aracId > 0, "Araç eklenebilmeli.");

        var tespitler1 = new List<HasarTespit>
        {
            new() { Tur = "Göçük", Konum = "Sol Üst", Guven = 0.88, X = 10, Y = 10, W = 50, H = 50 },
            new() { Tur = "Çizik", Konum = "Merkez / Kaporta", Guven = 0.72, X = 80, Y = 80, W = 60, H = 20 }
        };

        var orj1 = Path.Combine(Veritabani.AnalizCiktilariKlasoru, "t1_orj.jpg");
        var isl1 = Path.Combine(Veritabani.AnalizCiktilariKlasoru, "t1_isl.jpg");
        File.WriteAllText(orj1, "dummy");
        File.WriteAllText(isl1, "dummy");

        var (a1, _, _) = depo.AnalizKaydet(kullanici.KullaniciId, false, aracId, null, null, null, orj1, isl1, tespitler1, 0.25, 450, "Ön tampon [test]'%");
        var (a2, _, _) = depo.AnalizKaydet(kullanici.KullaniciId, false, null, "Renault", "Clio", "06 klm 456", orj1, isl1, new List<HasarTespit>(), 0.30, 320, "Temiz araç");
        Dogrula(a1 == 1 && a2 == 2, "Analiz ID'leri sıralı atanmalı.");

        // Analize bağlı araç silinememeli
        Dogrula(!depo.AracSil(aracId, kullanici.KullaniciId, false).Basarili, "Analize bağlı araç silinememeli.");

        // Özel karakterli güvenli arama ([%']* crash olmamalı)
        var arama1 = depo.GecmisGetir(admin.KullaniciId, true, "[test]'%");
        Dogrula(arama1.Rows.Count == 1, "Özel karakterli SQL LIKE araması doğru çalışmalı.");
        var aramaHasarli = depo.GecmisGetir(admin.KullaniciId, true, null, "Hasarlı");
        Dogrula(aramaHasarli.Rows.Count == 1, "Hasarlı filtresi çalışmalı.");
        var aramaHasarsiz = depo.GecmisGetir(admin.KullaniciId, true, null, "Hasarsız");
        Dogrula(aramaHasarsiz.Rows.Count == 1, "Hasarsız filtresi çalışmalı.");

        // İstatistik kontrolü
        var ozet = depo.OzetIstatistikGetir(kullanici.KullaniciId, false);
        Dogrula(ozet.ToplamAnaliz == 2 && ozet.ToplamHasar == 2 && ozet.ToplamArac == 2, "Özet istatistikler doğru olmalı.");
        Dogrula(Math.Abs(ozet.OrtalamaGuven - 0.80) < 0.01, "Ortalama güven 0.80 olmalı.");
        Dogrula(ozet.HasarDagilimi["Göçük"] == 1 && ozet.HasarDagilimi["Çizik"] == 1, "Hasar dağılımı doğru olmalı.");

        // Silme sonrası ID yeniden numaralandırma YAPILMAMALI (a2 hala 2 olmalı) ve FK cascade hasarı silmeli
        var (silindi, _) = depo.AnalizSil(a1);
        Dogrula(silindi, "Analiz #1 silinmeli.");
        Dogrula(depo.HasarlariGetirListe(a1).Count == 0, "Silinen analizin hasarları da silinmeli.");
        Dogrula(depo.AnalizGetir(a2) != null, "Analiz #2 ID'si değişmeden korunmalı.");

        // Log kayıt ve filtreleme
        depo.LogKaydet("TEST_ISLEM", "Örnek detay %_", admin.KullaniciId, admin.KullaniciAdi, admin.Rol);
        var loglar = depo.LoglariGetir("%_", "TEST_ISLEM");
        Dogrula(loglar.Rows.Count == 1, "Log kaydetme ve özel karakterli arama çalışmalı.");
    }

    private static void TestGorselServisi(string kok)
    {
        string dbYolu = Path.Combine(kok, "gorsel", "otohasar.db");
        Veritabani.Baslat(dbYolu);

        Dogrula(GorselServisi.PlakaBicimlendir("  34   abç  123  ") == "34 ABÇ 123", "Plaka Türkçe büyük harfle biçimlenmeli.");
        Dogrula(GorselServisi.HasarSeviyesiHesapla(new List<HasarTespit>()).Seviye == "Hasarsız", "0 hasar Hasarsız olmalı.");
        Dogrula(GorselServisi.HasarSeviyesiHesapla(new List<HasarTespit> { new() { Tur = "Çizik" } }).Seviye == "Hafif Hasar", "Tek çizik Hafif Hasar olmalı.");
        Dogrula(GorselServisi.HasarSeviyesiHesapla(new List<HasarTespit> { new() { Tur = "Cam Kırığı" } }).Seviye == "Orta Hasar", "Tek cam kırığı Orta Hasar olmalı.");
        Dogrula(GorselServisi.HasarSeviyesiHesapla(new List<HasarTespit>
        {
            new() { Tur = "Cam Kırığı" }, new() { Tur = "Kırık Far / Lamba" }
        }).Seviye == "Ağır Hasar", "2 kritik hasar Ağır Hasar olmalı.");

        using var kaynak = new Bitmap(320, 240);
        using (var g = Graphics.FromImage(kaynak)) g.Clear(Color.LightGray);

        using var islenmis = GorselServisi.HasarlariCiz(kaynak, new List<HasarTespit>
        {
            new() { Tur = "Göçük", Konum = "Sol Üst", Guven = 0.91, X = 10, Y = 5, W = 90, H = 70 },
            new() { Tur = "Cam Kırığı", Konum = "Sağ Alt", Guven = 0.64, X = 210, Y = 160, W = 100, H = 75 }
        });

        var (orjYol, islYol) = GorselServisi.AnalizGorselleriniSakla(kaynak, islenmis);
        Dogrula(File.Exists(orjYol) && File.Exists(islYol), "Orijinal ve işlenmiş görseller kaydedilmeli.");

        string goreceli = Veritabani.GoreceliYolYap(islYol);
        Dogrula(!Path.IsPathRooted(goreceli), "AnalizCiktilari altındaki yollar göreceli saklanmalı.");
        Dogrula(Path.GetFullPath(Veritabani.TamYolCoz(goreceli)!) == Path.GetFullPath(islYol), "Göreceli yol tekrar tam yola çözülebilmeli.");

        // Güvenli silme: dışarıdaki dosyaya dokunmamalı
        string disDosya = Path.Combine(kok, "korunacak.txt");
        File.WriteAllText(disDosya, "dokunma");
        GorselServisi.DosyaGuvenliSil(disDosya);
        Dogrula(File.Exists(disDosya), "AnalizCiktilari dışındaki dosya ASLA silinmemeli.");

        GorselServisi.DosyaGuvenliSil(goreceli);
        Dogrula(!File.Exists(islYol), "AnalizCiktilari içindeki dosya güvenle silinmeli.");
    }

    private static void TestRaporServisi(string kok)
    {
        string dbYolu = Path.Combine(kok, "rapor", "otohasar.db");
        Veritabani.Baslat(dbYolu);

        using var bmp = new Bitmap(200, 120);
        using (var g = Graphics.FromImage(bmp)) g.Clear(Color.SteelBlue);
        var (orj, isl) = GorselServisi.AnalizGorselleriniSakla(bmp, bmp);

        var analiz = new AnalizKaydi
        {
            AnalizId = 7,
            Plaka = "34 <script>alert(1)</script>",
            Arac = "Honda \"Civic\"; 2024",
            Ekleyen = "admin",
            Tarih = "2026-12-30 04:00:00",
            ToplamHasar = 1,
            GuvenEsigi = 0.25,
            AnalizSuresiMs = 512,
            Notlar = "Satır 1; \"özel\"\nSatır 2"
        };
        var hasarlar = new List<HasarTespit>
        {
            new() { HasarId = 1, Tur = "Çizik", Konum = "Sağ Üst", Guven = 0.77, X = 10, Y = 10, W = 50, H = 50 }
        };

        string html = RaporServisi.HtmlRaporOlustur(analiz, hasarlar, orj, isl);
        Dogrula(html.Contains("data:image/jpeg;base64,"), "HTML rapor Base64 görsel içermeli.");
        Dogrula(html.Contains("@media print"), "HTML rapor yazdırma/PDF stili içermeli.");
        Dogrula(!html.Contains("<script>alert(1)</script>"), "HTML rapor XSS kodlaması yapmalı.");

        string csv = RaporServisi.CsvRaporOlustur(analiz, hasarlar);
        Dogrula(csv.Contains("\"Honda \"\"Civic\"\"; 2024\""), "CSV ayraç ve tırnak kaçışı RFC-4180 uyumlu olmalı.");
        Dogrula(!csv.Contains("GuvenEsigi"), "CSV raporda GuvenEsigi sütunu olmamalı.");

        string txt = RaporServisi.TxtRaporOlustur(analiz, hasarlar);
        Dogrula(txt.Contains("OTOHASAR ANALİZ RAPORU") && txt.Contains("Çizik"), "TXT rapor beklenen başlık ve hasarı içermeli.");
        Dogrula(!txt.Contains("Güven Eşiği"), "TXT raporda Güven Eşiği satırı olmamalı.");

        // PNG rapor testi (hasarlı + görselli + notlu)
        string pngDolu = Path.Combine(kok, "rapor_dolu.png");
        RaporServisi.PngRaporKaydet(pngDolu, analiz, hasarlar, orj, isl);
        Dogrula(File.Exists(pngDolu), "Dolu PNG rapor dosyası oluşturulmalı.");
        byte[] imza1 = File.ReadAllBytes(pngDolu).Take(4).ToArray();
        Dogrula(imza1.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }), "Dolu rapor geçerli PNG imzasına sahip olmalı.");
        using (var img1 = Image.FromFile(pngDolu))
        {
            Dogrula(img1.Width == 1200 && img1.Height > 450, $"Dolu PNG boyutları geçersiz: {img1.Width}x{img1.Height}");
        }

        // PNG rapor testi (hasarsız + görselsiz + notsuz)
        string pngBos = Path.Combine(kok, "rapor_bos.png");
        var analizBos = new AnalizKaydi
        {
            AnalizId = 8,
            Plaka = "06 BSH 01",
            Arac = "Renault Clio",
            Ekleyen = "admin",
            Tarih = "2026-12-30 04:05:00",
            ToplamHasar = 0,
            AnalizSuresiMs = 310,
            Notlar = null
        };
        RaporServisi.PngRaporKaydet(pngBos, analizBos, new List<HasarTespit>(), null, null);
        Dogrula(File.Exists(pngBos), "Boş PNG rapor dosyası oluşturulmalı.");
        byte[] imza2 = File.ReadAllBytes(pngBos).Take(4).ToArray();
        Dogrula(imza2.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }), "Boş rapor geçerli PNG imzasına sahip olmalı.");
        using (var img2 = Image.FromFile(pngBos))
        {
            Dogrula(img2.Width == 1200 && img2.Height > 450, $"Boş PNG boyutları geçersiz: {img2.Width}x{img2.Height}");
        }
    }

    private static async Task TestYoloServisiAsync(string kok)
    {
        var yolo = new YoloServisi(AppDomain.CurrentDomain.BaseDirectory);
        var durum = await yolo.SistemDurumuKontrolEtAsync();
        Dogrula(durum.Hazir, $"YOLO hazır olmalı. Gelen mesaj: {durum.Mesaj}");
        Dogrula(durum.ModelVar, "trained.pt mevcut olmalı.");
        Dogrula(durum.Siniflar.Count == 6, $"Beklenen 6 sınıf, bulunan: {durum.Siniflar.Count}");

        // Olmayan görselde temiz hata
        var hataSonuc = await yolo.TespitEtAsync(Path.Combine(kok, "yok.jpg"), 0.25);
        Dogrula(!hataSonuc.Basarili && !string.IsNullOrWhiteSpace(hataSonuc.HataMesaji), "Olmayan görselde temiz hata dönmeli.");

        // Gerçek örnek görsel üzerinde tahmin testi (referans Python çıktısı olan görsel varsa onu kullan)
        string ornekKlasor = @"C:\Users\ilker\source\repos\OtoHasar\OtoHasar\bin\Debug\net10.0-windows\AnalizCiktilari";
        string refFoto = Path.Combine(ornekKlasor, "analiz_20261214_050743.jpg");
        string? testFoto = File.Exists(refFoto)
            ? refFoto
            : (Directory.Exists(ornekKlasor) ? Directory.GetFiles(ornekKlasor, "*.jpg").FirstOrDefault() : null);

        if (testFoto == null)
        {
            testFoto = Path.Combine(kok, "sentetik.jpg");
            using var bmp = new Bitmap(640, 480);
            using (var g = Graphics.FromImage(bmp)) g.Clear(Color.DarkSlateGray);
            GorselServisi.JpegKaydet(bmp, testFoto);
        }

        var sonuc = await yolo.TespitEtAsync(testFoto, 0.25);
        Dogrula(sonuc.Basarili, $"Gerçek ONNX YOLO analizi başarılı olmalı. Hata: {sonuc.HataMesaji}");
        Dogrula(sonuc.SureMs >= 0, "Analiz süresi ölçülmeli.");
        Console.WriteLine($"       ONNX sure: {sonuc.SureMs} ms | tespit: {sonuc.Tespitler.Count}");
        foreach (var t in sonuc.Tespitler)
        {
            Console.WriteLine($"       -> {t.Tur} ({t.Guven:0.0000}) [{t.X:0.0}, {t.Y:0.0}, {t.X + t.W:0.0}, {t.Y + t.H:0.0}]");
        }

        string[] yasakliIng = { "shattered_glass", "broken_lamp", "flat_tire", "dent", "scratch", "crack" };
        foreach (var t in sonuc.Tespitler)
        {
            Dogrula(!yasakliIng.Contains(t.Tur.Trim().ToLowerInvariant()), $"Etiket Türkçeleştirilmemiş: {t.Tur}");
        }
    }

    private static void TestWinFormsSmoke(string kok)
    {
        string dbYolu = Path.Combine(kok, "ui", "otohasar.db");
        Veritabani.Baslat(dbYolu);
        var depo = new VeriDeposu();
        var yolo = new YoloServisi();
        var (_, _, admin) = depo.GirisDogrula("admin", "1234");
        Dogrula(admin != null, "Smoke test için admin gerekli.");

        using (var giris = new GirisForm(depo))
        {
            giris.CreateControl();
            giris.Size = new Size(450, 470);
        }

        using (var ana = new Form1())
        {
            ana.CreateControl();
            ana.Size = new Size(1060, 680);
            ana.Size = new Size(1360, 860);
        }

        using (var yonetim = new AdminKayitlarForm(depo, yolo, admin!))
        {
            yonetim.CreateControl();
            yonetim.Size = new Size(920, 560);
        }

        using var tmpBmp = new Bitmap(100, 100);
        using (var onizleme = new GorselOnizlemeForm("Test", tmpBmp, tmpBmp))
        {
            onizleme.CreateControl();
            onizleme.Size = new Size(800, 600);
        }
    }

    private static void TestDataGridViewSutunTipleri(string kok)
    {
        string dbYolu = Path.Combine(kok, "dgv_regresyon", "otohasar.db");
        Veritabani.Baslat(dbYolu);
        var depo = new VeriDeposu();
        var (_, _, admin) = depo.GirisDogrula("admin", "1234");
        Dogrula(admin != null, "Admin girişi gerekli.");

        // 1. Boş tablo senaryosu
        TabloVeGridDogrula("GecmisGetir (boş)", depo.GecmisGetir(admin!.KullaniciId, true));
        TabloVeGridDogrula("AraclariGetirTablo (boş)", depo.AraclariGetirTablo(admin.KullaniciId, true));
        TabloVeGridDogrula("LoglariGetir (boş)", depo.LoglariGetir());

        // 2. NULL değerli ve dolu satır senaryosu
        var (_, aracId) = depo.AracEkle(admin.KullaniciId, "Fiat", "Doblo", "34 XYZ 99");
        var tespitler = new List<HasarTespit>
        {
            new() { Tur = "Göçük", Konum = "Merkez / Kaporta", Guven = 0.90, X = 10, Y = 10, W = 50, H = 50 }
        };
        var (analizId, _, _) = depo.AnalizKaydet(admin.KullaniciId, true, aracId, null, null, null, "orj.jpg", "isl.jpg", tespitler, 0.25, 420, null);
        depo.LogKaydet("TEST_NULL", "Detay", null, null, null);
        depo.LogKaydet("TEST_DOLU", "Detay 2", admin.KullaniciId, admin.KullaniciAdi, admin.Rol);

        TabloVeGridDogrula("GecmisGetir (dolu + NULL not)", depo.GecmisGetir(admin.KullaniciId, true));
        TabloVeGridDogrula("AraclariGetirTablo (dolu)", depo.AraclariGetirTablo(admin.KullaniciId, true));
        TabloVeGridDogrula("TumKullanicilariGetir (dolu)", depo.TumKullanicilariGetir());
        TabloVeGridDogrula("LoglariGetir (NULL + dolu)", depo.LoglariGetir());
        TabloVeGridDogrula("HasarlariGetirTablo (dolu)", depo.HasarlariGetirTablo(analizId));
    }

    private static void TabloVeGridDogrula(string ad, System.Data.DataTable dt)
    {
        foreach (System.Data.DataColumn col in dt.Columns)
        {
            Dogrula(col.DataType != typeof(byte[]), $"{ad}: '{col.ColumnName}' sütunu byte[] tipinde olmamalı.");
        }

        string? dataError = null;
        using var grid = new DataGridView
        {
            BindingContext = new BindingContext()
        };
        grid.DataError += (s, e) =>
        {
            dataError = e.Exception?.Message ?? "Bilinmeyen DataError";
            e.ThrowException = false;
        };
        Tema.GridStilUygula(grid);
        grid.DataSource = dt;
        grid.CreateControl();

        foreach (DataGridViewColumn col in grid.Columns)
        {
            Dogrula(col is not DataGridViewImageColumn, $"{ad}: '{col.Name}' sütunu DataGridViewImageColumn olmamalı.");
        }

        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;
            foreach (DataGridViewCell cell in row.Cells)
            {
                _ = cell.FormattedValue;
                Dogrula(dataError == null, $"{ad}: Hücre formatlama hatası ({cell.OwningColumn?.Name}): {dataError}");
            }
        }
    }
}
