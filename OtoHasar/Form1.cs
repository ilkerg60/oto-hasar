using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using OtoHasar.Models;
using OtoHasar.Services;
using OtoHasar.UI;

namespace OtoHasar
{
    public partial class Form1 : Form
    {
        private readonly VeriDeposu _depo;
        private readonly YoloServisi _yolo;

        private KullaniciBilgisi? _aktifKullanici;
        private bool AdminMi => _aktifKullanici?.AdminMi ?? false;
        private int AktifKullaniciId => _aktifKullanici?.KullaniciId ?? 0;

        // Kabuk (Header + Sidebar)
        private Button _btnKullaniciMenu = null!;
        private ContextMenuStrip _cmsKullanici = null!;
        private Button _btnAnaSayfa = null!;
        private Button _btnGecmis = null!;
        private Button _btnAraclar = null!;
        private Button _btnProfil = null!;
        private Button _btnYonetim = null!;
        private Button _btnCikis = null!;
        private Label _lblAiDurum = null!;
        private YoloSistemDurumu? _sonYoloDurumu;

        // Sayfalar
        private Panel _pnlIcerik = null!;
        private Panel _pnlAnaSayfa = null!;
        private Panel _pnlGecmis = null!;
        private Panel _pnlAraclar = null!;
        private Panel _pnlProfil = null!;

        // Ana Sayfa & Yeni Analiz
        private Label _lblHosgeldin = null!;
        private Label _lblKpiAnaliz = null!;
        private Label _lblKpiHasar = null!;
        private Label _lblKpiArac = null!;
        private Label _lblKpiGuven = null!;
        private Panel _pnlGrafik = null!;
        private Dictionary<string, int> _hasarDagilimi = new(StringComparer.OrdinalIgnoreCase);

        private ComboBox _cmbArac = null!;
        private TextBox _txtMarka = null!;
        private TextBox _txtModel = null!;
        private TextBox _txtPlaka = null!;
        private TextBox _txtYeniNot = null!;
        private Button _btnAracEkle = null!;
        private Button _btnFotoSec = null!;
        private Button _btnAnalizEt = null!;
        private Button _btnYeniRapor = null!;
        private Button _btnYeniGorselMod = null!;
        private ProgressBar _pbAnaliz = null!;
        private Label _lblYeniDurum = null!;
        private Label _lblHasarSeviye = null!;
        private SplitContainer _splitAna = null!;
        private PictureBox _pbYeniGorsel = null!;
        private DataGridView _dgvYeniHasarlar = null!;

        private string? _secilenFotoYolu;
        private Bitmap? _yeniOrijinalBmp;
        private Bitmap? _yeniIslenmisBmp;
        private bool _yeniOrijinalGosteriliyor;
        private int _sonYeniAnalizId;

        // Geçmiş
        private TextBox _txtAra = null!;
        private ComboBox _cmbHasarFiltre = null!;
        private Button _btnAnalizSil = null!;
        private Button _btnGecmisTemizle = null!;
        private Button _btnPngRapor = null!;
        private Button _btnTxtCsvRapor = null!;
        private Button _btnGecmisGorselMod = null!;
        private Label _lblGecmisDurum = null!;
        private SplitContainer _splitGecmis = null!;
        private SplitContainer _splitGecmisSol = null!;
        private DataGridView _dgvGecmis = null!;
        private DataGridView _dgvHasarDetay = null!;
        private TextBox _txtGecmisNot = null!;
        private Button _btnNotKaydet = null!;
        private PictureBox _pbGecmisGorsel = null!;

        private string? _gecmisOrijinalYolu;
        private string? _gecmisIslenmisYolu;
        private bool _gecmisOrijinalGosteriliyor;

        // Araçlarım
        private DataGridView _dgvAraclar = null!;
        private TextBox _txtAracMarka = null!;
        private TextBox _txtAracModel = null!;
        private TextBox _txtAracPlaka = null!;
        private Label _lblAracDurum = null!;
        private int _seciliAracDuzenleId;

        // Profil
        private Label _lblProfilAd = null!;
        private Label _lblProfilKadi = null!;
        private Label _lblProfilRol = null!;
        private Label _lblProfilIstatistik = null!;
        private TextBox _txtProfilAdDuzenle = null!;
        private TextBox _txtEskiSifre = null!;
        private TextBox _txtYeniSifre = null!;
        private TextBox _txtYeniSifre2 = null!;
        private CheckBox _chkProfilSifreGoster = null!;

        private bool _girisAcik;

        public Form1()
        {
            InitializeComponent();
            _depo = new VeriDeposu();
            _yolo = new YoloServisi();
            ArayuzuKur();

            this.Shown += Form1_Shown;
            this.Resize += (s, e) => SplitleriUyarla();
            this.FormClosing += (s, e) => GorselKaynaklariniTemizle();
        }

        private void ArayuzuKur()
        {
            this.Text = "OtoHasar — Yapay Zeka Destekli Araç Hasar Tespit Sistemi";
            this.Size = new Size(1320, 820);
            this.MinimumSize = new Size(1060, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Tema.TuvalArka;
            this.Font = Tema.FontNormal;

            // Üst çubuk
            var pnlUst = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Tema.UstCubuk
            };

            var lblMarka = new Label
            {
                Text = "OTOHASAR",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Location = new Point(20, 13),
                AutoSize = true
            };

            var lblSurum = new Label
            {
                Text = "v2.0",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = Tema.FontKucuk,
                Location = new Point(128, 21),
                AutoSize = true
            };

            _cmsKullanici = new ContextMenuStrip();
            _cmsKullanici.Items.Add("Profil Ayarları", null, (s, e) => { SayfaAc(_pnlProfil, _btnProfil); ProfilYukle(); });
            _cmsKullanici.Items.Add(new ToolStripSeparator());
            _cmsKullanici.Items.Add("Çıkış Yap", null, CikisYap);

            _btnKullaniciMenu = new Button
            {
                Text = "Kullanıcı ▾",
                ForeColor = Color.White,
                BackColor = Tema.MenuAktif,
                FlatStyle = FlatStyle.Flat,
                Font = Tema.FontKalin,
                Dock = DockStyle.Fill,
                Cursor = Cursors.Hand
            };
            _btnKullaniciMenu.FlatAppearance.BorderSize = 0;
            _btnKullaniciMenu.FlatAppearance.MouseOverBackColor = Tema.MenuHover;
            _btnKullaniciMenu.Click += (s, e) => _cmsKullanici.Show(_btnKullaniciMenu, new Point(0, _btnKullaniciMenu.Height));

            var pnlKullaniciSag = new Panel
            {
                Dock = DockStyle.Right,
                Width = 216,
                Padding = new Padding(0, 9, 16, 9),
                BackColor = Color.Transparent
            };
            pnlKullaniciSag.Controls.Add(_btnKullaniciMenu);

            pnlUst.Controls.AddRange(new Control[] { lblMarka, lblSurum, pnlKullaniciSag });

            // Sol menü
            var pnlSol = new Panel
            {
                Dock = DockStyle.Left,
                Width = 206,
                BackColor = Tema.MenuArka
            };

            _btnAnaSayfa = MenuButonuOlustur("  Ana Sayfa & Analiz", 18);
            _btnAnaSayfa.Click += (s, e) =>
            {
                SayfaAc(_pnlAnaSayfa, _btnAnaSayfa);
                OzetYukle();
                AraclariYukle();
            };

            _btnGecmis = MenuButonuOlustur("  Analiz Geçmişi", 64);
            _btnGecmis.Click += (s, e) =>
            {
                SayfaAc(_pnlGecmis, _btnGecmis);
                GecmisYukle();
            };

            _btnAraclar = MenuButonuOlustur("  Araçlarım", 110);
            _btnAraclar.Click += (s, e) =>
            {
                SayfaAc(_pnlAraclar, _btnAraclar);
                AraclarSayfasiYukle();
            };

            _btnProfil = MenuButonuOlustur("  Profil", 156);
            _btnProfil.Click += (s, e) =>
            {
                SayfaAc(_pnlProfil, _btnProfil);
                ProfilYukle();
            };

            _btnYonetim = MenuButonuOlustur("  Yönetim Konsolu", 202);
            _btnYonetim.Visible = false;
            _btnYonetim.Click += YonetimAc;

            _btnCikis = new Button
            {
                Text = "  Çıkış Yap",
                ForeColor = Color.FromArgb(252, 165, 165),
                BackColor = Tema.MenuArka,
                FlatStyle = FlatStyle.Flat,
                Font = Tema.FontKalin,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                Size = new Size(184, 38),
                Dock = DockStyle.Bottom,
                Cursor = Cursors.Hand
            };
            _btnCikis.FlatAppearance.BorderSize = 0;
            _btnCikis.FlatAppearance.MouseOverBackColor = Color.FromArgb(69, 10, 10);
            _btnCikis.Click += CikisYap;

            _lblAiDurum = new Label
            {
                Text = "● YOLO kontrol ediliyor...",
                ForeColor = Color.FromArgb(251, 191, 36),
                BackColor = Tema.MenuAktif,
                Font = Tema.FontKucuk,
                Dock = DockStyle.Bottom,
                Height = 36,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 8, 0),
                Cursor = Cursors.Hand
            };
            _lblAiDurum.Click += (s, e) =>
            {
                string detay = _sonYoloDurumu == null
                    ? "YOLO sağlık kontrolü henüz tamamlanmadı."
                    : $"{_sonYoloDurumu.Mesaj}\n\nPython: {_sonYoloDurumu.PythonYolu}\nSınıflar: {string.Join(", ", _sonYoloDurumu.Siniflar)}";
                MessageBox.Show(detay, "AI Motor Durumu", MessageBoxButtons.OK,
                    _sonYoloDurumu?.Hazir == true ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            };

            pnlSol.Controls.AddRange(new Control[]
            {
                _btnAnaSayfa, _btnGecmis, _btnAraclar, _btnProfil, _btnYonetim, _lblAiDurum, _btnCikis
            });

            // İçerik kapsayıcısı
            _pnlIcerik = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.TuvalArka
            };

