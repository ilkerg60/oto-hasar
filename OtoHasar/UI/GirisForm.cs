using System;
using System.Drawing;
using System.Windows.Forms;
using OtoHasar.Models;
using OtoHasar.Services;

namespace OtoHasar.UI
{
    public sealed class GirisForm : Form
    {
        private readonly VeriDeposu _depo;
        private readonly TabControl _tabs;
        private readonly TextBox _txtKadi;
        private readonly TextBox _txtSifre;
        private readonly CheckBox _chkGirisGoster;
        private readonly Label _lblGirisDurum;
        private readonly Button _btnGiris;

        private readonly TextBox _txtKayitAd;
        private readonly TextBox _txtKayitKadi;
        private readonly TextBox _txtKayitSifre;
        private readonly TextBox _txtKayitSifre2;
        private readonly CheckBox _chkKayitGoster;
        private readonly Label _lblKayitDurum;
        private readonly Button _btnKayit;

        public bool GirisBasarili { get; private set; }
        public bool YeniKayitMi { get; private set; }
        public KullaniciBilgisi? AktifKullanici { get; private set; }

        public GirisForm(VeriDeposu depo)
        {
            _depo = depo;

            this.Text = "OtoHasar - Giriş";
            this.Size = new Size(450, 470);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Tema.TuvalArka;
            this.Font = Tema.FontNormal;

            var ust = new Panel
            {
                Dock = DockStyle.Top,
                Height = 92,
                BackColor = Tema.MenuArka
            };

            var lblMarka = new Label
            {
                Text = "OTOHASAR",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                Location = new Point(26, 18),
                AutoSize = true
            };

            var lblAlt = new Label
            {
                Text = "Yapay Zeka Destekli Araç Hasar Tespit Sistemi",
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(28, 56),
                AutoSize = true
            };

            ust.Controls.AddRange(new Control[] { lblMarka, lblAlt });

            _tabs = new TabControl
            {
                Location = new Point(24, 110),
                Size = new Size(386, 300),
                Font = Tema.FontNormal
            };

            // Giriş sekmesi
            var tabGiris = new TabPage("Giriş Yap") { BackColor = Color.White, Padding = new Padding(16) };

            var lblKadi = new Label { Text = "Kullanıcı Adı", Location = new Point(24, 24), AutoSize = true, Font = Tema.FontKalin, ForeColor = Tema.YaziIkincil };
            _txtKadi = new TextBox { Location = new Point(24, 46), Size = new Size(328, 28), Font = new Font("Segoe UI", 10f) };

            var lblSifre = new Label { Text = "Şifre", Location = new Point(24, 86), AutoSize = true, Font = Tema.FontKalin, ForeColor = Tema.YaziIkincil };
            _txtSifre = new TextBox { Location = new Point(24, 108), Size = new Size(328, 28), UseSystemPasswordChar = true, Font = new Font("Segoe UI", 10f) };

            _chkGirisGoster = new CheckBox { Text = "Şifreyi göster", Location = new Point(24, 144), AutoSize = true, ForeColor = Tema.YaziIkincil };
            _chkGirisGoster.CheckedChanged += (s, e) => _txtSifre.UseSystemPasswordChar = !_chkGirisGoster.Checked;

            _lblGirisDurum = new Label
            {
                Text = string.Empty,
                Location = new Point(24, 172),
                Size = new Size(328, 22),
                ForeColor = Tema.Tehlike,
                Font = Tema.FontKucuk
            };

            _btnGiris = new Button { Text = "Giriş Yap", Location = new Point(24, 198), Size = new Size(328, 38) };
            Tema.ButonStilUygula(_btnGiris, ButonTuru.Primary);
            _btnGiris.Click += GirisYap;

            tabGiris.Controls.AddRange(new Control[]
            {
                lblKadi, _txtKadi, lblSifre, _txtSifre, _chkGirisGoster, _lblGirisDurum, _btnGiris
            });

            // Kayıt sekmesi
            var tabKayit = new TabPage("Kayıt Ol") { BackColor = Color.White, Padding = new Padding(16) };

            var lblKAd = new Label { Text = "Ad Soyad", Location = new Point(24, 14), AutoSize = true, Font = Tema.FontKalin, ForeColor = Tema.YaziIkincil };
            _txtKayitAd = new TextBox { Location = new Point(24, 34), Size = new Size(328, 26) };

            var lblKKadi = new Label { Text = "Kullanıcı Adı (en az 3 karakter)", Location = new Point(24, 66), AutoSize = true, Font = Tema.FontKalin, ForeColor = Tema.YaziIkincil };
            _txtKayitKadi = new TextBox { Location = new Point(24, 86), Size = new Size(328, 26) };

            var lblKSifre = new Label { Text = "Şifre (en az 4 karakter)", Location = new Point(24, 118), AutoSize = true, Font = Tema.FontKalin, ForeColor = Tema.YaziIkincil };
            _txtKayitSifre = new TextBox { Location = new Point(24, 138), Size = new Size(158, 26), UseSystemPasswordChar = true };

            var lblKSifre2 = new Label { Text = "Şifre Tekrar", Location = new Point(194, 118), AutoSize = true, Font = Tema.FontKalin, ForeColor = Tema.YaziIkincil };
            _txtKayitSifre2 = new TextBox { Location = new Point(194, 138), Size = new Size(158, 26), UseSystemPasswordChar = true };

            _chkKayitGoster = new CheckBox { Text = "Şifreleri göster", Location = new Point(24, 170), AutoSize = true, ForeColor = Tema.YaziIkincil };
            _chkKayitGoster.CheckedChanged += (s, e) =>
            {
                bool gizle = !_chkKayitGoster.Checked;
                _txtKayitSifre.UseSystemPasswordChar = gizle;
                _txtKayitSifre2.UseSystemPasswordChar = gizle;
            };

            _lblKayitDurum = new Label
            {
                Text = string.Empty,
                Location = new Point(24, 194),
                Size = new Size(328, 20),
                ForeColor = Tema.Tehlike,
                Font = Tema.FontKucuk
            };

            _btnKayit = new Button { Text = "Hesap Oluştur", Location = new Point(24, 218), Size = new Size(328, 36) };
            Tema.ButonStilUygula(_btnKayit, ButonTuru.Primary);
            _btnKayit.Click += KayitOl;

            tabKayit.Controls.AddRange(new Control[]
            {
                lblKAd, _txtKayitAd, lblKKadi, _txtKayitKadi,
                lblKSifre, _txtKayitSifre, lblKSifre2, _txtKayitSifre2,
                _chkKayitGoster, _lblKayitDurum, _btnKayit
            });

            _tabs.TabPages.Add(tabGiris);
            _tabs.TabPages.Add(tabKayit);
            _tabs.SelectedIndexChanged += (s, e) =>
            {
                this.AcceptButton = _tabs.SelectedIndex == 0 ? _btnGiris : _btnKayit;
                _lblGirisDurum.Text = string.Empty;
                _lblKayitDurum.Text = string.Empty;
            };

            this.AcceptButton = _btnGiris;
            this.Controls.AddRange(new Control[] { _tabs, ust });
            this.Shown += (s, e) => _txtKadi.Focus();
        }

