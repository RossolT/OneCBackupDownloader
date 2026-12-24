using System;
using System.Security.Cryptography;
using System.Text;

namespace OneCBackupDownloader
{
    /// <summary>
    /// Шифрование API-токена средствами Windows DPAPI (область CurrentUser).
    /// Зашифрованные данные может расшифровать только тот же пользователь Windows
    /// на том же компьютере; в файле хранится строка "dpapi:" + Base64.
    /// Старый формат (открытый текст) поддерживается для чтения и автоматически
    /// пересохраняется в зашифрованном виде при загрузке.
    /// </summary>
    public static class TokenProtector
    {
        public const string Prefix = "dpapi:";

        // Дополнительная энтропия приложения: защищает от подмены blob-а данными другого приложения того же пользователя.
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("OneCBackupDownloader.token.v1");

        public static bool IsProtected(string stored)
        {
            return stored != null && stored.TrimStart().StartsWith(Prefix, StringComparison.Ordinal);
        }

        /// <summary>Шифрует токен и возвращает строку для записи в token.txt.</summary>
        public static string Protect(string token)
        {
            if (string.IsNullOrEmpty(token)) return "";
            byte[] plain = Encoding.UTF8.GetBytes(token);
            byte[] blob = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            return Prefix + Convert.ToBase64String(blob);
        }

        /// <summary>
        /// Читает содержимое token.txt: расшифровывает DPAPI-формат или принимает старый открытый текст.
        /// Возвращает false, если файл повреждён или был создан другим пользователем Windows / на другом компьютере.
        /// </summary>
        public static bool TryUnprotect(string stored, out string token)
        {
            token = null;
            if (string.IsNullOrWhiteSpace(stored)) return false;

            string s = stored.Trim();
            if (!IsProtected(s))
            {
                token = s; // старый формат — открытый текст
                return true;
            }

            try
            {
                string b64 = s.Substring(Prefix.Length).Trim();
                byte[] blob = Convert.FromBase64String(b64);
                byte[] plain = ProtectedData.Unprotect(blob, Entropy, DataProtectionScope.CurrentUser);
                token = Encoding.UTF8.GetString(plain);
                return !string.IsNullOrWhiteSpace(token);
            }
            catch
            {
                return false;
            }
        }
    }
}
