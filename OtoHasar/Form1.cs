using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace OtoHasar
{
    public partial class Form1 : Form
    {
        private readonly string _baglantiCumlesi =
            @"Server=.\SQLEXPRESS;Database=OtoHasarDB;Trusted_Connection=True;TrustServerCertificate=True;";

        private int _aktifKullaniciId = 0;
        private string _aktifKullaniciAdi = string.Empty;
        private string _aktifAdSoyad = string.Empty;
        private string _aktifRol = string.Empty;

        private Panel _pnlUst = null!;
        private Button _btnKullaniciMenu = null!;
        private ContextMenuStrip _cmsKullanici = null!;

        private Panel _pnlSol = null!;
        private Button _btnAnaSayfa = null!;
        private Button _btnGecmis = null!;
        private Button _btnProfil = null!;
        private Button _btnYonetim = null!;
        private Button _btnCikis = null!;

        private Panel _pnlAnaSayfa = null!;
        private Panel _pnlGecmis = null!;
        private Panel _pnlProfil = null!;

        // Birleşik Ana Sayfa + Yeni Analiz kontrolleri
        private Label _lblHosgeldin = null!;
        private Label _lblToplamAnaliz = null!;
        private Label _lblToplamHasar = null!;
        private Label _lblToplamArac = null!;
        private ComboBox _cmbArac = null!;
        private TextBox _txtMarka = null!;
        private TextBox _txtModel = null!;
        private TextBox _txtPlaka = null!;
        private Button _btnAracEkle = null!;
        private Button _btnFotoSec = null!;
        private Button _btnAnalizEt = null!;
        private PictureBox _pbYeniGorsel = null!;
        private DataGridView _dgvYeniHasarlar = null!;
        private Label _lblYeniDurum = null!;

        // Geçmiş ekranı kontrolleri
        private TextBox _txtAra = null!;
        private Button _btnAraTemizle = null!;
        private Button _btnAnalizSil = null!;
        private Button _btnGecmisTemizle = null!;
        private Button _btnRaporIndir = null!;
        private Button _btnYenile = null!;
        private Button _btnGorselMod = null!;
        private DataGridView _dgvGecmis = null!;
        private DataGridView _dgvHasarDetay = null!;
        private PictureBox _pbGecmisGorsel = null!;
        private Label _lblGecmisDurum = null!;

        // Profil ekranı kontrolleri
        private Label _lblProfilAd = null!;
        private Label _lblProfilKadi = null!;
        private Label _lblProfilRol = null!;
        private TextBox _txtEskiSifre = null!;
        private TextBox _txtYeniSifre = null!;
        private TextBox _txtYeniSifre2 = null!;
        private Button _btnSifreDegistir = null!;

        private DataTable? _gecmisTablo;
        private string? _secilenFotoYolu;
        private string? _aktifOrijinalGorselYolu;
        private string? _aktifIslenmisGorselYolu;
        private bool _orijinalGorselGosteriliyor = false;

        private bool AdminMi => string.Equals(_aktifRol, "Admin", StringComparison.OrdinalIgnoreCase);

        private sealed class YoloTespit
        {
            public string tur { get; set; } = string.Empty;
            public string konum { get; set; } = string.Empty;
            public double guven { get; set; }
            public float x { get; set; }
            public float y { get; set; }
            public float w { get; set; }
            public float h { get; set; }
        }

        private sealed class EskiAnaliz
        {
            public int EskiId { get; init; }
            public int KullaniciId { get; init; }
            public int AracId { get; init; }
            public DateTime Tarih { get; init; }
            public string GorselYolu { get; init; } = string.Empty;
            public string? IslenmisGorselYolu { get; init; }
            public int ToplamHasar { get; init; }
        }

        private sealed class EskiHasar
        {
            public int EskiAnalizId { get; init; }
            public string HasarTuru { get; init; } = string.Empty;
            public string? Konum { get; init; }
            public double GuvenOrani { get; init; }
            public double? X { get; init; }
            public double? Y { get; init; }
            public double? Genislik { get; init; }
            public double? Yukseklik { get; init; }
        }

        public Form1()
        {
            InitializeComponent();
            EkranlariHazirla();
            this.Shown += Form1_Shown;
        }

        private void EkranlariHazirla()
        {
            this.Text = "OtoHasar";
            this.Size = new Size(1240, 760);
            this.MinimumSize = new Size(1080, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Color.FromArgb(245, 246, 248);
            this.Resize += (s, e) => SayfaDuzeniniUyarla();

            var fNormal = new Font("Segoe UI", 9.5f);
            var fKalin = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            var fMenu = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            var fSayi = new Font("Segoe UI", 18f, FontStyle.Bold);

            // Üst çubuk
            _pnlUst = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.FromArgb(30, 41, 59)
            };

            var lblBaslik = new Label
            {
                Text = "OTOHASAR",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Location = new Point(18, 13),
                AutoSize = true
            };

            _cmsKullanici = new ContextMenuStrip();
            _cmsKullanici.Items.Add("Profil", null, (s, e) => SayfaAc(_pnlProfil, _btnProfil));
            _cmsKullanici.Items.Add(new ToolStripSeparator());
            _cmsKullanici.Items.Add("Çıkış Yap", null, CikisYap);

            _btnKullaniciMenu = new Button
            {
                Text = "Kullanıcı v",
                ForeColor = Color.White,
                BackColor = Color.FromArgb(51, 65, 85),
                FlatStyle = FlatStyle.Flat,
                Font = fKalin,
                Size = new Size(175, 30),
                Location = new Point(this.ClientSize.Width - 195, 9),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnKullaniciMenu.FlatAppearance.BorderSize = 0;
            _btnKullaniciMenu.Click += (s, e) => _cmsKullanici.Show(_btnKullaniciMenu, new Point(0, _btnKullaniciMenu.Height));

            _pnlUst.Controls.AddRange(new Control[] { lblBaslik, _btnKullaniciMenu });

            // Sol menü (Ana Sayfa ve Yeni Analiz tek ekranda birleşti)
            _pnlSol = new Panel
            {
                Dock = DockStyle.Left,
                Width = 175,
                BackColor = Color.FromArgb(30, 41, 59)
            };

            _btnAnaSayfa = SolButonYap("Ana Sayfa", 16, fMenu);
            _btnAnaSayfa.Click += (s, e) => { SayfaAc(_pnlAnaSayfa, _btnAnaSayfa); OzetYukle(); AraclariYukle(); };

            _btnGecmis = SolButonYap("Geçmiş", 62, fMenu);
            _btnGecmis.Click += (s, e) => { SayfaAc(_pnlGecmis, _btnGecmis); GecmisYukle(); };

            _btnProfil = SolButonYap("Profil", 108, fMenu);
            _btnProfil.Click += (s, e) => { SayfaAc(_pnlProfil, _btnProfil); ProfilYukle(); };

            _btnYonetim = SolButonYap("Yönetim", 154, fMenu);
            _btnYonetim.Visible = false;
            _btnYonetim.Click += YonetimAc;

            _btnCikis = new Button
            {
                Text = "Çıkış",
                ForeColor = Color.FromArgb(252, 165, 165),
                BackColor = Color.FromArgb(30, 41, 59),
                FlatStyle = FlatStyle.Flat,
                Font = fMenu,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0),
                Size = new Size(155, 38),
                Location = new Point(10, this.ClientSize.Height - _pnlUst.Height - 52),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _btnCikis.FlatAppearance.BorderSize = 0;
            _btnCikis.Click += CikisYap;

            _pnlSol.Controls.AddRange(new Control[]
            {
                _btnAnaSayfa, _btnGecmis, _btnProfil, _btnYonetim, _btnCikis
            });

            // Sayfalar
            _pnlAnaSayfa = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(245, 246, 248) };
            _pnlGecmis = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(245, 246, 248), Visible = false };
            _pnlProfil = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(245, 246, 248), Visible = false };

            AnaSayfaVeAnalizHazirla(fNormal, fKalin, fSayi);
            GecmisHazirla(fNormal, fKalin);
            ProfilHazirla(fNormal, fKalin);

            this.Controls.AddRange(new Control[]
            {
                _pnlAnaSayfa, _pnlGecmis, _pnlProfil,
                _pnlSol, _pnlUst
            });

            SayfaDuzeniniUyarla();
        }

        private static Button SolButonYap(string yazi, int top, Font font)
        {
            var btn = new Button
            {
                Text = yazi,
                ForeColor = Color.FromArgb(215, 222, 232),
                BackColor = Color.FromArgb(30, 41, 59),
                FlatStyle = FlatStyle.Flat,
                Font = font,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0),
                Size = new Size(155, 38),
                Location = new Point(10, top)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private static string PlakaBicimlendir(string? hamPlaka)
        {
            if (string.IsNullOrWhiteSpace(hamPlaka))
                return string.Empty;

            string buyuk = hamPlaka.Trim().ToUpper(new CultureInfo("tr-TR"));
            var parcalar = buyuk.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", parcalar);
        }

        private void AnalizKontrolleriniKilitle(bool kilitli)
        {
            _btnAnalizEt.Enabled = !kilitli;
            _btnFotoSec.Enabled = !kilitli;
            _cmbArac.Enabled = !kilitli;
            _txtMarka.Enabled = !kilitli;
            _txtModel.Enabled = !kilitli;
            _txtPlaka.Enabled = !kilitli;
        }

        private void SayfaDuzeniniUyarla()
        {
            int solPay = 24;
            int sagPay = 24;
            int altPay = 24;

            // Ana Sayfa düzeni
            if (_pnlAnaSayfa != null && _pbYeniGorsel != null && _dgvYeniHasarlar != null)
            {
                int w = Math.Max(820, _pnlAnaSayfa.ClientSize.Width);
                int h = Math.Max(560, _pnlAnaSayfa.ClientSize.Height);
                int icGenislik = w - solPay - sagPay;
                int altY = 258;
                int altYukseklik = Math.Max(260, h - altY - altPay);

                int gorselGenislik = Math.Max(420, (int)(icGenislik * 0.56f));
                int araBosluk = 16;
                int tabloGenislik = Math.Max(280, icGenislik - gorselGenislik - araBosluk);
                int tabloSol = solPay + gorselGenislik + araBosluk;

                _lblYeniDurum.Width = Math.Max(400, gorselGenislik);
                _pbYeniGorsel.SetBounds(solPay, altY, gorselGenislik, altYukseklik);

                if (_pnlAnaSayfa.Controls[12] is Label lblHasar)
                {
                    lblHasar.Location = new Point(tabloSol, 232);
                }

                _dgvYeniHasarlar.SetBounds(tabloSol, altY, tabloGenislik, altYukseklik);
            }

            // Geçmiş ekranı düzeni
            if (_pnlGecmis != null && _dgvGecmis != null && _dgvHasarDetay != null && _pbGecmisGorsel != null)
            {
                int w = Math.Max(820, _pnlGecmis.ClientSize.Width);
                int h = Math.Max(560, _pnlGecmis.ClientSize.Height);
                int icGenislik = w - solPay - sagPay;

                int araBosluk = 16;
                int solKolonW = Math.Max(460, (int)(icGenislik * 0.56f));
                int sagKolonW = Math.Max(320, icGenislik - solKolonW - araBosluk);
                int sagKolonX = solPay + solKolonW + araBosluk;

                int ustTabloY = 114;
                int toplamAltH = Math.Max(340, h - ustTabloY - altPay);
                int detayBaslikH = 24;
                int ustTabloH = Math.Max(180, (int)((toplamAltH - detayBaslikH - 8) * 0.54f));
                int detayBaslikY = ustTabloY + ustTabloH + 6;
                int detayTabloY = detayBaslikY + detayBaslikH;
                int detayTabloH = Math.Max(140, (ustTabloY + toplamAltH) - detayTabloY);

                _dgvGecmis.SetBounds(solPay, ustTabloY, solKolonW, ustTabloH);

                if (_pnlGecmis.Controls[8] is Label lblDetay)
                {
                    lblDetay.Location = new Point(solPay, detayBaslikY);
                }

                _dgvHasarDetay.SetBounds(solPay, detayTabloY, solKolonW, detayTabloH);

                if (_btnGorselMod != null)
                {
                    int modBtnW = 135;
                    _btnGorselMod.SetBounds(sagKolonX + sagKolonW - modBtnW, 82, modBtnW, 26);
                    _lblGecmisDurum.SetBounds(solPay, 84, Math.Max(300, (sagKolonX + sagKolonW - modBtnW - 12) - solPay), 24);
                }
                else
                {
                    _lblGecmisDurum.Width = Math.Max(300, solKolonW);
                }

                _pbGecmisGorsel.SetBounds(sagKolonX, ustTabloY, sagKolonW, toplamAltH);
            }
        }

        private void SayfaAc(Panel hedef, Button aktifButon)
        {
            _pnlAnaSayfa.Visible = hedef == _pnlAnaSayfa;
            _pnlGecmis.Visible = hedef == _pnlGecmis;
            _pnlProfil.Visible = hedef == _pnlProfil;

            foreach (var btn in new[] { _btnAnaSayfa, _btnGecmis, _btnProfil, _btnYonetim })
            {
                if (btn == aktifButon)
                {
                    btn.BackColor = Color.FromArgb(51, 65, 85);
                    btn.ForeColor = Color.White;
                }
                else
                {
                    btn.BackColor = Color.FromArgb(30, 41, 59);
                    btn.ForeColor = Color.FromArgb(215, 222, 232);
                }
            }

            SayfaDuzeniniUyarla();
        }

        private void AnaSayfaVeAnalizHazirla(Font fNormal, Font fKalin, Font fSayi)
        {
            _lblHosgeldin = new Label
            {
                Text = "HOŞ GELDİNİZ",
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(24, 14),
                AutoSize = true
            };

            var (k1, s1) = KartYap("Analiz", 24, 52, fSayi, fNormal);
            var (k2, s2) = KartYap("Hasar", 184, 52, fSayi, fNormal);
            var (k3, s3) = KartYap("Araç", 344, 52, fSayi, fNormal);
            _lblToplamAnaliz = s1;
            _lblToplamHasar = s2;
            _lblToplamArac = s3;

            // Araç seçimi ve doğrudan marka/model/plaka giriş satırı
            var lblArac = new Label { Text = "Araç:", Location = new Point(24, 162), AutoSize = true, Font = fNormal };
            _cmbArac = new ComboBox
            {
                Location = new Point(66, 158),
                Size = new Size(220, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = fNormal
            };

            _txtMarka = new TextBox { PlaceholderText = "Marka", Location = new Point(296, 158), Size = new Size(125, 28), Font = fNormal };
            _txtModel = new TextBox { PlaceholderText = "Model", Location = new Point(429, 158), Size = new Size(125, 28), Font = fNormal };
            _txtPlaka = new TextBox { PlaceholderText = "Plaka", Location = new Point(562, 158), Size = new Size(135, 28), Font = fNormal };
            _txtPlaka.Leave += (s, e) => _txtPlaka.Text = PlakaBicimlendir(_txtPlaka.Text);

            // Gizli tutuldu; artık Analiz Et doğrudan marka/model/plakayı kaydeder
            _btnAracEkle = new Button { Text = "Araç Ekle", Location = new Point(705, 157), Size = new Size(95, 30), Font = fNormal, Visible = false };
            _btnAracEkle.Click += AracEkle;

            // Fotoğraf seçme ve analiz butonu
            _btnFotoSec = new Button { Text = "Fotoğraf Seç", Location = new Point(24, 196), Size = new Size(115, 30), Font = fNormal };
            _btnFotoSec.Click += FotoSec;

            _btnAnalizEt = new Button
            {
                Text = "Analiz Et",
                Location = new Point(147, 196),
                Size = new Size(110, 30),
                Font = fKalin,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(37, 99, 235),
                FlatStyle = FlatStyle.Flat
            };
            _btnAnalizEt.FlatAppearance.BorderSize = 0;
            _btnAnalizEt.Click += AnalizEt;

            _lblYeniDurum = new Label
            {
                Text = "Marka, model ve plaka yazıp (veya kayıtlı araç seçip) fotoğraf yükleyin.",
                Location = new Point(24, 232),
                Size = new Size(540, 22),
                Font = fNormal,
                ForeColor = Color.FromArgb(71, 85, 105)
            };

            _pbYeniGorsel = new PictureBox
            {
                Location = new Point(24, 258),
                Size = new Size(490, 360),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            var lblHasar = new Label
            {
                Text = "Tespit Edilen Hasarlar",
                Location = new Point(530, 232),
                AutoSize = true,
                Font = fKalin,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            _dgvYeniHasarlar = new DataGridView
            {
                Location = new Point(530, 258),
                Size = new Size(375, 360),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                Font = fNormal
            };

            _pnlAnaSayfa.Controls.AddRange(new Control[]
            {
                _lblHosgeldin, k1, k2, k3,
                lblArac, _cmbArac, _txtMarka, _txtModel, _txtPlaka, _btnAracEkle,
                _btnFotoSec, _btnAnalizEt, _lblYeniDurum,
                _pbYeniGorsel, lblHasar, _dgvYeniHasarlar
            });
        }

        private void HasarTablosuStilAyarla(DataGridView grid)
        {
            if (grid.Columns.Count == 0) return;

            if (grid.Columns["HasarID"] != null)
            {
                grid.Columns["HasarID"].HeaderText = "No";
                grid.Columns["HasarID"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                grid.Columns["HasarID"].Width = 42;
            }

            if (grid.Columns["HasarTuru"] != null)
            {
                grid.Columns["HasarTuru"].HeaderText = "Tür";
                grid.Columns["HasarTuru"].FillWeight = 22;
            }

            if (grid.Columns["Konum"] != null)
            {
                grid.Columns["Konum"].HeaderText = "Konum";
                grid.Columns["Konum"].FillWeight = 56;
            }

            if (grid.Columns["GuvenOrani"] != null)
            {
                grid.Columns["GuvenOrani"].HeaderText = "Güven";
                grid.Columns["GuvenOrani"].FillWeight = 22;
                grid.Columns["GuvenOrani"].DefaultCellStyle.Format = "0.00";
            }
        }

        private static (Panel, Label) KartYap(string baslik, int x, int y, Font fSayi, Font fBaslik)
        {
            var pnl = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(146, 92),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            var lblSayi = new Label
            {
                Text = "0",
                Font = fSayi,
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(14, 10),
                Size = new Size(118, 36)
            };

            var lblBaslik = new Label
            {
                Text = baslik,
                Font = fBaslik,
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(15, 54),
                AutoSize = true
            };

            pnl.Controls.AddRange(new Control[] { lblSayi, lblBaslik });
            return (pnl, lblSayi);
        }

        private void GecmisHazirla(Font fNormal, Font fKalin)
        {
            var lblBaslik = new Label
            {
                Text = "Geçmiş",
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(24, 16),
                AutoSize = true
            };

            _txtAra = new TextBox
            {
                PlaceholderText = "Plaka, araç veya kullanıcı ara...",
                Location = new Point(24, 54),
                Size = new Size(255, 28),
                Font = fNormal
            };
            _txtAra.TextChanged += (s, e) => GecmisFiltrele();

            _btnAraTemizle = new Button { Text = "Temizle", Location = new Point(285, 54), Size = new Size(78, 28), Font = fNormal };
            _btnAraTemizle.Click += (s, e) => _txtAra.Clear();

            _btnAnalizSil = new Button { Text = "Analizi Sil", Location = new Point(375, 54), Size = new Size(100, 28), Font = fNormal };
            _btnAnalizSil.Click += AnalizSil;

            _btnGecmisTemizle = new Button { Text = "Geçmişi Temizle", Location = new Point(482, 54), Size = new Size(125, 28), Font = fNormal };
            _btnGecmisTemizle.Click += GecmisTemizle;

            _btnRaporIndir = new Button { Text = "Rapor İndir", Location = new Point(614, 54), Size = new Size(105, 28), Font = fNormal };
            _btnRaporIndir.Click += RaporIndir;

            _btnYenile = new Button { Text = "Yenile", Location = new Point(726, 54), Size = new Size(80, 28), Font = fNormal };
            _btnYenile.Click += (s, e) => GecmisYukle();

            _lblGecmisDurum = new Label
            {
                Text = "Kayıtlar listeleniyor.",
                Location = new Point(24, 86),
                Size = new Size(860, 24),
                Font = fNormal,
                ForeColor = Color.FromArgb(71, 85, 105)
            };

            _btnGorselMod = new Button
            {
                Text = "Orijinali Göster",
                Location = new Point(890, 82),
                Size = new Size(135, 26),
                Font = fNormal,
                Enabled = false
            };
            _btnGorselMod.Click += GorselModDegistir;

            _dgvGecmis = new DataGridView
            {
                Location = new Point(24, 114),
                Size = new Size(575, 265),
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                Font = fNormal
            };
            _dgvGecmis.SelectionChanged += GecmisSecimDegisti;

            var lblDetay = new Label { Text = "Hasar Detayları", Location = new Point(24, 388), AutoSize = true, Font = fKalin };
            _dgvHasarDetay = new DataGridView
            {
                Location = new Point(24, 412),
                Size = new Size(575, 215),
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                Font = fNormal
            };

            _pbGecmisGorsel = new PictureBox
            {
                Location = new Point(615, 114),
                Size = new Size(410, 513),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            _pnlGecmis.Controls.AddRange(new Control[]
            {
                lblBaslik, _txtAra, _btnAraTemizle, _btnAnalizSil, _btnGecmisTemizle, _btnRaporIndir, _btnYenile,
                _lblGecmisDurum, _dgvGecmis, lblDetay, _dgvHasarDetay, _pbGecmisGorsel, _btnGorselMod
            });
        }

        private void ProfilHazirla(Font fNormal, Font fKalin)
        {
            var lblBaslik = new Label
            {
                Text = "Profil",
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(24, 16),
                AutoSize = true
            };

            var pnlBilgi = new Panel
            {
                Location = new Point(24, 58),
                Size = new Size(420, 130),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _lblProfilAd = new Label { Text = "Ad Soyad: -", Location = new Point(16, 16), AutoSize = true, Font = fKalin };
            _lblProfilKadi = new Label { Text = "Kullanıcı Adı: -", Location = new Point(16, 48), AutoSize = true, Font = fNormal };
            _lblProfilRol = new Label { Text = "Rol: -", Location = new Point(16, 80), AutoSize = true, Font = fNormal };
            pnlBilgi.Controls.AddRange(new Control[] { _lblProfilAd, _lblProfilKadi, _lblProfilRol });

            var pnlSifre = new Panel
            {
                Location = new Point(24, 206),
                Size = new Size(420, 230),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            var lblSifre = new Label { Text = "Şifre Değiştir", Location = new Point(16, 14), AutoSize = true, Font = fKalin };
            _txtEskiSifre = new TextBox { PlaceholderText = "Mevcut Şifre", Location = new Point(16, 46), Size = new Size(250, 28), UseSystemPasswordChar = true, Font = fNormal };
            _txtYeniSifre = new TextBox { PlaceholderText = "Yeni Şifre", Location = new Point(16, 84), Size = new Size(250, 28), UseSystemPasswordChar = true, Font = fNormal };
            _txtYeniSifre2 = new TextBox { PlaceholderText = "Yeni Şifre Tekrar", Location = new Point(16, 122), Size = new Size(250, 28), UseSystemPasswordChar = true, Font = fNormal };

            _btnSifreDegistir = new Button
            {
                Text = "Kaydet",
                Location = new Point(16, 164),
                Size = new Size(120, 32),
                Font = fKalin,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(37, 99, 235),
                FlatStyle = FlatStyle.Flat
            };
            _btnSifreDegistir.FlatAppearance.BorderSize = 0;
            _btnSifreDegistir.Click += SifreDegistir;

            pnlSifre.Controls.AddRange(new Control[] { lblSifre, _txtEskiSifre, _txtYeniSifre, _txtYeniSifre2, _btnSifreDegistir });
            _pnlProfil.Controls.AddRange(new Control[] { lblBaslik, pnlBilgi, pnlSifre });
        }

        private void ProfilYukle()
        {
            _lblProfilAd.Text = $"Ad Soyad: {_aktifAdSoyad}";
            _lblProfilKadi.Text = $"Kullanıcı Adı: {_aktifKullaniciAdi}";
            _lblProfilRol.Text = $"Rol: {_aktifRol}";
            _txtEskiSifre.Clear();
            _txtYeniSifre.Clear();
            _txtYeniSifre2.Clear();
        }

        private void SifreDegistir(object? sender, EventArgs e)
        {
            string eski = _txtEskiSifre.Text;
            string yeni = _txtYeniSifre.Text;
            string yeni2 = _txtYeniSifre2.Text;

            if (string.IsNullOrWhiteSpace(eski) || string.IsNullOrWhiteSpace(yeni))
            {
                MessageBox.Show("Mevcut ve yeni şifreyi girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.Equals(yeni, yeni2, StringComparison.Ordinal))
            {
                MessageBox.Show("Yeni şifreler aynı değil.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using var baglanti = new SqlConnection(_baglantiCumlesi);
                baglanti.Open();

                const string sql = @"
                    UPDATE KULLANICILAR
                    SET Sifre = @YeniSifre
                    WHERE KullaniciID = @KullaniciID AND Sifre = @EskiSifre;";

                using var cmd = new SqlCommand(sql, baglanti);
                cmd.Parameters.AddWithValue("@YeniSifre", yeni);
                cmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);
                cmd.Parameters.AddWithValue("@EskiSifre", eski);

                if (cmd.ExecuteNonQuery() == 0)
                {
                    MessageBox.Show("Mevcut şifre yanlış.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                LogKaydet("SIFRE_GUNCELLE", $"{_aktifKullaniciAdi} şifresini değiştirdi.");
                _txtEskiSifre.Clear();
                _txtYeniSifre.Clear();
                _txtYeniSifre2.Clear();
                MessageBox.Show("Şifre güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LogKaydet(string islemTuru, string detay, int? kullaniciId = null, string? kullaniciAdi = null, string? rol = null)
        {
            try
            {
                using var baglanti = new SqlConnection(_baglantiCumlesi);
                baglanti.Open();

                const string sql = @"
                    INSERT INTO ISLEM_LOGLARI (KullaniciID, KullaniciAdi, Rol, IslemTuru, Detay, Tarih)
                    VALUES (@KullaniciID, @KullaniciAdi, @Rol, @IslemTuru, @Detay, GETDATE());";

                using var cmd = new SqlCommand(sql, baglanti);
                int? idVal = kullaniciId ?? (_aktifKullaniciId > 0 ? _aktifKullaniciId : null);
                string? kadiVal = kullaniciAdi ?? (string.IsNullOrWhiteSpace(_aktifKullaniciAdi) ? null : _aktifKullaniciAdi);
                string? rolVal = rol ?? (string.IsNullOrWhiteSpace(_aktifRol) ? null : _aktifRol);

                cmd.Parameters.AddWithValue("@KullaniciID", (object?)idVal ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@KullaniciAdi", (object?)kadiVal ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Rol", (object?)rolVal ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@IslemTuru", islemTuru);
                cmd.Parameters.AddWithValue("@Detay", detay);
                cmd.ExecuteNonQuery();
            }
            catch
            {
            }
        }

        private void Form1_Shown(object? sender, EventArgs e)
        {
            GirisAc();
        }

        private void GirisAc()
        {
            using var giris = new GirisForm(_baglantiCumlesi);
            if (giris.ShowDialog(this) == DialogResult.OK && giris.GirisBasarili)
            {
                _aktifKullaniciId = giris.KullaniciId;
                _aktifKullaniciAdi = giris.KullaniciAdi;
                _aktifAdSoyad = giris.AdSoyad;
                _aktifRol = giris.Rol;

                LogKaydet(
                    giris.YeniKayitMi ? "KAYIT_VE_GIRIS" : "GIRIS",
                    $"{_aktifAdSoyad} ({_aktifKullaniciAdi}) giriş yaptı.",
                    _aktifKullaniciId,
                    _aktifKullaniciAdi,
                    _aktifRol);

                _txtAra.Clear();
                YetkileriAyarla();
                SayfaAc(_pnlAnaSayfa, _btnAnaSayfa);
                OzetYukle();
                AraclariYukle();
                GecmisYukle();
                ProfilYukle();
            }
            else if (_aktifKullaniciId == 0)
            {
                this.Close();
            }
        }

        private void YetkileriAyarla()
        {
            _btnYonetim.Visible = AdminMi;
            _btnAnalizSil.Visible = AdminMi;
            _btnGecmisTemizle.Visible = AdminMi;

            _btnKullaniciMenu.Text = $"{_aktifAdSoyad} v";
            _lblHosgeldin.Text = $"HOŞ GELDİNİZ, {_aktifAdSoyad.ToUpper(new CultureInfo("tr-TR"))}";
            _lblYeniDurum.Text = "Marka, model ve plaka yazıp (veya kayıtlı araç seçip) fotoğraf yükleyin.";
            SayfaDuzeniniUyarla();
        }

        private void OzetYukle()
        {
            using var baglanti = new SqlConnection(_baglantiCumlesi);
            baglanti.Open();

            string analizSql = AdminMi
                ? "SELECT COUNT(*), ISNULL(SUM(ToplamHasar), 0) FROM ANALIZLER;"
                : "SELECT COUNT(*), ISNULL(SUM(ToplamHasar), 0) FROM ANALIZLER WHERE KullaniciID = @KullaniciID;";

            using (var cmd = new SqlCommand(analizSql, baglanti))
            {
                if (!AdminMi)
                {
                    cmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);
                }

                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    _lblToplamAnaliz.Text = dr.GetInt32(0).ToString();
                    _lblToplamHasar.Text = dr.GetInt32(1).ToString();
                }
            }

            string aracSql = AdminMi
                ? "SELECT COUNT(DISTINCT AracID) FROM ANALIZLER;"
                : "SELECT COUNT(DISTINCT AracID) FROM ANALIZLER WHERE KullaniciID = @KullaniciID;";

            using (var cmd = new SqlCommand(aracSql, baglanti))
            {
                if (!AdminMi)
                {
                    cmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);
                }

                _lblToplamArac.Text = Convert.ToInt32(cmd.ExecuteScalar()).ToString();
            }
        }

        private void YonetimAc(object? sender, EventArgs e)
        {
            if (!AdminMi)
            {
                MessageBox.Show("Bu ekran yalnızca Admin içindir.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var frm = new AdminKayitlarForm(_baglantiCumlesi);
            frm.ShowDialog(this);
        }

        private void CikisYap(object? sender, EventArgs e)
        {
            LogKaydet("CIKIS", $"{_aktifKullaniciAdi} çıkış yaptı.");

            _aktifKullaniciId = 0;
            _aktifKullaniciAdi = string.Empty;
            _aktifAdSoyad = string.Empty;
            _aktifRol = string.Empty;
            _secilenFotoYolu = null;
            _aktifOrijinalGorselYolu = null;
            _aktifIslenmisGorselYolu = null;
            _orijinalGorselGosteriliyor = false;
            _gecmisTablo = null;

            _pbYeniGorsel.Image?.Dispose();
            _pbYeniGorsel.Image = null;
            _pbGecmisGorsel.Image?.Dispose();
            _pbGecmisGorsel.Image = null;
            _btnGorselMod.Enabled = false;
            _btnGorselMod.Text = "Orijinali Göster";
            _dgvGecmis.DataSource = null;
            _dgvHasarDetay.DataSource = null;
            _dgvYeniHasarlar.DataSource = null;

            GirisAc();
        }

        private void AraclariYukle(int? seciliId = null)
        {
            using var baglanti = new SqlConnection(_baglantiCumlesi);
            string sql = AdminMi
                ? "SELECT AracID, Marka + ' ' + Model + ' (' + Plaka + ')' AS AracBilgi FROM ARACLAR ORDER BY AracID DESC"
                : "SELECT AracID, Marka + ' ' + Model + ' (' + Plaka + ')' AS AracBilgi FROM ARACLAR WHERE KullaniciID = @KullaniciID ORDER BY AracID DESC";

            using var cmd = new SqlCommand(sql, baglanti);
            if (!AdminMi) cmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);

            using var da = new SqlDataAdapter(cmd);
            var dt = new DataTable();
            da.Fill(dt);

            _cmbArac.DisplayMember = "AracBilgi";
            _cmbArac.ValueMember = "AracID";
            _cmbArac.DataSource = dt;

            if (seciliId.HasValue && dt.Rows.Count > 0)
            {
                _cmbArac.SelectedValue = seciliId.Value;
            }
        }

        private int? AracBulVeyaEkle(SqlConnection baglanti, SqlTransaction tx, out string aracOzeti)
        {
            string marka = _txtMarka.Text.Trim();
            string model = _txtModel.Text.Trim();
            string plaka = PlakaBicimlendir(_txtPlaka.Text);

            bool herhangiYazildi = !string.IsNullOrWhiteSpace(marka)
                || !string.IsNullOrWhiteSpace(model)
                || !string.IsNullOrWhiteSpace(plaka);

            if (herhangiYazildi)
            {
                if (string.IsNullOrWhiteSpace(marka) || string.IsNullOrWhiteSpace(model) || string.IsNullOrWhiteSpace(plaka))
                {
                    MessageBox.Show("Marka, model ve plakanın tamamını girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    aracOzeti = string.Empty;
                    return null;
                }

                const string bulSql = @"
                    SELECT TOP 1 AracID
                    FROM ARACLAR
                    WHERE UPPER(LTRIM(RTRIM(Plaka))) = @Plaka
                      AND (@AdminMi = 1 OR KullaniciID = @KullaniciID)
                    ORDER BY AracID DESC;";

                using (var bulCmd = new SqlCommand(bulSql, baglanti, tx))
                {
                    bulCmd.Parameters.AddWithValue("@Plaka", plaka);
                    bulCmd.Parameters.AddWithValue("@AdminMi", AdminMi ? 1 : 0);
                    bulCmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);

                    object? mevcutId = bulCmd.ExecuteScalar();
                    if (mevcutId != null && mevcutId != DBNull.Value)
                    {
                        int id = Convert.ToInt32(mevcutId);

                        const string guncelleSql = @"
                            UPDATE ARACLAR
                            SET Marka = @Marka, Model = @Model, Plaka = @Plaka
                            WHERE AracID = @AracID;";

                        using var guncelleCmd = new SqlCommand(guncelleSql, baglanti, tx);
                        guncelleCmd.Parameters.AddWithValue("@Marka", marka);
                        guncelleCmd.Parameters.AddWithValue("@Model", model);
                        guncelleCmd.Parameters.AddWithValue("@Plaka", plaka);
                        guncelleCmd.Parameters.AddWithValue("@AracID", id);
                        guncelleCmd.ExecuteNonQuery();

                        aracOzeti = $"{marka} {model} ({plaka})";
                        return id;
                    }
                }

                const string ekleSql = @"
                    INSERT INTO ARACLAR (KullaniciID, Marka, Model, Plaka)
                    VALUES (@KullaniciID, @Marka, @Model, @Plaka);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                int yeniId;
                using (var ekleCmd = new SqlCommand(ekleSql, baglanti, tx))
                {
                    ekleCmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);
                    ekleCmd.Parameters.AddWithValue("@Marka", marka);
                    ekleCmd.Parameters.AddWithValue("@Model", model);
                    ekleCmd.Parameters.AddWithValue("@Plaka", plaka);
                    yeniId = Convert.ToInt32(ekleCmd.ExecuteScalar());
                }

                aracOzeti = $"{marka} {model} ({plaka})";
                return yeniId;
            }

            if (_cmbArac.SelectedValue == null)
            {
                MessageBox.Show("Marka, model ve plaka girin veya listeden bir araç seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                aracOzeti = string.Empty;
                return null;
            }

            aracOzeti = _cmbArac.Text;
            return Convert.ToInt32(_cmbArac.SelectedValue);
        }

        private void AracEkle(object? sender, EventArgs e)
        {
            string marka = _txtMarka.Text.Trim();
            string model = _txtModel.Text.Trim();
            string plaka = PlakaBicimlendir(_txtPlaka.Text);

            if (string.IsNullOrWhiteSpace(marka) || string.IsNullOrWhiteSpace(model) || string.IsNullOrWhiteSpace(plaka))
            {
                MessageBox.Show("Marka, model ve plaka girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using var baglanti = new SqlConnection(_baglantiCumlesi);
                baglanti.Open();

                const string sql = @"
                    INSERT INTO ARACLAR (KullaniciID, Marka, Model, Plaka)
                    VALUES (@KullaniciID, @Marka, @Model, @Plaka);
                    SELECT SCOPE_IDENTITY();";

                using var cmd = new SqlCommand(sql, baglanti);
                cmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);
                cmd.Parameters.AddWithValue("@Marka", marka);
                cmd.Parameters.AddWithValue("@Model", model);
                cmd.Parameters.AddWithValue("@Plaka", plaka);

                int yeniId = Convert.ToInt32(cmd.ExecuteScalar());
                LogKaydet("ARAC_EKLE", $"Araç eklendi: {marka} {model} ({plaka})");

                _txtMarka.Clear();
                _txtModel.Clear();
                _txtPlaka.Clear();

                AraclariYukle(yeniId);
                OzetYukle();
                _lblYeniDurum.Text = $"Araç eklendi: {marka} {model} ({plaka})";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FotoSec(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog { Filter = "Görseller|*.jpg;*.jpeg;*.png;*.bmp" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                _secilenFotoYolu = ofd.FileName;
                GorselYukle(_pbYeniGorsel, _secilenFotoYolu);
                _lblYeniDurum.Text = "Fotoğraf: " + Path.GetFileName(_secilenFotoYolu);
            }
        }

        private static void GorselYukle(PictureBox kutu, string? yol)
        {
            if (string.IsNullOrWhiteSpace(yol) || !File.Exists(yol))
            {
                kutu.Image?.Dispose();
                kutu.Image = null;
                return;
            }

            using var fs = new FileStream(yol, FileMode.Open, FileAccess.Read);
            using var img = Image.FromStream(fs);
            var kopya = new Bitmap(img);

            kutu.Image?.Dispose();
            kutu.Image = kopya;
        }

        private List<(string Tur, string Konum, double Guven, float X, float Y, float W, float H)> YoloIleTespitEt(string gorselYolu)
        {
            string projeKlasoru = @"C:\Users\ilker\source\repos\OtoHasar\OtoHasar";
            string betikYolu = Path.Combine(projeKlasoru, "yolo_analiz.py");
            string modelYolu = Path.Combine(projeKlasoru, "trained.pt");

            var psi = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = $"\"{betikYolu}\" \"{gorselYolu}\" \"{modelYolu}\" 0.25",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using var proc = Process.Start(psi)!;
            string cikti = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();

            var liste = new List<(string Tur, string Konum, double Guven, float X, float Y, float W, float H)>();
            if (string.IsNullOrWhiteSpace(cikti))
                return liste;

            var ham = JsonSerializer.Deserialize<List<YoloTespit>>(cikti);
            if (ham == null)
                return liste;

            foreach (var item in ham)
            {
                liste.Add((
                    string.IsNullOrWhiteSpace(item.tur) ? "Tespit" : item.tur,
                    string.IsNullOrWhiteSpace(item.konum) ? "Görsel Bölgesi" : item.konum,
                    item.guven,
                    item.x,
                    item.y,
                    item.w,
                    item.h
                ));
            }

            return liste;
        }

        private async void AnalizEt(object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_secilenFotoYolu) || !File.Exists(_secilenFotoYolu))
            {
                MessageBox.Show("Geçerli bir fotoğraf seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _txtPlaka.Text = PlakaBicimlendir(_txtPlaka.Text);

            string marka = _txtMarka.Text.Trim();
            string model = _txtModel.Text.Trim();
            string plaka = _txtPlaka.Text;

            bool herhangiYazildi = !string.IsNullOrWhiteSpace(marka)
                || !string.IsNullOrWhiteSpace(model)
                || !string.IsNullOrWhiteSpace(plaka);

            if (herhangiYazildi && (string.IsNullOrWhiteSpace(marka) || string.IsNullOrWhiteSpace(model) || string.IsNullOrWhiteSpace(plaka)))
            {
                MessageBox.Show("Marka, model ve plakanın tamamını girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!herhangiYazildi && _cmbArac.SelectedValue == null)
            {
                MessageBox.Show("Marka, model ve plaka girin veya listeden bir araç seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string fotoYolu = _secilenFotoYolu;
            AnalizKontrolleriniKilitle(true);
            _lblYeniDurum.Text = "YOLO modeli analiz yapıyor...";

            try
            {
                var tespitListe = await Task.Run(() => YoloIleTespitEt(fotoYolu));
                var tespitler = tespitListe.ToArray();

                using var fs = new FileStream(fotoYolu, FileMode.Open, FileAccess.Read);
                using var orijinal = Image.FromStream(fs);
                var islenmis = new Bitmap(orijinal);

                float kalinlik = Math.Max(3f, islenmis.Width / 250f);
                float yaziBoyut = Math.Max(11f, islenmis.Width / 85f);

                using (var g = Graphics.FromImage(islenmis))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                    using var kalem = new Pen(Color.FromArgb(230, 220, 38, 38), kalinlik);
                    using var font = new Font("Segoe UI", yaziBoyut, FontStyle.Bold);
                    using var arkaPlanFirca = new SolidBrush(Color.FromArgb(205, 15, 23, 42));
                    using var yaziFirca = new SolidBrush(Color.White);

                    foreach (var t in tespitler)
                    {
                        g.DrawRectangle(kalem, t.X, t.Y, t.W, t.H);

                        string etiket = $"{t.Tur} ({t.Guven:0.00})";
                        SizeF olcu = g.MeasureString(etiket, font);

                        float dolguX = Math.Max(4f, yaziBoyut * 0.35f);
                        float dolguY = Math.Max(2f, yaziBoyut * 0.20f);
                        float kutuW = olcu.Width + (dolguX * 2f);
                        float kutuH = olcu.Height + (dolguY * 2f);

                        float etiketX = Math.Max(4f, Math.Min(t.X, islenmis.Width - kutuW - 4f));
                        float etiketY = t.Y - kutuH - 3f;
                        if (etiketY < 4f)
                        {
                            etiketY = Math.Min(islenmis.Height - kutuH - 4f, t.Y + 4f);
                        }

                        g.FillRectangle(arkaPlanFirca, etiketX, etiketY, kutuW, kutuH);
                        g.DrawString(etiket, font, yaziFirca, etiketX + dolguX, etiketY + dolguY);
                    }
                }

                _pbYeniGorsel.Image?.Dispose();
                _pbYeniGorsel.Image = (Bitmap)islenmis.Clone();

                string klasor = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AnalizCiktilari");
                Directory.CreateDirectory(klasor);
                string ciktiYolu = Path.Combine(klasor, $"analiz_{DateTime.Now:yyyyMMdd_HHmmss}.jpg");
                islenmis.Save(ciktiYolu);
                islenmis.Dispose();

                using var baglanti = new SqlConnection(_baglantiCumlesi);
                baglanti.Open();
                using var tx = baglanti.BeginTransaction();

                int? aracId = AracBulVeyaEkle(baglanti, tx, out string aracYazi);
                if (!aracId.HasValue)
                {
                    tx.Rollback();
                    return;
                }

                const string analizSql = @"
                    INSERT INTO ANALIZLER (KullaniciID, AracID, Tarih, GorselYolu, IslenmisGorselYolu, ToplamHasar)
                    VALUES (@KullaniciID, @AracID, GETDATE(), @GorselYolu, @IslenmisGorselYolu, @ToplamHasar);
                    SELECT SCOPE_IDENTITY();";

                int yeniAnalizId;
                using (var cmd = new SqlCommand(analizSql, baglanti, tx))
                {
                    cmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);
                    cmd.Parameters.AddWithValue("@AracID", aracId.Value);
                    cmd.Parameters.AddWithValue("@GorselYolu", fotoYolu);
                    cmd.Parameters.AddWithValue("@IslenmisGorselYolu", ciktiYolu);
                    cmd.Parameters.AddWithValue("@ToplamHasar", tespitler.Length);
                    yeniAnalizId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                const string hasarSql = @"
                    INSERT INTO HASARLAR (AnalizID, HasarTuru, Konum, GuvenOrani, X, Y, Genislik, Yukseklik)
                    VALUES (@AnalizID, @HasarTuru, @Konum, @GuvenOrani, @X, @Y, @Genislik, @Yukseklik);";

                foreach (var t in tespitler)
                {
                    using var cmd = new SqlCommand(hasarSql, baglanti, tx);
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
                LogKaydet("ANALIZ_KAYDET", $"Analiz #{yeniAnalizId} kaydedildi ({aracYazi}).");

                _txtMarka.Clear();
                _txtModel.Clear();
                _txtPlaka.Clear();

                var dtHasar = new DataTable();
                dtHasar.Columns.Add("HasarID", typeof(int));
                dtHasar.Columns.Add("HasarTuru", typeof(string));
                dtHasar.Columns.Add("Konum", typeof(string));
                dtHasar.Columns.Add("GuvenOrani", typeof(double));
                for (int i = 0; i < tespitler.Length; i++)
                {
                    dtHasar.Rows.Add(i + 1, tespitler[i].Tur, tespitler[i].Konum, tespitler[i].Guven);
                }
                _dgvYeniHasarlar.DataSource = dtHasar;
                HasarTablosuStilAyarla(_dgvYeniHasarlar);

                AraclariYukle(aracId.Value);
                OzetYukle();
                GecmisYukle();
                _lblYeniDurum.Text = $"Analiz #{yeniAnalizId} kaydedildi ({aracYazi}, {tespitler.Length} hasar).";
            }
            catch (Exception ex)
            {
                _lblYeniDurum.Text = "Analiz sırasında hata oluştu.";
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                AnalizKontrolleriniKilitle(false);
            }
        }

        private void AnalizSil(object? sender, EventArgs e)
        {
            if (!AdminMi)
            {
                MessageBox.Show("Bu işlem yalnızca Admin içindir.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_dgvGecmis.CurrentRow == null || _dgvGecmis.CurrentRow.Cells["AnalizID"]?.Value == null)
            {
                MessageBox.Show("Silinecek analizi seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(_dgvGecmis.CurrentRow.Cells["AnalizID"].Value.ToString(), out int analizId))
            {
                return;
            }

            if (MessageBox.Show($"Analiz #{analizId} silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            string? islenmisYol = _dgvGecmis.CurrentRow.Cells["IslenmisGorselYolu"]?.Value?.ToString();

            try
            {
                using var baglanti = new SqlConnection(_baglantiCumlesi);
                baglanti.Open();
                using var tx = baglanti.BeginTransaction();

                using (var cmd = new SqlCommand("DELETE FROM HASARLAR WHERE AnalizID = @AnalizID", baglanti, tx))
                {
                    cmd.Parameters.AddWithValue("@AnalizID", analizId);
                    cmd.ExecuteNonQuery();
                }

                int silinen;
                using (var cmd = new SqlCommand("DELETE FROM ANALIZLER WHERE AnalizID = @AnalizID", baglanti, tx))
                {
                    cmd.Parameters.AddWithValue("@AnalizID", analizId);
                    silinen = cmd.ExecuteNonQuery();
                }

                if (silinen > 0)
                {
                    AnalizIdYenidenNumaralandir(baglanti, tx);
                }

                tx.Commit();
                LogKaydet("ANALIZ_SIL", $"Analiz #{analizId} silindi.");

                _pbGecmisGorsel.Image?.Dispose();
                _pbGecmisGorsel.Image = null;

                if (!string.IsNullOrWhiteSpace(islenmisYol) && File.Exists(islenmisYol))
                {
                    try { File.Delete(islenmisYol); } catch { }
                }

                OzetYukle();
                GecmisYukle();
                if (_dgvGecmis.Rows.Count == 0)
                {
                    _dgvHasarDetay.DataSource = null;
                }

                _lblGecmisDurum.Text = $"Analiz #{analizId} silindi.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

private void GecmisTemizle(object? sender, EventArgs e)
        {
            if (!AdminMi)
            {
                MessageBox.Show("Bu işlem yalnızca Admin içindir.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Tüm analiz geçmişi ve araç listesi silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                using var baglanti = new SqlConnection(_baglantiCumlesi);
                baglanti.Open();
                using var tx = baglanti.BeginTransaction();

                const string sql = @"
                    DELETE FROM HASARLAR;
                    DELETE FROM ANALIZLER;
                    DELETE FROM ARACLAR;
                    DBCC CHECKIDENT ('HASARLAR', RESEED, 0);
                    DBCC CHECKIDENT ('ANALIZLER', RESEED, 0);
                    DBCC CHECKIDENT ('ARACLAR', RESEED, 0);";

                using var cmd = new SqlCommand(sql, baglanti, tx);
                cmd.ExecuteNonQuery();
                tx.Commit();

                LogKaydet("GECMIS_TEMIZLE", "Tüm analiz geçmişi ve araç listesi temizlendi.");

                _pbGecmisGorsel.Image?.Dispose();
                _pbGecmisGorsel.Image = null;
                _gecmisTablo = null;
                _dgvGecmis.DataSource = null;
                _dgvHasarDetay.DataSource = null;
                _cmbArac.DataSource = null;
                _cmbArac.Items.Clear();

                AraclariYukle();
                OzetYukle();
                _lblGecmisDurum.Text = "Geçmiş ve araç listesi temizlendi.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RaporIndir(object? sender, EventArgs e)
        {
            if (_dgvGecmis.CurrentRow == null || _dgvGecmis.CurrentRow.Cells["AnalizID"]?.Value == null)
            {
                MessageBox.Show("Rapor için bir analiz seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string id = _dgvGecmis.CurrentRow.Cells["AnalizID"].Value.ToString() ?? "0";
            string plaka = _dgvGecmis.CurrentRow.Cells["Plaka"].Value?.ToString() ?? "";
            string arac = _dgvGecmis.CurrentRow.Cells["Arac"].Value?.ToString() ?? "";
            string ekleyen = _dgvGecmis.CurrentRow.Cells["Ekleyen"].Value?.ToString() ?? "";
            string tarih = _dgvGecmis.CurrentRow.Cells["Tarih"].Value?.ToString() ?? "";
            string toplam = _dgvGecmis.CurrentRow.Cells["ToplamHasar"].Value?.ToString() ?? "0";

            using var sfd = new SaveFileDialog
            {
                FileName = $"OtoHasar_Analiz_{id}_{DateTime.Now:yyyyMMdd_HHmm}",
                Filter = "Metin Dosyası (*.txt)|*.txt|CSV Dosyası (*.csv)|*.csv",
                DefaultExt = "txt"
            };

            if (sfd.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                bool csv = string.Equals(Path.GetExtension(sfd.FileName), ".csv", StringComparison.OrdinalIgnoreCase);
                string metin = csv
                    ? CsvRaporYap(id, plaka, arac, ekleyen, tarih, toplam)
                    : TxtRaporYap(id, plaka, arac, ekleyen, tarih, toplam);

                File.WriteAllText(sfd.FileName, metin, new UTF8Encoding(true));
                LogKaydet("RAPOR_INDIR", $"Analiz #{id} raporu kaydedildi.");
                MessageBox.Show("Rapor kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string TxtRaporYap(string id, string plaka, string arac, string ekleyen, string tarih, string toplam)
        {
            var sb = new StringBuilder();
            sb.AppendLine("OTOHASAR ANALİZ RAPORU");
            sb.AppendLine("----------------------");
            sb.AppendLine($"Analiz ID   : #{id}");
            sb.AppendLine($"Araç        : {arac}");
            sb.AppendLine($"Plaka       : {plaka}");
            sb.AppendLine($"Ekleyen     : {ekleyen}");
            sb.AppendLine($"Tarih       : {tarih}");
            sb.AppendLine($"Hasar Sayısı: {toplam}");
            sb.AppendLine("----------------------");
            sb.AppendLine("Hasarlar:");

            foreach (DataGridViewRow row in _dgvHasarDetay.Rows)
            {
                if (row.IsNewRow) continue;
                sb.AppendLine($"- {row.Cells["HasarTuru"]?.Value} | {row.Cells["Konum"]?.Value} | Güven: {row.Cells["GuvenOrani"]?.Value}");
            }

            return sb.ToString();
        }

        private string CsvRaporYap(string id, string plaka, string arac, string ekleyen, string tarih, string toplam)
        {
            var sb = new StringBuilder();
            sb.AppendLine("AnalizID;Plaka;Arac;Ekleyen;Tarih;ToplamHasar;HasarTuru;Konum;GuvenOrani");

            foreach (DataGridViewRow row in _dgvHasarDetay.Rows)
            {
                if (row.IsNewRow) continue;
                sb.AppendLine(string.Join(";",
                    id, plaka, arac, ekleyen, tarih, toplam,
                    row.Cells["HasarTuru"]?.Value, row.Cells["Konum"]?.Value, row.Cells["GuvenOrani"]?.Value));
            }

            return sb.ToString();
        }

        private static void AnalizIdYenidenNumaralandir(SqlConnection baglanti, SqlTransaction tx)
        {
            var analizler = new List<EskiAnaliz>();
            const string okuAnaliz = @"
                SELECT AnalizID, KullaniciID, AracID, Tarih, GorselYolu, IslenmisGorselYolu, ToplamHasar
                FROM ANALIZLER ORDER BY AnalizID ASC;";

            using (var cmd = new SqlCommand(okuAnaliz, baglanti, tx))
            using (var dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    analizler.Add(new EskiAnaliz
                    {
                        EskiId = dr.GetInt32(0),
                        KullaniciId = dr.GetInt32(1),
                        AracId = dr.GetInt32(2),
                        Tarih = dr.GetDateTime(3),
                        GorselYolu = dr.GetString(4),
                        IslenmisGorselYolu = dr.IsDBNull(5) ? null : dr.GetString(5),
                        ToplamHasar = dr.GetInt32(6)
                    });
                }
            }

            var hasarlar = new List<EskiHasar>();
            const string okuHasar = @"
                SELECT AnalizID, HasarTuru, Konum, GuvenOrani, X, Y, Genislik, Yukseklik
                FROM HASARLAR ORDER BY HasarID ASC;";

            using (var cmd = new SqlCommand(okuHasar, baglanti, tx))
            using (var dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    hasarlar.Add(new EskiHasar
                    {
                        EskiAnalizId = dr.GetInt32(0),
                        HasarTuru = dr.GetString(1),
                        Konum = dr.IsDBNull(2) ? null : dr.GetString(2),
                        GuvenOrani = dr.GetDouble(3),
                        X = dr.IsDBNull(4) ? null : dr.GetDouble(4),
                        Y = dr.IsDBNull(5) ? null : dr.GetDouble(5),
                        Genislik = dr.IsDBNull(6) ? null : dr.GetDouble(6),
                        Yukseklik = dr.IsDBNull(7) ? null : dr.GetDouble(7)
                    });
                }
            }

            using (var cmd = new SqlCommand(@"
                DELETE FROM HASARLAR;
                DELETE FROM ANALIZLER;
                DBCC CHECKIDENT ('HASARLAR', RESEED, 0);
                DBCC CHECKIDENT ('ANALIZLER', RESEED, 0);", baglanti, tx))
            {
                cmd.ExecuteNonQuery();
            }

            var yeniIdMap = new Dictionary<int, int>();
            const string ekleAnaliz = @"
                INSERT INTO ANALIZLER (KullaniciID, AracID, Tarih, GorselYolu, IslenmisGorselYolu, ToplamHasar)
                VALUES (@KullaniciID, @AracID, @Tarih, @GorselYolu, @IslenmisGorselYolu, @ToplamHasar);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            foreach (var a in analizler)
            {
                int yeniId;
                using (var cmd = new SqlCommand(ekleAnaliz, baglanti, tx))
                {
                    cmd.Parameters.AddWithValue("@KullaniciID", a.KullaniciId);
                    cmd.Parameters.AddWithValue("@AracID", a.AracId);
                    cmd.Parameters.AddWithValue("@Tarih", a.Tarih);
                    cmd.Parameters.AddWithValue("@GorselYolu", a.GorselYolu);
                    cmd.Parameters.AddWithValue("@IslenmisGorselYolu", (object?)a.IslenmisGorselYolu ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ToplamHasar", a.ToplamHasar);
                    yeniId = Convert.ToInt32(cmd.ExecuteScalar());
                }
                yeniIdMap[a.EskiId] = yeniId;
            }

            const string ekleHasar = @"
                INSERT INTO HASARLAR (AnalizID, HasarTuru, Konum, GuvenOrani, X, Y, Genislik, Yukseklik)
                VALUES (@AnalizID, @HasarTuru, @Konum, @GuvenOrani, @X, @Y, @Genislik, @Yukseklik);";

            foreach (var h in hasarlar)
            {
                if (!yeniIdMap.TryGetValue(h.EskiAnalizId, out int yeniAnalizId)) continue;

                using var cmd = new SqlCommand(ekleHasar, baglanti, tx);
                cmd.Parameters.AddWithValue("@AnalizID", yeniAnalizId);
                cmd.Parameters.AddWithValue("@HasarTuru", h.HasarTuru);
                cmd.Parameters.AddWithValue("@Konum", (object?)h.Konum ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@GuvenOrani", h.GuvenOrani);
                cmd.Parameters.AddWithValue("@X", (object?)h.X ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Y", (object?)h.Y ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Genislik", (object?)h.Genislik ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Yukseklik", (object?)h.Yukseklik ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private void GecmisYukle()
        {
            using var baglanti = new SqlConnection(_baglantiCumlesi);
            string sql = AdminMi
                ? @"
                    SELECT
                        a.AnalizID, ar.Plaka, ar.Marka + ' ' + ar.Model AS Arac,
                        k.KullaniciAdi AS Ekleyen, a.Tarih, a.ToplamHasar, a.GorselYolu, a.IslenmisGorselYolu
                    FROM ANALIZLER a
                    INNER JOIN ARACLAR ar ON a.AracID = ar.AracID
                    INNER JOIN KULLANICILAR k ON a.KullaniciID = k.KullaniciID
                    ORDER BY a.AnalizID ASC;"
                : @"
                    SELECT
                        a.AnalizID, ar.Plaka, ar.Marka + ' ' + ar.Model AS Arac,
                        k.KullaniciAdi AS Ekleyen, a.Tarih, a.ToplamHasar, a.GorselYolu, a.IslenmisGorselYolu
                    FROM ANALIZLER a
                    INNER JOIN ARACLAR ar ON a.AracID = ar.AracID
                    INNER JOIN KULLANICILAR k ON a.KullaniciID = k.KullaniciID
                    WHERE a.KullaniciID = @KullaniciID
                    ORDER BY a.AnalizID ASC;";

            using var cmd = new SqlCommand(sql, baglanti);
            if (!AdminMi) cmd.Parameters.AddWithValue("@KullaniciID", _aktifKullaniciId);

            using var da = new SqlDataAdapter(cmd);
            var dt = new DataTable();
            da.Fill(dt);

            _gecmisTablo = dt;
            GecmisFiltrele();
        }

        private void GecmisFiltrele()
        {
            if (_gecmisTablo == null)
            {
                _dgvGecmis.DataSource = null;
                return;
            }

            string arama = _txtAra.Text.Trim().Replace("'", "''");
            var dv = new DataView(_gecmisTablo);
            if (!string.IsNullOrWhiteSpace(arama))
            {
                dv.RowFilter = $"Plaka LIKE '%{arama}%' OR Arac LIKE '%{arama}%' OR Ekleyen LIKE '%{arama}%'";
            }

            _dgvGecmis.DataSource = dv;

            if (_dgvGecmis.Columns["GorselYolu"] != null)
            {
                _dgvGecmis.Columns["GorselYolu"].Visible = false;
            }

            if (_dgvGecmis.Columns["IslenmisGorselYolu"] != null)
            {
                _dgvGecmis.Columns["IslenmisGorselYolu"].Visible = false;
            }

            if (dv.Count == 0)
            {
                _dgvHasarDetay.DataSource = null;
                _pbGecmisGorsel.Image?.Dispose();
                _pbGecmisGorsel.Image = null;
                _aktifOrijinalGorselYolu = null;
                _aktifIslenmisGorselYolu = null;
                _btnGorselMod.Enabled = false;
            }
        }

        private void GecmisSecimDegisti(object? sender, EventArgs e)
        {
            if (_dgvGecmis.CurrentRow == null) return;

            int analizId = 0;
            int.TryParse(_dgvGecmis.CurrentRow.Cells["AnalizID"]?.Value?.ToString(), out analizId);

            string ozetMetni = analizId > 0 ? HasarDetayYukle(analizId) : "Hasar kaydı bulunamadı.";

            _aktifOrijinalGorselYolu = _dgvGecmis.CurrentRow.Cells["GorselYolu"]?.Value?.ToString();
            _aktifIslenmisGorselYolu = _dgvGecmis.CurrentRow.Cells["IslenmisGorselYolu"]?.Value?.ToString();
            _orijinalGorselGosteriliyor = false;

            bool orijinalVar = !string.IsNullOrWhiteSpace(_aktifOrijinalGorselYolu) && File.Exists(_aktifOrijinalGorselYolu);
            bool islenmisVar = !string.IsNullOrWhiteSpace(_aktifIslenmisGorselYolu) && File.Exists(_aktifIslenmisGorselYolu);

            _btnGorselMod.Enabled = orijinalVar && islenmisVar;
            _btnGorselMod.Text = "Orijinali Göster";

            if (islenmisVar)
            {
                GorselYukle(_pbGecmisGorsel, _aktifIslenmisGorselYolu);
            }
            else if (orijinalVar)
            {
                GorselYukle(_pbGecmisGorsel, _aktifOrijinalGorselYolu);
                _orijinalGorselGosteriliyor = true;
                _btnGorselMod.Text = "İşleneni Göster";
            }
            else
            {
                GorselYukle(_pbGecmisGorsel, null);
            }

            if (analizId > 0)
            {
                _lblGecmisDurum.Text = $"Analiz #{analizId} — {ozetMetni}";
            }
        }

        private void GorselModDegistir(object? sender, EventArgs e)
        {
            bool orijinalVar = !string.IsNullOrWhiteSpace(_aktifOrijinalGorselYolu) && File.Exists(_aktifOrijinalGorselYolu);
            bool islenmisVar = !string.IsNullOrWhiteSpace(_aktifIslenmisGorselYolu) && File.Exists(_aktifIslenmisGorselYolu);

            if (!orijinalVar || !islenmisVar)
                return;

            _orijinalGorselGosteriliyor = !_orijinalGorselGosteriliyor;

            if (_orijinalGorselGosteriliyor)
            {
                GorselYukle(_pbGecmisGorsel, _aktifOrijinalGorselYolu);
                _btnGorselMod.Text = "İşleneni Göster";
            }
            else
            {
                GorselYukle(_pbGecmisGorsel, _aktifIslenmisGorselYolu);
                _btnGorselMod.Text = "Orijinali Göster";
            }
        }

        private string HasarDetayYukle(int analizId)
        {
            using var baglanti = new SqlConnection(_baglantiCumlesi);
            const string sql = "SELECT HasarTuru, Konum, GuvenOrani FROM HASARLAR WHERE AnalizID = @AnalizID ORDER BY HasarID ASC;";

            using var cmd = new SqlCommand(sql, baglanti);
            cmd.Parameters.AddWithValue("@AnalizID", analizId);

            using var da = new SqlDataAdapter(cmd);
            var dt = new DataTable();
            da.Fill(dt);

            var sira = new DataColumn("HasarID", typeof(int));
            dt.Columns.Add(sira);
            sira.SetOrdinal(0);
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                dt.Rows[i]["HasarID"] = i + 1;
            }

            _dgvHasarDetay.DataSource = dt;
            HasarTablosuStilAyarla(_dgvHasarDetay);

            if (dt.Rows.Count == 0)
                return "Hasar tespit edilmedi";

            var gruplar = dt.AsEnumerable()
                .Select(r => r["HasarTuru"]?.ToString()?.Trim())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .GroupBy(t => t!)
                .Select(g => $"{g.Count()} {g.Key}");

            string ozet = string.Join(", ", gruplar);
            return string.IsNullOrWhiteSpace(ozet) ? $"{dt.Rows.Count} hasar" : ozet;
        }
    }

    internal sealed class AdminKayitlarForm : Form
    {
        private readonly string _baglantiCumlesi;
        private readonly DataGridView _dgvLoglar;
        private readonly DataGridView _dgvKullanicilar;

        public AdminKayitlarForm(string baglantiCumlesi)
        {
            _baglantiCumlesi = baglantiCumlesi;

            this.Text = "Yönetim - Loglar ve Kullanıcılar";
            this.Size = new Size(920, 520);
            this.StartPosition = FormStartPosition.CenterParent;

            var btnYenile = new Button { Text = "Yenile", Location = new Point(810, 12), Size = new Size(80, 28) };
            btnYenile.Click += (s, e) => ListeleriYukle();

            var tabs = new TabControl { Location = new Point(15, 42), Size = new Size(875, 425) };

            var tabLog = new TabPage("İşlem Logları");
            _dgvLoglar = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            tabLog.Controls.Add(_dgvLoglar);

            var tabKullanici = new TabPage("Kullanıcılar");
            _dgvKullanicilar = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };
            tabKullanici.Controls.Add(_dgvKullanicilar);

            tabs.TabPages.Add(tabLog);
            tabs.TabPages.Add(tabKullanici);

            this.Controls.AddRange(new Control[] { btnYenile, tabs });
            ListeleriYukle();
        }

        private void ListeleriYukle()
        {
            using var baglanti = new SqlConnection(_baglantiCumlesi);

            try
            {
                using var da = new SqlDataAdapter(
                    "SELECT LogID, KullaniciID, KullaniciAdi, Rol, IslemTuru, Detay, Tarih FROM ISLEM_LOGLARI ORDER BY LogID DESC",
                    baglanti);
                var dt = new DataTable();
                da.Fill(dt);
                _dgvLoglar.DataSource = dt;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Loglar alınamadı: " + ex.Message);
            }

            try
            {
                using var da = new SqlDataAdapter(
                    "SELECT KullaniciID, AdSoyad, KullaniciAdi, Rol FROM KULLANICILAR ORDER BY KullaniciID ASC",
                    baglanti);
                var dt = new DataTable();
                da.Fill(dt);
                _dgvKullanicilar.DataSource = dt;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kullanıcılar alınamadı: " + ex.Message);
            }
        }
    }

    internal sealed class GirisForm : Form
    {
        private readonly string _baglantiCumlesi;
        private readonly ComboBox _cmbTip;
        private readonly TextBox _txtKadi;
        private readonly TextBox _txtSifre;
        private readonly TextBox _txtKayitAd;
        private readonly TextBox _txtKayitKadi;
        private readonly TextBox _txtKayitSifre;
        private readonly TextBox _txtKayitSifre2;

        public bool GirisBasarili { get; private set; }
        public bool YeniKayitMi { get; private set; }
        public int KullaniciId { get; private set; }
        public string KullaniciAdi { get; private set; } = string.Empty;
        public string AdSoyad { get; private set; } = string.Empty;
        public string Rol { get; private set; } = string.Empty;

        public GirisForm(string baglantiCumlesi)
        {
            _baglantiCumlesi = baglantiCumlesi;

            this.Text = "OtoHasar - Giriş";
            this.Size = new Size(400, 300);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;

            var tabs = new TabControl { Location = new Point(14, 12), Size = new Size(355, 235) };
            var tabGiris = new TabPage("Giriş Yap");
            var tabKayit = new TabPage("Kayıt Ol");

            tabGiris.Controls.Add(new Label { Text = "Tür:", Location = new Point(20, 22), AutoSize = true });
            _cmbTip = new ComboBox
            {
                Location = new Point(115, 18),
                Size = new Size(205, 28),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbTip.Items.AddRange(new object[] { "Kullanıcı Girişi", "Admin Girişi" });
            _cmbTip.SelectedIndex = 0;

            tabGiris.Controls.Add(new Label { Text = "Kullanıcı Adı:", Location = new Point(20, 62), AutoSize = true });
            _txtKadi = new TextBox { Location = new Point(115, 58), Size = new Size(205, 28) };

            tabGiris.Controls.Add(new Label { Text = "Şifre:", Location = new Point(20, 102), AutoSize = true });
            _txtSifre = new TextBox { Location = new Point(115, 98), Size = new Size(205, 28), UseSystemPasswordChar = true };

            var btnGiris = new Button { Text = "Giriş Yap", Location = new Point(115, 144), Size = new Size(205, 34) };
            btnGiris.Click += GirisYap;
            this.AcceptButton = btnGiris;

            tabGiris.Controls.AddRange(new Control[] { _cmbTip, _txtKadi, _txtSifre, btnGiris });

            tabKayit.Controls.Add(new Label { Text = "Ad Soyad:", Location = new Point(20, 18), AutoSize = true });
            _txtKayitAd = new TextBox { Location = new Point(120, 14), Size = new Size(200, 26) };

            tabKayit.Controls.Add(new Label { Text = "Kullanıcı Adı:", Location = new Point(20, 52), AutoSize = true });
            _txtKayitKadi = new TextBox { Location = new Point(120, 48), Size = new Size(200, 26) };

            tabKayit.Controls.Add(new Label { Text = "Şifre:", Location = new Point(20, 86), AutoSize = true });
            _txtKayitSifre = new TextBox { Location = new Point(120, 82), Size = new Size(200, 26), UseSystemPasswordChar = true };

            tabKayit.Controls.Add(new Label { Text = "Şifre Tekrar:", Location = new Point(20, 120), AutoSize = true });
            _txtKayitSifre2 = new TextBox { Location = new Point(120, 116), Size = new Size(200, 26), UseSystemPasswordChar = true };

            var btnKayit = new Button { Text = "Kayıt Ol", Location = new Point(120, 154), Size = new Size(200, 34) };
            btnKayit.Click += KayitOl;

            tabKayit.Controls.AddRange(new Control[] { _txtKayitAd, _txtKayitKadi, _txtKayitSifre, _txtKayitSifre2, btnKayit });

            tabs.TabPages.Add(tabGiris);
            tabs.TabPages.Add(tabKayit);
            this.Controls.Add(tabs);
        }

        private void GirisYap(object? sender, EventArgs e)
        {
            string kadi = _txtKadi.Text.Trim();
            string sifre = _txtSifre.Text;

            if (string.IsNullOrWhiteSpace(kadi) || string.IsNullOrWhiteSpace(sifre))
            {
                MessageBox.Show("Kullanıcı adı ve şifre girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool adminSecili = _cmbTip.SelectedIndex == 1;

            try
            {
                using var baglanti = new SqlConnection(_baglantiCumlesi);
                baglanti.Open();

                const string sql = @"
                    SELECT TOP 1 KullaniciID, AdSoyad, KullaniciAdi, Rol
                    FROM KULLANICILAR
                    WHERE KullaniciAdi = @kadi AND Sifre = @sifre;";

                using var cmd = new SqlCommand(sql, baglanti);
                cmd.Parameters.AddWithValue("@kadi", kadi);
                cmd.Parameters.AddWithValue("@sifre", sifre);

                using var dr = cmd.ExecuteReader();
                if (!dr.Read())
                {
                    MessageBox.Show("Kullanıcı adı veya şifre hatalı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string rol = dr.GetString(3);
                if (adminSecili && !string.Equals(rol, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Bu hesap Admin değil.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                KullaniciId = dr.GetInt32(0);
                AdSoyad = dr.GetString(1);
                KullaniciAdi = dr.GetString(2);
                Rol = rol;
                YeniKayitMi = false;
                GirisBasarili = true;

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void KayitOl(object? sender, EventArgs e)
        {
            string ad = _txtKayitAd.Text.Trim();
            string kadi = _txtKayitKadi.Text.Trim();
            string sifre = _txtKayitSifre.Text;
            string sifre2 = _txtKayitSifre2.Text;

            if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(kadi) || string.IsNullOrWhiteSpace(sifre))
            {
                MessageBox.Show("Tüm alanları doldurun.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.Equals(sifre, sifre2, StringComparison.Ordinal))
            {
                MessageBox.Show("Şifreler uyuşmuyor.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using var baglanti = new SqlConnection(_baglantiCumlesi);
                baglanti.Open();

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM KULLANICILAR WHERE KullaniciAdi = @kadi;", baglanti))
                {
                    cmd.Parameters.AddWithValue("@kadi", kadi);
                    if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                    {
                        MessageBox.Show("Bu kullanıcı adı alınmış.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                const string ekle = @"
                    INSERT INTO KULLANICILAR (AdSoyad, KullaniciAdi, Sifre, Rol)
                    VALUES (@AdSoyad, @KullaniciAdi, @Sifre, 'Kullanici');
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                int yeniId;
                using (var cmd = new SqlCommand(ekle, baglanti))
                {
                    cmd.Parameters.AddWithValue("@AdSoyad", ad);
                    cmd.Parameters.AddWithValue("@KullaniciAdi", kadi);
                    cmd.Parameters.AddWithValue("@Sifre", sifre);
                    yeniId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                MessageBox.Show("Kayıt tamamlandı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

                KullaniciId = yeniId;
                AdSoyad = ad;
                KullaniciAdi = kadi;
                Rol = "Kullanici";
                YeniKayitMi = true;
                GirisBasarili = true;

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}