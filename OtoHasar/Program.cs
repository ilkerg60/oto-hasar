using System;
using System.IO;
using System.Windows.Forms;

namespace OtoHasar
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => HatayiRaporla(e.Exception, "Arayüz Hatası");
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    HatayiRaporla(ex, "Kritik Uygulama Hatası");
                }
            };

            ApplicationConfiguration.Initialize();

            try
            {
                Veritabani.Baslat();
            }
            catch (Exception ex)
            {
                HatayiRaporla(ex, "Veritabanı Başlatma Hatası");
                return;
            }

            Application.Run(new Form1());
        }

        private static void HatayiRaporla(Exception ex, string baslik)
        {
            try
            {
                string logYolu = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hata_log.txt");
                string satir = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {baslik}: {ex}{Environment.NewLine}{new string('-', 60)}{Environment.NewLine}";
                File.AppendAllText(logYolu, satir);
            }
            catch
            {
            }

            try
            {
                MessageBox.Show(
                    $"Beklenmeyen bir hata oluştu:\n\n{ex.Message}\n\nAyrıntılar 'hata_log.txt' dosyasına kaydedildi.",
                    $"OtoHasar - {baslik}",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
            }
        }
    }
}
