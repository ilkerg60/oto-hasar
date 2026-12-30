using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using OtoHasar.Models;
using OtoHasar.Services;

namespace OtoHasar.UI
{
    public sealed class AdminKayitlarForm : Form
    {
        private readonly VeriDeposu _depo;
        private readonly YoloServisi _yolo;
        private readonly KullaniciBilgisi _aktifKullanici;

        private readonly TextBox _txtLogAra;
        private readonly ComboBox _cmbLogTur;
        private readonly DataGridView _dgvLoglar;

        private readonly DataGridView _dgvKullanicilar;
        private readonly Button _btnRolDegistir;
        private readonly Button _btnSifreSifirla;
        private readonly Button _btnKullaniciSil;

        private readonly Label _lblSistemBilgi;
        private readonly Button _btnYoloKontrol;

        public AdminKayitlarForm(VeriDeposu depo, YoloServisi yolo, KullaniciBilgisi aktifKullanici)
        {
            _depo = depo;
            _yolo = yolo;
            _aktifKullanici = aktifKullanici;

            this.Text = "OtoHasar - Yönetim Konsolu";
            this.Size = new Size(1020, 620);
            this.MinimumSize = new Size(860, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Tema.TuvalArka;
            this.Font = Tema.FontNormal;

            var ust = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Tema.MenuArka
            };

            var lblBaslik = new Label
            {
                Text = "Yönetim Konsolu — Loglar, Kullanıcılar ve Sistem Durumu",
                ForeColor = Color.White,
                Font = Tema.FontAltBaslik,
                Location = new Point(18, 16),
                AutoSize = true
            };

            var btnYenile = new Button
            {
                Text = "Tümünü Yenile",
                Dock = DockStyle.Fill
            };
            Tema.ButonStilUygula(btnYenile, ButonTuru.Secondary);
            btnYenile.Click += (s, e) => TumunuYukle();

            var pnlYenileSag = new Panel
            {
                Dock = DockStyle.Right,
                Width = 142,
                Padding = new Padding(0, 10, 16, 10),
                BackColor = Color.Transparent
            };
            pnlYenileSag.Controls.Add(btnYenile);

            ust.Controls.AddRange(new Control[] { lblBaslik, pnlYenileSag });

            var tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(14, 6),
                Font = Tema.FontNormal
            };

            // Sekme 1: İşlem Logları
            var tabLog = new TabPage("İşlem Logları") { BackColor = Tema.TuvalArka, Padding = new Padding(12) };

            var logUst = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.White,
                Padding = new Padding(8, 6, 8, 6),
                WrapContents = false
            };

            _txtLogAra = new TextBox { PlaceholderText = "Kullanıcı, işlem veya detay ara...", Width = 260, Margin = new Padding(0, 3, 8, 0) };
            _txtLogAra.TextChanged += (s, e) => LoglariYukle();

