using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using OtoHasar.Models;

namespace OtoHasar.Services
{
    public sealed class YoloServisi
    {
        private const string KaynakModelAdi = "OtoHasar.Embedded.trained.onnx";
        private const string ModelDosyaAdi = "trained.onnx";
        private const float VarsayilanIouEsigi = 0.45f;

        private static readonly string[] VarsayilanSiniflar =
        {
            "dent",
            "scratch",
            "crack",
            "shattered_glass",
            "broken_lamp",
            "flat_tire"
        };

        private static readonly Dictionary<string, string> EtiketCeviri = new(StringComparer.OrdinalIgnoreCase)
        {
            ["scratch"] = "Çizik",
            ["scratches"] = "Çizik",
            ["dent"] = "Göçük",
            ["dents"] = "Göçük",
            ["crack"] = "Çatlak / Kırık",
            ["cracks"] = "Çatlak / Kırık",
            ["shattered glass"] = "Cam Kırığı",
            ["glass shatter"] = "Cam Kırığı",
            ["broken glass"] = "Cam Kırığı",
            ["broken lamp"] = "Kırık Far / Lamba",
            ["lamp broken"] = "Kırık Far / Lamba",
            ["headlight"] = "Far Bölgesi",
            ["bumper"] = "Tampon",
            ["hood"] = "Kaput",
            ["door"] = "Kapı",
            ["fender"] = "Çamurluk",
            ["flat tire"] = "Patlak / İnik Lastik",
            ["car"] = "Araç Bölgesi",
            ["truck"] = "Ağır Araç Bölgesi",
            ["bus"] = "Otobüs Bölgesi"
        };

        private static readonly object _oturumKilit = new();
        private static InferenceSession? _oturum;
        private static string _yukluModelYolu = string.Empty;
        private static string _girisAdi = "images";
        private static int _girisBoyut = 640;
        private static string[] _modelSiniflari = VarsayilanSiniflar;

        private readonly string _projeKlasoru;

        private sealed class HamKutu
        {
            public int SinifId { get; init; }
            public float Skor { get; init; }
            public float X1 { get; init; }
            public float Y1 { get; init; }
            public float X2 { get; init; }
            public float Y2 { get; init; }
        }

        public YoloServisi(string? projeKlasoru = null)
        {
            _projeKlasoru = string.IsNullOrWhiteSpace(projeKlasoru)
                ? AppDomain.CurrentDomain.BaseDirectory
                : projeKlasoru;
        }

        private string ModelYolunuHazirla()
        {
            string diskModel = Path.Combine(_projeKlasoru, ModelDosyaAdi);
            if (File.Exists(diskModel))
            {
                return diskModel;
            }

            string hedefKlasor = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "OtoHasar",
                "ai_motor");
            string hedefYol = Path.Combine(hedefKlasor, ModelDosyaAdi);

            Directory.CreateDirectory(hedefKlasor);

            using var stream = typeof(YoloServisi).Assembly.GetManifestResourceStream(KaynakModelAdi);
            if (stream == null)
            {
                return hedefYol;
            }

            if (File.Exists(hedefYol) && new FileInfo(hedefYol).Length == stream.Length)
            {
                return hedefYol;
            }

            string geciciYol = hedefYol + ".tmp";
            using (var fs = new FileStream(geciciYol, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.CopyTo(fs);
            }

            File.Move(geciciYol, hedefYol, overwrite: true);
            return hedefYol;
        }

        private InferenceSession OturumAl()
        {
            lock (_oturumKilit)
            {
                string modelYolu = ModelYolunuHazirla();
                if (_oturum != null && string.Equals(_yukluModelYolu, modelYolu, StringComparison.OrdinalIgnoreCase))
                {
                    return _oturum;
                }

                if (!File.Exists(modelYolu))
                {
                    throw new FileNotFoundException($"AI model dosyası bulunamadı: {modelYolu}");
                }

                var secenekler = new SessionOptions
                {
                    GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
                };

                var yeniOturum = new InferenceSession(modelYolu, secenekler);
                string girisAdi = yeniOturum.InputMetadata.Keys.FirstOrDefault() ?? "images";
                int girisBoyut = 640;

                if (yeniOturum.InputMetadata.TryGetValue(girisAdi, out var meta) &&
                    meta.Dimensions.Length == 4 &&
                    meta.Dimensions[2] > 0)
                {
                    girisBoyut = meta.Dimensions[2];
                }

                _modelSiniflari = SinifAdlariniCoz(yeniOturum);
                _girisAdi = girisAdi;
                _girisBoyut = girisBoyut;
                _yukluModelYolu = modelYolu;
                _oturum?.Dispose();
                _oturum = yeniOturum;

                return _oturum;
            }
        }

