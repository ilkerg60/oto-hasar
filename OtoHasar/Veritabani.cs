using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;
using OtoHasar.Services;

namespace OtoHasar
{
    public static class Veritabani
    {
        public static string TabanKlasor { get; private set; } = AppDomain.CurrentDomain.BaseDirectory;
        public static string DbYolu { get; private set; } = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "otohasar.db");
        public static string BaglantiCumlesi { get; private set; } = $"Data Source={DbYolu}";

        public static string AnalizCiktilariKlasoru => Path.Combine(TabanKlasor, "AnalizCiktilari");

        public static SqliteConnection BaglantiAc(string? ozelBaglanti = null)
        {
            var baglanti = new SqliteConnection(ozelBaglanti ?? BaglantiCumlesi);
            baglanti.Open();

            using var pragma = new SqliteCommand(
                "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA busy_timeout = 5000;",
                baglanti);
            pragma.ExecuteNonQuery();

            return baglanti;
        }

        public static void Baslat(string? ozelDbYolu = null)
        {
            if (!string.IsNullOrWhiteSpace(ozelDbYolu))
            {
                string tamYol = Path.GetFullPath(ozelDbYolu);
                string? klasor = Path.GetDirectoryName(tamYol);
                if (!string.IsNullOrWhiteSpace(klasor))
                {
                    Directory.CreateDirectory(klasor);
                    TabanKlasor = klasor;
                }
                DbYolu = tamYol;
                BaglantiCumlesi = $"Data Source={DbYolu}";
            }
            else
            {
                TabanKlasor = AppDomain.CurrentDomain.BaseDirectory;
                DbYolu = Path.Combine(TabanKlasor, "otohasar.db");
                BaglantiCumlesi = $"Data Source={DbYolu}";
            }

            Directory.CreateDirectory(AnalizCiktilariKlasoru);

            using var baglanti = BaglantiAc();

            const string tabloKomutu = @"
                CREATE TABLE IF NOT EXISTS KULLANICILAR (
                    KullaniciID INTEGER PRIMARY KEY AUTOINCREMENT,
                    AdSoyad TEXT NOT NULL,
                    KullaniciAdi TEXT NOT NULL UNIQUE,
                    Sifre TEXT NOT NULL,
                    Rol TEXT NOT NULL DEFAULT 'Kullanici',
                    OlusturmaTarihi TEXT
                );

                CREATE TABLE IF NOT EXISTS ARACLAR (
                    AracID INTEGER PRIMARY KEY AUTOINCREMENT,
                    KullaniciID INTEGER NOT NULL,
                    Marka TEXT NOT NULL,
                    Model TEXT NOT NULL,
                    Plaka TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS ANALIZLER (
                    AnalizID INTEGER PRIMARY KEY AUTOINCREMENT,
                    KullaniciID INTEGER NOT NULL,
                    AracID INTEGER NOT NULL,
                    Tarih TEXT NOT NULL,
                    GorselYolu TEXT NOT NULL,
                    IslenmisGorselYolu TEXT,
                    ToplamHasar INTEGER NOT NULL DEFAULT 0,
                    Notlar TEXT,
                    GuvenEsigi REAL NOT NULL DEFAULT 0.25,
                    AnalizSuresiMs INTEGER NOT NULL DEFAULT 0
                );

                CREATE TABLE IF NOT EXISTS HASARLAR (
                    HasarID INTEGER PRIMARY KEY AUTOINCREMENT,
                    AnalizID INTEGER NOT NULL,
                    HasarTuru TEXT NOT NULL,
                    Konum TEXT,
                    GuvenOrani REAL NOT NULL,
                    X REAL,
                    Y REAL,
                    Genislik REAL,
                    Yukseklik REAL,
                    FOREIGN KEY (AnalizID) REFERENCES ANALIZLER(AnalizID) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS ISLEM_LOGLARI (
                    LogID INTEGER PRIMARY KEY AUTOINCREMENT,
                    KullaniciID INTEGER,
                    KullaniciAdi TEXT,
                    Rol TEXT,
                    IslemTuru TEXT NOT NULL,
                    Detay TEXT,
                    Tarih TEXT NOT NULL
                );

                CREATE INDEX IF NOT EXISTS IX_ARACLAR_KullaniciID ON ARACLAR(KullaniciID);
                CREATE INDEX IF NOT EXISTS IX_ANALIZLER_KullaniciID ON ANALIZLER(KullaniciID);
                CREATE INDEX IF NOT EXISTS IX_ANALIZLER_AracID ON ANALIZLER(AracID);
                CREATE INDEX IF NOT EXISTS IX_HASARLAR_AnalizID ON HASARLAR(AnalizID);
                CREATE INDEX IF NOT EXISTS IX_LOGLAR_Tarih ON ISLEM_LOGLARI(Tarih);";

            using (var cmd = new SqliteCommand(tabloKomutu, baglanti))
            {
                cmd.ExecuteNonQuery();
            }

            SutunYoksaEkle(baglanti, "KULLANICILAR", "OlusturmaTarihi", "TEXT");
            SutunYoksaEkle(baglanti, "ANALIZLER", "Notlar", "TEXT");
            SutunYoksaEkle(baglanti, "ANALIZLER", "GuvenEsigi", "REAL NOT NULL DEFAULT 0.25");
            SutunYoksaEkle(baglanti, "ANALIZLER", "AnalizSuresiMs", "INTEGER NOT NULL DEFAULT 0");

            VarsayilanAdminEkle(baglanti);
            EskiSifreleriYukselt(baglanti);
        }

        private static void SutunYoksaEkle(SqliteConnection baglanti, string tablo, string sutun, string tipTanimi)
        {
            var mevcut = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = new SqliteCommand($"PRAGMA table_info({tablo});", baglanti))
            using (var dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    mevcut.Add(dr.GetString(1));
                }
            }

            if (!mevcut.Contains(sutun))
            {
                using var alter = new SqliteCommand($"ALTER TABLE {tablo} ADD COLUMN {sutun} {tipTanimi};", baglanti);
                alter.ExecuteNonQuery();
            }
        }

