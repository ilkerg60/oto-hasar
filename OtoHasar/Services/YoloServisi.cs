using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OtoHasar.Models;

namespace OtoHasar.Services
{
    public sealed class YoloServisi
    {
        private const string KaynakBetikAdi = "OtoHasar.Embedded.yolo_analiz.py";
        private const string KaynakModelAdi = "OtoHasar.Embedded.trained.pt";
        private const string PythonEksikMesaji =
            "Bu bilgisayarda Python bulunamadı. Canlı hasar analizi için Python 3.10+ kurup " +
            "'AI_Kurulum_Kontrol.bat' dosyasını (veya 'pip install ultralytics pillow' komutunu) çalıştırın.";

        private static readonly object _cikarKilit = new();
        private static bool _betikBuSurecteCikarildi;

        private readonly string _projeKlasoru;

        public YoloServisi(string? projeKlasoru = null)
        {
            _projeKlasoru = string.IsNullOrWhiteSpace(projeKlasoru)
                ? AppDomain.CurrentDomain.BaseDirectory
                : projeKlasoru;
        }

        private (string BetikYolu, string ModelYolu) DosyaYollariniHazirla()
        {
            string diskBetik = Path.Combine(_projeKlasoru, "yolo_analiz.py");
            string diskModel = Path.Combine(_projeKlasoru, "trained.pt");
            if (File.Exists(diskBetik) && File.Exists(diskModel))
            {
                return (diskBetik, diskModel);
            }

            return GomuluDosyalariHazirla();
        }

        private static (string BetikYolu, string ModelYolu) GomuluDosyalariHazirla()
        {
            string hedefKlasor = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "OtoHasar",
                "ai_motor");

            string betikYolu = Path.Combine(hedefKlasor, "yolo_analiz.py");
            string modelYolu = Path.Combine(hedefKlasor, "trained.pt");

            lock (_cikarKilit)
            {
                Directory.CreateDirectory(hedefKlasor);
                var assembly = typeof(YoloServisi).Assembly;

                if (!_betikBuSurecteCikarildi || !File.Exists(betikYolu))
                {
                    KaynagiCikar(assembly, KaynakBetikAdi, betikYolu, herZamanYaz: true);
                    _betikBuSurecteCikarildi = true;
                }

                KaynagiCikar(assembly, KaynakModelAdi, modelYolu, herZamanYaz: false);
            }

            return (betikYolu, modelYolu);
        }

