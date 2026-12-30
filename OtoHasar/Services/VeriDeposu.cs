using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;
using OtoHasar.Models;

namespace OtoHasar.Services
{
    public sealed class VeriDeposu
    {
        private readonly string? _baglantiCumlesi;

        public VeriDeposu(string? baglantiCumlesi = null)
        {
            _baglantiCumlesi = baglantiCumlesi;
        }

        private SqliteConnection BaglantiAc() => Veritabani.BaglantiAc(_baglantiCumlesi);

        private DataTable TabloGetir(string sql, params (string Ad, object? Deger)[] parametreler)
        {
            using var baglanti = BaglantiAc();
            using var cmd = new SqliteCommand(sql, baglanti);
            foreach (var (ad, deger) in parametreler)
            {
                cmd.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
            }

            using var reader = cmd.ExecuteReader();
            int sutunSayisi = reader.FieldCount;
            var sutunAdlari = new string[sutunSayisi];
            var tespitEdilenTipler = new Type?[sutunSayisi];

            for (int i = 0; i < sutunSayisi; i++)
            {
                sutunAdlari[i] = reader.GetName(i);
            }

            var satirlar = new List<object?[]>();
            while (reader.Read())
            {
                var hucreler = new object?[sutunSayisi];
                for (int i = 0; i < sutunSayisi; i++)
                {
                    if (reader.IsDBNull(i))
                    {
                        hucreler[i] = null;
                        continue;
                    }

                    object val = reader.GetValue(i);
                    hucreler[i] = val;

                    Type t = val.GetType();
                    if (t == typeof(byte[]))
                    {
                        tespitEdilenTipler[i] = typeof(string);
                    }
                    else if (tespitEdilenTipler[i] == null)
                    {
                        tespitEdilenTipler[i] = t;
                    }
                    else if (tespitEdilenTipler[i] != t)
                    {
                        tespitEdilenTipler[i] = typeof(string);
                    }
                }
                satirlar.Add(hucreler);
            }

            var dt = new DataTable();
            for (int i = 0; i < sutunSayisi; i++)
            {
                Type sutunTipi = tespitEdilenTipler[i] ?? typeof(string);
                if (sutunTipi == typeof(byte[]))
                {
                    sutunTipi = typeof(string);
                }
                dt.Columns.Add(sutunAdlari[i], sutunTipi);
            }

            foreach (var hucreler in satirlar)
            {
                var row = dt.NewRow();
                for (int i = 0; i < sutunSayisi; i++)
                {
                    object? val = hucreler[i];
                    if (val == null)
                    {
                        row[i] = DBNull.Value;
                    }
                    else if (dt.Columns[i].DataType == typeof(string))
                    {
                        row[i] = val is byte[] bytes
                            ? System.Text.Encoding.UTF8.GetString(bytes)
                            : (Convert.ToString(val, CultureInfo.InvariantCulture) ?? string.Empty);
                    }
                    else
                    {
                        row[i] = val;
                    }
                }
                dt.Rows.Add(row);
            }

            return dt;
        }

        private static string LikeKacis(string arama)
        {
            return arama
                .Replace("!", "!!")
                .Replace("%", "!%")
                .Replace("_", "!_");
        }

        #region Kimlik ve Kullanıcı İşlemleri

        public (bool Basarili, string Mesaj, KullaniciBilgisi? Kullanici) GirisDogrula(string kullaniciAdi, string sifre)
        {
            string kadi = kullaniciAdi.Trim();
            if (string.IsNullOrWhiteSpace(kadi) || string.IsNullOrWhiteSpace(sifre))
            {
                return (false, "Kullanıcı adı ve şifre girin.", null);
            }

            using var baglanti = BaglantiAc();
            const string sql = @"
                SELECT KullaniciID, AdSoyad, KullaniciAdi, Sifre, Rol, OlusturmaTarihi
                FROM KULLANICILAR
                WHERE LOWER(KullaniciAdi) = LOWER(@kadi)
                LIMIT 1;";

            int id;
            string adSoyad;
            string gercekKadi;
            string kayitliSifre;
            string rol;
            string? olusturmaTarihi;

            using (var cmd = new SqliteCommand(sql, baglanti))
            {
                cmd.Parameters.AddWithValue("@kadi", kadi);
                using var dr = cmd.ExecuteReader();
                if (!dr.Read())
                {
                    return (false, "Kullanıcı adı veya şifre hatalı.", null);
                }

                id = dr.GetInt32(0);
                adSoyad = dr.GetString(1);
                gercekKadi = dr.GetString(2);
                kayitliSifre = dr.IsDBNull(3) ? string.Empty : dr.GetString(3);
                rol = dr.GetString(4);
                olusturmaTarihi = dr.IsDBNull(5) ? null : dr.GetString(5);
            }

            if (!SifreYardimcisi.Dogrula(sifre, kayitliSifre, out bool yukseltmeGerekli))
            {
                return (false, "Kullanıcı adı veya şifre hatalı.", null);
            }

            if (yukseltmeGerekli)
            {
                using var up = new SqliteCommand("UPDATE KULLANICILAR SET Sifre = @Sifre WHERE KullaniciID = @Id;", baglanti);
                up.Parameters.AddWithValue("@Sifre", SifreYardimcisi.Hashle(sifre));
                up.Parameters.AddWithValue("@Id", id);
                up.ExecuteNonQuery();
            }

            var kullanici = new KullaniciBilgisi
            {
                KullaniciId = id,
                AdSoyad = adSoyad,
                KullaniciAdi = gercekKadi,
                Rol = rol,
                OlusturmaTarihi = olusturmaTarihi
            };

            return (true, string.Empty, kullanici);
        }