            _pnlAnaSayfa = new Panel { Dock = DockStyle.Fill, BackColor = Tema.TuvalArka, Padding = new Padding(20, 14, 20, 16) };
            _pnlGecmis = new Panel { Dock = DockStyle.Fill, BackColor = Tema.TuvalArka, Padding = new Padding(20, 14, 20, 16), Visible = false };
            _pnlAraclar = new Panel { Dock = DockStyle.Fill, BackColor = Tema.TuvalArka, Padding = new Padding(20, 14, 20, 16), Visible = false };
            _pnlProfil = new Panel { Dock = DockStyle.Fill, BackColor = Tema.TuvalArka, Padding = new Padding(20, 14, 20, 16), Visible = false };

            AnaSayfaKur();
            GecmisSayfasiKur();
            AraclarSayfasiKur();
            ProfilSayfasiKur();

            _pnlIcerik.Controls.AddRange(new Control[] { _pnlAnaSayfa, _pnlGecmis, _pnlAraclar, _pnlProfil });

            this.Controls.Add(_pnlIcerik);
            this.Controls.Add(pnlSol);
            this.Controls.Add(pnlUst);
        }

        private static Button MenuButonuOlustur(string text, int top)
        {
            var btn = new Button
            {
                Text = text,
                ForeColor = Color.FromArgb(203, 213, 225),
                BackColor = Tema.MenuArka,
                FlatStyle = FlatStyle.Flat,
                Font = Tema.FontKalin,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                Size = new Size(184, 40),
                Location = new Point(11, top),
                UseMnemonic = false,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Tema.MenuHover;
            return btn;
        }

        private void SayfaAc(Panel hedef, Button aktifBtn)
        {
            _pnlAnaSayfa.Visible = hedef == _pnlAnaSayfa;
            _pnlGecmis.Visible = hedef == _pnlGecmis;
            _pnlAraclar.Visible = hedef == _pnlAraclar;
            _pnlProfil.Visible = hedef == _pnlProfil;

            foreach (var b in new[] { _btnAnaSayfa, _btnGecmis, _btnAraclar, _btnProfil, _btnYonetim })
            {
                bool aktif = b == aktifBtn;
                b.BackColor = aktif ? Tema.VurguMavi : Tema.MenuArka;
                b.ForeColor = aktif ? Color.White : Color.FromArgb(203, 213, 225);
            }

            SplitleriUyarla();
        }

        private void SplitleriUyarla()
        {
            SplitGuvenliAyarla(_splitAna, 0.58, 280, 260);
            SplitGuvenliAyarla(_splitGecmis, 0.58, 360, 260);
            SplitGuvenliAyarla(_splitGecmisSol, 0.55, 160, 180);
        }

        private static void SplitGuvenliAyarla(SplitContainer? split, double oran, int min1, int min2)
        {
            if (split == null || split.IsDisposed) return;

            int toplam = split.Orientation == Orientation.Vertical ? split.Width : split.Height;
            int gereken = min1 + min2 + split.SplitterWidth;
            if (toplam <= gereken || toplam <= 0) return;

            try
            {
                split.Panel1MinSize = min1;
                split.Panel2MinSize = min2;
                int hedef = (int)Math.Round(toplam * oran);
                hedef = Math.Max(min1, Math.Min(hedef, toplam - min2 - split.SplitterWidth));
                if (split.SplitterDistance != hedef)
                {
                    split.SplitterDistance = hedef;
                }
            }
            catch
            {
            }
        }

        #region Ana Sayfa & Yeni Analiz Kurulumu

        private void AnaSayfaKur()
        {
            var ustBaslik = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.Transparent };
            _lblHosgeldin = new Label
            {
                Text = "HOŞ GELDİNİZ",
                Font = Tema.FontBaslik,
                ForeColor = Tema.YaziAna,
                AutoSize = true,
                Location = new Point(0, 2)
            };
            ustBaslik.Controls.Add(_lblHosgeldin);

            // KPI + Hasar Dağılımı şeridi
            var kpiSatir = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 104,
                ColumnCount = 5,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0, 4, 0, 8)
            };
            kpiSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16f));
            kpiSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16f));
            kpiSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16f));
            kpiSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16f));
            kpiSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            kpiSatir.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var (k1, s1) = Tema.KpiKartOlustur("Toplam Analiz", "Kayıtlı tarama sayısı", Tema.VurguMavi);
            var (k2, s2) = Tema.KpiKartOlustur("Toplam Hasar", "Tespit edilen bulgu", Tema.Tehlike);
            var (k3, s3) = Tema.KpiKartOlustur("Kayıtlı Araç", "Sistemdeki araç", Color.FromArgb(147, 51, 234));
            var (k4, s4) = Tema.KpiKartOlustur("Ort. Güven", "Model doğruluk skoru", Tema.Basari);
            _lblKpiAnaliz = s1;
            _lblKpiHasar = s2;
            _lblKpiArac = s3;
            _lblKpiGuven = s4;

            _pnlGrafik = Tema.KartPanelOlustur();
            _pnlGrafik.Dock = DockStyle.Fill;
            _pnlGrafik.Margin = new Padding(0);
            Tema.DoubleBufferAc(_pnlGrafik);
            _pnlGrafik.Paint += GrafikCiz;

            kpiSatir.Controls.Add(k1, 0, 0);
            kpiSatir.Controls.Add(k2, 1, 0);
            kpiSatir.Controls.Add(k3, 2, 0);
            kpiSatir.Controls.Add(k4, 3, 0);
            kpiSatir.Controls.Add(_pnlGrafik, 4, 0);

            // Analiz kontrol kartı
            var kontrolKart = Tema.KartPanelOlustur();
            kontrolKart.Dock = DockStyle.Top;
            kontrolKart.Height = 96;
            kontrolKart.Padding = new Padding(12, 10, 12, 8);

            var satir1 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                WrapContents = false,
                AutoScroll = false
            };

            var lblArac = new Label { Text = "Araç:", AutoSize = true, Margin = new Padding(0, 7, 4, 0), Font = Tema.FontKalin, ForeColor = Tema.YaziIkincil };
            _cmbArac = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 215, Margin = new Padding(0, 3, 10, 0) };
            _txtMarka = new TextBox { PlaceholderText = "Marka (ör. Toyota)", Width = 135, Margin = new Padding(0, 3, 6, 0) };
            _txtModel = new TextBox { PlaceholderText = "Model (ör. Corolla)", Width = 135, Margin = new Padding(0, 3, 6, 0) };
            _txtPlaka = new TextBox { PlaceholderText = "Plaka (34 ABC 123)", Width = 135, Margin = new Padding(0, 3, 8, 0) };
            _txtPlaka.Leave += (s, e) => _txtPlaka.Text = GorselServisi.PlakaBicimlendir(_txtPlaka.Text);

            _btnAracEkle = new Button { Text = "Araç Ekle", Size = new Size(96, 28), Margin = new Padding(0, 2, 0, 0) };
            Tema.ButonStilUygula(_btnAracEkle, ButonTuru.Secondary);
            _btnAracEkle.Click += HizliAracEkle;

            satir1.Controls.AddRange(new Control[] { lblArac, _cmbArac, _txtMarka, _txtModel, _txtPlaka, _btnAracEkle });

            var satir2 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 0)
            };

            _btnFotoSec = new Button { Text = "Fotoğraf Seç", Size = new Size(118, 30), Margin = new Padding(0, 0, 8, 0) };
            Tema.ButonStilUygula(_btnFotoSec, ButonTuru.Secondary);
            _btnFotoSec.Click += FotoSec;

            _btnAnalizEt = new Button { Text = "Analiz Et", Size = new Size(114, 30), Margin = new Padding(0, 0, 12, 0) };
            Tema.ButonStilUygula(_btnAnalizEt, ButonTuru.Primary);
            _btnAnalizEt.Click += AnalizEt;

            _txtYeniNot = new TextBox { PlaceholderText = "Analiz notu (opsiyonel)...", Width = 280, Margin = new Padding(0, 3, 12, 0) };

            _btnYeniRapor = new Button { Text = "PNG Rapor İndir", Size = new Size(140, 30), Enabled = false, Margin = new Padding(0, 0, 10, 0) };
            Tema.ButonStilUygula(_btnYeniRapor, ButonTuru.Success);
            _btnYeniRapor.Click += (s, e) =>
            {
                if (_sonYeniAnalizId > 0) PngRaporOlusturVeKaydet(_sonYeniAnalizId);
            };

            _pbAnaliz = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 25,
                Size = new Size(130, 16),
                Margin = new Padding(0, 7, 0, 0),
                Visible = false
            };

            satir2.Controls.AddRange(new Control[] { _btnFotoSec, _btnAnalizEt, _txtYeniNot, _btnYeniRapor, _pbAnaliz });

            kontrolKart.Controls.Add(satir2);
            kontrolKart.Controls.Add(satir1);

            // Durum çubuğu
            var durumSatir = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.Transparent };
            _lblYeniDurum = new Label
            {
                Text = "Fotoğraf sürükleyip bırakabilir veya 'Fotoğraf Seç' butonunu kullanabilirsiniz.",
                Location = new Point(2, 7),
                AutoSize = true,
                ForeColor = Tema.YaziIkincil
            };
            durumSatir.Controls.Add(_lblYeniDurum);

            // Alt çalışma alanı (SplitContainer)
            _splitAna = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 10,
                BackColor = Tema.TuvalArka
            };

            // Sol: Görsel Kartı
            var solKart = Tema.KartPanelOlustur();
            solKart.Dock = DockStyle.Fill;
            solKart.Padding = new Padding(10);

            var gorselBaslik = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.White };
            var lblGorselBaslik = new Label
            {
                Text = "Görsel Önizleme (Sürükle-Bırak Destekli • Büyütmek için tıklayın)",
                Font = Tema.FontKalin,
                ForeColor = Tema.YaziIkincil,
                Location = new Point(2, 6),
                AutoSize = true
            };

            _btnYeniGorselMod = new Button
            {
                Text = "Orijinali Göster",
                Size = new Size(126, 26),
                Dock = DockStyle.Right,
                Enabled = false
            };
            Tema.ButonStilUygula(_btnYeniGorselMod, ButonTuru.Secondary);
            _btnYeniGorselMod.Click += YeniGorselModDegistir;

            gorselBaslik.Controls.Add(lblGorselBaslik);
            gorselBaslik.Controls.Add(_btnYeniGorselMod);

            _pbYeniGorsel = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(248, 250, 252),
                SizeMode = PictureBoxSizeMode.Zoom,
                AllowDrop = true,
                Cursor = Cursors.Hand
            };
            _pbYeniGorsel.DragEnter += YeniGorsel_DragEnter;
            _pbYeniGorsel.DragDrop += YeniGorsel_DragDrop;
            _pbYeniGorsel.Click += (s, e) =>
            {
                if (_yeniOrijinalBmp == null && _yeniIslenmisBmp == null) return;
                using var frm = new GorselOnizlemeForm("Yeni Analiz Önizleme", _yeniOrijinalBmp, _yeniIslenmisBmp, _yeniOrijinalGosteriliyor);
                frm.ShowDialog(this);
            };

            solKart.Controls.Add(_pbYeniGorsel);
            solKart.Controls.Add(gorselBaslik);
            _splitAna.Panel1.Controls.Add(solKart);

            // Sağ: Hasarlar Kartı
            var sagKart = Tema.KartPanelOlustur();
            sagKart.Dock = DockStyle.Fill;
            sagKart.Padding = new Padding(10);

            var hasarBaslik = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.White };
            var lblHasarBaslik = new Label
            {
                Text = "Tespit Edilen Hasarlar",
                Font = Tema.FontKalin,
                ForeColor = Tema.YaziIkincil,
                Location = new Point(2, 6),
                AutoSize = true
            };

            _lblHasarSeviye = new Label
            {
                Text = "Bekleniyor",
                Font = Tema.FontKucuk,
                ForeColor = Color.White,
                BackColor = Tema.YaziSoluk,
                Dock = DockStyle.Right,
                Width = 104,
                TextAlign = ContentAlignment.MiddleCenter
            };

            hasarBaslik.Controls.Add(lblHasarBaslik);
            hasarBaslik.Controls.Add(_lblHasarSeviye);

            _dgvYeniHasarlar = new DataGridView { Dock = DockStyle.Fill };
            Tema.GridStilUygula(_dgvYeniHasarlar);
            _dgvYeniHasarlar.CellFormatting += HasarGrid_CellFormatting;

            sagKart.Controls.Add(_dgvYeniHasarlar);
            sagKart.Controls.Add(hasarBaslik);
            _splitAna.Panel2.Controls.Add(sagKart);

            _pnlAnaSayfa.Controls.Add(_splitAna);
            _pnlAnaSayfa.Controls.Add(durumSatir);
            _pnlAnaSayfa.Controls.Add(kontrolKart);
            _pnlAnaSayfa.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10 });
            _pnlAnaSayfa.Controls.Add(kpiSatir);
            _pnlAnaSayfa.Controls.Add(ustBaslik);
        }

        private void GrafikCiz(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            using (var pen = new Pen(Tema.Kenarlik, 1))
            {
                g.DrawRectangle(pen, 0, 0, _pnlGrafik.Width - 1, _pnlGrafik.Height - 1);
            }

            using (var baslikFirca = new SolidBrush(Tema.YaziIkincil))
            {
                g.DrawString("Hasar Türü Dağılımı", Tema.FontKalin, baslikFirca, 12, 8);
            }

            if (_hasarDagilimi.Count == 0)
            {
                using var soluk = new SolidBrush(Tema.YaziSoluk);
                g.DrawString("Henüz hasar verisi bulunmuyor.", Tema.FontNormal, soluk, 12, 40);
                return;
            }

            var sirali = _hasarDagilimi.OrderByDescending(kv => kv.Value).Take(4).ToList();
            int maxDeger = Math.Max(1, sirali.Max(kv => kv.Value));
            int y = 30;
            int barX = 122;
            int barMaxW = Math.Max(60, _pnlGrafik.Width - barX - 42);

            foreach (var kv in sirali)
            {
                string ad = kv.Key.Length > 15 ? kv.Key[..14] + "…" : kv.Key;
                Color renk = GorselServisi.HasarRengiGetir(kv.Key);
                int w = Math.Max(6, (int)Math.Round(barMaxW * (kv.Value / (double)maxDeger)));

                using (var textBrush = new SolidBrush(Tema.YaziAna))
                {
                    g.DrawString(ad, Tema.FontKucuk, textBrush, 12, y - 1);
                }

                using (var arka = new SolidBrush(Color.FromArgb(241, 245, 249)))
                {
                    g.FillRectangle(arka, barX, y + 1, barMaxW, 11);
                }

                using (var dolgu = new SolidBrush(renk))
                {
                    g.FillRectangle(dolgu, barX, y + 1, w, 11);
                }

                using (var sayiBrush = new SolidBrush(Tema.YaziIkincil))
                {
                    g.DrawString(kv.Value.ToString(), Tema.FontKucuk, sayiBrush, barX + barMaxW + 6, y - 1);
                }

                y += 16;
            }
        }

        private void YeniGorsel_DragEnter(object? sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void YeniGorsel_DragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is not string[] dosyalar || dosyalar.Length == 0)
            {
                return;
            }

            string yol = dosyalar[0];
            string uzanti = Path.GetExtension(yol).ToLowerInvariant();
            if (uzanti is ".jpg" or ".jpeg" or ".png" or ".bmp" or ".webp")
            {
                SecilenFotoyuYukle(yol);
            }
            else
            {
                MessageBox.Show("Lütfen geçerli bir görsel dosyası (.jpg, .png, .bmp) bırakın.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        #endregion

        #region Geçmiş Sayfası Kurulumu

        private void GecmisSayfasiKur()
        {
            var baslikSatir = new Panel { Dock = DockStyle.Top, Height = 36 };
            baslikSatir.Controls.Add(new Label
            {
                Text = "Analiz Geçmişi",
                Font = Tema.FontBaslik,
                ForeColor = Tema.YaziAna,
                AutoSize = true,
                Location = new Point(0, 2)
            });

            var aracCubugu = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.White,
                Padding = new Padding(10, 8, 10, 6),
                WrapContents = false
            };
            aracCubugu.Paint += (s, e) =>
            {
                using var pen = new Pen(Tema.Kenarlik, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, aracCubugu.Width - 1, aracCubugu.Height - 1);
            };

            _txtAra = new TextBox { PlaceholderText = "Plaka, araç, kullanıcı veya not ara...", Width = 230, Margin = new Padding(0, 3, 6, 0) };
            _txtAra.TextChanged += (s, e) => GecmisYukle();

            _cmbHasarFiltre = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Margin = new Padding(0, 2, 6, 0) };
            _cmbHasarFiltre.Items.AddRange(new object[] { "Tümü", "Hasarlı", "Hasarsız" });
            _cmbHasarFiltre.SelectedIndex = 0;
            _cmbHasarFiltre.SelectedIndexChanged += (s, e) => GecmisYukle();

            var btnTemizle = new Button { Text = "Temizle", Size = new Size(76, 29), Margin = new Padding(0, 0, 10, 0) };
            Tema.ButonStilUygula(btnTemizle, ButonTuru.Secondary);
            btnTemizle.Click += (s, e) =>
            {
                _txtAra.Clear();
                _cmbHasarFiltre.SelectedIndex = 0;
            };

            _btnPngRapor = new Button { Text = "PNG Rapor İndir", Size = new Size(134, 29), Margin = new Padding(0, 0, 6, 0) };
            Tema.ButonStilUygula(_btnPngRapor, ButonTuru.Primary);
            _btnPngRapor.Click += SeciliPngRaporIndir;

            _btnTxtCsvRapor = new Button { Text = "TXT / CSV İndir", Size = new Size(118, 29), Margin = new Padding(0, 0, 6, 0) };
            Tema.ButonStilUygula(_btnTxtCsvRapor, ButonTuru.Secondary);
            _btnTxtCsvRapor.Click += SeciliTxtCsvIndir;

            _btnAnalizSil = new Button { Text = "Analizi Sil", Size = new Size(92, 29), Margin = new Padding(0, 0, 6, 0) };
            Tema.ButonStilUygula(_btnAnalizSil, ButonTuru.Danger);
            _btnAnalizSil.Click += AnalizSil;

            _btnGecmisTemizle = new Button { Text = "Tümünü Temizle", Size = new Size(122, 29), Margin = new Padding(0, 0, 6, 0) };
            Tema.ButonStilUygula(_btnGecmisTemizle, ButonTuru.Danger);
            _btnGecmisTemizle.Click += GecmisTemizle;

            var btnYenile = new Button { Text = "Yenile", Size = new Size(74, 29) };
            Tema.ButonStilUygula(btnYenile, ButonTuru.Secondary);
            btnYenile.Click += (s, e) => GecmisYukle();

            aracCubugu.Controls.AddRange(new Control[]
            {
                _txtAra, _cmbHasarFiltre, btnTemizle, _btnPngRapor, _btnTxtCsvRapor,
                _btnAnalizSil, _btnGecmisTemizle, btnYenile
            });

            var durumSatir = new Panel { Dock = DockStyle.Top, Height = 28 };
            _lblGecmisDurum = new Label
            {
                Text = "Kayıtlar listeleniyor.",
                Location = new Point(2, 6),
                AutoSize = true,
                ForeColor = Tema.YaziIkincil
            };
            durumSatir.Controls.Add(_lblGecmisDurum);

            _splitGecmis = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 10,
                BackColor = Tema.TuvalArka
            };

            _splitGecmisSol = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 10,
                BackColor = Tema.TuvalArka
            };

            // Üst Sol: Analiz Listesi
            var gecmisKart = Tema.KartPanelOlustur();
            gecmisKart.Dock = DockStyle.Fill;
            gecmisKart.Padding = new Padding(1);
            _dgvGecmis = new DataGridView { Dock = DockStyle.Fill, MultiSelect = false };
            Tema.GridStilUygula(_dgvGecmis);
            _dgvGecmis.SelectionChanged += GecmisSecimDegisti;
            gecmisKart.Controls.Add(_dgvGecmis);
            _splitGecmisSol.Panel1.Controls.Add(gecmisKart);

            // Alt Sol: Hasar Detayları + Not
            var detayKart = Tema.KartPanelOlustur();
            detayKart.Dock = DockStyle.Fill;
            detayKart.Padding = new Padding(10);

            var lblDetay = new Label
            {
                Text = "Hasar Detayları",
                Dock = DockStyle.Top,
                Height = 24,
                Font = Tema.FontKalin,
                ForeColor = Tema.YaziIkincil
            };

            _dgvHasarDetay = new DataGridView { Dock = DockStyle.Fill };
            Tema.GridStilUygula(_dgvHasarDetay);
            _dgvHasarDetay.CellFormatting += HasarGrid_CellFormatting;

            var notPanel = new Panel { Dock = DockStyle.Bottom, Height = 58, Padding = new Padding(0, 6, 0, 0) };
            var lblNot = new Label { Text = "Analiz Notu:", Dock = DockStyle.Top, Height = 18, Font = Tema.FontKucuk, ForeColor = Tema.YaziIkincil };
            _txtGecmisNot = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Seçili analiz için not ekleyin..." };
            _btnNotKaydet = new Button { Text = "Notu Kaydet", Dock = DockStyle.Right, Width = 106 };
            Tema.ButonStilUygula(_btnNotKaydet, ButonTuru.Primary);
            _btnNotKaydet.Click += GecmisNotKaydet;

            var notIc = new Panel { Dock = DockStyle.Fill };
            notIc.Controls.Add(_txtGecmisNot);
            notIc.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 6 });
            notIc.Controls.Add(_btnNotKaydet);
            notPanel.Controls.Add(notIc);
            notPanel.Controls.Add(lblNot);

            detayKart.Controls.Add(_dgvHasarDetay);
            detayKart.Controls.Add(notPanel);
            detayKart.Controls.Add(lblDetay);
            _splitGecmisSol.Panel2.Controls.Add(detayKart);

            _splitGecmis.Panel1.Controls.Add(_splitGecmisSol);

            // Sağ: Görsel Önizleme
            var gorselKart = Tema.KartPanelOlustur();
            gorselKart.Dock = DockStyle.Fill;
            gorselKart.Padding = new Padding(10);

            var gorselUst = new Panel { Dock = DockStyle.Top, Height = 32 };
            gorselUst.Controls.Add(new Label
            {
                Text = "Analiz Görseli (Büyütmek için tıklayın)",
                Font = Tema.FontKalin,
                ForeColor = Tema.YaziIkincil,
                Location = new Point(2, 6),
                AutoSize = true
            });

            _btnGecmisGorselMod = new Button
            {
                Text = "Orijinali Göster",
                Size = new Size(126, 26),
                Dock = DockStyle.Right,
                Enabled = false
            };
            Tema.ButonStilUygula(_btnGecmisGorselMod, ButonTuru.Secondary);
            _btnGecmisGorselMod.Click += GecmisGorselModDegistir;
            gorselUst.Controls.Add(_btnGecmisGorselMod);

            _pbGecmisGorsel = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(248, 250, 252),
                SizeMode = PictureBoxSizeMode.Zoom,
                Cursor = Cursors.Hand
            };
            _pbGecmisGorsel.Click += (s, e) =>
            {
                using var orj = GorselServisi.GorselYukleKopya(_gecmisOrijinalYolu);
                using var isl = GorselServisi.GorselYukleKopya(_gecmisIslenmisYolu);
                if (orj == null && isl == null) return;
                int id = SeciliAnalizId() ?? 0;
                using var frm = new GorselOnizlemeForm($"Analiz #{id} Görsel Önizleme", orj, isl, _gecmisOrijinalGosteriliyor);
                frm.ShowDialog(this);
            };

            gorselKart.Controls.Add(_pbGecmisGorsel);
            gorselKart.Controls.Add(gorselUst);
            _splitGecmis.Panel2.Controls.Add(gorselKart);

            _pnlGecmis.Controls.Add(_splitGecmis);
            _pnlGecmis.Controls.Add(durumSatir);
            _pnlGecmis.Controls.Add(aracCubugu);
            _pnlGecmis.Controls.Add(baslikSatir);
        }

        #endregion

        #region Araçlarım Sayfası Kurulumu

        private void AraclarSayfasiKur()
        {
            var baslikSatir = new Panel { Dock = DockStyle.Top, Height = 36 };
            baslikSatir.Controls.Add(new Label
            {
                Text = "Kayıtlı Araçlarım",
                Font = Tema.FontBaslik,
                ForeColor = Tema.YaziAna,
                AutoSize = true,
                Location = new Point(0, 2)
            });

            var formKart = Tema.KartPanelOlustur();
            formKart.Dock = DockStyle.Top;
            formKart.Height = 76;
            formKart.Padding = new Padding(14, 12, 14, 10);

            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            _txtAracMarka = new TextBox { PlaceholderText = "Marka", Width = 140, Margin = new Padding(0, 4, 8, 0) };
            _txtAracModel = new TextBox { PlaceholderText = "Model", Width = 140, Margin = new Padding(0, 4, 8, 0) };
            _txtAracPlaka = new TextBox { PlaceholderText = "Plaka", Width = 140, Margin = new Padding(0, 4, 12, 0) };
            _txtAracPlaka.Leave += (s, e) => _txtAracPlaka.Text = GorselServisi.PlakaBicimlendir(_txtAracPlaka.Text);

            var btnEkle = new Button { Text = "Yeni Ekle", Size = new Size(96, 30), Margin = new Padding(0, 1, 6, 0) };
            Tema.ButonStilUygula(btnEkle, ButonTuru.Primary);
            btnEkle.Click += AracSayfaEkle;

            var btnGuncelle = new Button { Text = "Güncelle", Size = new Size(96, 30), Margin = new Padding(0, 1, 6, 0) };
            Tema.ButonStilUygula(btnGuncelle, ButonTuru.Success);
            btnGuncelle.Click += AracSayfaGuncelle;

            var btnSil = new Button { Text = "Sil", Size = new Size(76, 30), Margin = new Padding(0, 1, 10, 0) };
            Tema.ButonStilUygula(btnSil, ButonTuru.Danger);
            btnSil.Click += AracSayfaSil;

            var btnAnalizeGec = new Button { Text = "Bu Araçla Analiz Yap →", Size = new Size(176, 30), Margin = new Padding(0, 1, 0, 0) };
            Tema.ButonStilUygula(btnAnalizeGec, ButonTuru.Secondary);
            btnAnalizeGec.Click += AracIleAnalizeGec;

            flow.Controls.AddRange(new Control[] { _txtAracMarka, _txtAracModel, _txtAracPlaka, btnEkle, btnGuncelle, btnSil, btnAnalizeGec });
            formKart.Controls.Add(flow);

            var durumSatir = new Panel { Dock = DockStyle.Top, Height = 28 };
            _lblAracDurum = new Label { Text = "Bir araç seçerek düzenleyebilir veya doğrudan analiz ekranına geçebilirsiniz.", Location = new Point(2, 6), AutoSize = true, ForeColor = Tema.YaziIkincil };
            durumSatir.Controls.Add(_lblAracDurum);

            var tabloKart = Tema.KartPanelOlustur();
            tabloKart.Dock = DockStyle.Fill;
            tabloKart.Padding = new Padding(1);
            _dgvAraclar = new DataGridView { Dock = DockStyle.Fill, MultiSelect = false };
            Tema.GridStilUygula(_dgvAraclar);
            _dgvAraclar.SelectionChanged += AracSecimDegisti;
            tabloKart.Controls.Add(_dgvAraclar);

            _pnlAraclar.Controls.Add(tabloKart);
            _pnlAraclar.Controls.Add(durumSatir);
            _pnlAraclar.Controls.Add(formKart);
            _pnlAraclar.Controls.Add(baslikSatir);
        }

        #endregion

        #region Profil Sayfası Kurulumu

        private void ProfilSayfasiKur()
        {
            var baslikSatir = new Panel { Dock = DockStyle.Top, Height = 36 };
            baslikSatir.Controls.Add(new Label
            {
                Text = "Profil ve Güvenlik",
                Font = Tema.FontBaslik,
                ForeColor = Tema.YaziAna,
                AutoSize = true,
                Location = new Point(0, 2)
            });

            var ic = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(0, 8, 0, 0)
            };

            // Hesap Bilgileri Kartı
            var pnlBilgi = Tema.KartPanelOlustur();
            pnlBilgi.Size = new Size(440, 290);
            pnlBilgi.Margin = new Padding(0, 0, 16, 16);

            var lblB1 = new Label { Text = "Hesap Bilgileri", Location = new Point(20, 18), AutoSize = true, Font = Tema.FontAltBaslik, ForeColor = Tema.YaziAna };
            _lblProfilAd = new Label { Text = "Ad Soyad: -", Location = new Point(20, 56), AutoSize = true, Font = Tema.FontKalin };
            _lblProfilKadi = new Label { Text = "Kullanıcı Adı: -", Location = new Point(20, 84), AutoSize = true };
            _lblProfilRol = new Label { Text = "Rol: -", Location = new Point(20, 110), AutoSize = true };
            _lblProfilIstatistik = new Label { Text = "İstatistikler: -", Location = new Point(20, 138), AutoSize = true, ForeColor = Tema.VurguMavi, Font = Tema.FontKalin };

            var lblAdDuzen = new Label { Text = "Ad Soyad Güncelle:", Location = new Point(20, 178), AutoSize = true, ForeColor = Tema.YaziIkincil };
            _txtProfilAdDuzenle = new TextBox { Location = new Point(20, 200), Size = new Size(255, 28) };
            var btnAdKaydet = new Button { Text = "Güncelle", Location = new Point(285, 199), Size = new Size(115, 29) };
            Tema.ButonStilUygula(btnAdKaydet, ButonTuru.Primary);
            btnAdKaydet.Click += AdSoyadKaydet;

            pnlBilgi.Controls.AddRange(new Control[]
            {
                lblB1, _lblProfilAd, _lblProfilKadi, _lblProfilRol, _lblProfilIstatistik,
                lblAdDuzen, _txtProfilAdDuzenle, btnAdKaydet
            });

            // Şifre Kartı
            var pnlSifre = Tema.KartPanelOlustur();
            pnlSifre.Size = new Size(440, 290);

            var lblSBaslik = new Label { Text = "Şifre Değiştir", Location = new Point(20, 18), AutoSize = true, Font = Tema.FontAltBaslik, ForeColor = Tema.YaziAna };
            var lblSEski = new Label { Text = "Mevcut Şifre", Location = new Point(20, 52), AutoSize = true, ForeColor = Tema.YaziIkincil };
            _txtEskiSifre = new TextBox { Location = new Point(20, 72), Size = new Size(380, 28), UseSystemPasswordChar = true };

            var lblSYeni = new Label { Text = "Yeni Şifre (en az 4 karakter)", Location = new Point(20, 108), AutoSize = true, ForeColor = Tema.YaziIkincil };
            _txtYeniSifre = new TextBox { Location = new Point(20, 128), Size = new Size(184, 28), UseSystemPasswordChar = true };

            var lblSYeni2 = new Label { Text = "Yeni Şifre Tekrar", Location = new Point(216, 108), AutoSize = true, ForeColor = Tema.YaziIkincil };
            _txtYeniSifre2 = new TextBox { Location = new Point(216, 128), Size = new Size(184, 28), UseSystemPasswordChar = true };

            _chkProfilSifreGoster = new CheckBox { Text = "Şifreleri göster", Location = new Point(20, 166), AutoSize = true, ForeColor = Tema.YaziIkincil };
            _chkProfilSifreGoster.CheckedChanged += (s, e) =>
            {
                bool gizle = !_chkProfilSifreGoster.Checked;
                _txtEskiSifre.UseSystemPasswordChar = gizle;
                _txtYeniSifre.UseSystemPasswordChar = gizle;
                _txtYeniSifre2.UseSystemPasswordChar = gizle;
            };

            var btnSifre = new Button { Text = "Şifreyi Güncelle", Location = new Point(20, 200), Size = new Size(180, 34) };
            Tema.ButonStilUygula(btnSifre, ButonTuru.Primary);
            btnSifre.Click += SifreDegistir;

            pnlSifre.Controls.AddRange(new Control[]
            {
                lblSBaslik, lblSEski, _txtEskiSifre, lblSYeni, _txtYeniSifre,
                lblSYeni2, _txtYeniSifre2, _chkProfilSifreGoster, btnSifre
            });

            ic.Controls.AddRange(new Control[] { pnlBilgi, pnlSifre });

            _pnlProfil.Controls.Add(ic);
            _pnlProfil.Controls.Add(baslikSatir);
        }

        #endregion

        #region Oturum ve Başlatma

        private async void Form1_Shown(object? sender, EventArgs e)
        {
            SplitleriUyarla();
            _ = YoloDurumunuKontrolEtAsync();
            await Task.Yield();
            GirisAc();
        }

        private async Task YoloDurumunuKontrolEtAsync()
        {
            try
            {
                var durum = await _yolo.SistemDurumuKontrolEtAsync();
                _sonYoloDurumu = durum;

                if (this.IsDisposed) return;

                void Guncelle()
                {
                    if (durum.Hazir)
                    {
                        _lblAiDurum.Text = "● YOLO Motoru Hazır";
                        _lblAiDurum.ForeColor = Color.FromArgb(74, 222, 128);
                    }
                    else
                    {
                        _lblAiDurum.Text = "● YOLO Sorunu (Tıkla)";
                        _lblAiDurum.ForeColor = Color.FromArgb(248, 113, 113);
                    }
                }

                if (this.InvokeRequired) this.BeginInvoke(Guncelle);
                else Guncelle();
            }
            catch
            {
            }
        }

        private void GirisAc()
        {
            if (_girisAcik) return;
            _girisAcik = true;
            try
            {
                using var giris = new GirisForm(_depo);
                if (giris.ShowDialog(this) == DialogResult.OK && giris.GirisBasarili && giris.AktifKullanici != null)
                {
                    _aktifKullanici = giris.AktifKullanici;
                    _depo.LogKaydet(
                        giris.YeniKayitMi ? "KAYIT_VE_GIRIS" : "GIRIS",
                        $"{_aktifKullanici.AdSoyad} ({_aktifKullanici.KullaniciAdi}) giriş yaptı.",
                        _aktifKullanici.KullaniciId,
                        _aktifKullanici.KullaniciAdi,
                        _aktifKullanici.Rol);

                    YetkileriUyarla();
                    SayfaAc(_pnlAnaSayfa, _btnAnaSayfa);
                    OzetYukle();
                    AraclariYukle();
                    GecmisYukle();
                    AraclarSayfasiYukle();
                    ProfilYukle();
                }
                else if (_aktifKullanici == null)
                {
                    this.Close();
                }
            }
            finally
            {
                _girisAcik = false;
            }
        }

        private void YetkileriUyarla()
        {
            _btnYonetim.Visible = AdminMi;
            _btnAnalizSil.Visible = AdminMi;
            _btnGecmisTemizle.Visible = AdminMi;

            string ad = _aktifKullanici?.AdSoyad ?? "Kullanıcı";
            _btnKullaniciMenu.Text = $"{ad} ▾";
            _lblHosgeldin.Text = $"HOŞ GELDİNİZ, {ad.ToUpper(new System.Globalization.CultureInfo("tr-TR"))}";
        }

        private void CikisYap(object? sender, EventArgs e)
        {
            if (_aktifKullanici != null)
            {
                _depo.LogKaydet("CIKIS", $"{_aktifKullanici.KullaniciAdi} çıkış yaptı.",
                    _aktifKullanici.KullaniciId, _aktifKullanici.KullaniciAdi, _aktifKullanici.Rol);
            }

            _aktifKullanici = null;
            _secilenFotoYolu = null;
            _sonYeniAnalizId = 0;
            _yeniOrijinalGosteriliyor = false;
            _gecmisOrijinalYolu = null;
            _gecmisIslenmisYolu = null;
            _gecmisOrijinalGosteriliyor = false;
            _seciliAracDuzenleId = 0;

            GorselKaynaklariniTemizle();
            _pbYeniGorsel.Image = null;
            _pbGecmisGorsel.Image = null;
            _dgvYeniHasarlar.DataSource = null;
            _dgvGecmis.DataSource = null;
            _dgvHasarDetay.DataSource = null;
            _dgvAraclar.DataSource = null;
            _cmbArac.DataSource = null;

            _txtAra.Clear();
            _txtMarka.Clear();
            _txtModel.Clear();
            _txtPlaka.Clear();
            _txtYeniNot.Clear();
            _txtGecmisNot.Clear();
            _txtEskiSifre.Clear();
            _txtYeniSifre.Clear();
            _txtYeniSifre2.Clear();
            _btnYeniRapor.Enabled = false;
            _btnYeniGorselMod.Enabled = false;
            _btnGecmisGorselMod.Enabled = false;
            _lblHasarSeviye.Text = "Bekleniyor";
            _lblHasarSeviye.BackColor = Tema.YaziSoluk;

            GirisAc();
        }

        private void GorselKaynaklariniTemizle()
        {
            _pbYeniGorsel.Image = null;
            _pbGecmisGorsel.Image?.Dispose();
            _pbGecmisGorsel.Image = null;
            _yeniOrijinalBmp?.Dispose();
            _yeniOrijinalBmp = null;
            _yeniIslenmisBmp?.Dispose();
            _yeniIslenmisBmp = null;
        }

        private void YonetimAc(object? sender, EventArgs e)
        {
            if (!AdminMi || _aktifKullanici == null) return;
            using var frm = new AdminKayitlarForm(_depo, _yolo, _aktifKullanici);
            frm.ShowDialog(this);
            OzetYukle();
            GecmisYukle();
        }

        #endregion

        #region Veri Yükleme ve Analiz

        private void OzetYukle()
        {
            var ozet = _depo.OzetIstatistikGetir(AktifKullaniciId, AdminMi);
            _lblKpiAnaliz.Text = ozet.ToplamAnaliz.ToString();
            _lblKpiHasar.Text = ozet.ToplamHasar.ToString();
            _lblKpiArac.Text = ozet.ToplamArac.ToString();
            _lblKpiGuven.Text = ozet.OrtalamaGuven > 0 ? $"%{(int)Math.Round(ozet.OrtalamaGuven * 100)}" : "—";
            _hasarDagilimi = ozet.HasarDagilimi;
            _pnlGrafik.Invalidate();
        }

        private void AraclariYukle(int? seciliId = null)
        {
            var dt = _depo.AraclariGetirTablo(AktifKullaniciId, AdminMi);
            _cmbArac.DisplayMember = "AracBilgi";
            _cmbArac.ValueMember = "AracID";
            _cmbArac.DataSource = dt;

            if (seciliId.HasValue && dt.Rows.Count > 0)
            {
                _cmbArac.SelectedValue = seciliId.Value;
            }
        }

        private void HizliAracEkle(object? sender, EventArgs e)
        {
            var (sonuc, aracId) = _depo.AracEkle(AktifKullaniciId, _txtMarka.Text, _txtModel.Text, _txtPlaka.Text);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _depo.LogKaydet("ARAC_EKLE", sonuc.Mesaj, AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);
            _txtMarka.Clear();
            _txtModel.Clear();
            _txtPlaka.Clear();
            AraclariYukle(aracId);
            AraclarSayfasiYukle();
            OzetYukle();
            _lblYeniDurum.Text = sonuc.Mesaj;
        }

        private void FotoSec(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog { Filter = "Görseller|*.jpg;*.jpeg;*.png;*.bmp;*.webp" };
            if (ofd.ShowDialog(this) == DialogResult.OK)
            {
                SecilenFotoyuYukle(ofd.FileName);
            }
        }

        private void SecilenFotoyuYukle(string yol)
        {
            try
            {
                var bmp = GorselServisi.GorselYukleKopya(yol);
                if (bmp == null)
                {
                    MessageBox.Show("Görsel okunamadı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                _secilenFotoYolu = yol;
                _sonYeniAnalizId = 0;
                _btnYeniRapor.Enabled = false;
                _btnYeniGorselMod.Enabled = false;
                _btnYeniGorselMod.Text = "Orijinali Göster";
                _yeniOrijinalGosteriliyor = true;

                _pbYeniGorsel.Image = null;
                _yeniOrijinalBmp?.Dispose();
                _yeniIslenmisBmp?.Dispose();
                _yeniOrijinalBmp = bmp;
                _yeniIslenmisBmp = null;
                _pbYeniGorsel.Image = _yeniOrijinalBmp;

                _dgvYeniHasarlar.DataSource = null;
                _lblHasarSeviye.Text = "Analize Hazır";
                _lblHasarSeviye.BackColor = Tema.VurguMavi;
                _lblYeniDurum.Text = $"Seçilen fotoğraf: {Path.GetFileName(yol)} ({bmp.Width}×{bmp.Height})";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fotoğraf yüklenirken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void YeniGorselModDegistir(object? sender, EventArgs e)
        {
            if (_yeniOrijinalBmp == null || _yeniIslenmisBmp == null) return;
            _yeniOrijinalGosteriliyor = !_yeniOrijinalGosteriliyor;
            _pbYeniGorsel.Image = _yeniOrijinalGosteriliyor ? _yeniOrijinalBmp : _yeniIslenmisBmp;
            _btnYeniGorselMod.Text = _yeniOrijinalGosteriliyor ? "İşleneni Göster" : "Orijinali Göster";
        }

        private void AnalizKontrolleriKilitle(bool kilitli)
        {
            _btnAnalizEt.Enabled = !kilitli;
            _btnFotoSec.Enabled = !kilitli;
            _cmbArac.Enabled = !kilitli;
            _txtMarka.Enabled = !kilitli;
            _txtModel.Enabled = !kilitli;
            _txtPlaka.Enabled = !kilitli;
            _btnAracEkle.Enabled = !kilitli;
            _pbAnaliz.Visible = kilitli;
        }

        private async void AnalizEt(object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_secilenFotoYolu) || _yeniOrijinalBmp == null || !File.Exists(_secilenFotoYolu))
            {
                MessageBox.Show("Lütfen önce geçerli bir araç fotoğrafı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _txtPlaka.Text = GorselServisi.PlakaBicimlendir(_txtPlaka.Text);
            string marka = _txtMarka.Text.Trim();
            string model = _txtModel.Text.Trim();
            string plaka = _txtPlaka.Text;

            bool herhangiYazildi = !string.IsNullOrWhiteSpace(marka) || !string.IsNullOrWhiteSpace(model) || !string.IsNullOrWhiteSpace(plaka);
            if (herhangiYazildi && (string.IsNullOrWhiteSpace(marka) || string.IsNullOrWhiteSpace(model) || string.IsNullOrWhiteSpace(plaka)))
            {
                MessageBox.Show("Yeni araç için marka, model ve plakanın tamamını girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int? seciliAracId = _cmbArac.SelectedValue != null && int.TryParse(_cmbArac.SelectedValue.ToString(), out int aid) ? aid : null;
            if (!herhangiYazildi && !seciliAracId.HasValue)
            {
                MessageBox.Show("Marka, model ve plaka girin veya listeden bir araç seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            const double guvenEsigi = 0.25;
            string fotoYolu = _secilenFotoYolu;

            AnalizKontrolleriKilitle(true);
            _lblYeniDurum.Text = "Yapay zeka modeli hasar analizi yapıyor...";

            try
            {
                var sonuc = await _yolo.TespitEtAsync(fotoYolu, guvenEsigi);
                if (!sonuc.Basarili)
                {
                    _lblYeniDurum.Text = "Analiz başarısız oldu.";
                    MessageBox.Show("YOLO analizi tamamlanamadı:\n\n" + sonuc.HataMesaji, "Analiz Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var islenmisBmp = GorselServisi.HasarlariCiz(_yeniOrijinalBmp, sonuc.Tespitler);
                var (orijinalKayitYol, islenmisKayitYol) = GorselServisi.AnalizGorselleriniSakla(_yeniOrijinalBmp, islenmisBmp);

                var (yeniAnalizId, aracId, aracOzeti) = _depo.AnalizKaydet(
                    AktifKullaniciId,
                    AdminMi,
                    seciliAracId,
                    marka,
                    model,
                    plaka,
                    orijinalKayitYol,
                    islenmisKayitYol,
                    sonuc.Tespitler,
                    guvenEsigi,
                    sonuc.SureMs,
                    _txtYeniNot.Text);

                _pbYeniGorsel.Image = null;
                _yeniIslenmisBmp?.Dispose();
                _yeniIslenmisBmp = islenmisBmp;
                _yeniOrijinalGosteriliyor = false;
                _pbYeniGorsel.Image = _yeniIslenmisBmp;
                _btnYeniGorselMod.Enabled = true;
                _btnYeniGorselMod.Text = "Orijinali Göster";

                _sonYeniAnalizId = yeniAnalizId;
                _btnYeniRapor.Enabled = true;

                var (seviye, seviyeRenk, _) = GorselServisi.HasarSeviyesiHesapla(sonuc.Tespitler);
                _lblHasarSeviye.Text = seviye;
                _lblHasarSeviye.BackColor = seviyeRenk;

                var dtHasar = new DataTable();
                dtHasar.Columns.Add("HasarID", typeof(int));
                dtHasar.Columns.Add("HasarTuru", typeof(string));
                dtHasar.Columns.Add("Konum", typeof(string));
                dtHasar.Columns.Add("GuvenOrani", typeof(double));
                for (int i = 0; i < sonuc.Tespitler.Count; i++)
                {
                    var t = sonuc.Tespitler[i];
                    dtHasar.Rows.Add(i + 1, t.Tur, t.Konum, t.Guven);
                }
                _dgvYeniHasarlar.DataSource = dtHasar;
                HasarTablosuStilAyarla(_dgvYeniHasarlar);

                _depo.LogKaydet("ANALIZ_KAYDET", $"Analiz #{yeniAnalizId} ({aracOzeti}, {sonuc.Tespitler.Count} hasar, {sonuc.SureMs} ms).",
                    AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);

                _txtMarka.Clear();
                _txtModel.Clear();
                _txtPlaka.Clear();
                _txtYeniNot.Clear();

                AraclariYukle(aracId);
                OzetYukle();
                GecmisYukle();
                _lblYeniDurum.Text = $"Analiz #{yeniAnalizId} kaydedildi — {aracOzeti} • {sonuc.Tespitler.Count} hasar ({seviye}) • {sonuc.SureMs} ms";
            }
            catch (Exception ex)
            {
                _lblYeniDurum.Text = "Analiz sırasında hata oluştu.";
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                AnalizKontrolleriKilitle(false);
            }
        }

        private static void HasarTablosuStilAyarla(DataGridView grid)
        {
            if (grid.Columns.Count == 0) return;

            if (grid.Columns["HasarID"] is DataGridViewColumn cId)
            {
                cId.HeaderText = "No";
                cId.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                cId.Width = 46;
            }
            if (grid.Columns["HasarTuru"] is DataGridViewColumn cTur)
            {
                cTur.HeaderText = "Hasar Türü";
                cTur.FillWeight = 38;
            }
            if (grid.Columns["Konum"] is DataGridViewColumn cKonum)
            {
                cKonum.HeaderText = "Konum";
                cKonum.FillWeight = 40;
            }
            if (grid.Columns["GuvenOrani"] is DataGridViewColumn cGuv)
            {
                cGuv.HeaderText = "Güven";
                cGuv.FillWeight = 22;
                cGuv.DefaultCellStyle.Format = "0.00";
            }
        }

        private static void HasarGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (sender is not DataGridView grid || e.RowIndex < 0) return;
            if (grid.Columns[e.ColumnIndex].Name == "HasarTuru" && e.Value != null)
            {
                e.CellStyle!.ForeColor = GorselServisi.HasarRengiGetir(e.Value.ToString());
                e.CellStyle.Font = Tema.FontKalin;
            }
            else if (grid.Columns[e.ColumnIndex].Name == "GuvenOrani" && e.Value != null && double.TryParse(e.Value.ToString(), out double g))
            {
                e.Value = $"%{(int)Math.Round(g * 100)} ({g:0.00})";
                e.FormattingApplied = true;
            }
        }

        #endregion

        #region Geçmiş İşlemleri

        private void GecmisYukle()
        {
            string? filtre = _cmbHasarFiltre.SelectedItem?.ToString();
            var dt = _depo.GecmisGetir(AktifKullaniciId, AdminMi, _txtAra.Text, filtre);
            _dgvGecmis.DataSource = dt;

            string[] gizli = { "GorselYolu", "IslenmisGorselYolu", "Notlar", "GuvenEsigi", "AnalizSuresiMs" };
            foreach (var col in gizli)
            {
                if (_dgvGecmis.Columns[col] is DataGridViewColumn c) c.Visible = false;
            }

            if (_dgvGecmis.Columns["AnalizID"] is DataGridViewColumn cId)
            {
                cId.HeaderText = "ID";
                cId.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                cId.Width = 52;
            }
            if (_dgvGecmis.Columns["ToplamHasar"] is DataGridViewColumn cH)
            {
                cH.HeaderText = "Hasar";
                cH.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                cH.Width = 62;
            }

            if (dt.Rows.Count == 0)
            {
                _dgvHasarDetay.DataSource = null;
                _pbGecmisGorsel.Image?.Dispose();
                _pbGecmisGorsel.Image = null;
                _gecmisOrijinalYolu = null;
                _gecmisIslenmisYolu = null;
                _txtGecmisNot.Clear();
                _btnGecmisGorselMod.Enabled = false;
                _lblGecmisDurum.Text = "Eşleşen analiz kaydı bulunamadı.";
            }
            else
            {
                _lblGecmisDurum.Text = $"Toplam {dt.Rows.Count} analiz kaydı listelendi.";
            }
        }

        private int? SeciliAnalizId()
        {
            if (_dgvGecmis.CurrentRow == null) return null;
            var val = _dgvGecmis.CurrentRow.Cells["AnalizID"]?.Value;
            return val != null && int.TryParse(val.ToString(), out int id) ? id : null;
        }

        private void GecmisSecimDegisti(object? sender, EventArgs e)
        {
            int? id = SeciliAnalizId();
            if (!id.HasValue || _dgvGecmis.CurrentRow == null) return;

            var dtDetay = _depo.HasarlariGetirTablo(id.Value);
            _dgvHasarDetay.DataSource = dtDetay;
            HasarTablosuStilAyarla(_dgvHasarDetay);

            _txtGecmisNot.Text = _dgvGecmis.CurrentRow.Cells["Notlar"]?.Value?.ToString() ?? string.Empty;
            _gecmisOrijinalYolu = _dgvGecmis.CurrentRow.Cells["GorselYolu"]?.Value?.ToString();
            _gecmisIslenmisYolu = _dgvGecmis.CurrentRow.Cells["IslenmisGorselYolu"]?.Value?.ToString();
            _gecmisOrijinalGosteriliyor = false;

            string? orjTam = Veritabani.TamYolCoz(_gecmisOrijinalYolu);
            string? islTam = Veritabani.TamYolCoz(_gecmisIslenmisYolu);
            bool orjVar = !string.IsNullOrWhiteSpace(orjTam) && File.Exists(orjTam);
            bool islVar = !string.IsNullOrWhiteSpace(islTam) && File.Exists(islTam);

            _btnGecmisGorselMod.Enabled = orjVar && islVar;
            _btnGecmisGorselMod.Text = "Orijinali Göster";

            _pbGecmisGorsel.Image?.Dispose();
            if (islVar)
            {
                _pbGecmisGorsel.Image = GorselServisi.GorselYukleKopya(islTam);
            }
            else if (orjVar)
            {
                _pbGecmisGorsel.Image = GorselServisi.GorselYukleKopya(orjTam);
                _gecmisOrijinalGosteriliyor = true;
                _btnGecmisGorselMod.Text = "İşleneni Göster";
            }
            else
            {
                _pbGecmisGorsel.Image = null;
            }

            string ozet = dtDetay.Rows.Count == 0
                ? "Hasar tespit edilmedi"
                : string.Join(", ", dtDetay.AsEnumerable()
                    .Select(r => r["HasarTuru"]?.ToString())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .GroupBy(t => t!)
                    .Select(g => $"{g.Count()} {g.Key}"));

            _lblGecmisDurum.Text = $"Analiz #{id.Value} — {ozet}";
        }

        private void GecmisGorselModDegistir(object? sender, EventArgs e)
        {
            string? orjTam = Veritabani.TamYolCoz(_gecmisOrijinalYolu);
            string? islTam = Veritabani.TamYolCoz(_gecmisIslenmisYolu);
            if (string.IsNullOrWhiteSpace(orjTam) || !File.Exists(orjTam) || string.IsNullOrWhiteSpace(islTam) || !File.Exists(islTam))
            {
                return;
            }

            _gecmisOrijinalGosteriliyor = !_gecmisOrijinalGosteriliyor;
            _pbGecmisGorsel.Image?.Dispose();
            _pbGecmisGorsel.Image = GorselServisi.GorselYukleKopya(_gecmisOrijinalGosteriliyor ? orjTam : islTam);
            _btnGecmisGorselMod.Text = _gecmisOrijinalGosteriliyor ? "İşleneni Göster" : "Orijinali Göster";
        }

        private void GecmisNotKaydet(object? sender, EventArgs e)
        {
            int? id = SeciliAnalizId();
            if (!id.HasValue) return;

            var sonuc = _depo.AnalizNotGuncelle(id.Value, AktifKullaniciId, AdminMi, _txtGecmisNot.Text);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _depo.LogKaydet("NOT_GUNCELLE", $"Analiz #{id.Value} notu güncellendi.",
                AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);
            if (_dgvGecmis.CurrentRow?.Cells["Notlar"] != null)
            {
                _dgvGecmis.CurrentRow.Cells["Notlar"].Value = _txtGecmisNot.Text.Trim();
            }
            _lblGecmisDurum.Text = $"Analiz #{id.Value} notu kaydedildi.";
        }

        private void AnalizSil(object? sender, EventArgs e)
        {
            if (!AdminMi) return;
            int? id = SeciliAnalizId();
            if (!id.HasValue)
            {
                MessageBox.Show("Silinecek analizi seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Analiz #{id.Value} ve bağlı hasar kayıtları silinsin mi?", "Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            var (silindi, gorseller) = _depo.AnalizSil(id.Value);
            if (silindi)
            {
                foreach (var g in gorseller) GorselServisi.DosyaGuvenliSil(g);
                _depo.LogKaydet("ANALIZ_SIL", $"Analiz #{id.Value} silindi.",
                    AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);
                OzetYukle();
                GecmisYukle();
                _lblGecmisDurum.Text = $"Analiz #{id.Value} silindi.";
            }
        }

        private void GecmisTemizle(object? sender, EventArgs e)
        {
            if (!AdminMi) return;
            if (MessageBox.Show("Tüm analiz geçmişi, hasarlar ve araç listesi kalıcı olarak silinsin mi?", "Kritik Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            var gorseller = _depo.GecmisTemizle();
            foreach (var g in gorseller) GorselServisi.DosyaGuvenliSil(g);

            _depo.LogKaydet("GECMIS_TEMIZLE", "Tüm analiz geçmişi ve araç listesi temizlendi.",
                AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);

            OzetYukle();
            AraclariYukle();
            AraclarSayfasiYukle();
            GecmisYukle();
            _lblGecmisDurum.Text = "Tüm geçmiş ve araç listesi temizlendi.";
        }

        private void SeciliPngRaporIndir(object? sender, EventArgs e)
        {
            int? id = SeciliAnalizId();
            if (!id.HasValue)
            {
                MessageBox.Show("Rapor için bir analiz seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            PngRaporOlusturVeKaydet(id.Value);
        }

        private void PngRaporOlusturVeKaydet(int analizId)
        {
            var analiz = _depo.AnalizGetir(analizId);
            if (analiz == null)
            {
                MessageBox.Show("Analiz kaydı bulunamadı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var hasarlar = _depo.HasarlariGetirListe(analizId);

            using var sfd = new SaveFileDialog
            {
                FileName = $"OtoHasar_Rapor_{analiz.AnalizId}_{DateTime.Now:yyyyMMdd_HHmm}.png",
                Filter = "PNG Görsel Raporu (*.png)|*.png",
                DefaultExt = "png"
            };

            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                RaporServisi.PngRaporKaydet(sfd.FileName, analiz, hasarlar, analiz.GorselYolu, analiz.IslenmisGorselYolu);

                _depo.LogKaydet("RAPOR_PNG", $"Analiz #{analizId} PNG raporu oluşturuldu.",
                    AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);

                if (MessageBox.Show("PNG raporu kaydedildi.\n\nRapor görselini şimdi açmak ister misiniz?",
                    "Rapor Hazır", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Rapor hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SeciliTxtCsvIndir(object? sender, EventArgs e)
        {
            int? id = SeciliAnalizId();
            if (!id.HasValue)
            {
                MessageBox.Show("Rapor için bir analiz seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var analiz = _depo.AnalizGetir(id.Value);
            if (analiz == null) return;
            var hasarlar = _depo.HasarlariGetirListe(id.Value);

            using var sfd = new SaveFileDialog
            {
                FileName = $"OtoHasar_Analiz_{id.Value}_{DateTime.Now:yyyyMMdd_HHmm}",
                Filter = "Metin Dosyası (*.txt)|*.txt|CSV Dosyası (*.csv)|*.csv",
                DefaultExt = "txt"
            };

            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                bool csv = string.Equals(Path.GetExtension(sfd.FileName), ".csv", StringComparison.OrdinalIgnoreCase);
                string metin = csv
                    ? RaporServisi.CsvRaporOlustur(analiz, hasarlar)
                    : RaporServisi.TxtRaporOlustur(analiz, hasarlar);

                File.WriteAllText(sfd.FileName, metin, new UTF8Encoding(true));
                _depo.LogKaydet("RAPOR_INDIR", $"Analiz #{id.Value} {(csv ? "CSV" : "TXT")} raporu kaydedildi.",
                    AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);
                MessageBox.Show("Rapor kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Araçlarım İşlemleri

        private void AraclarSayfasiYukle()
        {
            var dt = _depo.AraclariGetirTablo(AktifKullaniciId, AdminMi);
            _dgvAraclar.DataSource = dt;

            if (_dgvAraclar.Columns["AracBilgi"] is DataGridViewColumn cBilgi) cBilgi.Visible = false;
            if (_dgvAraclar.Columns["AracID"] is DataGridViewColumn cId)
            {
                cId.HeaderText = "ID";
                cId.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                cId.Width = 56;
            }
            if (_dgvAraclar.Columns["AnalizSayisi"] is DataGridViewColumn cS)
            {
                cS.HeaderText = "Analiz Sayısı";
            }
        }

        private void AracSecimDegisti(object? sender, EventArgs e)
        {
            if (_dgvAraclar.CurrentRow == null) return;
            var idVal = _dgvAraclar.CurrentRow.Cells["AracID"]?.Value;
            if (idVal != null && int.TryParse(idVal.ToString(), out int id))
            {
                _seciliAracDuzenleId = id;
                _txtAracMarka.Text = _dgvAraclar.CurrentRow.Cells["Marka"]?.Value?.ToString() ?? string.Empty;
                _txtAracModel.Text = _dgvAraclar.CurrentRow.Cells["Model"]?.Value?.ToString() ?? string.Empty;
                _txtAracPlaka.Text = _dgvAraclar.CurrentRow.Cells["Plaka"]?.Value?.ToString() ?? string.Empty;
            }
        }

        private void AracSayfaEkle(object? sender, EventArgs e)
        {
            var (sonuc, _) = _depo.AracEkle(AktifKullaniciId, _txtAracMarka.Text, _txtAracModel.Text, _txtAracPlaka.Text);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _depo.LogKaydet("ARAC_EKLE", sonuc.Mesaj, AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);
            AraclarSayfasiYukle();
            AraclariYukle();
            OzetYukle();
            _lblAracDurum.Text = sonuc.Mesaj;
        }

        private void AracSayfaGuncelle(object? sender, EventArgs e)
        {
            if (_seciliAracDuzenleId <= 0)
            {
                MessageBox.Show("Güncellenecek aracı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var sonuc = _depo.AracGuncelle(_seciliAracDuzenleId, AktifKullaniciId, AdminMi,
                _txtAracMarka.Text, _txtAracModel.Text, _txtAracPlaka.Text);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _depo.LogKaydet("ARAC_GUNCELLE", $"Araç #{_seciliAracDuzenleId} güncellendi.",
                AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);
            AraclarSayfasiYukle();
            AraclariYukle();
            GecmisYukle();
            _lblAracDurum.Text = sonuc.Mesaj;
        }

        private void AracSayfaSil(object? sender, EventArgs e)
        {
            if (_seciliAracDuzenleId <= 0)
            {
                MessageBox.Show("Silinecek aracı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Seçili araç (#{_seciliAracDuzenleId}) silinsin mi?", "Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            var sonuc = _depo.AracSil(_seciliAracDuzenleId, AktifKullaniciId, AdminMi);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _depo.LogKaydet("ARAC_SIL", $"Araç #{_seciliAracDuzenleId} silindi.",
                AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);
            _seciliAracDuzenleId = 0;
            _txtAracMarka.Clear();
            _txtAracModel.Clear();
            _txtAracPlaka.Clear();
            AraclarSayfasiYukle();
            AraclariYukle();
            OzetYukle();
            _lblAracDurum.Text = sonuc.Mesaj;
        }

        private void AracIleAnalizeGec(object? sender, EventArgs e)
        {
            if (_seciliAracDuzenleId <= 0)
            {
                MessageBox.Show("Lütfen listeden bir araç seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AraclariYukle(_seciliAracDuzenleId);
            _txtMarka.Clear();
            _txtModel.Clear();
            _txtPlaka.Clear();
            SayfaAc(_pnlAnaSayfa, _btnAnaSayfa);
            _lblYeniDurum.Text = $"Seçili araç analiz için hazır: {_cmbArac.Text}";
        }

        #endregion

        #region Profil İşlemleri

        private void ProfilYukle()
        {
            if (_aktifKullanici == null) return;
            _lblProfilAd.Text = $"Ad Soyad: {_aktifKullanici.AdSoyad}";
            _lblProfilKadi.Text = $"Kullanıcı Adı: {_aktifKullanici.KullaniciAdi}";
            _lblProfilRol.Text = $"Rol: {_aktifKullanici.Rol}";
            _txtProfilAdDuzenle.Text = _aktifKullanici.AdSoyad;

            var kisisel = _depo.OzetIstatistikGetir(AktifKullaniciId, false);
            _lblProfilIstatistik.Text = $"Kişisel Özet: {kisisel.ToplamAnaliz} analiz • {kisisel.ToplamHasar} hasar • {kisisel.ToplamArac} araç";
        }

        private void AdSoyadKaydet(object? sender, EventArgs e)
        {
            if (_aktifKullanici == null) return;
            string yeniAd = _txtProfilAdDuzenle.Text.Trim();
            var sonuc = _depo.AdSoyadGuncelle(AktifKullaniciId, yeniAd);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _aktifKullanici = new KullaniciBilgisi
            {
                KullaniciId = _aktifKullanici.KullaniciId,
                AdSoyad = yeniAd,
                KullaniciAdi = _aktifKullanici.KullaniciAdi,
                Rol = _aktifKullanici.Rol,
                OlusturmaTarihi = _aktifKullanici.OlusturmaTarihi
            };

            _depo.LogKaydet("PROFIL_GUNCELLE", $"{_aktifKullanici.KullaniciAdi} ad soyadını güncelledi.",
                AktifKullaniciId, _aktifKullanici.KullaniciAdi, _aktifKullanici.Rol);
            YetkileriUyarla();
            ProfilYukle();
            MessageBox.Show(sonuc.Mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void SifreDegistir(object? sender, EventArgs e)
        {
            if (!string.Equals(_txtYeniSifre.Text, _txtYeniSifre2.Text, StringComparison.Ordinal))
            {
                MessageBox.Show("Yeni şifreler aynı değil.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var sonuc = _depo.SifreDegistir(AktifKullaniciId, _txtEskiSifre.Text, _txtYeniSifre.Text);
            if (!sonuc.Basarili)
            {
                MessageBox.Show(sonuc.Mesaj, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _depo.LogKaydet("SIFRE_GUNCELLE", $"{_aktifKullanici?.KullaniciAdi} şifresini değiştirdi.",
                AktifKullaniciId, _aktifKullanici?.KullaniciAdi, _aktifKullanici?.Rol);
            _txtEskiSifre.Clear();
            _txtYeniSifre.Clear();
            _txtYeniSifre2.Clear();
            MessageBox.Show(sonuc.Mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        #endregion
    }
}
