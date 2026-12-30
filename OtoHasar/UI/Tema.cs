using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace OtoHasar.UI
{
    public enum ButonTuru
    {
        Primary,
        Secondary,
        Danger,
        Success
    }

    public static class Tema
    {
        public static readonly Color MenuArka = Color.FromArgb(15, 23, 42);        // #0F172A
        public static readonly Color MenuAktif = Color.FromArgb(30, 41, 59);       // #1E293B
        public static readonly Color MenuHover = Color.FromArgb(51, 65, 85);       // #334155
        public static readonly Color UstCubuk = Color.FromArgb(15, 23, 42);        // #0F172A
        public static readonly Color TuvalArka = Color.FromArgb(241, 245, 249);    // #F1F5F9
        public static readonly Color KartArka = Color.White;
        public static readonly Color Kenarlik = Color.FromArgb(226, 232, 240);     // #E2E8F0
        public static readonly Color YaziAna = Color.FromArgb(15, 23, 42);         // #0F172A
        public static readonly Color YaziIkincil = Color.FromArgb(71, 85, 105);    // #475569
        public static readonly Color YaziSoluk = Color.FromArgb(100, 116, 139);    // #64748B
        public static readonly Color VurguMavi = Color.FromArgb(37, 99, 235);      // #2563EB
        public static readonly Color VurguMaviHover = Color.FromArgb(29, 78, 216); // #1D4ED8
        public static readonly Color Tehlike = Color.FromArgb(220, 38, 38);        // #DC2626
        public static readonly Color TehlikeHover = Color.FromArgb(185, 28, 28);   // #B91C1C
        public static readonly Color Basari = Color.FromArgb(22, 163, 74);         // #16A34A
        public static readonly Color BasariHover = Color.FromArgb(21, 128, 61);    // #15803D
        public static readonly Color Uyari = Color.FromArgb(217, 119, 6);          // #D97706
        public static readonly Color SecimArka = Color.FromArgb(219, 234, 254);    // #DBEAFE
        public static readonly Color ZebraArka = Color.FromArgb(248, 250, 252);    // #F8FAFC

        public static readonly Font FontNormal = new("Segoe UI", 9.5f);
        public static readonly Font FontKucuk = new("Segoe UI", 8.5f);
        public static readonly Font FontKalin = new("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font FontBaslik = new("Segoe UI", 15f, FontStyle.Bold);
        public static readonly Font FontAltBaslik = new("Segoe UI", 10.5f, FontStyle.Bold);
        public static readonly Font FontKpiSayi = new("Segoe UI", 19f, FontStyle.Bold);

        public static void ButonStilUygula(Button btn, ButonTuru tur)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;

            switch (tur)
            {
                case ButonTuru.Primary:
                    btn.BackColor = VurguMavi;
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.BorderSize = 0;
                    btn.FlatAppearance.MouseOverBackColor = VurguMaviHover;
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 64, 175);
                    btn.Font = FontKalin;
                    break;
                case ButonTuru.Danger:
                    btn.BackColor = Tehlike;
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.BorderSize = 0;
                    btn.FlatAppearance.MouseOverBackColor = TehlikeHover;
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(153, 27, 27);
                    btn.Font = FontNormal;
                    break;
                case ButonTuru.Success:
                    btn.BackColor = Basari;
                    btn.ForeColor = Color.White;
                    btn.FlatAppearance.BorderSize = 0;
                    btn.FlatAppearance.MouseOverBackColor = BasariHover;
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(22, 101, 52);
                    btn.Font = FontKalin;
                    break;
                default:
                    btn.BackColor = Color.White;
                    btn.ForeColor = YaziAna;
                    btn.FlatAppearance.BorderSize = 1;
                    btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(226, 232, 240);
                    btn.Font = FontNormal;
                    break;
            }
        }

        public static void GridStilUygula(DataGridView grid)
        {
            DoubleBufferAc(grid);

            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Kenarlik;
            grid.EnableHeadersVisualStyles = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.RowTemplate.Height = 32;
            grid.Font = FontNormal;

            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeight = 36;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ZebraArka,
                ForeColor = YaziIkincil,
                Font = FontKalin,
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0),
                SelectionBackColor = ZebraArka,
                SelectionForeColor = YaziIkincil
            };

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = YaziAna,
                Font = FontNormal,
                SelectionBackColor = SecimArka,
                SelectionForeColor = YaziAna,
                Padding = new Padding(8, 0, 8, 0)
            };

            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = ZebraArka,
                ForeColor = YaziAna,
                SelectionBackColor = SecimArka,
                SelectionForeColor = YaziAna,
                Padding = new Padding(8, 0, 8, 0)
            };

            grid.DataError += (s, e) =>
            {
                e.ThrowException = false;
            };
        }

        public static (Panel Kart, Label SayiLabel) KpiKartOlustur(string baslik, string altMetin, Color vurguRengi)
        {
            var kart = new Panel
            {
                BackColor = KartArka,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 12, 0),
                Padding = new Padding(0)
            };

            kart.Paint += (s, e) =>
            {
                using var pen = new Pen(Kenarlik, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, kart.Width - 1, kart.Height - 1);
            };

            var serit = new Panel
            {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = vurguRengi
            };

            var lblSayi = new Label
            {
                Text = "0",
                Font = FontKpiSayi,
                ForeColor = YaziAna,
                Location = new Point(16, 14),
                AutoSize = true
            };

            var lblBaslik = new Label
            {
                Text = baslik,
                Font = FontKalin,
                ForeColor = YaziIkincil,
                Location = new Point(17, 50),
                AutoSize = true
            };

            var lblAlt = new Label
            {
                Text = altMetin,
                Font = FontKucuk,
                ForeColor = YaziSoluk,
                Location = new Point(17, 70),
                AutoSize = true
            };

            kart.Controls.AddRange(new Control[] { lblSayi, lblBaslik, lblAlt, serit });
            return (kart, lblSayi);
        }

        public static Panel KartPanelOlustur()
        {
            var pnl = new Panel
            {
                BackColor = KartArka
            };
            pnl.Paint += (s, e) =>
            {
                using var pen = new Pen(Kenarlik, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, pnl.Width - 1, pnl.Height - 1);
            };
            return pnl;
        }

        public static void DoubleBufferAc(Control control)
        {
            try
            {
                typeof(Control)
                    .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(control, true, null);
            }
            catch
            {
            }
        }
    }
}