        public (bool Basarili, string Mesaj, KullaniciBilgisi? Kullanici) KullaniciKaydet(string adSoyad, string kullaniciAdi, string sifre)
        {
            string ad = adSoyad.Trim();
            string kadi = kullaniciAdi.Trim();

            if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(kadi) || string.IsNullOrWhiteSpace(sifre))
            {
                return (false, "Tüm alanları doldurun.", null);
            }

            if (kadi.Length < 3)
            {
                return (false, "Kullanıcı adı en az 3 karakter olmalıdır.", null);
            }

            if (sifre.Length < 4)
            {
                return (false, "Şifre en az 4 karakter olmalıdır.", null);
            }

            using var baglanti = BaglantiAc();

            using (var check = new SqliteCommand(
                "SELECT COUNT(*) FROM KULLANICILAR WHERE LOWER(KullaniciAdi) = LOWER(@kadi);", baglanti))
            {
                check.Parameters.AddWithValue("@kadi", kadi);
                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                {
                    return (false, "Bu kullanıcı adı zaten kullanılıyor.", null);
                }
            }

            string tarih = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            const string ekle = @"
                INSERT INTO KULLANICILAR (AdSoyad, KullaniciAdi, Sifre, Rol, OlusturmaTarihi)
                VALUES (@AdSoyad, @KullaniciAdi, @Sifre, 'Kullanici', @Tarih);
                SELECT last_insert_rowid();";

            int yeniId;
            using (var cmd = new SqliteCommand(ekle, baglanti))
            {
                cmd.Parameters.AddWithValue("@AdSoyad", ad);
                cmd.Parameters.AddWithValue("@KullaniciAdi", kadi);
                cmd.Parameters.AddWithValue("@Sifre", SifreYardimcisi.Hashle(sifre));
                cmd.Parameters.AddWithValue("@Tarih", tarih);
                yeniId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            var kullanici = new KullaniciBilgisi
            {
                KullaniciId = yeniId,
                AdSoyad = ad,
                KullaniciAdi = kadi,
                Rol = "Kullanici",
                OlusturmaTarihi = tarih
            };

            return (true, "Kayıt tamamlandı.", kullanici);
        }

        public IslemSonucu SifreDegistir(int kullaniciId, string eskiSifre, string yeniSifre)
        {
            if (string.IsNullOrWhiteSpace(eskiSifre) || string.IsNullOrWhiteSpace(yeniSifre))
            {
                return IslemSonucu.Hata("Mevcut ve yeni şifreyi girin.");
            }

            if (yeniSifre.Length < 4)
            {
                return IslemSonucu.Hata("Yeni şifre en az 4 karakter olmalıdır.");
            }

            using var baglanti = BaglantiAc();

            string? kayitli;
            using (var oku = new SqliteCommand("SELECT Sifre FROM KULLANICILAR WHERE KullaniciID = @Id;", baglanti))
            {
                oku.Parameters.AddWithValue("@Id", kullaniciId);
                kayitli = oku.ExecuteScalar()?.ToString();
            }

            if (kayitli == null || !SifreYardimcisi.Dogrula(eskiSifre, kayitli, out _))
            {
                return IslemSonucu.Hata("Mevcut şifre yanlış.");
            }

            using var up = new SqliteCommand("UPDATE KULLANICILAR SET Sifre = @YeniSifre WHERE KullaniciID = @Id;", baglanti);
            up.Parameters.AddWithValue("@YeniSifre", SifreYardimcisi.Hashle(yeniSifre));
            up.Parameters.AddWithValue("@Id", kullaniciId);
            up.ExecuteNonQuery();

            return IslemSonucu.Tamam("Şifreniz güncellendi.");
        }

        public IslemSonucu AdSoyadGuncelle(int kullaniciId, string yeniAdSoyad)
        {
            string temiz = yeniAdSoyad.Trim();
            if (temiz.Length < 2)
            {
                return IslemSonucu.Hata("Ad soyad en az 2 karakter olmalıdır.");
            }

            using var baglanti = BaglantiAc();
            using var cmd = new SqliteCommand("UPDATE KULLANICILAR SET AdSoyad = @Ad WHERE KullaniciID = @Id;", baglanti);
            cmd.Parameters.AddWithValue("@Ad", temiz);
            cmd.Parameters.AddWithValue("@Id", kullaniciId);
            int etkilenen = cmd.ExecuteNonQuery();

            return etkilenen > 0
                ? IslemSonucu.Tamam("Profil bilgisi güncellendi.")
                : IslemSonucu.Hata("Kullanıcı bulunamadı.");
        }

        #endregion

        #region Admin Yönetimi ve Loglar

        public DataTable TumKullanicilariGetir()
        {
            const string sql = @"
                SELECT
                    k.KullaniciID,
                    k.AdSoyad,
                    k.KullaniciAdi,
                    k.Rol,
                    COALESCE(k.OlusturmaTarihi, '-') AS OlusturmaTarihi,
                    (SELECT COUNT(*) FROM ANALIZLER a WHERE a.KullaniciID = k.KullaniciID) AS AnalizSayisi
                FROM KULLANICILAR k
                ORDER BY k.KullaniciID ASC;";

            return TabloGetir(sql);
        }

