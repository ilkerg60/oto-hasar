using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace OtoHasar
{
    public static class Veritabani
    {
        private static readonly string DbYolu = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "otohasar.db");
        public static readonly string BaglantiCumlesi = $"Data Source={DbYolu}";

        public static void Baslat()
        {
            using var baglanti = new SqliteConnection(BaglantiCumlesi);
            baglanti.Open();

            const string tabloKomutu = @"
                CREATE TABLE IF NOT EXISTS KULLANICILAR (
                    KullaniciID INTEGER PRIMARY KEY AUTOINCREMENT,
                    AdSoyad TEXT NOT NULL,
                    KullaniciAdi TEXT NOT NULL UNIQUE,
                    Sifre TEXT NOT NULL,
                    Rol TEXT NOT NULL DEFAULT 'Kullanici'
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
                    ToplamHasar INTEGER NOT NULL DEFAULT 0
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
                    Yukseklik REAL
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

                INSERT OR IGNORE INTO KULLANICILAR (AdSoyad, KullaniciAdi, Sifre, Rol)
                VALUES ('Yonetici', 'admin', '1234', 'Admin');";

            using var cmd = new SqliteCommand(tabloKomutu, baglanti);
            cmd.ExecuteNonQuery();
        }
    }
}