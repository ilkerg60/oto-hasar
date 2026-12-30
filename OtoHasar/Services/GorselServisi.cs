using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using OtoHasar.Models;

namespace OtoHasar.Services
{
    public static class GorselServisi
    {
        private const int ExifOrientationTag = 0x0112;

        public static string PlakaBicimlendir(string? hamPlaka)
        {
            if (string.IsNullOrWhiteSpace(hamPlaka))
            {
                return string.Empty;
            }

            string buyuk = hamPlaka.Trim().ToUpper(new CultureInfo("tr-TR"));
            var parcalar = buyuk.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", parcalar);
        }

        public static void ExifDuzelt(Image img)
        {
            try
            {
                if (!Array.Exists(img.PropertyIdList, id => id == ExifOrientationTag))
                {
                    return;
                }

                var prop = img.GetPropertyItem(ExifOrientationTag);
                if (prop?.Value == null || prop.Value.Length < 2)
                {
                    return;
                }

                ushort yon = BitConverter.ToUInt16(prop.Value, 0);
                RotateFlipType donus = yon switch
                {
                    2 => RotateFlipType.RotateNoneFlipX,
                    3 => RotateFlipType.Rotate180FlipNone,
                    4 => RotateFlipType.Rotate180FlipX,
                    5 => RotateFlipType.Rotate90FlipX,
                    6 => RotateFlipType.Rotate90FlipNone,
                    7 => RotateFlipType.Rotate270FlipX,
                    8 => RotateFlipType.Rotate270FlipNone,
                    _ => RotateFlipType.RotateNoneFlipNone
                };

                if (donus != RotateFlipType.RotateNoneFlipNone)
                {
                    img.RotateFlip(donus);
                }

                img.RemovePropertyItem(ExifOrientationTag);
            }
            catch
            {
            }
        }

        public static Bitmap? GorselYukleKopya(string? yol)
        {
            string? tamYol = Veritabani.TamYolCoz(yol);
            if (string.IsNullOrWhiteSpace(tamYol) || !File.Exists(tamYol))
            {
                return null;
            }

            using var fs = new FileStream(tamYol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var img = Image.FromStream(fs);
            ExifDuzelt(img);
            return new Bitmap(img);
        }

        public static Color HasarRengiGetir(string? hasarTuru)
        {
            string t = (hasarTuru ?? string.Empty).ToLower(new CultureInfo("tr-TR"));

            if (t.Contains("cam")) return Color.FromArgb(220, 38, 38);       // #DC2626 Kırmızı
            if (t.Contains("far") || t.Contains("lamba")) return Color.FromArgb(147, 51, 234); // #9333EA Mor
            if (t.Contains("lastik")) return Color.FromArgb(225, 29, 72);    // #E11D48 Gül Kırmızısı
            if (t.Contains("çatlak") || t.Contains("kırık") || t.Contains("catlak")) return Color.FromArgb(234, 88, 12); // #EA580C Turuncu
            if (t.Contains("göçük") || t.Contains("gocuk")) return Color.FromArgb(217, 119, 6); // #D97706 Amber
            if (t.Contains("çizik") || t.Contains("cizik")) return Color.FromArgb(2, 132, 199); // #0284C7 Mavi

            return Color.FromArgb(220, 38, 38);
        }

        public static (string Seviye, Color Renk, string Aciklama) HasarSeviyesiHesapla(IReadOnlyList<HasarTespit> tespitler)
        {
            if (tespitler == null || tespitler.Count == 0)
            {
                return ("Hasarsız", Color.FromArgb(22, 163, 74), "Görselde hasar tespit edilmedi.");
            }

            int kritikSayisi = tespitler.Count(t =>
            {
                string tur = (t.Tur ?? string.Empty).ToLower(new CultureInfo("tr-TR"));
                return tur.Contains("cam") || tur.Contains("far") || tur.Contains("lamba") || tur.Contains("lastik");
            });

            if (tespitler.Count >= 4 || kritikSayisi >= 2)
            {
                return ("Ağır Hasar", Color.FromArgb(220, 38, 38), "Kapsamlı ekspertiz incelemesi önerilir.");
            }

            if (tespitler.Count >= 2 || kritikSayisi == 1)
            {
                return ("Orta Hasar", Color.FromArgb(234, 88, 12), "Birden fazla veya kritik bölgede hasar mevcut.");
            }

            return ("Hafif Hasar", Color.FromArgb(2, 132, 199), "Tekil yüzeysel hasar tespit edildi.");
        }

        public static Bitmap HasarlariCiz(Bitmap kaynak, IReadOnlyList<HasarTespit> tespitler)
        {
            var islenmis = new Bitmap(kaynak.Width, kaynak.Height, PixelFormat.Format24bppRgb);

            using (var g = Graphics.FromImage(islenmis))
            {
                g.DrawImage(kaynak, 0, 0, kaynak.Width, kaynak.Height);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                float kalinlik = Math.Max(3f, islenmis.Width / 240f);
                float yaziBoyut = Math.Max(11f, islenmis.Width / 80f);

                using var font = new Font("Segoe UI", yaziBoyut, FontStyle.Bold);
                using var yaziFirca = new SolidBrush(Color.White);

                for (int i = 0; i < tespitler.Count; i++)
                {
                    var t = tespitler[i];
                    Color renk = HasarRengiGetir(t.Tur);

                    float x = Math.Max(0f, Math.Min(t.X, islenmis.Width - 2f));
                    float y = Math.Max(0f, Math.Min(t.Y, islenmis.Height - 2f));
                    float w = Math.Max(2f, Math.Min(t.W, islenmis.Width - x));
                    float h = Math.Max(2f, Math.Min(t.H, islenmis.Height - y));

                    using (var dolgu = new SolidBrush(Color.FromArgb(36, renk)))
                    {
                        g.FillRectangle(dolgu, x, y, w, h);
                    }

                    using (var kalem = new Pen(renk, kalinlik))
                    {
                        g.DrawRectangle(kalem, x, y, w, h);
                    }

                    int yuzde = (int)Math.Round(t.Guven * 100);
                    string etiket = $"#{i + 1} {t.Tur} (%{yuzde})";
                    SizeF olcu = g.MeasureString(etiket, font);

                    float dolguX = Math.Max(5f, yaziBoyut * 0.4f);
                    float dolguY = Math.Max(3f, yaziBoyut * 0.2f);
                    float kutuW = olcu.Width + (dolguX * 2f);
                    float kutuH = olcu.Height + (dolguY * 2f);

                    float etiketX = Math.Max(4f, Math.Min(x, islenmis.Width - kutuW - 4f));
                    float etiketY = y - kutuH - 2f;
                    if (etiketY < 4f)
                    {
                        etiketY = Math.Min(islenmis.Height - kutuH - 4f, y + 4f);
                    }

                    using var etiketArka = new SolidBrush(Color.FromArgb(225, renk));
                    g.FillRectangle(etiketArka, etiketX, etiketY, kutuW, kutuH);
                    g.DrawString(etiket, font, yaziFirca, etiketX + dolguX, etiketY + dolguY);
                }
            }

            return islenmis;
        }

        public static (string OrijinalTamYol, string IslenmisTamYol) AnalizGorselleriniSakla(Bitmap orijinalBmp, Bitmap islenmisBmp)
        {
            string klasor = Veritabani.AnalizCiktilariKlasoru;
            Directory.CreateDirectory(klasor);

            string benzersiz = $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..6]}";
            string orijinalYol = Path.Combine(klasor, $"analiz_{benzersiz}_orijinal.jpg");
            string islenmisYol = Path.Combine(klasor, $"analiz_{benzersiz}_islenmis.jpg");