        private static void KaynagiCikar(Assembly assembly, string kaynakAdi, string hedefYol, bool herZamanYaz)
        {
            using var stream = assembly.GetManifestResourceStream(kaynakAdi);
            if (stream == null)
            {
                return;
            }

            if (!herZamanYaz && File.Exists(hedefYol))
            {
                var info = new FileInfo(hedefYol);
                if (info.Length == stream.Length)
                {
                    return;
                }
            }

            string geciciYol = hedefYol + ".tmp";
            using (var fs = new FileStream(geciciYol, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.CopyTo(fs);
            }

            File.Move(geciciYol, hedefYol, overwrite: true);
        }

        private (string Exe, string OnArguman)? PythonBul()
        {
            string venvPython = Path.Combine(_projeKlasoru, ".venv", "Scripts", "python.exe");
            if (File.Exists(venvPython) && KomutCalisiyorMu(venvPython, "--version"))
            {
                return (venvPython, string.Empty);
            }

            if (KomutCalisiyorMu("python", "--version"))
            {
                return ("python", string.Empty);
            }

            if (KomutCalisiyorMu("py", "-3 --version"))
            {
                return ("py", "-3 ");
            }

            foreach (var aday in StandartPythonAdaylari())
            {
                if (File.Exists(aday) && KomutCalisiyorMu(aday, "--version"))
                {
                    return (aday, string.Empty);
                }
            }

            return null;
        }

        private static IEnumerable<string> StandartPythonAdaylari()
        {
            var kokler = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Python"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)),
                @"C:\"
            };

            foreach (var kok in kokler)
            {
                if (string.IsNullOrWhiteSpace(kok) || !Directory.Exists(kok))
                {
                    continue;
                }

                List<string> altlar;
                try
                {
                    altlar = Directory.GetDirectories(kok, "Python3*")
                        .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                }
                catch
                {
                    continue;
                }

                foreach (var alt in altlar)
                {
                    yield return Path.Combine(alt, "python.exe");
                }
            }

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrWhiteSpace(userProfile))
            {
                yield return Path.Combine(userProfile, "miniconda3", "python.exe");
                yield return Path.Combine(userProfile, "anaconda3", "python.exe");
            }
        }

        private static bool KomutCalisiyorMu(string exe, string arguman)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = arguman,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var p = Process.Start(psi);
                if (p == null) return false;
                if (!p.WaitForExit(3000))
                {
                    try { p.Kill(true); } catch { }
                    return false;
                }
                return p.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private async Task<(int ExitCode, string Stdout, string Stderr, bool ZamanAsimi)> CalistirAsync(
            string exe,
            string arguments,
            int timeoutMs,
            CancellationToken ct)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using var proc = Process.Start(psi);
            if (proc == null)
            {
                return (-1, string.Empty, "Python süreci başlatılamadı.", false);
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeoutMs);

            var outTask = proc.StandardOutput.ReadToEndAsync(cts.Token);
            var errTask = proc.StandardError.ReadToEndAsync(cts.Token);

            try
            {
                await proc.WaitForExitAsync(cts.Token).ConfigureAwait(false);
                string stdout = await outTask.ConfigureAwait(false);
                string stderr = await errTask.ConfigureAwait(false);
                return (proc.ExitCode, stdout, stderr, false);
            }
            catch (OperationCanceledException)
            {
                try { proc.Kill(true); } catch { }
                bool timeout = !ct.IsCancellationRequested;
                return (-1, string.Empty, timeout ? "İşlem zaman aşımına uğradı." : "İşlem iptal edildi.", timeout);
            }
        }

        private static string? JsonAyikla(string stdout)
        {
            if (string.IsNullOrWhiteSpace(stdout))
            {
                return null;
            }

            string temiz = stdout.Trim();
            if (temiz.StartsWith("{") && temiz.EndsWith("}"))
            {
                return temiz;
            }

            var satirlar = temiz.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = satirlar.Length - 1; i >= 0; i--)
            {
                string satir = satirlar[i].Trim();
                if (satir.StartsWith("{") && satir.EndsWith("}"))
                {
                    return satir;
                }
            }

            int sonAc = temiz.LastIndexOf('{');
            int sonKapa = temiz.LastIndexOf('}');
            if (sonAc >= 0 && sonKapa > sonAc)
            {
                return temiz.Substring(sonAc, sonKapa - sonAc + 1);
            }

            return null;
        }

        public async Task<YoloSistemDurumu> SistemDurumuKontrolEtAsync(CancellationToken ct = default)
        {
            var (betikYolu, modelYolu) = DosyaYollariniHazirla();
            if (!File.Exists(betikYolu))
            {
                return new YoloSistemDurumu
                {
                    Hazir = false,
                    ModelVar = File.Exists(modelYolu),
                    Mesaj = $"yolo_analiz.py bulunamadı: {betikYolu}"
                };
            }

            var python = PythonBul();
            if (!python.HasValue)
            {
                return new YoloSistemDurumu
                {
                    Hazir = false,
                    ModelVar = File.Exists(modelYolu),
                    Mesaj = PythonEksikMesaji
                };
            }

            var (exe, onArg) = python.Value;
            string args = $"{onArg}\"{betikYolu}\" --check \"{modelYolu}\"";

            try
            {
                var (exitCode, stdout, stderr, zamanAsimi) = await CalistirAsync(exe, args, 45_000, ct).ConfigureAwait(false);
                if (zamanAsimi)
                {
                    return new YoloSistemDurumu
                    {
                        Hazir = false,
                        PythonYolu = exe,
                        ModelVar = File.Exists(modelYolu),
                        Mesaj = "YOLO sağlık kontrolü zaman aşımına uğradı."
                    };
                }

                string? jsonMetin = JsonAyikla(stdout);
                if (jsonMetin == null)
                {
                    string detay = string.IsNullOrWhiteSpace(stderr) ? "Çıktı alınamadı." : stderr.Trim();
                    return new YoloSistemDurumu
                    {
                        Hazir = false,
                        PythonYolu = exe,
                        ModelVar = File.Exists(modelYolu),
                        Mesaj = $"Python/YOLO yanıtı okunamadı: {detay}"
                    };
                }

                using var doc = JsonDocument.Parse(jsonMetin);
                var root = doc.RootElement;
                bool ok = root.TryGetProperty("ok", out var okEl) && okEl.GetBoolean();
                string surum = root.TryGetProperty("ultralytics", out var uEl) ? (uEl.GetString() ?? string.Empty) : string.Empty;
                bool modelVar = root.TryGetProperty("model_var", out var mEl) && mEl.GetBoolean();
                string hata = root.TryGetProperty("hata", out var hEl) ? (hEl.GetString() ?? string.Empty) : string.Empty;

                var siniflar = new List<string>();
                if (root.TryGetProperty("siniflar", out var sEl) && sEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in sEl.EnumerateArray())
                    {
                        string? s = item.GetString();
                        if (!string.IsNullOrWhiteSpace(s))
                        {
                            siniflar.Add(s);
                        }
                    }
                }

                return new YoloSistemDurumu
                {
                    Hazir = ok && exitCode == 0,
                    PythonYolu = exe,
                    UltralyticsSurum = surum,
                    ModelVar = modelVar,
                    Siniflar = siniflar,
                    Mesaj = ok && exitCode == 0
                        ? $"YOLO hazır (ultralytics {surum}, {siniflar.Count} sınıf)"
                        : (string.IsNullOrWhiteSpace(hata) ? "YOLO hazır değil." : hata)
                };
            }
            catch (Exception ex)
            {
                return new YoloSistemDurumu
                {
                    Hazir = false,
                    PythonYolu = exe,
                    ModelVar = File.Exists(modelYolu),
                    Mesaj = "Kontrol hatası: " + ex.Message
                };
            }
        }

        public async Task<YoloAnalizSonucu> TespitEtAsync(string gorselYolu, double guvenEsigi = 0.25, CancellationToken ct = default)
        {
            if (!File.Exists(gorselYolu))
            {
                return new YoloAnalizSonucu
                {
                    Basarili = false,
                    HataMesaji = "Seçilen görsel dosyası bulunamadı."
                };
            }

            var (betikYolu, modelYolu) = DosyaYollariniHazirla();
            if (!File.Exists(betikYolu))
            {
                return new YoloAnalizSonucu
                {
                    Basarili = false,
                    HataMesaji = "yolo_analiz.py betiği hazırlanamadı."
                };
            }

            if (!File.Exists(modelYolu))
            {
                return new YoloAnalizSonucu
                {
                    Basarili = false,
                    HataMesaji = "trained.pt model dosyası hazırlanamadı."
                };
            }

            var python = PythonBul();
            if (!python.HasValue)
            {
                return new YoloAnalizSonucu
                {
                    Basarili = false,
                    HataMesaji = PythonEksikMesaji
                };
            }

            double clampedConf = Math.Clamp(guvenEsigi, 0.05, 0.95);
            string confMetin = clampedConf.ToString("0.00", CultureInfo.InvariantCulture);

            var (exe, onArg) = python.Value;
            string args = $"{onArg}\"{betikYolu}\" \"{gorselYolu}\" \"{modelYolu}\" {confMetin}";

            var (exitCode, stdout, stderr, zamanAsimi) = await CalistirAsync(exe, args, 120_000, ct).ConfigureAwait(false);
            if (zamanAsimi)
            {
                return new YoloAnalizSonucu
                {
                    Basarili = false,
                    HataMesaji = "YOLO analizi zaman aşımına uğradı (120 sn)."
                };
            }

            string? jsonMetin = JsonAyikla(stdout);
            if (jsonMetin == null)
            {
                string detay = string.IsNullOrWhiteSpace(stderr)
                    ? "Python betiği geçerli bir JSON çıktısı üretmedi."
                    : stderr.Trim();
                return new YoloAnalizSonucu
                {
                    Basarili = false,
                    HataMesaji = detay
                };
            }

            try
            {
                using var doc = JsonDocument.Parse(jsonMetin);
                var root = doc.RootElement;

                bool ok = root.TryGetProperty("ok", out var okEl) && okEl.GetBoolean();
                if (!ok || exitCode != 0)
                {
                    string hata = root.TryGetProperty("hata", out var hEl)
                        ? (hEl.GetString() ?? "Bilinmeyen analiz hatası.")
                        : "Analiz başarısız oldu.";
                    return new YoloAnalizSonucu
                    {
                        Basarili = false,
                        HataMesaji = hata
                    };
                }

                int sureMs = root.TryGetProperty("sure_ms", out var sEl) ? sEl.GetInt32() : 0;
                string modelAdi = root.TryGetProperty("model", out var mEl) ? (mEl.GetString() ?? "trained.pt") : "trained.pt";

                var tespitler = new List<HasarTespit>();
                if (root.TryGetProperty("tespitler", out var tEl) && tEl.ValueKind == JsonValueKind.Array)
                {
                    int idx = 1;
                    foreach (var item in tEl.EnumerateArray())
                    {
                        string tur = item.TryGetProperty("tur", out var turEl) ? (turEl.GetString() ?? "Tespit") : "Tespit";
                        string konum = item.TryGetProperty("konum", out var kEl) ? (kEl.GetString() ?? "Görsel Bölgesi") : "Görsel Bölgesi";
                        double guven = item.TryGetProperty("guven", out var gEl) ? gEl.GetDouble() : 0;
                        float x = item.TryGetProperty("x", out var xEl) ? (float)xEl.GetDouble() : 0;
                        float y = item.TryGetProperty("y", out var yEl) ? (float)yEl.GetDouble() : 0;
                        float w = item.TryGetProperty("w", out var wEl) ? (float)wEl.GetDouble() : 1;
                        float h = item.TryGetProperty("h", out var hBoxEl) ? (float)hBoxEl.GetDouble() : 1;

                        tespitler.Add(new HasarTespit
                        {
                            HasarId = idx++,
                            Tur = string.IsNullOrWhiteSpace(tur) ? "Tespit" : tur,
                            Konum = string.IsNullOrWhiteSpace(konum) ? "Görsel Bölgesi" : konum,
                            Guven = guven,
                            X = x,
                            Y = y,
                            W = w,
                            H = h
                        });
                    }
                }

                return new YoloAnalizSonucu
                {
                    Basarili = true,
                    Tespitler = tespitler,
                    SureMs = sureMs,
                    ModelAdi = modelAdi
                };
            }
            catch (JsonException ex)
            {
                return new YoloAnalizSonucu
                {
                    Basarili = false,
                    HataMesaji = "YOLO çıktısı çözümlenemedi: " + ex.Message
                };
            }
        }
    }
}