        private static string[] SinifAdlariniCoz(InferenceSession session)
        {
            try
            {
                var map = session.ModelMetadata.CustomMetadataMap;
                if (map != null && map.TryGetValue("names", out string? ham) && !string.IsNullOrWhiteSpace(ham))
                {
                    // Ultralytics ONNX metadata formatı: {0: 'dent', 1: 'scratch', ...}
                    var eslesmeler = Regex.Matches(ham, @"(\d+)\s*:\s*['""]([^'""]+)['""]");
                    if (eslesmeler.Count > 0)
                    {
                        var liste = new SortedDictionary<int, string>();
                        foreach (Match m in eslesmeler)
                        {
                            if (int.TryParse(m.Groups[1].Value, out int idx))
                            {
                                liste[idx] = m.Groups[2].Value.Trim();
                            }
                        }
                        if (liste.Count > 0)
                        {
                            return liste.Values.ToArray();
                        }
                    }
                }
            }
            catch
            {
            }

            return VarsayilanSiniflar;
        }

        private static string EtiketTurkcelestir(string? etiket)
        {
            string temiz = (etiket ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(temiz))
            {
                return "Tespit";
            }

            string anahtar = string.Join(" ",
                temiz.ToLowerInvariant().Replace('_', ' ').Replace('-', ' ')
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries));

            if (EtiketCeviri.TryGetValue(anahtar, out string? ceviri))
            {
                return ceviri;
            }

            foreach (var kv in EtiketCeviri)
            {
                if (anahtar.Contains(kv.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return kv.Value;
                }
            }

            return temiz;
        }

        private static string KonumHesapla(float cx, float cy, float genislik, float yukseklik)
        {
            if (genislik <= 0 || yukseklik <= 0)
            {
                return "Görsel Bölgesi";
            }

            float oranX = cx / genislik;
            float oranY = cy / yukseklik;

            string yatay = oranX < 0.33f ? "Sol" : (oranX > 0.67f ? "Sağ" : "Orta");
            string dikey = oranY < 0.33f ? "Üst" : (oranY > 0.67f ? "Alt" : "Orta");

            if (yatay == "Orta" && dikey == "Orta")
            {
                return "Merkez / Kaporta";
            }

            return $"{yatay} {dikey}";
        }

        private static (DenseTensor<float> Tensor, float Oran, int PadLeft, int PadTop) LetterBoxTensorOlustur(Bitmap kaynak, int inputSize)
        {
            int origW = kaynak.Width;
            int origH = kaynak.Height;

            float r = Math.Min((float)inputSize / origW, (float)inputSize / origH);
            int newW = Math.Max(1, (int)Math.Round(origW * r));
            int newH = Math.Max(1, (int)Math.Round(origH * r));
            float dw = (inputSize - newW) / 2.0f;
            float dh = (inputSize - newH) / 2.0f;
            int padLeft = (int)Math.Round(dw - 0.1f);
            int padTop = (int)Math.Round(dh - 0.1f);

            using var tuval = new Bitmap(inputSize, inputSize, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(tuval))
            {
                g.Clear(Color.FromArgb(114, 114, 114));
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.SmoothingMode = SmoothingMode.None;
                g.DrawImage(kaynak, padLeft, padTop, newW, newH);
            }

            var tensor = new DenseTensor<float>(new[] { 1, 3, inputSize, inputSize });
            var rect = new Rectangle(0, 0, inputSize, inputSize);
            BitmapData data = tuval.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);