        private static int AdminSayisi(SqliteConnection baglanti, SqliteTransaction? tx = null)
        {
            using var cmd = new SqliteCommand(
                "SELECT COUNT(*) FROM KULLANICILAR WHERE LOWER(Rol) = 'admin';", baglanti, tx);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public IslemSonucu KullaniciRolGuncelle(int hedefId, string yeniRol, int islemYapanId)
        {
            string normalized = string.Equals(yeniRol, "Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "Kullanici";

            using var baglanti = BaglantiAc();
            using var tx = baglanti.BeginTransaction();

            string? mevcutRol;
            using (var oku = new SqliteCommand("SELECT Rol FROM KULLANICILAR WHERE KullaniciID = @Id;", baglanti, tx))
            {
                oku.Parameters.AddWithValue("@Id", hedefId);
                mevcutRol = oku.ExecuteScalar()?.ToString();
            }

            if (mevcutRol == null)
            {
                return IslemSonucu.Hata("Kullanıcı bulunamadı.");
            }

            if (string.Equals(mevcutRol, "Admin", StringComparison.OrdinalIgnoreCase) && normalized != "Admin")
            {
                if (hedefId == islemYapanId)
                {
                    return IslemSonucu.Hata("Kendi yönetici yetkinizi kaldıramazsınız.");
                }

                if (AdminSayisi(baglanti, tx) <= 1)
                {
                    return IslemSonucu.Hata("Sistemde en az bir Admin hesabı kalmalıdır.");
                }
            }

            using (var up = new SqliteCommand("UPDATE KULLANICILAR SET Rol = @Rol WHERE KullaniciID = @Id;", baglanti, tx))
            {
                up.Parameters.AddWithValue("@Rol", normalized);
                up.Parameters.AddWithValue("@Id", hedefId);
                up.ExecuteNonQuery();
            }

            tx.Commit();
            return IslemSonucu.Tamam($"Kullanıcı rolü '{normalized}' olarak güncellendi.");
        }

        public IslemSonucu KullaniciSifreSifirla(int hedefId, string yeniSifre)
        {
            if (string.IsNullOrWhiteSpace(yeniSifre) || yeniSifre.Length < 4)
            {
                return IslemSonucu.Hata("Yeni şifre en az 4 karakter olmalıdır.");
            }

            using var baglanti = BaglantiAc();
            using var cmd = new SqliteCommand("UPDATE KULLANICILAR SET Sifre = @Sifre WHERE KullaniciID = @Id;", baglanti);
            cmd.Parameters.AddWithValue("@Sifre", SifreYardimcisi.Hashle(yeniSifre));
            cmd.Parameters.AddWithValue("@Id", hedefId);

            return cmd.ExecuteNonQuery() > 0
                ? IslemSonucu.Tamam("Kullanıcı şifresi sıfırlandı.")
                : IslemSonucu.Hata("Kullanıcı bulunamadı.");
        }

        public (IslemSonucu Sonuc, List<string?> SilinecekGorseller) KullaniciSil(int hedefId, int islemYapanId)
        {
            var gorseller = new List<string?>();

            if (hedefId == islemYapanId)
            {
                return (IslemSonucu.Hata("Kendi hesabınızı silemezsiniz."), gorseller);
            }

            using var baglanti = BaglantiAc();
            using var tx = baglanti.BeginTransaction();

            string? rol;
            using (var oku = new SqliteCommand("SELECT Rol FROM KULLANICILAR WHERE KullaniciID = @Id;", baglanti, tx))
            {
                oku.Parameters.AddWithValue("@Id", hedefId);
                rol = oku.ExecuteScalar()?.ToString();
            }

            if (rol == null)
            {
                return (IslemSonucu.Hata("Kullanıcı bulunamadı."), gorseller);
            }

            if (string.Equals(rol, "Admin", StringComparison.OrdinalIgnoreCase) && AdminSayisi(baglanti, tx) <= 1)
            {
                return (IslemSonucu.Hata("Sistemdeki son Admin hesabı silinemez."), gorseller);
            }

            using (var cmd = new SqliteCommand(
                "SELECT GorselYolu, IslenmisGorselYolu FROM ANALIZLER WHERE KullaniciID = @Id;", baglanti, tx))
            {
                cmd.Parameters.AddWithValue("@Id", hedefId);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    if (!dr.IsDBNull(0)) gorseller.Add(dr.GetString(0));
                    if (!dr.IsDBNull(1)) gorseller.Add(dr.GetString(1));
                }
            }

            using (var cmd = new SqliteCommand("DELETE FROM ANALIZLER WHERE KullaniciID = @Id;", baglanti, tx))
            {
                cmd.Parameters.AddWithValue("@Id", hedefId);
                cmd.ExecuteNonQuery();
            }

            using (var cmd = new SqliteCommand("DELETE FROM ARACLAR WHERE KullaniciID = @Id;", baglanti, tx))
            {
                cmd.Parameters.AddWithValue("@Id", hedefId);
                cmd.ExecuteNonQuery();
            }

            using (var cmd = new SqliteCommand("DELETE FROM KULLANICILAR WHERE KullaniciID = @Id;", baglanti, tx))
            {
                cmd.Parameters.AddWithValue("@Id", hedefId);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return (IslemSonucu.Tamam("Kullanıcı ve ilişkili kayıtları silindi."), gorseller);
        }

        public void LogKaydet(string islemTuru, string detay, int? kullaniciId = null, string? kullaniciAdi = null, string? rol = null)
        {
            try
            {
                using var baglanti = BaglantiAc();
                const string sql = @"
                    INSERT INTO ISLEM_LOGLARI (KullaniciID, KullaniciAdi, Rol, IslemTuru, Detay, Tarih)
                    VALUES (@KullaniciID, @KullaniciAdi, @Rol, @IslemTuru, @Detay, @Tarih);";

                using var cmd = new SqliteCommand(sql, baglanti);
                cmd.Parameters.AddWithValue("@KullaniciID", (object?)kullaniciId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@KullaniciAdi", (object?)kullaniciAdi ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Rol", (object?)rol ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@IslemTuru", islemTuru);
                cmd.Parameters.AddWithValue("@Detay", detay);
                cmd.Parameters.AddWithValue("@Tarih", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                cmd.ExecuteNonQuery();
            }
            catch
            {
            }
        }

        public DataTable LoglariGetir(string? arama = null, string? islemTuru = null)
        {
            var kosullar = new List<string>();
            var parametreler = new List<(string Ad, object? Deger)>();

            if (!string.IsNullOrWhiteSpace(islemTuru) && !string.Equals(islemTuru, "Tümü", StringComparison.OrdinalIgnoreCase))
            {
                kosullar.Add("IslemTuru = @Tur");
                parametreler.Add(("@Tur", islemTuru));
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                kosullar.Add("(COALESCE(KullaniciAdi, '') LIKE @Ara ESCAPE '!' OR COALESCE(Detay, '') LIKE @Ara ESCAPE '!' OR IslemTuru LIKE @Ara ESCAPE '!')");
                parametreler.Add(("@Ara", $"%{LikeKacis(arama.Trim())}%"));
            }

            string where = kosullar.Count > 0 ? "WHERE " + string.Join(" AND ", kosullar) : string.Empty;
            string sql = $@"
                SELECT LogID, KullaniciID, KullaniciAdi, Rol, IslemTuru, Detay, Tarih
                FROM ISLEM_LOGLARI
                {where}
                ORDER BY LogID DESC;";

            return TabloGetir(sql, parametreler.ToArray());
        }

        public List<string> LogIslemTurleriGetir()
        {
            var liste = new List<string> { "Tümü" };
            using var baglanti = BaglantiAc();
            using var cmd = new SqliteCommand("SELECT DISTINCT IslemTuru FROM ISLEM_LOGLARI ORDER BY IslemTuru ASC;", baglanti);
            using var dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                liste.Add(dr.GetString(0));
            }
            return liste;
        }

        #endregion

        #region Araç İşlemleri

        public DataTable AraclariGetirTablo(int kullaniciId, bool adminMi)
        {
            string where = adminMi ? string.Empty : "WHERE ar.KullaniciID = @KullaniciID";
            string sql = $@"
                SELECT
                    ar.AracID,
                    ar.Marka,
                    ar.Model,
                    ar.Plaka,
                    (ar.Marka || ' ' || ar.Model || ' (' || ar.Plaka || ')') AS AracBilgi,
                    COALESCE(k.KullaniciAdi, '-') AS Ekleyen,
                    (SELECT COUNT(*) FROM ANALIZLER a WHERE a.AracID = ar.AracID) AS AnalizSayisi
                FROM ARACLAR ar
                LEFT JOIN KULLANICILAR k ON ar.KullaniciID = k.KullaniciID
                {where}
                ORDER BY ar.AracID DESC;";

            return adminMi
                ? TabloGetir(sql)
                : TabloGetir(sql, ("@KullaniciID", kullaniciId));
        }

        public List<AracBilgisi> AraclariGetirListe(int kullaniciId, bool adminMi)
        {
            var dt = AraclariGetirTablo(kullaniciId, adminMi);
            var liste = new List<AracBilgisi>(dt.Rows.Count);
            foreach (DataRow row in dt.Rows)
            {
                liste.Add(new AracBilgisi
                {
                    AracId = Convert.ToInt32(row["AracID"]),
                    Marka = row["Marka"]?.ToString() ?? string.Empty,
                    Model = row["Model"]?.ToString() ?? string.Empty,
                    Plaka = row["Plaka"]?.ToString() ?? string.Empty,
                    AnalizSayisi = Convert.ToInt32(row["AnalizSayisi"])
                });
            }
            return liste;
        }

        public (IslemSonucu Sonuc, int AracId) AracEkle(int kullaniciId, string marka, string model, string plaka)
        {
            string temizMarka = marka.Trim();
            string temizModel = model.Trim();
            string temizPlaka = GorselServisi.PlakaBicimlendir(plaka);

            if (string.IsNullOrWhiteSpace(temizMarka) || string.IsNullOrWhiteSpace(temizModel) || string.IsNullOrWhiteSpace(temizPlaka))
            {
                return (IslemSonucu.Hata("Marka, model ve plaka alanlarının tamamını girin."), 0);
            }

            using var baglanti = BaglantiAc();

            using (var check = new SqliteCommand(
                "SELECT AracID FROM ARACLAR WHERE UPPER(TRIM(Plaka)) = @Plaka AND KullaniciID = @KullaniciID LIMIT 1;", baglanti))
            {
                check.Parameters.AddWithValue("@Plaka", temizPlaka);
                check.Parameters.AddWithValue("@KullaniciID", kullaniciId);
                object? mevcut = check.ExecuteScalar();
                if (mevcut != null && mevcut != DBNull.Value)
                {
                    return (IslemSonucu.Hata($"'{temizPlaka}' plakalı araç zaten kayıtlı."), Convert.ToInt32(mevcut));
                }
            }

            const string sql = @"
                INSERT INTO ARACLAR (KullaniciID, Marka, Model, Plaka)
                VALUES (@KullaniciID, @Marka, @Model, @Plaka);
                SELECT last_insert_rowid();";

            using var cmd = new SqliteCommand(sql, baglanti);
            cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
            cmd.Parameters.AddWithValue("@Marka", temizMarka);
            cmd.Parameters.AddWithValue("@Model", temizModel);
            cmd.Parameters.AddWithValue("@Plaka", temizPlaka);

            int yeniId = Convert.ToInt32(cmd.ExecuteScalar());
            return (IslemSonucu.Tamam($"Araç eklendi: {temizMarka} {temizModel} ({temizPlaka})"), yeniId);
        }

        public IslemSonucu AracGuncelle(int aracId, int kullaniciId, bool adminMi, string marka, string model, string plaka)
        {
            string temizMarka = marka.Trim();
            string temizModel = model.Trim();
            string temizPlaka = GorselServisi.PlakaBicimlendir(plaka);

            if (string.IsNullOrWhiteSpace(temizMarka) || string.IsNullOrWhiteSpace(temizModel) || string.IsNullOrWhiteSpace(temizPlaka))
            {
                return IslemSonucu.Hata("Marka, model ve plaka boş bırakılamaz.");
            }

            using var baglanti = BaglantiAc();
            string sql = adminMi
                ? "UPDATE ARACLAR SET Marka = @Marka, Model = @Model, Plaka = @Plaka WHERE AracID = @AracID;"
                : "UPDATE ARACLAR SET Marka = @Marka, Model = @Model, Plaka = @Plaka WHERE AracID = @AracID AND KullaniciID = @KullaniciID;";

            using var cmd = new SqliteCommand(sql, baglanti);
            cmd.Parameters.AddWithValue("@Marka", temizMarka);
            cmd.Parameters.AddWithValue("@Model", temizModel);
            cmd.Parameters.AddWithValue("@Plaka", temizPlaka);
            cmd.Parameters.AddWithValue("@AracID", aracId);
            if (!adminMi)
            {
                cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
            }

            return cmd.ExecuteNonQuery() > 0
                ? IslemSonucu.Tamam("Araç bilgileri güncellendi.")
                : IslemSonucu.Hata("Araç bulunamadı veya düzenleme yetkiniz yok.");
        }

        public IslemSonucu AracSil(int aracId, int kullaniciId, bool adminMi)
        {
            using var baglanti = BaglantiAc();

            using (var check = new SqliteCommand("SELECT COUNT(*) FROM ANALIZLER WHERE AracID = @AracID;", baglanti))
            {
                check.Parameters.AddWithValue("@AracID", aracId);
                int analizSayisi = Convert.ToInt32(check.ExecuteScalar());
                if (analizSayisi > 0)
                {
                    return IslemSonucu.Hata($"Bu araca bağlı {analizSayisi} analiz kaydı var. Önce analiz kayıtları silinmelidir.");
                }
            }

            string sql = adminMi
                ? "DELETE FROM ARACLAR WHERE AracID = @AracID;"
                : "DELETE FROM ARACLAR WHERE AracID = @AracID AND KullaniciID = @KullaniciID;";

            using var cmd = new SqliteCommand(sql, baglanti);
            cmd.Parameters.AddWithValue("@AracID", aracId);
            if (!adminMi)
            {
                cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
            }

            return cmd.ExecuteNonQuery() > 0
                ? IslemSonucu.Tamam("Araç silindi.")
                : IslemSonucu.Hata("Araç bulunamadı veya silme yetkiniz yok.");
        }

        private static int AracBulVeyaEkle(
            SqliteConnection baglanti,
            SqliteTransaction tx,
            int kullaniciId,
            bool adminMi,
            int? seciliAracId,
            string? marka,
            string? model,
            string? plaka,
            out string aracOzeti)
        {
            string temizMarka = (marka ?? string.Empty).Trim();
            string temizModel = (model ?? string.Empty).Trim();
            string temizPlaka = GorselServisi.PlakaBicimlendir(plaka);

            if (!string.IsNullOrWhiteSpace(temizMarka) || !string.IsNullOrWhiteSpace(temizModel) || !string.IsNullOrWhiteSpace(temizPlaka))
            {
                if (string.IsNullOrWhiteSpace(temizMarka) || string.IsNullOrWhiteSpace(temizModel) || string.IsNullOrWhiteSpace(temizPlaka))
                {
                    throw new InvalidOperationException("Marka, model ve plakanın tamamını girin.");
                }

                const string bulSql = @"
                    SELECT AracID
                    FROM ARACLAR
                    WHERE UPPER(TRIM(Plaka)) = @Plaka
                      AND (@AdminMi = 1 OR KullaniciID = @KullaniciID)
                    ORDER BY AracID DESC
                    LIMIT 1;";

                using (var bulCmd = new SqliteCommand(bulSql, baglanti, tx))
                {
                    bulCmd.Parameters.AddWithValue("@Plaka", temizPlaka);
                    bulCmd.Parameters.AddWithValue("@AdminMi", adminMi ? 1 : 0);
                    bulCmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);

                    object? mevcutId = bulCmd.ExecuteScalar();
                    if (mevcutId != null && mevcutId != DBNull.Value)
                    {
                        int id = Convert.ToInt32(mevcutId);
                        using var guncelleCmd = new SqliteCommand(
                            "UPDATE ARACLAR SET Marka = @Marka, Model = @Model, Plaka = @Plaka WHERE AracID = @AracID;",
                            baglanti, tx);
                        guncelleCmd.Parameters.AddWithValue("@Marka", temizMarka);
                        guncelleCmd.Parameters.AddWithValue("@Model", temizModel);
                        guncelleCmd.Parameters.AddWithValue("@Plaka", temizPlaka);
                        guncelleCmd.Parameters.AddWithValue("@AracID", id);
                        guncelleCmd.ExecuteNonQuery();

                        aracOzeti = $"{temizMarka} {temizModel} ({temizPlaka})";
                        return id;
                    }
                }

                const string ekleSql = @"
                    INSERT INTO ARACLAR (KullaniciID, Marka, Model, Plaka)
                    VALUES (@KullaniciID, @Marka, @Model, @Plaka);
                    SELECT last_insert_rowid();";

                using var ekleCmd = new SqliteCommand(ekleSql, baglanti, tx);
                ekleCmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
                ekleCmd.Parameters.AddWithValue("@Marka", temizMarka);
                ekleCmd.Parameters.AddWithValue("@Model", temizModel);
                ekleCmd.Parameters.AddWithValue("@Plaka", temizPlaka);
                int yeniId = Convert.ToInt32(ekleCmd.ExecuteScalar());

                aracOzeti = $"{temizMarka} {temizModel} ({temizPlaka})";
                return yeniId;
            }

            if (!seciliAracId.HasValue || seciliAracId.Value <= 0)
            {
                throw new InvalidOperationException("Marka, model ve plaka girin veya listeden bir araç seçin.");
            }

            using (var oku = new SqliteCommand(
                "SELECT (Marka || ' ' || Model || ' (' || Plaka || ')') FROM ARACLAR WHERE AracID = @Id;",
                baglanti, tx))
            {
                oku.Parameters.AddWithValue("@Id", seciliAracId.Value);
                aracOzeti = oku.ExecuteScalar()?.ToString() ?? $"Araç #{seciliAracId.Value}";
            }

            return seciliAracId.Value;
        }

        #endregion

        #region Analiz ve Hasar İşlemleri

        public (int AnalizId, int AracId, string AracOzeti) AnalizKaydet(
            int kullaniciId,
            bool adminMi,
            int? seciliAracId,
            string? marka,
            string? model,
            string? plaka,
            string orijinalYol,
            string islenmisYol,
            IReadOnlyList<HasarTespit> tespitler,
            double guvenEsigi,
            int analizSuresiMs,
            string? notlar)
        {
            using var baglanti = BaglantiAc();
            using var tx = baglanti.BeginTransaction();

            int aracId = AracBulVeyaEkle(baglanti, tx, kullaniciId, adminMi, seciliAracId, marka, model, plaka, out string aracOzeti);

            const string analizSql = @"
                INSERT INTO ANALIZLER (KullaniciID, AracID, Tarih, GorselYolu, IslenmisGorselYolu, ToplamHasar, Notlar, GuvenEsigi, AnalizSuresiMs)
                VALUES (@KullaniciID, @AracID, @Tarih, @GorselYolu, @IslenmisGorselYolu, @ToplamHasar, @Notlar, @GuvenEsigi, @AnalizSuresiMs);
                SELECT last_insert_rowid();";

            int yeniAnalizId;
            using (var cmd = new SqliteCommand(analizSql, baglanti, tx))
            {
                cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
                cmd.Parameters.AddWithValue("@AracID", aracId);
                cmd.Parameters.AddWithValue("@Tarih", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("@GorselYolu", Veritabani.GoreceliYolYap(orijinalYol));
                cmd.Parameters.AddWithValue("@IslenmisGorselYolu", Veritabani.GoreceliYolYap(islenmisYol));
                cmd.Parameters.AddWithValue("@ToplamHasar", tespitler.Count);
                cmd.Parameters.AddWithValue("@Notlar", string.IsNullOrWhiteSpace(notlar) ? DBNull.Value : notlar.Trim());
                cmd.Parameters.AddWithValue("@GuvenEsigi", Math.Round(guvenEsigi, 2));
                cmd.Parameters.AddWithValue("@AnalizSuresiMs", analizSuresiMs);
                yeniAnalizId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            const string hasarSql = @"
                INSERT INTO HASARLAR (AnalizID, HasarTuru, Konum, GuvenOrani, X, Y, Genislik, Yukseklik)
                VALUES (@AnalizID, @HasarTuru, @Konum, @GuvenOrani, @X, @Y, @Genislik, @Yukseklik);";

            foreach (var t in tespitler)
            {
                using var cmd = new SqliteCommand(hasarSql, baglanti, tx);
                cmd.Parameters.AddWithValue("@AnalizID", yeniAnalizId);
                cmd.Parameters.AddWithValue("@HasarTuru", t.Tur);
                cmd.Parameters.AddWithValue("@Konum", t.Konum);
                cmd.Parameters.AddWithValue("@GuvenOrani", t.Guven);
                cmd.Parameters.AddWithValue("@X", t.X);
                cmd.Parameters.AddWithValue("@Y", t.Y);
                cmd.Parameters.AddWithValue("@Genislik", t.W);
                cmd.Parameters.AddWithValue("@Yukseklik", t.H);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return (yeniAnalizId, aracId, aracOzeti);
        }

        public IslemSonucu AnalizNotGuncelle(int analizId, int kullaniciId, bool adminMi, string? notlar)
        {
            using var baglanti = BaglantiAc();
            string sql = adminMi
                ? "UPDATE ANALIZLER SET Notlar = @Notlar WHERE AnalizID = @Id;"
                : "UPDATE ANALIZLER SET Notlar = @Notlar WHERE AnalizID = @Id AND KullaniciID = @KullaniciID;";

            using var cmd = new SqliteCommand(sql, baglanti);
            cmd.Parameters.AddWithValue("@Notlar", string.IsNullOrWhiteSpace(notlar) ? DBNull.Value : notlar.Trim());
            cmd.Parameters.AddWithValue("@Id", analizId);
            if (!adminMi)
            {
                cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
            }

            return cmd.ExecuteNonQuery() > 0
                ? IslemSonucu.Tamam("Analiz notu kaydedildi.")
                : IslemSonucu.Hata("Analiz bulunamadı veya düzenleme yetkiniz yok.");
        }

        public DataTable GecmisGetir(int kullaniciId, bool adminMi, string? arama = null, string? hasarFiltre = null)
        {
            var kosullar = new List<string>();
            var parametreler = new List<(string Ad, object? Deger)>();

            if (!adminMi)
            {
                kosullar.Add("a.KullaniciID = @KullaniciID");
                parametreler.Add(("@KullaniciID", kullaniciId));
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string desen = $"%{LikeKacis(arama.Trim())}%";
                kosullar.Add("(ar.Plaka LIKE @Ara ESCAPE '!' OR (ar.Marka || ' ' || ar.Model) LIKE @Ara ESCAPE '!' OR k.KullaniciAdi LIKE @Ara ESCAPE '!' OR COALESCE(a.Notlar, '') LIKE @Ara ESCAPE '!')");
                parametreler.Add(("@Ara", desen));
            }

            if (string.Equals(hasarFiltre, "Hasarlı", StringComparison.OrdinalIgnoreCase))
            {
                kosullar.Add("a.ToplamHasar > 0");
            }
            else if (string.Equals(hasarFiltre, "Hasarsız", StringComparison.OrdinalIgnoreCase))
            {
                kosullar.Add("a.ToplamHasar = 0");
            }

            string where = kosullar.Count > 0 ? "WHERE " + string.Join(" AND ", kosullar) : string.Empty;
            string sql = $@"
                SELECT
                    a.AnalizID,
                    ar.Plaka,
                    (ar.Marka || ' ' || ar.Model) AS Arac,
                    k.KullaniciAdi AS Ekleyen,
                    a.Tarih,
                    a.ToplamHasar,
                    a.GuvenEsigi,
                    a.AnalizSuresiMs,
                    COALESCE(a.Notlar, '') AS Notlar,
                    a.GorselYolu,
                    a.IslenmisGorselYolu
                FROM ANALIZLER a
                INNER JOIN ARACLAR ar ON a.AracID = ar.AracID
                INNER JOIN KULLANICILAR k ON a.KullaniciID = k.KullaniciID
                {where}
                ORDER BY a.AnalizID DESC;";

            return TabloGetir(sql, parametreler.ToArray());
        }

        public AnalizKaydi? AnalizGetir(int analizId)
        {
            const string sql = @"
                SELECT
                    a.AnalizID, a.KullaniciID, a.AracID,
                    ar.Plaka, (ar.Marka || ' ' || ar.Model) AS Arac,
                    k.KullaniciAdi AS Ekleyen,
                    a.Tarih, a.ToplamHasar, COALESCE(a.Notlar, ''),
                    a.GuvenEsigi, a.AnalizSuresiMs,
                    a.GorselYolu, a.IslenmisGorselYolu
                FROM ANALIZLER a
                INNER JOIN ARACLAR ar ON a.AracID = ar.AracID
                INNER JOIN KULLANICILAR k ON a.KullaniciID = k.KullaniciID
                WHERE a.AnalizID = @Id
                LIMIT 1;";

            using var baglanti = BaglantiAc();
            using var cmd = new SqliteCommand(sql, baglanti);
            cmd.Parameters.AddWithValue("@Id", analizId);
            using var dr = cmd.ExecuteReader();
            if (!dr.Read())
            {
                return null;
            }

            return new AnalizKaydi
            {
                AnalizId = dr.GetInt32(0),
                KullaniciId = dr.GetInt32(1),
                AracId = dr.GetInt32(2),
                Plaka = dr.GetString(3),
                Arac = dr.GetString(4),
                Ekleyen = dr.GetString(5),
                Tarih = dr.GetString(6),
                ToplamHasar = dr.GetInt32(7),
                Notlar = dr.GetString(8),
                GuvenEsigi = dr.IsDBNull(9) ? 0.25 : dr.GetDouble(9),
                AnalizSuresiMs = dr.IsDBNull(10) ? 0 : dr.GetInt32(10),
                GorselYolu = dr.GetString(11),
                IslenmisGorselYolu = dr.IsDBNull(12) ? null : dr.GetString(12)
            };
        }

        public DataTable HasarlariGetirTablo(int analizId)
        {
            const string sql = @"
                SELECT HasarTuru, Konum, GuvenOrani
                FROM HASARLAR
                WHERE AnalizID = @AnalizID
                ORDER BY GuvenOrani DESC, HasarID ASC;";

            var dt = TabloGetir(sql, ("@AnalizID", analizId));
            var sira = new DataColumn("HasarID", typeof(int));
            dt.Columns.Add(sira);
            sira.SetOrdinal(0);
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                dt.Rows[i]["HasarID"] = i + 1;
            }
            return dt;
        }

        public List<HasarTespit> HasarlariGetirListe(int analizId)
        {
            var liste = new List<HasarTespit>();
            using var baglanti = BaglantiAc();
            const string sql = @"
                SELECT HasarTuru, COALESCE(Konum, ''), GuvenOrani, COALESCE(X, 0), COALESCE(Y, 0), COALESCE(Genislik, 0), COALESCE(Yukseklik, 0)
                FROM HASARLAR
                WHERE AnalizID = @AnalizID
                ORDER BY GuvenOrani DESC, HasarID ASC;";

            using var cmd = new SqliteCommand(sql, baglanti);
            cmd.Parameters.AddWithValue("@AnalizID", analizId);
            using var dr = cmd.ExecuteReader();
            int i = 1;
            while (dr.Read())
            {
                liste.Add(new HasarTespit
                {
                    HasarId = i++,
                    Tur = dr.GetString(0),
                    Konum = dr.GetString(1),
                    Guven = dr.GetDouble(2),
                    X = (float)dr.GetDouble(3),
                    Y = (float)dr.GetDouble(4),
                    W = (float)dr.GetDouble(5),
                    H = (float)dr.GetDouble(6)
                });
            }
            return liste;
        }

        public (bool Silindi, List<string?> GorselYollari) AnalizSil(int analizId)
        {
            var gorseller = new List<string?>();
            using var baglanti = BaglantiAc();
            using var tx = baglanti.BeginTransaction();

            using (var oku = new SqliteCommand(
                "SELECT GorselYolu, IslenmisGorselYolu FROM ANALIZLER WHERE AnalizID = @Id;", baglanti, tx))
            {
                oku.Parameters.AddWithValue("@Id", analizId);
                using var dr = oku.ExecuteReader();
                if (dr.Read())
                {
                    if (!dr.IsDBNull(0)) gorseller.Add(dr.GetString(0));
                    if (!dr.IsDBNull(1)) gorseller.Add(dr.GetString(1));
                }
            }

            // FK ON DELETE CASCADE hasarları otomatik siler; yine de güvenlik için doğrudan da siliyoruz
            using (var silHasar = new SqliteCommand("DELETE FROM HASARLAR WHERE AnalizID = @Id;", baglanti, tx))
            {
                silHasar.Parameters.AddWithValue("@Id", analizId);
                silHasar.ExecuteNonQuery();
            }

            int silinen;
            using (var silAnaliz = new SqliteCommand("DELETE FROM ANALIZLER WHERE AnalizID = @Id;", baglanti, tx))
            {
                silAnaliz.Parameters.AddWithValue("@Id", analizId);
                silinen = silAnaliz.ExecuteNonQuery();
            }

            tx.Commit();
            return (silinen > 0, gorseller);
        }

        public List<string?> GecmisTemizle()
        {
            var gorseller = new List<string?>();
            using var baglanti = BaglantiAc();
            using var tx = baglanti.BeginTransaction();

            using (var oku = new SqliteCommand("SELECT GorselYolu, IslenmisGorselYolu FROM ANALIZLER;", baglanti, tx))
            using (var dr = oku.ExecuteReader())
            {
                while (dr.Read())
                {
                    if (!dr.IsDBNull(0)) gorseller.Add(dr.GetString(0));
                    if (!dr.IsDBNull(1)) gorseller.Add(dr.GetString(1));
                }
            }

            const string sql = @"
                DELETE FROM HASARLAR;
                DELETE FROM ANALIZLER;
                DELETE FROM ARACLAR;
                DELETE FROM sqlite_sequence WHERE name IN ('HASARLAR', 'ANALIZLER', 'ARACLAR');";

            using (var cmd = new SqliteCommand(sql, baglanti, tx))
            {
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return gorseller;
        }

        public OzetIstatistik OzetIstatistikGetir(int kullaniciId, bool adminMi)
        {
            int toplamAnaliz = 0;
            int toplamHasar = 0;
            int toplamArac = 0;
            double ortGuven = 0;
            var dagilim = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            using var baglanti = BaglantiAc();

            string analizSql = adminMi
                ? "SELECT COUNT(*), COALESCE(SUM(ToplamHasar), 0) FROM ANALIZLER;"
                : "SELECT COUNT(*), COALESCE(SUM(ToplamHasar), 0) FROM ANALIZLER WHERE KullaniciID = @KullaniciID;";

            using (var cmd = new SqliteCommand(analizSql, baglanti))
            {
                if (!adminMi) cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    toplamAnaliz = Convert.ToInt32(dr.GetValue(0));
                    toplamHasar = Convert.ToInt32(dr.GetValue(1));
                }
            }

            string aracSql = adminMi
                ? "SELECT COUNT(*) FROM ARACLAR;"
                : "SELECT COUNT(*) FROM ARACLAR WHERE KullaniciID = @KullaniciID;";

            using (var cmd = new SqliteCommand(aracSql, baglanti))
            {
                if (!adminMi) cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
                toplamArac = Convert.ToInt32(cmd.ExecuteScalar());
            }

            string guvenSql = adminMi
                ? "SELECT COALESCE(AVG(GuvenOrani), 0) FROM HASARLAR;"
                : @"SELECT COALESCE(AVG(h.GuvenOrani), 0)
                    FROM HASARLAR h
                    INNER JOIN ANALIZLER a ON h.AnalizID = a.AnalizID
                    WHERE a.KullaniciID = @KullaniciID;";

            using (var cmd = new SqliteCommand(guvenSql, baglanti))
            {
                if (!adminMi) cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
                ortGuven = Convert.ToDouble(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            string dagilimSql = adminMi
                ? @"SELECT HasarTuru, COUNT(*) AS Adet
                    FROM HASARLAR
                    GROUP BY HasarTuru
                    ORDER BY Adet DESC;"
                : @"SELECT h.HasarTuru, COUNT(*) AS Adet
                    FROM HASARLAR h
                    INNER JOIN ANALIZLER a ON h.AnalizID = a.AnalizID
                    WHERE a.KullaniciID = @KullaniciID
                    GROUP BY h.HasarTuru
                    ORDER BY Adet DESC;";

            using (var cmd = new SqliteCommand(dagilimSql, baglanti))
            {
                if (!adminMi) cmd.Parameters.AddWithValue("@KullaniciID", kullaniciId);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    string tur = dr.GetString(0);
                    int adet = Convert.ToInt32(dr.GetValue(1));
                    dagilim[tur] = adet;
                }
            }

            return new OzetIstatistik
            {
                ToplamAnaliz = toplamAnaliz,
                ToplamHasar = toplamHasar,
                ToplamArac = toplamArac,
                OrtalamaGuven = ortGuven,
                HasarDagilimi = dagilim
            };
        }

        #endregion
    }
}
