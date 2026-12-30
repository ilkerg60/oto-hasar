using System;
using System.Security.Cryptography;
using System.Text;

namespace OtoHasar.Services
{
    public static class SifreYardimcisi
    {
        private const string OnEk = "PBKDF2";
        private const int Iterasyon = 100_000;
        private const int SaltBoyutu = 16;
        private const int HashBoyutu = 32;

        public static bool HashliMi(string? deger)
        {
            return !string.IsNullOrEmpty(deger) && deger.StartsWith(OnEk + "$", StringComparison.Ordinal);
        }

        public static string Hashle(string duzSifre)
        {
            ArgumentNullException.ThrowIfNull(duzSifre);

            byte[] salt = RandomNumberGenerator.GetBytes(SaltBoyutu);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(duzSifre),
                salt,
                Iterasyon,
                HashAlgorithmName.SHA256,
                HashBoyutu);

            return $"{OnEk}${Iterasyon}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool Dogrula(string girilen, string kayitli, out bool yukseltmeGerekli)
        {
            yukseltmeGerekli = false;

            if (string.IsNullOrEmpty(kayitli))
            {
                return false;
            }

            if (!HashliMi(kayitli))
            {
                bool eslesti = string.Equals(girilen, kayitli, StringComparison.Ordinal);
                yukseltmeGerekli = eslesti;
                return eslesti;
            }

            string[] parcalar = kayitli.Split('$');
            if (parcalar.Length != 4)
            {
                return false;
            }

            if (!int.TryParse(parcalar[1], out int iterasyon) || iterasyon < 10_000)
            {
                return false;
            }

            try
            {
                byte[] salt = Convert.FromBase64String(parcalar[2]);
                byte[] beklenenHash = Convert.FromBase64String(parcalar[3]);
                byte[] hesaplananHash = Rfc2898DeriveBytes.Pbkdf2(
                    Encoding.UTF8.GetBytes(girilen),
                    salt,
                    iterasyon,
                    HashAlgorithmName.SHA256,
                    beklenenHash.Length);

                return CryptographicOperations.FixedTimeEquals(hesaplananHash, beklenenHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