            try
            {
                int stride = data.Stride;
                int byteSayisi = Math.Abs(stride) * inputSize;
                byte[] pikseller = new byte[byteSayisi];
                Marshal.Copy(data.Scan0, pikseller, 0, byteSayisi);

                int kanalBoyutu = inputSize * inputSize;
                var hedef = tensor.Buffer.Span;

                for (int y = 0; y < inputSize; y++)
                {
                    int satirBaslangic = y * stride;
                    int hedefSatir = y * inputSize;
                    for (int x = 0; x < inputSize; x++)
                    {
                        int p = satirBaslangic + (x * 3);
                        int dst = hedefSatir + x;

                        // GDI+ Format24bppRgb bellek sırası: B, G, R -> Tensör sırası: R, G, B
                        hedef[dst] = pikseller[p + 2] / 255.0f;
                        hedef[kanalBoyutu + dst] = pikseller[p + 1] / 255.0f;
                        hedef[(kanalBoyutu * 2) + dst] = pikseller[p] / 255.0f;
                    }
                }
            }
            finally
            {
                tuval.UnlockBits(data);
            }

            return (tensor, r, padLeft, padTop);
        }

        private static float IouHesapla(HamKutu a, HamKutu b)
        {
            float xx1 = Math.Max(a.X1, b.X1);
            float yy1 = Math.Max(a.Y1, b.Y1);
            float xx2 = Math.Min(a.X2, b.X2);
            float yy2 = Math.Min(a.Y2, b.Y2);

            float w = Math.Max(0f, xx2 - xx1);
            float h = Math.Max(0f, yy2 - yy1);
            float kesisim = w * h;

            float alanA = Math.Max(0f, a.X2 - a.X1) * Math.Max(0f, a.Y2 - a.Y1);
            float alanB = Math.Max(0f, b.X2 - b.X1) * Math.Max(0f, b.Y2 - b.Y1);
            float birlesim = alanA + alanB - kesisim;

            return birlesim <= 0f ? 0f : kesisim / birlesim;
        }

        private static List<HamKutu> NmsUygula(List<HamKutu> adaylar, float iouEsigi)
        {
            var secilen = new List<HamKutu>();
            foreach (var grup in adaylar.GroupBy(a => a.SinifId))
            {
                var sirali = grup.OrderByDescending(a => a.Skor).ToList();
                var aktif = new bool[sirali.Count];
                Array.Fill(aktif, true);

                for (int i = 0; i < sirali.Count; i++)
                {
                    if (!aktif[i]) continue;
                    var enIyi = sirali[i];
                    secilen.Add(enIyi);

                    for (int j = i + 1; j < sirali.Count; j++)
                    {
                        if (!aktif[j]) continue;
                        if (IouHesapla(enIyi, sirali[j]) > iouEsigi)
                        {
                            aktif[j] = false;
                        }
                    }
                }
            }

            return secilen.OrderByDescending(k => k.Skor).ToList();
        }

        public Task<YoloSistemDurumu> SistemDurumuKontrolEtAsync(CancellationToken ct = default)
        {
            return Task.Run(() =>
            {
                try
                {
                    ct.ThrowIfCancellationRequested();
                    OturumAl();
                    return new YoloSistemDurumu
                    {
                        Hazir = true,
                        PythonYolu = "Yerleşik C# ONNX Runtime (Python Gerekmez)",
                        UltralyticsSurum = "Microsoft.ML.OnnxRuntime 1.32.0 (YOLO11/v8)",
                        ModelVar = true,
                        Siniflar = _modelSiniflari.ToList(),
                        Mesaj = $"Yerleşik AI motoru hazır (Python kurulumu gerekmez, {_modelSiniflari.Length} sınıf)"
                    };
                }
                catch (Exception ex)
                {
                    return new YoloSistemDurumu
                    {
                        Hazir = false,
                        PythonYolu = "Yerleşik C# ONNX Runtime",
                        ModelVar = false,
                        Mesaj = "AI motoru başlatılamadı: " + ex.Message
                    };
                }
            }, ct);
        }