            JpegKaydet(orijinalBmp, orijinalYol, 92L);
            JpegKaydet(islenmisBmp, islenmisYol, 92L);

            return (orijinalYol, islenmisYol);
        }

        public static void JpegKaydet(Bitmap bmp, string hedefYol, long kalite = 92L)
        {
            var codec = ImageCodecInfo.GetImageEncoders()
                .FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);

            if (codec == null)
            {
                bmp.Save(hedefYol, ImageFormat.Jpeg);
                return;
            }

            using var ep = new EncoderParameters(1);
            ep.Param[0] = new EncoderParameter(Encoder.Quality, kalite);
            bmp.Save(hedefYol, codec, ep);
        }

        public static string? DosyaBase64JpegGetir(string? kayitliYol, int maxGenislik = 960)
        {
            try
            {
                using var bmp = GorselYukleKopya(kayitliYol);
                if (bmp == null) return null;

                Bitmap kaynak = bmp;
                bool olceklendi = false;
                if (bmp.Width > maxGenislik)
                {
                    int yeniH = Math.Max(1, (int)Math.Round(bmp.Height * (maxGenislik / (double)bmp.Width)));
                    var kucuk = new Bitmap(maxGenislik, yeniH);
                    using (var g = Graphics.FromImage(kucuk))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(bmp, 0, 0, maxGenislik, yeniH);
                    }
                    kaynak = kucuk;
                    olceklendi = true;
                }

                try
                {
                    using var ms = new MemoryStream();
                    var codec = ImageCodecInfo.GetImageEncoders()
                        .FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);
                    if (codec != null)
                    {
                        using var ep = new EncoderParameters(1);
                        ep.Param[0] = new EncoderParameter(Encoder.Quality, 84L);
                        kaynak.Save(ms, codec, ep);
                    }
                    else
                    {
                        kaynak.Save(ms, ImageFormat.Jpeg);
                    }

                    return Convert.ToBase64String(ms.ToArray());
                }
                finally
                {
                    if (olceklendi) kaynak.Dispose();
                }
            }
            catch
            {
                return null;
            }
        }

        public static void DosyaGuvenliSil(string? kayitliYol)
        {
            if (string.IsNullOrWhiteSpace(kayitliYol))
            {
                return;
            }

            try
            {
                string? tamYol = Veritabani.TamYolCoz(kayitliYol);
                if (string.IsNullOrWhiteSpace(tamYol) || !File.Exists(tamYol))
                {
                    return;
                }

                string ciktiKlasoru = Path.GetFullPath(Veritabani.AnalizCiktilariKlasoru);
                if (!ciktiKlasoru.EndsWith(Path.DirectorySeparatorChar))
                {
                    ciktiKlasoru += Path.DirectorySeparatorChar;
                }

                string dosyaTam = Path.GetFullPath(tamYol);
                if (dosyaTam.StartsWith(ciktiKlasoru, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(dosyaTam);
                }
            }
            catch
            {
            }
        }
    }
}