        private static void VarsayilanAdminEkle(SqliteConnection baglanti)
        {
            const string sql = @"
                INSERT OR IGNORE INTO KULLANICILAR (AdSoyad, KullaniciAdi, Sifre, Rol, OlusturmaTarihi)
                VALUES ('Yönetici', 'admin', @Sifre, 'Admin', @Tarih);";

            using var cmd = new SqliteCommand(sql, baglanti);
            cmd.Parameters.AddWithValue("@Sifre", SifreYardimcisi.Hashle("1234"));
            cmd.Parameters.AddWithValue("@Tarih", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.ExecuteNonQuery();
        }

        private static void EskiSifreleriYukselt(SqliteConnection baglanti)
        {
            var yukseltilecekler = new List<(int Id, string Sifre)>();

            using (var cmd = new SqliteCommand("SELECT KullaniciID, Sifre FROM KULLANICILAR;", baglanti))
            using (var dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    int id = dr.GetInt32(0);
                    string sifre = dr.IsDBNull(1) ? string.Empty : dr.GetString(1);
                    if (!SifreYardimcisi.HashliMi(sifre) && !string.IsNullOrEmpty(sifre))
                    {
                        yukseltilecekler.Add((id, sifre));
                    }
                }
            }

            if (yukseltilecekler.Count == 0)
            {
                return;
            }

            using var tx = baglanti.BeginTransaction();
            foreach (var (id, sifre) in yukseltilecekler)
            {
                using var update = new SqliteCommand(
                    "UPDATE KULLANICILAR SET Sifre = @Sifre WHERE KullaniciID = @Id;",
                    baglanti,
                    tx);
                update.Parameters.AddWithValue("@Sifre", SifreYardimcisi.Hashle(sifre));
                update.Parameters.AddWithValue("@Id", id);
                update.ExecuteNonQuery();
            }
            tx.Commit();
        }

        public static string GoreceliYolYap(string tamYol)
        {
            if (string.IsNullOrWhiteSpace(tamYol))
            {
                return string.Empty;
            }

            try
            {
                string tam = Path.GetFullPath(tamYol);
                string taban = Path.GetFullPath(TabanKlasor);
                if (!taban.EndsWith(Path.DirectorySeparatorChar))
                {
                    taban += Path.DirectorySeparatorChar;
                }

                if (tam.StartsWith(taban, StringComparison.OrdinalIgnoreCase))
                {
                    return Path.GetRelativePath(TabanKlasor, tam);
                }

                return tam;
            }
            catch
            {
                return tamYol;
            }
        }

        public static string? TamYolCoz(string? kayitliYol)
        {
            if (string.IsNullOrWhiteSpace(kayitliYol))
            {
                return null;
            }

            try
            {
                if (Path.IsPathRooted(kayitliYol))
                {
                    return kayitliYol;
                }

                return Path.GetFullPath(Path.Combine(TabanKlasor, kayitliYol));
            }
            catch
            {
                return kayitliYol;
            }
        }
    }
}