        public Task<YoloAnalizSonucu> TespitEtAsync(string gorselYolu, double guvenEsigi = 0.25, CancellationToken ct = default)
        {
            return Task.Run(() =>
            {
                if (string.IsNullOrWhiteSpace(gorselYolu) || !File.Exists(gorselYolu))
                {
                    return new YoloAnalizSonucu
                    {
                        Basarili = false,
                        HataMesaji = "Seçilen görsel dosyası bulunamadı."
                    };
                }

                try
                {
                    ct.ThrowIfCancellationRequested();
                    var sw = Stopwatch.StartNew();

                    var oturum = OturumAl();
                    using var kaynak = GorselServisi.GorselYukleKopya(gorselYolu);
                    if (kaynak == null)
                    {
                        return new YoloAnalizSonucu
                        {
                            Basarili = false,
                            HataMesaji = "Görsel dosyası okunamadı."
                        };
                    }

                    int origW = kaynak.Width;
                    int origH = kaynak.Height;
                    var (tensor, r, padLeft, padTop) = LetterBoxTensorOlustur(kaynak, _girisBoyut);

                    var girdiler = new List<NamedOnnxValue>
                    {
                        NamedOnnxValue.CreateFromTensor(_girisAdi, tensor)
                    };

                    Tensor<float> cikti;
                    lock (_oturumKilit)
                    {
                        using var sonuclar = oturum.Run(girdiler);
                        cikti = sonuclar.First().AsTensor<float>().Clone();
                    }

                    // Çıktı boyutu: [1, 4 + sinifSayisi, anchorSayisi]
                    int kanalSayisi = cikti.Dimensions[1];
                    int anchorSayisi = cikti.Dimensions[2];
                    int sinifSayisi = kanalSayisi - 4;
                    float esik = (float)Math.Clamp(guvenEsigi, 0.05, 0.95);

                    var adaylar = new List<HamKutu>();
                    for (int a = 0; a < anchorSayisi; a++)
                    {
                        int enIyiSinif = -1;
                        float enIyiSkor = esik;

                        for (int c = 0; c < sinifSayisi; c++)
                        {
                            float skor = cikti[0, 4 + c, a];
                            if (skor > enIyiSkor)
                            {
                                enIyiSkor = skor;
                                enIyiSinif = c;
                            }
                        }

                        if (enIyiSinif < 0)
                        {
                            continue;
                        }

                        float cx = cikti[0, 0, a];
                        float cy = cikti[0, 1, a];
                        float bw = cikti[0, 2, a];
                        float bh = cikti[0, 3, a];

                        float x1 = Math.Clamp(((cx - (bw / 2f)) - padLeft) / r, 0f, origW);
                        float y1 = Math.Clamp(((cy - (bh / 2f)) - padTop) / r, 0f, origH);
                        float x2 = Math.Clamp(((cx + (bw / 2f)) - padLeft) / r, Math.Min(origW, x1 + 1f), origW);
                        float y2 = Math.Clamp(((cy + (bh / 2f)) - padTop) / r, Math.Min(origH, y1 + 1f), origH);

                        adaylar.Add(new HamKutu
                        {
                            SinifId = enIyiSinif,
                            Skor = enIyiSkor,
                            X1 = x1,
                            Y1 = y1,
                            X2 = x2,
                            Y2 = y2
                        });
                    }

                    var temizKutular = NmsUygula(adaylar, VarsayilanIouEsigi);
                    var tespitler = new List<HasarTespit>(temizKutular.Count);

                    for (int i = 0; i < temizKutular.Count; i++)
                    {
                        var k = temizKutular[i];
                        string hamEtiket = k.SinifId >= 0 && k.SinifId < _modelSiniflari.Length
                            ? _modelSiniflari[k.SinifId]
                            : $"Sinif_{k.SinifId}";

                        float w = Math.Max(1f, k.X2 - k.X1);
                        float h = Math.Max(1f, k.Y2 - k.Y1);
                        float cxOrig = k.X1 + (w / 2f);
                        float cyOrig = k.Y1 + (h / 2f);

                        tespitler.Add(new HasarTespit
                        {
                            HasarId = i + 1,
                            Tur = EtiketTurkcelestir(hamEtiket),
                            Konum = KonumHesapla(cxOrig, cyOrig, origW, origH),
                            Guven = Math.Round(k.Skor, 4),
                            X = (float)Math.Round(k.X1, 2),
                            Y = (float)Math.Round(k.Y1, 2),
                            W = (float)Math.Round(w, 2),
                            H = (float)Math.Round(h, 2)
                        });
                    }

                    sw.Stop();
                    return new YoloAnalizSonucu
                    {
                        Basarili = true,
                        Tespitler = tespitler,
                        SureMs = (int)sw.ElapsedMilliseconds,
                        ModelAdi = ModelDosyaAdi
                    };
                }
                catch (Exception ex)
                {
                    return new YoloAnalizSonucu
                    {
                        Basarili = false,
                        HataMesaji = "ONNX analiz hatası: " + ex.Message
                    };
                }
            }, ct);
        }
    }
}