        private void GirisYap(object? sender, EventArgs e)
        {
            _lblGirisDurum.Text = string.Empty;
            try
            {
                var (basarili, mesaj, kullanici) = _depo.GirisDogrula(_txtKadi.Text, _txtSifre.Text);
                if (!basarili || kullanici == null)
                {
                    _lblGirisDurum.Text = mesaj;
                    _txtSifre.SelectAll();
                    _txtSifre.Focus();
                    return;
                }

                AktifKullanici = kullanici;
                YeniKayitMi = false;
                GirisBasarili = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                _lblGirisDurum.Text = "Giriş hatası: " + ex.Message;
            }
        }

        private void KayitOl(object? sender, EventArgs e)
        {
            _lblKayitDurum.Text = string.Empty;

            if (!string.Equals(_txtKayitSifre.Text, _txtKayitSifre2.Text, StringComparison.Ordinal))
            {
                _lblKayitDurum.Text = "Şifreler uyuşmuyor.";
                return;
            }

            try
            {
                var (basarili, mesaj, kullanici) = _depo.KullaniciKaydet(
                    _txtKayitAd.Text, _txtKayitKadi.Text, _txtKayitSifre.Text);

                if (!basarili || kullanici == null)
                {
                    _lblKayitDurum.Text = mesaj;
                    return;
                }

                AktifKullanici = kullanici;
                YeniKayitMi = true;
                GirisBasarili = true;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                _lblKayitDurum.Text = "Kayıt hatası: " + ex.Message;
            }
        }
    }
}