            _cmbLogTur = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, Margin = new Padding(0, 2, 8, 0) };
            _cmbLogTur.SelectedIndexChanged += (s, e) => LoglariYukle();

            var btnLogTemizle = new Button { Text = "Filtreyi Temizle", Size = new Size(125, 29), Margin = new Padding(0, 0, 8, 0) };
            Tema.ButonStilUygula(btnLogTemizle, ButonTuru.Secondary);
            btnLogTemizle.Click += (s, e) =>
            {
                _txtLogAra.Clear();
                if (_cmbLogTur.Items.Count > 0) _cmbLogTur.SelectedIndex = 0;
            };

            var btnCsv = new Button { Text = "CSV Dışa Aktar", Size = new Size(125, 29) };
            Tema.ButonStilUygula(btnCsv, ButonTuru.Primary);
            btnCsv.Click += LogCsvAktar;

            logUst.Controls.AddRange(new Control[] { _txtLogAra, _cmbLogTur, btnLogTemizle, btnCsv });

            _dgvLoglar = new DataGridView { Dock = DockStyle.Fill };
            Tema.GridStilUygula(_dgvLoglar);

            var logKart = Tema.KartPanelOlustur();
            logKart.Dock = DockStyle.Fill;
            logKart.Padding = new Padding(1);
            logKart.Controls.Add(_dgvLoglar);

            tabLog.Controls.Add(logKart);
            tabLog.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            tabLog.Controls.Add(logUst);

            // Sekme 2: Kullanıcı Yönetimi
            var tabKullanici = new TabPage("Kullanıcı Yönetimi") { BackColor = Tema.TuvalArka, Padding = new Padding(12) };

            var kulUst = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.White,
                Padding = new Padding(8, 7, 8, 7),
                WrapContents = false
            };

            _btnRolDegistir = new Button { Text = "Rol Değiştir (Admin/Kullanıcı)", Size = new Size(210, 30), Margin = new Padding(0, 0, 8, 0) };
            Tema.ButonStilUygula(_btnRolDegistir, ButonTuru.Primary);
            _btnRolDegistir.Click += RolDegistir;

            _btnSifreSifirla = new Button { Text = "Şifre Sıfırla", Size = new Size(120, 30), Margin = new Padding(0, 0, 8, 0) };
            Tema.ButonStilUygula(_btnSifreSifirla, ButonTuru.Secondary);
            _btnSifreSifirla.Click += SifreSifirla;

            _btnKullaniciSil = new Button { Text = "Kullanıcı Sil", Size = new Size(120, 30) };
            Tema.ButonStilUygula(_btnKullaniciSil, ButonTuru.Danger);
            _btnKullaniciSil.Click += KullaniciSil;

            kulUst.Controls.AddRange(new Control[] { _btnRolDegistir, _btnSifreSifirla, _btnKullaniciSil });

            _dgvKullanicilar = new DataGridView { Dock = DockStyle.Fill, MultiSelect = false };
            Tema.GridStilUygula(_dgvKullanicilar);

            var kulKart = Tema.KartPanelOlustur();
            kulKart.Dock = DockStyle.Fill;
            kulKart.Padding = new Padding(1);
            kulKart.Controls.Add(_dgvKullanicilar);

            tabKullanici.Controls.Add(kulKart);
            tabKullanici.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            tabKullanici.Controls.Add(kulUst);

            // Sekme 3: Sistem Durumu
            var tabSistem = new TabPage("Sistem Durumu") { BackColor = Tema.TuvalArka, Padding = new Padding(16) };

            var sisKart = Tema.KartPanelOlustur();
            sisKart.Dock = DockStyle.Fill;
            sisKart.Padding = new Padding(22);

            _btnYoloKontrol = new Button { Text = "AI Motor Durumunu Yeniden Test Et", Size = new Size(290, 36), Location = new Point(22, 22) };
            Tema.ButonStilUygula(_btnYoloKontrol, ButonTuru.Primary);
            _btnYoloKontrol.Click += async (s, e) => await SistemDurumuYukleAsync();

            _lblSistemBilgi = new Label
            {
                Location = new Point(22, 74),
                Size = new Size(900, 380),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                Font = new Font("Consolas", 10f),
                ForeColor = Tema.YaziAna,
                Text = "Sistem bilgileri yükleniyor..."
            };

            sisKart.Controls.AddRange(new Control[] { _btnYoloKontrol, _lblSistemBilgi });
            tabSistem.Controls.Add(sisKart);

            tabs.TabPages.Add(tabLog);
            tabs.TabPages.Add(tabKullanici);
            tabs.TabPages.Add(tabSistem);

            this.Controls.Add(tabs);
            this.Controls.Add(ust);

            this.Load += async (s, e) =>
            {
                TumunuYukle();
                await SistemDurumuYukleAsync();
            };
        }

        private void TumunuYukle()
        {
            try
            {
                var seciliTur = _cmbLogTur.SelectedItem?.ToString() ?? "Tümü";
                var turler = _depo.LogIslemTurleriGetir();
                _cmbLogTur.BeginUpdate();
                _cmbLogTur.Items.Clear();
                foreach (var t in turler) _cmbLogTur.Items.Add(t);
                int idx = _cmbLogTur.Items.IndexOf(seciliTur);
                _cmbLogTur.SelectedIndex = idx >= 0 ? idx : 0;
                _cmbLogTur.EndUpdate();
            }
            catch
            {
            }

            LoglariYukle();
            KullanicilariYukle();
        }

        private void LoglariYukle()
        {
            try
            {
                string? tur = _cmbLogTur.SelectedItem?.ToString();
                _dgvLoglar.DataSource = _depo.LoglariGetir(_txtLogAra.Text, tur);
                if (_dgvLoglar.Columns["LogID"] != null)
                {
                    _dgvLoglar.Columns["LogID"]!.Width = 65;
                    _dgvLoglar.Columns["LogID"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                }
                if (_dgvLoglar.Columns["KullaniciID"] != null)
                {
                    _dgvLoglar.Columns["KullaniciID"]!.Visible = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Loglar alınamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void KullanicilariYukle()
        {
            try
            {
                _dgvKullanicilar.DataSource = _depo.TumKullanicilariGetir();
                if (_dgvKullanicilar.Columns["KullaniciID"] != null)
                {
                    _dgvKullanicilar.Columns["KullaniciID"]!.HeaderText = "ID";
                    _dgvKullanicilar.Columns["KullaniciID"]!.Width = 55;
                    _dgvKullanicilar.Columns["KullaniciID"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kullanıcılar alınamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LogCsvAktar(object? sender, EventArgs e)
        {
            if (_dgvLoglar.DataSource is not DataTable dt || dt.Rows.Count == 0)
            {
                MessageBox.Show("Dışa aktarılacak log kaydı yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                FileName = $"OtoHasar_Loglar_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                Filter = "CSV Dosyası (*.csv)|*.csv",
                DefaultExt = "csv"
            };

            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                string csv = RaporServisi.DataTableCsvOlustur(dt);
                File.WriteAllText(sfd.FileName, csv, new UTF8Encoding(true));
                _depo.LogKaydet("LOG_EXPORT", $"{dt.Rows.Count} log kaydı CSV olarak aktarıldı.", _aktifKullanici.KullaniciId, _aktifKullanici.KullaniciAdi, _aktifKullanici.Rol);
                MessageBox.Show("Loglar CSV olarak kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dışa aktarma hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private (int Id, string Kadi, string Rol)? SeciliKullanici()
        {
            if (_dgvKullanicilar.CurrentRow == null) return null;
            var idVal = _dgvKullanicilar.CurrentRow.Cells["KullaniciID"]?.Value;
            if (idVal == null || !int.TryParse(idVal.ToString(), out int id)) return null;

            string kadi = _dgvKullanicilar.CurrentRow.Cells["KullaniciAdi"]?.Value?.ToString() ?? string.Empty;
            string rol = _dgvKullanicilar.CurrentRow.Cells["Rol"]?.Value?.ToString() ?? "Kullanici";
            return (id, kadi, rol);
        }

        private void RolDegistir(object? sender, EventArgs e)
        {
            var secili = SeciliKullanici();
            if (!secili.HasValue)
            {
                MessageBox.Show("Lütfen bir kullanıcı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string yeniRol = string.Equals(secili.Value.Rol, "Admin", StringComparison.OrdinalIgnoreCase) ? "Kullanici" : "Admin";
            if (MessageBox.Show(
                $"'{secili.Value.Kadi}' kullanıcısının rolü '{yeniRol}' olarak değiştirilsin mi?",
                "Rol Değişikliği",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            var sonuc = _depo.KullaniciRolGuncelle(secili.Value.Id, yeniRol, _aktifKullanici.KullaniciId);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _depo.LogKaydet("ROL_GUNCELLE", $"{secili.Value.Kadi} rolü {yeniRol} yapıldı.", _aktifKullanici.KullaniciId, _aktifKullanici.KullaniciAdi, _aktifKullanici.Rol);
            TumunuYukle();
            MessageBox.Show(sonuc.Mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void SifreSifirla(object? sender, EventArgs e)
        {
            var secili = SeciliKullanici();
            if (!secili.HasValue)
            {
                MessageBox.Show("Lütfen bir kullanıcı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string? yeniSifre = YeniSifreDialogGoster(secili.Value.Kadi);
            if (yeniSifre == null) return;

            var sonuc = _depo.KullaniciSifreSifirla(secili.Value.Id, yeniSifre);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _depo.LogKaydet("SIFRE_SIFIRLA", $"{secili.Value.Kadi} şifresi yönetici tarafından sıfırlandı.", _aktifKullanici.KullaniciId, _aktifKullanici.KullaniciAdi, _aktifKullanici.Rol);
            TumunuYukle();
            MessageBox.Show(sonuc.Mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private string? YeniSifreDialogGoster(string kullaniciAdi)
        {
            using var dlg = new Form
            {
                Text = $"Şifre Sıfırla — {kullaniciAdi}",
                Size = new Size(360, 175),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White,
                Font = Tema.FontNormal
            };

            var lbl = new Label { Text = "Yeni şifre (en az 4 karakter):", Location = new Point(18, 18), AutoSize = true };
            var txt = new TextBox { Location = new Point(18, 44), Size = new Size(306, 26), UseSystemPasswordChar = true };
            var btnTamam = new Button { Text = "Kaydet", Location = new Point(148, 86), Size = new Size(85, 32), DialogResult = DialogResult.OK };
            Tema.ButonStilUygula(btnTamam, ButonTuru.Primary);
            var btnIptal = new Button { Text = "İptal", Location = new Point(239, 86), Size = new Size(85, 32), DialogResult = DialogResult.Cancel };
            Tema.ButonStilUygula(btnIptal, ButonTuru.Secondary);

            dlg.Controls.AddRange(new Control[] { lbl, txt, btnTamam, btnIptal });
            dlg.AcceptButton = btnTamam;
            dlg.CancelButton = btnIptal;

            return dlg.ShowDialog(this) == DialogResult.OK ? txt.Text : null;
        }

        private void KullaniciSil(object? sender, EventArgs e)
        {
            var secili = SeciliKullanici();
            if (!secili.HasValue)
            {
                MessageBox.Show("Lütfen silinecek kullanıcıyı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show(
                $"'{secili.Value.Kadi}' kullanıcısı ve bağlı tüm araç/analiz kayıtları silinsin mi?",
                "Kullanıcı Sil",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            var (sonuc, gorseller) = _depo.KullaniciSil(secili.Value.Id, _aktifKullanici.KullaniciId);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            foreach (var g in gorseller) GorselServisi.DosyaGuvenliSil(g);
            _depo.LogKaydet("KULLANICI_SIL", $"{secili.Value.Kadi} silindi.", _aktifKullanici.KullaniciId, _aktifKullanici.KullaniciAdi, _aktifKullanici.Rol);
            TumunuYukle();
            MessageBox.Show(sonuc.Mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task SistemDurumuYukleAsync()
        {
            _btnYoloKontrol.Enabled = false;
            _lblSistemBilgi.Text = "Python / YOLO motoru kontrol ediliyor, lütfen bekleyin...";

            var sb = new StringBuilder();
            try
            {
                var dbBilgi = new FileInfo(Veritabani.DbYolu);
                double dbMb = dbBilgi.Exists ? dbBilgi.Length / 1024.0 / 1024.0 : 0;

                string ciktiKlasor = Veritabani.AnalizCiktilariKlasoru;
                int dosyaSayisi = 0;
                double klasorMb = 0;
                if (Directory.Exists(ciktiKlasor))
                {
                    var dosyalar = new DirectoryInfo(ciktiKlasor).GetFiles();
                    dosyaSayisi = dosyalar.Length;
                    klasorMb = dosyalar.Sum(f => f.Length) / 1024.0 / 1024.0;
                }

                var yoloDurum = await _yolo.SistemDurumuKontrolEtAsync();

                sb.AppendLine("VERİTABANI");
                sb.AppendLine($"  Yol            : {Veritabani.DbYolu}");
                sb.AppendLine($"  Boyut          : {dbMb:0.00} MB");
                sb.AppendLine($"  Mod            : SQLite (WAL + Foreign Keys ON)");
                sb.AppendLine($"  Şifre Koruması : PBKDF2-SHA256 (100.000 iterasyon)");
                sb.AppendLine();
                sb.AppendLine("DEPOLAMA");
                sb.AppendLine($"  Analiz Çıktısı : {ciktiKlasor}");
                sb.AppendLine($"  Dosya Sayısı   : {dosyaSayisi}");
                sb.AppendLine($"  Toplam Boyut   : {klasorMb:0.00} MB");
                sb.AppendLine();
                sb.AppendLine("YAPAY ZEKA MOTORU (YERLEŞİK ONNX)");
                sb.AppendLine($"  Durum          : {(yoloDurum.Hazir ? "HAZIR" : "SORUN VAR")}");
                sb.AppendLine($"  Çalışma Motoru : {(string.IsNullOrWhiteSpace(yoloDurum.PythonYolu) ? "-" : yoloDurum.PythonYolu)}");
                sb.AppendLine($"  AI Çatısı      : {(string.IsNullOrWhiteSpace(yoloDurum.UltralyticsSurum) ? "-" : yoloDurum.UltralyticsSurum)}");
                sb.AppendLine($"  Model Dosyası  : {(yoloDurum.ModelVar ? "Mevcut (trained.onnx - gömülü)" : "Bulunamadı")}");
                sb.AppendLine($"  Sınıflar       : {(yoloDurum.Siniflar.Count > 0 ? string.Join(", ", yoloDurum.Siniflar) : "-")}");
                sb.AppendLine($"  Mesaj          : {yoloDurum.Mesaj}");
                sb.AppendLine();
                sb.AppendLine("UYGULAMA");
                sb.AppendLine($"  Sürüm          : OtoHasar v2.0.0");
                sb.AppendLine($"  Çalışma Zamanı : {Environment.Version}");
                sb.AppendLine($"  İşletim Sistemi: {Environment.OSVersion}");
            }
            catch (Exception ex)
            {
                sb.AppendLine("Sistem bilgisi alınırken hata oluştu: " + ex.Message);
            }
            finally
            {
                _lblSistemBilgi.Text = sb.ToString();
                _btnYoloKontrol.Enabled = true;
            }
        }
    }
}
