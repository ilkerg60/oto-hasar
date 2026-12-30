using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using OtoHasar.Models;

namespace OtoHasar.Services
{
    public static class RaporServisi
    {
        private static string CsvAlanKacis(object? deger)
        {
            string metin = deger?.ToString() ?? string.Empty;
            if (metin.Contains(';') || metin.Contains('"') || metin.Contains('\n') || metin.Contains('\r'))
            {
                return "\"" + metin.Replace("\"", "\"\"") + "\"";
            }
            return metin;
        }

        private static string RenkHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        public static string TxtRaporOlustur(AnalizKaydi analiz, IReadOnlyList<HasarTespit> hasarlar)
        {
            var (seviye, _, aciklama) = GorselServisi.HasarSeviyesiHesapla(hasarlar);

            var sb = new StringBuilder();
            sb.AppendLine("============================================================");
            sb.AppendLine("                  OTOHASAR ANALİZ RAPORU");
            sb.AppendLine("============================================================");
            sb.AppendLine($"Analiz No       : #{analiz.AnalizId}");
            sb.AppendLine($"Araç            : {analiz.Arac}");
            sb.AppendLine($"Plaka           : {analiz.Plaka}");
            sb.AppendLine($"Ekleyen         : {analiz.Ekleyen}");
            sb.AppendLine($"Tarih           : {analiz.Tarih}");
            sb.AppendLine($"Analiz Süresi   : {analiz.AnalizSuresiMs} ms");
            sb.AppendLine($"Hasar Sayısı    : {hasarlar.Count}");
            sb.AppendLine($"Hasar Seviyesi  : {seviye} ({aciklama})");
            if (!string.IsNullOrWhiteSpace(analiz.Notlar))
            {
                sb.AppendLine($"Notlar          : {analiz.Notlar}");
            }
            sb.AppendLine("------------------------------------------------------------");
            sb.AppendLine("TESPİT EDİLEN HASARLAR:");

            if (hasarlar.Count == 0)
            {
                sb.AppendLine("- Hasar tespit edilmedi.");
            }
            else
            {
                for (int i = 0; i < hasarlar.Count; i++)
                {
                    var h = hasarlar[i];
                    sb.AppendLine($"#{i + 1} | {h.Tur,-22} | {h.Konum,-18} | Güven: %{(int)Math.Round(h.Guven * 100)} ({h.Guven:0.00})");
                }
            }

            sb.AppendLine("------------------------------------------------------------");
            sb.AppendLine($"Oluşturma       : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("OtoHasar v2.0 — Yapay Zeka Destekli Araç Hasar Tespit Sistemi");
            return sb.ToString();
        }

        public static string CsvRaporOlustur(AnalizKaydi analiz, IReadOnlyList<HasarTespit> hasarlar)
        {
            var sb = new StringBuilder();
            sb.AppendLine("AnalizID;Plaka;Arac;Ekleyen;Tarih;ToplamHasar;AnalizSuresiMs;HasarNo;HasarTuru;Konum;GuvenOrani;Notlar");

            if (hasarlar.Count == 0)
            {
                sb.AppendLine(string.Join(";",
                    CsvAlanKacis(analiz.AnalizId),
                    CsvAlanKacis(analiz.Plaka),
                    CsvAlanKacis(analiz.Arac),
                    CsvAlanKacis(analiz.Ekleyen),
                    CsvAlanKacis(analiz.Tarih),
                    CsvAlanKacis(0),
                    CsvAlanKacis(analiz.AnalizSuresiMs),
                    CsvAlanKacis(""),
                    CsvAlanKacis("Hasar Yok"),
                    CsvAlanKacis(""),
                    CsvAlanKacis(""),
                    CsvAlanKacis(analiz.Notlar)));
            }
            else
            {
                for (int i = 0; i < hasarlar.Count; i++)
                {
                    var h = hasarlar[i];
                    sb.AppendLine(string.Join(";",
                        CsvAlanKacis(analiz.AnalizId),
                        CsvAlanKacis(analiz.Plaka),
                        CsvAlanKacis(analiz.Arac),
                        CsvAlanKacis(analiz.Ekleyen),
                        CsvAlanKacis(analiz.Tarih),
                        CsvAlanKacis(hasarlar.Count),
                        CsvAlanKacis(analiz.AnalizSuresiMs),
                        CsvAlanKacis(i + 1),
                        CsvAlanKacis(h.Tur),
                        CsvAlanKacis(h.Konum),
                        CsvAlanKacis(h.Guven.ToString("0.00", CultureInfo.InvariantCulture)),
                        CsvAlanKacis(analiz.Notlar)));
                }
            }

            return sb.ToString();
        }

        public static string DataTableCsvOlustur(DataTable dt)
        {
            var sb = new StringBuilder();
            var basliklar = dt.Columns.Cast<DataColumn>().Select(c => CsvAlanKacis(c.ColumnName));
            sb.AppendLine(string.Join(";", basliklar));

            foreach (DataRow row in dt.Rows)
            {
                var hucreler = dt.Columns.Cast<DataColumn>().Select(c => CsvAlanKacis(row[c]));
                sb.AppendLine(string.Join(";", hucreler));
            }

            return sb.ToString();
        }

        public static void PngRaporKaydet(
            string hedefDosyaYolu,
            AnalizKaydi analiz,
            IReadOnlyList<HasarTespit> hasarlar,
            string? orijinalYol,
            string? islenmisYol)
        {
            using var bmp = PngRaporOlustur(analiz, hasarlar, orijinalYol, islenmisYol);
            bmp.Save(hedefDosyaYolu, ImageFormat.Png);
        }

        public static Bitmap PngRaporOlustur(
            AnalizKaydi analiz,
            IReadOnlyList<HasarTespit> hasarlar,
            string? orijinalYol,
            string? islenmisYol)
        {
            const int genislik = 1200;
            const int kenarPay = 40;
            const int icGenislik = genislik - (kenarPay * 2);
            const int headerH = 108;
            const int footerH = 48;

            var (seviye, seviyeRenk, seviyeAciklama) = GorselServisi.HasarSeviyesiHesapla(hasarlar);

            using var islenmisBmp = GorselServisi.GorselYukleKopya(islenmisYol);
            using var orijinalBmp = GorselServisi.GorselYukleKopya(orijinalYol);
            bool gorselVar = islenmisBmp != null || orijinalBmp != null;

            using var fMarka = new Font("Segoe UI", 24f, FontStyle.Bold);
            using var fAltBaslik = new Font("Segoe UI", 10.5f);
            using var fBolum = new Font("Segoe UI", 13f, FontStyle.Bold);
            using var fKartEtiket = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            using var fKartDeger = new Font("Segoe UI", 12f, FontStyle.Bold);
            using var fRozet = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            using var fRozetAlt = new Font("Segoe UI", 8.5f);
            using var fTabloBaslik = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using var fNormal = new Font("Segoe UI", 10f);
            using var fKalin = new Font("Segoe UI", 10f, FontStyle.Bold);
            using var fKucuk = new Font("Segoe UI", 9f);
            using var fChip = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            // Dinamik yükseklik hesabı
            int toplamH = headerH + 28; // üst boşluk

            // 6 bilgi kartı (2x3)
            const int kartH = 66;
            const int kartAra = 14;
            toplamH += (kartH * 2) + kartAra + 28;

            // Görsel bölümü
            const int imgKartBaslikH = 34;
            const int imgAlanH = 320;
            if (gorselVar)
            {
                toplamH += 34 + imgKartBaslikH + imgAlanH + 28;
            }

            // Hasar tablosu bölümü
            var gruplar = hasarlar
                .GroupBy(h => h.Tur, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .ToList();

            toplamH += 34; // bölüm başlığı
            if (gruplar.Count > 0)
            {
                toplamH += 40; // özet chip şeridi
            }

            const int tabloBaslikH = 38;
            const int satirH = 42;
            int hasarSatirAlani = hasarlar.Count == 0 ? 58 : hasarlar.Count * satirH;
            toplamH += tabloBaslikH + hasarSatirAlani + 24;

            // Not bölümü yüksekliği (ölçüm amaçlı geçici graphics)
            int notKutuH = 0;
            bool notVar = !string.IsNullOrWhiteSpace(analiz.Notlar);
            if (notVar)
            {
                using var tempBmp = new Bitmap(1, 1);
                using var tempG = Graphics.FromImage(tempBmp);
                var olcu = tempG.MeasureString(analiz.Notlar!.Trim(), fNormal, icGenislik - 36);
                notKutuH = Math.Max(52, (int)Math.Ceiling(olcu.Height) + 26);
                toplamH += 34 + notKutuH + 24;
            }

            toplamH += 16 + footerH;

            var sonuc = new Bitmap(genislik, toplamH, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(sonuc);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.White);

            var renkSlate = Color.FromArgb(15, 23, 42);
            var renkSlate2 = Color.FromArgb(30, 41, 59);
            var renkBorder = Color.FromArgb(226, 232, 240);
            var renkZebra = Color.FromArgb(248, 250, 252);
            var renkMuted = Color.FromArgb(100, 116, 139);
            var renkBody = Color.FromArgb(51, 65, 85);

            // 1) Header
            using (var grad = new LinearGradientBrush(
                new Rectangle(0, 0, genislik, headerH),
                renkSlate, renkSlate2, LinearGradientMode.Horizontal))
            {
                g.FillRectangle(grad, 0, 0, genislik, headerH);
            }

            using (var fircaBeyaz = new SolidBrush(Color.White))
            using (var fircaAcik = new SolidBrush(Color.FromArgb(203, 213, 225)))
            {
                g.DrawString("OTOHASAR", fMarka, fircaBeyaz, kenarPay, 20);
                g.DrawString($"Yapay Zeka Destekli Araç Hasar Tespit Raporu  •  Analiz #{analiz.AnalizId}", fAltBaslik, fircaAcik, kenarPay + 2, 66);
            }

            // Sağda hasar seviyesi rozeti
            SizeF rozetOlcu = g.MeasureString(seviye, fRozet);
            int rozetW = Math.Max(152, (int)Math.Ceiling(rozetOlcu.Width) + 40);
            const int rozetH = 38;
            int rozetX = genislik - kenarPay - rozetW;
            const int rozetY = 22;
            using (var path = YuvarlakDikdortgen(new Rectangle(rozetX, rozetY, rozetW, rozetH), 19))
            using (var rozetFirca = new SolidBrush(seviyeRenk))
            {
                g.FillPath(rozetFirca, path);
            }
            using (var fircaBeyaz = new SolidBrush(Color.White))
            using (var sfMerkez = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var sfSag = new StringFormat { Alignment = StringAlignment.Far })
            {
                g.DrawString(seviye, fRozet, fircaBeyaz, new RectangleF(rozetX, rozetY, rozetW, rozetH), sfMerkez);
                using var fircaAcik = new SolidBrush(Color.FromArgb(226, 232, 240));
                g.DrawString(seviyeAciklama, fRozetAlt, fircaAcik, new RectangleF(genislik - kenarPay - 420, 68, 420, 22), sfSag);
            }

            int y = headerH + 28;

            // 2) 6 Bilgi Kartı (2 satır × 3 sütun)
            var kartlar = new (string Etiket, string Deger)[]
            {
                ("PLAKA", analiz.Plaka),
                ("ARAÇ", analiz.Arac),
                ("ANALİZ TARİHİ", analiz.Tarih),
                ("EKLEYEN", analiz.Ekleyen),
                ("TOPLAM HASAR", hasarlar.Count.ToString()),
                ("ANALİZ SÜRESİ", $"{analiz.AnalizSuresiMs} ms")
            };

            int kartW = (icGenislik - (kartAra * 2)) / 3;
            for (int i = 0; i < kartlar.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                int kx = kenarPay + col * (kartW + kartAra);
                int ky = y + row * (kartH + kartAra);
                var rect = new Rectangle(kx, ky, kartW, kartH);

                using (var path = YuvarlakDikdortgen(rect, 8))
                using (var arka = new SolidBrush(renkZebra))
                using (var pen = new Pen(renkBorder, 1))
                {
                    g.FillPath(arka, path);
                    g.DrawPath(pen, path);
                }

                using (var fEtiket = new SolidBrush(renkMuted))
                using (var fDeger = new SolidBrush(renkSlate))
                using (var sfTrim = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.DrawString(kartlar[i].Etiket, fKartEtiket, fEtiket, kx + 16, ky + 12);
                    g.DrawString(kartlar[i].Deger, fKartDeger, fDeger, new RectangleF(kx + 16, ky + 32, kartW - 32, 26), sfTrim);
                }
            }

            y += (kartH * 2) + kartAra + 28;

            // 3) Görsel Karşılaştırma
            if (gorselVar)
            {
                BolumBasligiCiz(g, "Görsel Karşılaştırma", kenarPay, y, icGenislik, fBolum, renkSlate, renkBorder);
                y += 34;

                bool ikisiDeVar = islenmisBmp != null && orijinalBmp != null;
                int imgKartW = ikisiDeVar ? (icGenislik - 18) / 2 : icGenislik;
                int imgX = kenarPay;

                if (islenmisBmp != null)
                {
                    GorselKartiCiz(g, islenmisBmp, "İşlenmiş Görsel (Tespit Kutuları)", imgX, y, imgKartW, imgKartBaslikH, imgAlanH, fTabloBaslik, renkBody, renkSlate, renkBorder);
                    imgX += imgKartW + 18;
                }

                if (orijinalBmp != null)
                {
                    GorselKartiCiz(g, orijinalBmp, "Orijinal Görsel", imgX, y, imgKartW, imgKartBaslikH, imgAlanH, fTabloBaslik, renkBody, renkSlate, renkBorder);
                }

                y += imgKartBaslikH + imgAlanH + 28;
            }

            // 4) Tespit Edilen Hasarlar
            BolumBasligiCiz(g, "Tespit Edilen Hasarlar", kenarPay, y, icGenislik, fBolum, renkSlate, renkBorder);
            y += 34;

            if (gruplar.Count > 0)
            {
                int chipX = kenarPay;
                foreach (var grp in gruplar)
                {
                    string metin = $"{grp.Key}: {grp.Count()}";
                    Color renk = GorselServisi.HasarRengiGetir(grp.Key);
                    SizeF olcu = g.MeasureString(metin, fChip);
                    int cw = (int)Math.Ceiling(olcu.Width) + 24;
                    const int ch = 28;

                    if (chipX + cw > genislik - kenarPay) break;

                    var rect = new Rectangle(chipX, y, cw, ch);
                    using (var path = YuvarlakDikdortgen(rect, 14))
                    using (var arka = new SolidBrush(Color.FromArgb(18, renk)))
                    using (var pen = new Pen(renk, 1.5f))
                    using (var fText = new SolidBrush(renk))
                    using (var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.FillPath(arka, path);
                        g.DrawPath(pen, path);
                        g.DrawString(metin, fChip, fText, rect, sfC);
                    }
                    chipX += cw + 10;
                }
                y += 40;
            }

            // Tablo başlığı
            var tabloBaslikRect = new Rectangle(kenarPay, y, icGenislik, tabloBaslikH);
            using (var arka = new SolidBrush(Color.FromArgb(241, 245, 249)))
            using (var altPen = new Pen(Color.FromArgb(203, 213, 225), 1.5f))
            using (var fBaslik = new SolidBrush(Color.FromArgb(71, 85, 105)))
            using (var sfMid = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                g.FillRectangle(arka, tabloBaslikRect);
                g.DrawLine(altPen, kenarPay, y + tabloBaslikH, kenarPay + icGenislik, y + tabloBaslikH);

                g.DrawString("NO", fTabloBaslik, fBaslik, new RectangleF(kenarPay + 14, y, 60, tabloBaslikH), sfMid);
                g.DrawString("HASAR TÜRÜ", fTabloBaslik, fBaslik, new RectangleF(kenarPay + 90, y, 360, tabloBaslikH), sfMid);
                g.DrawString("KONUM", fTabloBaslik, fBaslik, new RectangleF(kenarPay + 470, y, 320, tabloBaslikH), sfMid);
                g.DrawString("GÜVEN ORANI", fTabloBaslik, fBaslik, new RectangleF(kenarPay + 810, y, 280, tabloBaslikH), sfMid);
            }
            y += tabloBaslikH;

            if (hasarlar.Count == 0)
            {
                using (var yesil = new SolidBrush(Color.FromArgb(22, 163, 74)))
                using (var pen = new Pen(renkBorder, 1))
                using (var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString("Görselde herhangi bir hasar tespit edilmedi.", fKalin, yesil, new RectangleF(kenarPay, y, icGenislik, 58), sfC);
                    g.DrawLine(pen, kenarPay, y + 58, kenarPay + icGenislik, y + 58);
                }
                y += 58;
            }
            else
            {
                using var borderPen = new Pen(renkBorder, 1);
                using var fText = new SolidBrush(renkSlate);
                using var fMuted = new SolidBrush(renkBody);
                using var sfMid = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };

                for (int i = 0; i < hasarlar.Count; i++)
                {
                    var h = hasarlar[i];
                    if (i % 2 == 1)
                    {
                        using var zBrush = new SolidBrush(renkZebra);
                        g.FillRectangle(zBrush, kenarPay, y, icGenislik, satirH);
                    }

                    Color renk = GorselServisi.HasarRengiGetir(h.Tur);
                    int yuzde = (int)Math.Clamp(Math.Round(h.Guven * 100), 0, 100);

                    g.DrawString($"#{i + 1}", fKalin, fMuted, new RectangleF(kenarPay + 14, y, 60, satirH), sfMid);

                    using (var dotBrush = new SolidBrush(renk))
                    {
                        g.FillEllipse(dotBrush, kenarPay + 90, y + (satirH - 12) / 2, 12, 12);
                    }
                    using (var turBrush = new SolidBrush(renk))
                    {
                        g.DrawString(h.Tur, fKalin, turBrush, new RectangleF(kenarPay + 110, y, 340, satirH), sfMid);
                    }

                    g.DrawString(h.Konum, fNormal, fText, new RectangleF(kenarPay + 470, y, 320, satirH), sfMid);

                    // Güven barı
                    const int barW = 190;
                    const int barH = 10;
                    int barX = kenarPay + 810;
                    int barY = y + (satirH - barH) / 2;
                    using (var barArka = new SolidBrush(Color.FromArgb(226, 232, 240)))
                    using (var barArkaPath = YuvarlakDikdortgen(new Rectangle(barX, barY, barW, barH), 5))
                    {
                        g.FillPath(barArka, barArkaPath);
                    }

                    int dolguW = Math.Max(6, (int)Math.Round(barW * (yuzde / 100.0)));
                    using (var barDolgu = new SolidBrush(renk))
                    using (var barDolguPath = YuvarlakDikdortgen(new Rectangle(barX, barY, dolguW, barH), 5))
                    {
                        g.FillPath(barDolgu, barDolguPath);
                    }

                    g.DrawString($"%{yuzde} ({h.Guven:0.00})", fKucuk, fText, new RectangleF(barX + barW + 12, y, 110, satirH), sfMid);

                    g.DrawLine(borderPen, kenarPay, y + satirH, kenarPay + icGenislik, y + satirH);
                    y += satirH;
                }
            }

            y += 24;

            // 5) Notlar (varsa)
            if (notVar)
            {
                BolumBasligiCiz(g, "Ekspertiz / Kullanıcı Notu", kenarPay, y, icGenislik, fBolum, renkSlate, renkBorder);
                y += 34;

                var notRect = new Rectangle(kenarPay, y, icGenislik, notKutuH);
                using (var arka = new SolidBrush(Color.FromArgb(255, 251, 235)))
                using (var border = new Pen(Color.FromArgb(253, 230, 138), 1))
                using (var serit = new SolidBrush(Color.FromArgb(245, 158, 11)))
                using (var fText = new SolidBrush(Color.FromArgb(30, 41, 59)))
                {
                    g.FillRectangle(arka, notRect);
                    g.DrawRectangle(border, notRect);
                    g.FillRectangle(serit, kenarPay, y, 5, notKutuH);
                    g.DrawString(analiz.Notlar!.Trim(), fNormal, fText, new RectangleF(kenarPay + 18, y + 12, icGenislik - 32, notKutuH - 20));
                }
                y += notKutuH + 24;
            }

            // 6) Alt bilgi
            int footerY = toplamH - footerH;
            using (var arka = new SolidBrush(renkZebra))
            using (var border = new Pen(renkBorder, 1))
            using (var fMuted = new SolidBrush(renkMuted))
            using (var sfMid = new StringFormat { LineAlignment = StringAlignment.Center })
            using (var sfSag = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                g.FillRectangle(arka, 0, footerY, genislik, footerH);
                g.DrawLine(border, 0, footerY, genislik, footerY);
                g.DrawString("OtoHasar v2.0  •  Taşınabilir SQLite + YOLOv8 Analiz Sistemi", fKucuk, fMuted, new RectangleF(kenarPay, footerY, 640, footerH), sfMid);
                g.DrawString($"Rapor Tarihi: {DateTime.Now:yyyy-MM-dd HH:mm:ss}", fKucuk, fMuted, new RectangleF(genislik - kenarPay - 360, footerY, 360, footerH), sfSag);
            }

            return sonuc;
        }

        private static void BolumBasligiCiz(Graphics g, string baslik, int x, int y, int genislik, Font font, Color yaziRenk, Color cizgiRenk)
        {
            using var firca = new SolidBrush(yaziRenk);
            using var pen = new Pen(cizgiRenk, 1.5f);
            g.DrawString(baslik, font, firca, x, y);
            g.DrawLine(pen, x, y + 27, x + genislik, y + 27);
        }

        private static void GorselKartiCiz(
            Graphics g,
            Bitmap img,
            string baslik,
            int x,
            int y,
            int w,
            int baslikH,
            int alanH,
            Font font,
            Color baslikYaziRenk,
            Color koyuArka,
            Color kenarRenk)
        {
            var disRect = new Rectangle(x, y, w, baslikH + alanH);
            using (var headerArka = new SolidBrush(Color.FromArgb(241, 245, 249)))
            using (var imgArka = new SolidBrush(koyuArka))
            using (var firca = new SolidBrush(baslikYaziRenk))
            using (var pen = new Pen(kenarRenk, 1))
            using (var sfMid = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                g.FillRectangle(headerArka, x, y, w, baslikH);
                g.FillRectangle(imgArka, x, y + baslikH, w, alanH);
                g.DrawString(baslik, font, firca, new RectangleF(x + 12, y, w - 24, baslikH), sfMid);

                // En-boy oranı koruyarak ortala
                double oranX = (w - 16) / (double)img.Width;
                double oranY = (alanH - 16) / (double)img.Height;
                double oran = Math.Min(oranX, oranY);
                int cw = Math.Max(1, (int)Math.Round(img.Width * oran));
                int ch = Math.Max(1, (int)Math.Round(img.Height * oran));
                int cx = x + (w - cw) / 2;
                int cy = y + baslikH + (alanH - ch) / 2;
                g.DrawImage(img, cx, cy, cw, ch);

                g.DrawRectangle(pen, disRect);
                g.DrawLine(pen, x, y + baslikH, x + w, y + baslikH);
            }
        }

        private static GraphicsPath YuvarlakDikdortgen(Rectangle rect, int yaricap)
        {
            var path = new GraphicsPath();
            int cap = yaricap * 2;
            path.AddArc(rect.X, rect.Y, cap, cap, 180, 90);
            path.AddArc(rect.Right - cap, rect.Y, cap, cap, 270, 90);
            path.AddArc(rect.Right - cap, rect.Bottom - cap, cap, cap, 0, 90);
            path.AddArc(rect.X, rect.Bottom - cap, cap, cap, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static string HtmlRaporOlustur(
            AnalizKaydi analiz,
            IReadOnlyList<HasarTespit> hasarlar,
            string? orijinalTamYol,
            string? islenmisTamYol)
        {
            var (seviye, seviyeRenk, seviyeAciklama) = GorselServisi.HasarSeviyesiHesapla(hasarlar);
            string seviyeHex = RenkHex(seviyeRenk);

            string? islenmisB64 = GorselServisi.DosyaBase64JpegGetir(islenmisTamYol);
            string? orijinalB64 = GorselServisi.DosyaBase64JpegGetir(orijinalTamYol);

            var ozetGruplar = hasarlar
                .GroupBy(h => h.Tur, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .Select(g => $"<span class=\"chip\" style=\"border-color:{RenkHex(GorselServisi.HasarRengiGetir(g.Key))};color:{RenkHex(GorselServisi.HasarRengiGetir(g.Key))}\">{WebUtility.HtmlEncode(g.Key)}: <strong>{g.Count()}</strong></span>")
                .ToList();

            var satirlarSb = new StringBuilder();
            if (hasarlar.Count == 0)
            {
                satirlarSb.AppendLine("<tr><td colspan=\"4\" class=\"bos\">Görselde herhangi bir hasar tespit edilmedi.</td></tr>");
            }
            else
            {
                for (int i = 0; i < hasarlar.Count; i++)
                {
                    var h = hasarlar[i];
                    string renk = RenkHex(GorselServisi.HasarRengiGetir(h.Tur));
                    int yuzde = (int)Math.Round(h.Guven * 100);
                    satirlarSb.AppendLine($@"
                        <tr>
                            <td>#{i + 1}</td>
                            <td><span class=""dot"" style=""background:{renk}""></span>{WebUtility.HtmlEncode(h.Tur)}</td>
                            <td>{WebUtility.HtmlEncode(h.Konum)}</td>
                            <td>
                                <div class=""bar-wrap"">
                                    <div class=""bar-fill"" style=""width:{yuzde}%;background:{renk}""></div>
                                </div>
                                <span class=""pct"">%{yuzde}</span>
                            </td>
                        </tr>");
                }
            }

            string gorselBolumu = string.Empty;
            if (islenmisB64 != null || orijinalB64 != null)
            {
                var kartlar = new StringBuilder();
                if (islenmisB64 != null)
                {
                    kartlar.AppendLine($@"
                        <div class=""img-card"">
                            <div class=""img-title"">İşlenmiş Görsel (Tespit Kutuları)</div>
                            <img src=""data:image/jpeg;base64,{islenmisB64}"" alt=""İşlenmiş Görsel"" />
                        </div>");
                }
                if (orijinalB64 != null)
                {
                    kartlar.AppendLine($@"
                        <div class=""img-card"">
                            <div class=""img-title"">Orijinal Görsel</div>
                            <img src=""data:image/jpeg;base64,{orijinalB64}"" alt=""Orijinal Görsel"" />
                        </div>");
                }

                gorselBolumu = $@"
                    <section class=""section"">
                        <h2>Görsel Karşılaştırma</h2>
                        <div class=""img-grid"">
                            {kartlar}
                        </div>
                    </section>";
            }

            string notBolumu = string.IsNullOrWhiteSpace(analiz.Notlar)
                ? string.Empty
                : $@"
                    <section class=""section"">
                        <h2>Ekspertiz / Kullanıcı Notu</h2>
                        <div class=""note-box"">{WebUtility.HtmlEncode(analiz.Notlar).Replace("\n", "<br/>")}</div>
                    </section>";

            string ozetHtml = ozetGruplar.Count > 0
                ? $"<div class=\"chips\">{string.Join("", ozetGruplar)}</div>"
                : string.Empty;

            return $@"<!DOCTYPE html>
<html lang=""tr"">
<head>
<meta charset=""utf-8"" />
<meta name=""viewport"" content=""width=device-width, initial-scale=1"" />
<title>OtoHasar Rapor #{analiz.AnalizId} - {WebUtility.HtmlEncode(analiz.Plaka)}</title>
<style>
  :root {{ --slate: #0f172a; --blue: #2563eb; --bg: #f1f5f9; --border: #e2e8f0; --muted: #64748b; }}
  * {{ box-sizing: border-box; }}
  body {{ margin: 0; font-family: 'Segoe UI', Arial, sans-serif; background: var(--bg); color: #1e293b; }}
  .toolbar {{ max-width: 960px; margin: 16px auto 0; display: flex; justify-content: flex-end; gap: 10px; padding: 0 12px; }}
  .btn-print {{ background: var(--blue); color: #fff; border: none; padding: 10px 18px; border-radius: 6px; font-weight: 600; cursor: pointer; font-size: 14px; }}
  .btn-print:hover {{ background: #1d4ed8; }}
  .page {{ max-width: 960px; margin: 14px auto 32px; background: #fff; border-radius: 10px; box-shadow: 0 8px 28px rgba(15,23,42,.08); overflow: hidden; border: 1px solid var(--border); }}
  header {{ background: linear-gradient(135deg, #0f172a 0%, #1e293b 100%); color: #fff; padding: 26px 32px; display: flex; justify-content: space-between; align-items: center; }}
  header h1 {{ margin: 0; font-size: 26px; letter-spacing: 1px; }}
  header .sub {{ margin: 4px 0 0; color: #cbd5e1; font-size: 13px; }}
  .badge {{ background: {seviyeHex}; color: #fff; padding: 8px 16px; border-radius: 999px; font-weight: 700; font-size: 14px; text-align: center; }}
  .badge-sub {{ font-size: 11px; color: #e2e8f0; margin-top: 6px; text-align: right; }}
  main {{ padding: 26px 32px; }}
  .meta-grid {{ display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 22px; }}
  .meta-card {{ background: #f8fafc; border: 1px solid var(--border); border-radius: 8px; padding: 12px 14px; }}
  .meta-label {{ font-size: 11px; text-transform: uppercase; letter-spacing: .5px; color: var(--muted); }}
  .meta-val {{ font-size: 15px; font-weight: 700; margin-top: 4px; color: var(--slate); }}
  .section {{ margin-top: 22px; }}
  .section h2 {{ font-size: 16px; margin: 0 0 10px; padding-bottom: 6px; border-bottom: 2px solid var(--border); color: var(--slate); }}
  .chips {{ display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 12px; }}
  .chip {{ border: 1.5px solid; border-radius: 999px; padding: 4px 12px; font-size: 13px; background: #fff; }}
  table {{ width: 100%; border-collapse: collapse; font-size: 13.5px; }}
  th {{ background: #f1f5f9; text-align: left; padding: 10px 12px; border-bottom: 2px solid var(--border); font-size: 12px; text-transform: uppercase; color: #475569; }}
  td {{ padding: 10px 12px; border-bottom: 1px solid var(--border); vertical-align: middle; }}
  tr:nth-child(even) td {{ background: #f8fafc; }}
  .bos {{ text-align: center; color: #16a34a; font-weight: 600; padding: 18px; }}
  .dot {{ display: inline-block; width: 10px; height: 10px; border-radius: 50%; margin-right: 8px; vertical-align: middle; }}
  .bar-wrap {{ display: inline-block; width: 110px; height: 8px; background: #e2e8f0; border-radius: 99px; overflow: hidden; vertical-align: middle; margin-right: 8px; }}
  .bar-fill {{ height: 100%; border-radius: 99px; }}
  .pct {{ font-weight: 600; font-size: 12.5px; }}
  .img-grid {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 14px; }}
  .img-card {{ border: 1px solid var(--border); border-radius: 8px; overflow: hidden; background: #f8fafc; }}
  .img-title {{ padding: 8px 12px; font-size: 12.5px; font-weight: 600; color: #334155; background: #f1f5f9; border-bottom: 1px solid var(--border); }}
  .img-card img {{ width: 100%; height: auto; display: block; max-height: 360px; object-fit: contain; background: #0f172a; }}
  .note-box {{ background: #fffbeb; border: 1px solid #fde68a; border-left: 4px solid #f59e0b; padding: 12px 16px; border-radius: 6px; font-size: 13.5px; }}
  footer {{ padding: 14px 32px; background: #f8fafc; border-top: 1px solid var(--border); font-size: 12px; color: var(--muted); display: flex; justify-content: space-between; }}
  @media print {{
    body {{ background: #fff; }}
    .toolbar {{ display: none; }}
    .page {{ box-shadow: none; border: none; margin: 0; max-width: 100%; }}
  }}
</style>
</head>
<body>
  <div class=""toolbar"">
    <button class=""btn-print"" onclick=""window.print()"">Yazdır / PDF Olarak Kaydet</button>
  </div>
  <div class=""page"">
    <header>
      <div>
        <h1>OTOHASAR</h1>
        <div class=""sub"">Yapay Zeka Destekli Araç Hasar Tespit Raporu &bull; Analiz #{analiz.AnalizId}</div>
      </div>
      <div>
        <div class=""badge"">{WebUtility.HtmlEncode(seviye)}</div>
        <div class=""badge-sub"">{WebUtility.HtmlEncode(seviyeAciklama)}</div>
      </div>
    </header>
    <main>
      <div class=""meta-grid"">
        <div class=""meta-card"">
          <div class=""meta-label"">Plaka</div>
          <div class=""meta-val"">{WebUtility.HtmlEncode(analiz.Plaka)}</div>
        </div>
        <div class=""meta-card"">
          <div class=""meta-label"">Araç</div>
          <div class=""meta-val"">{WebUtility.HtmlEncode(analiz.Arac)}</div>
        </div>
        <div class=""meta-card"">
          <div class=""meta-label"">Analiz Tarihi</div>
          <div class=""meta-val"">{WebUtility.HtmlEncode(analiz.Tarih)}</div>
        </div>
        <div class=""meta-card"">
          <div class=""meta-label"">Ekleyen</div>
          <div class=""meta-val"">{WebUtility.HtmlEncode(analiz.Ekleyen)}</div>
        </div>
        <div class=""meta-card"">
          <div class=""meta-label"">Toplam Hasar</div>
          <div class=""meta-val"">{hasarlar.Count}</div>
        </div>
        <div class=""meta-card"">
          <div class=""meta-label"">Güven Eşiği</div>
          <div class=""meta-val"">%{(int)Math.Round(analiz.GuvenEsigi * 100)}</div>
        </div>
        <div class=""meta-card"">
          <div class=""meta-label"">Analiz Süresi</div>
          <div class=""meta-val"">{analiz.AnalizSuresiMs} ms</div>
        </div>
        <div class=""meta-card"">
          <div class=""meta-label"">Model</div>
          <div class=""meta-val"">YOLOv8 (trained.pt)</div>
        </div>
      </div>

      {gorselBolumu}

      <section class=""section"">
        <h2>Tespit Edilen Hasarlar</h2>
        {ozetHtml}
        <table>
          <thead>
            <tr>
              <th style=""width:64px"">No</th>
              <th>Hasar Türü</th>
              <th>Konum</th>
              <th style=""width:210px"">Güven Oranı</th>
            </tr>
          </thead>
          <tbody>
            {satirlarSb}
          </tbody>
        </table>
      </section>

      {notBolumu}
    </main>
    <footer>
      <span>OtoHasar v2.0 &bull; Taşınabilir SQLite + YOLOv8 Analiz Sistemi</span>
      <span>Rapor Tarihi: {DateTime.Now:yyyy-MM-dd HH:mm:ss}</span>
    </footer>
  </div>
</body>
</html>";
        }
    }
}
