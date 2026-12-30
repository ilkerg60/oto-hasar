using System;
using System.Drawing;
using System.Windows.Forms;

namespace OtoHasar.UI
{
    public sealed class GorselOnizlemeForm : Form
    {
        private readonly Panel _pnlKaydir;
        private readonly PictureBox _pb;
        private readonly Button _btnMod;
        private readonly Image? _orijinal;
        private readonly Image? _islenmis;
        private bool _orijinalGosteriliyor;
        private int _yakinlasmaMod = 0; // 0: Sigdir, 1: %100, 2: %150

        public GorselOnizlemeForm(string baslik, Image? orijinal, Image? islenmis, bool orijinalleBasla = false)
        {
            _orijinal = orijinal != null ? (Image)orijinal.Clone() : null;
            _islenmis = islenmis != null ? (Image)islenmis.Clone() : null;
            _orijinalGosteriliyor = orijinalleBasla || _islenmis == null;

            this.Text = string.IsNullOrWhiteSpace(baslik) ? "Görsel Önizleme" : baslik;
            this.Size = new Size(1060, 740);
            this.MinimumSize = new Size(640, 480);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Tema.MenuArka;
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    this.Close();
                }
            };

            var ust = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Tema.MenuAktif,
                Padding = new Padding(10, 7, 10, 7),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            _btnMod = new Button { Text = "Orijinali Göster", Size = new Size(140, 30) };
            Tema.ButonStilUygula(_btnMod, ButonTuru.Secondary);
            _btnMod.Enabled = _orijinal != null && _islenmis != null;
            _btnMod.Click += (s, e) =>
            {
                _orijinalGosteriliyor = !_orijinalGosteriliyor;
                GorselGuncelle();
            };

            var btnSigdir = new Button { Text = "Ekrana Sığdır", Size = new Size(120, 30), Margin = new Padding(8, 0, 0, 0) };
            Tema.ButonStilUygula(btnSigdir, ButonTuru.Secondary);
            btnSigdir.Click += (s, e) => { _yakinlasmaMod = 0; OlcekUygula(); };

            var btn100 = new Button { Text = "%100", Size = new Size(76, 30), Margin = new Padding(6, 0, 0, 0) };
            Tema.ButonStilUygula(btn100, ButonTuru.Secondary);
            btn100.Click += (s, e) => { _yakinlasmaMod = 1; OlcekUygula(); };

            var btn150 = new Button { Text = "%150", Size = new Size(76, 30), Margin = new Padding(6, 0, 0, 0) };
            Tema.ButonStilUygula(btn150, ButonTuru.Secondary);
            btn150.Click += (s, e) => { _yakinlasmaMod = 2; OlcekUygula(); };

            var btnKapat = new Button { Text = "Kapat (Esc)", Size = new Size(105, 30), Margin = new Padding(16, 0, 0, 0) };
            Tema.ButonStilUygula(btnKapat, ButonTuru.Danger);
            btnKapat.Click += (s, e) => this.Close();

            ust.Controls.AddRange(new Control[] { _btnMod, btnSigdir, btn100, btn150, btnKapat });

            _pnlKaydir = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Tema.MenuArka
            };

            _pb = new PictureBox
            {
                BackColor = Tema.MenuArka,
                SizeMode = PictureBoxSizeMode.Zoom,
                Dock = DockStyle.Fill
            };

            _pnlKaydir.Controls.Add(_pb);
            this.Controls.Add(_pnlKaydir);
            this.Controls.Add(ust);

            this.FormClosed += (s, e) =>
            {
                _pb.Image = null;
                _orijinal?.Dispose();
                _islenmis?.Dispose();
            };

            GorselGuncelle();
        }

        private void GorselGuncelle()
        {
            var aktif = _orijinalGosteriliyor ? _orijinal : _islenmis;
            _pb.Image = aktif;
            _btnMod.Text = _orijinalGosteriliyor ? "İşleneni Göster" : "Orijinali Göster";
            OlcekUygula();
        }

        private void OlcekUygula()
        {
            var aktif = _pb.Image;
            if (aktif == null) return;

            if (_yakinlasmaMod == 0)
            {
                _pb.Dock = DockStyle.Fill;
                _pb.SizeMode = PictureBoxSizeMode.Zoom;
            }
            else
            {
                double carpan = _yakinlasmaMod == 1 ? 1.0 : 1.5;
                _pb.Dock = DockStyle.None;
                _pb.SizeMode = PictureBoxSizeMode.Zoom;
                _pb.Size = new Size(
                    Math.Max(1, (int)Math.Round(aktif.Width * carpan)),
                    Math.Max(1, (int)Math.Round(aktif.Height * carpan)));
                _pb.Location = new Point(0, 0);
            }
        }
    }
}
