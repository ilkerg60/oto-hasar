using System;
using System.Collections.Generic;

namespace OtoHasar.Models
{
    public sealed class KullaniciBilgisi
    {
        public int KullaniciId { get; init; }
        public string AdSoyad { get; init; } = string.Empty;
        public string KullaniciAdi { get; init; } = string.Empty;
        public string Rol { get; init; } = "Kullanici";
        public string? OlusturmaTarihi { get; init; }

        public bool AdminMi => string.Equals(Rol, "Admin", StringComparison.OrdinalIgnoreCase);
    }

    public sealed class AracBilgisi
    {
        public int AracId { get; init; }
        public int KullaniciId { get; init; }
        public string Marka { get; init; } = string.Empty;
        public string Model { get; init; } = string.Empty;
        public string Plaka { get; init; } = string.Empty;
        public int AnalizSayisi { get; init; }
        public string GorunenAd => $"{Marka} {Model} ({Plaka})";
    }

    public sealed class HasarTespit
    {
        public int HasarId { get; set; }
        public string Tur { get; init; } = string.Empty;
        public string Konum { get; init; } = string.Empty;
        public double Guven { get; init; }
        public float X { get; init; }
        public float Y { get; init; }
        public float W { get; init; }
        public float H { get; init; }
    }

    public sealed class AnalizKaydi
    {
        public int AnalizId { get; init; }
        public int KullaniciId { get; init; }
        public int AracId { get; init; }
        public string Plaka { get; init; } = string.Empty;
        public string Arac { get; init; } = string.Empty;
        public string Ekleyen { get; init; } = string.Empty;
        public string Tarih { get; init; } = string.Empty;
        public int ToplamHasar { get; init; }
        public string? Notlar { get; init; }
        public double GuvenEsigi { get; init; } = 0.25;
        public int AnalizSuresiMs { get; init; }
        public string GorselYolu { get; init; } = string.Empty;
        public string? IslenmisGorselYolu { get; init; }
    }

    public sealed class OzetIstatistik
    {
        public int ToplamAnaliz { get; init; }
        public int ToplamHasar { get; init; }
        public int ToplamArac { get; init; }
        public double OrtalamaGuven { get; init; }
        public Dictionary<string, int> HasarDagilimi { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class YoloAnalizSonucu
    {
        public bool Basarili { get; init; }
        public string? HataMesaji { get; init; }
        public List<HasarTespit> Tespitler { get; init; } = new();
        public int SureMs { get; init; }
        public string ModelAdi { get; init; } = "trained.pt";
    }

    public sealed class YoloSistemDurumu
    {
        public bool Hazir { get; init; }
        public string PythonYolu { get; init; } = string.Empty;
        public string UltralyticsSurum { get; init; } = string.Empty;
        public bool ModelVar { get; init; }
        public List<string> Siniflar { get; init; } = new();
        public string Mesaj { get; init; } = string.Empty;
    }

    public sealed class IslemSonucu
    {
        public bool Basarili { get; init; }
        public string Mesaj { get; init; } = string.Empty;

        public static IslemSonucu Tamam(string mesaj = "") => new() { Basarili = true, Mesaj = mesaj };
        public static IslemSonucu Hata(string mesaj) => new() { Basarili = false, Mesaj = mesaj };
    }
}
