using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace OneCBackupDownloader
{
    // ============================= Модели =============================

    public class AppInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string CustomerId { get; set; }
        public string CustomerName { get; set; }   // <-- новое
        public string CustomerInn { get; set; }    // <-- новое
        public string ConfigurationName { get; set; }
        public string Status { get; set; }

        public override string ToString()
        {
            var cfg = string.IsNullOrEmpty(ConfigurationName) ? "" : $" [{ConfigurationName}]";
            var org = string.IsNullOrEmpty(CustomerName)
                ? ""
                : $" — {CustomerName}" + (string.IsNullOrEmpty(CustomerInn) ? "" : $" (ИНН {CustomerInn})");
            return $"{Name}{cfg}{org}  ({Id})";
        }
    }

    public class CustomerInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Inn { get; set; }
        public string Kpp { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
    }

    public class BackupInfo
    {
        public string Id { get; set; }
        public DateTime Date { get; set; }
        public long Size { get; set; }
        public string BackupType { get; set; }
        public string Link { get; set; }
        public string HashSum { get; set; }
        public string Status { get; set; }
    }

    // ============================= Клиент API =============================

    /// <summary>
    /// Тонкий клиент для API «Хостинг 1С» (service-api.1capp.com/partner-api/v2).
    ///
    /// ВАЖНО: для скачивания по presigned-ссылкам используется ОТДЕЛЬНЫЙ HttpClient
    /// БЕЗ заголовка Authorization. Иначе S3-совместимое хранилище вернёт 400.
    /// </summary>
    public class OneCApiClient : IDisposable
    {
        private const string BaseUrl = "https://service-api.1capp.com/partner-api/v2";

        private readonly HttpClient _http;         // для API, с Bearer
        private readonly HttpClient _downloadHttp; // для файлов, без Authorization

        public string Token { get; }

        public OneCApiClient(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                throw new ArgumentException("Токен не задан.", nameof(token));

            Token = token.Trim();

            _http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", Token);
            _http.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            _downloadHttp = new HttpClient { Timeout = TimeSpan.FromMinutes(120) };
            _downloadHttp.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("*/*"));
        }

        // ============================= API-запросы =============================

        private async Task<JToken> GetJsonAsync(string path, CancellationToken ct)
        {
            var url = BaseUrl + path;
            using (var resp = await _http.GetAsync(url, ct).ConfigureAwait(false))
            {
                var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (!resp.IsSuccessStatusCode)
                    throw new Exception(
                        $"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}: {Truncate(body, 500)}");

                if (string.IsNullOrWhiteSpace(body))
                    return new JArray();

                return JToken.Parse(body);
            }
        }

        public async Task<List<AppInfo>> GetApplicationsAsync(CancellationToken ct)
        {
            var json = await GetJsonAsync("/applications", ct).ConfigureAwait(false);
            var list = new List<AppInfo>();

            if (json is JArray arr)
            {
                foreach (var item in arr)
                {
                    list.Add(new AppInfo
                    {
                        Id = (string)item["id"],
                        Name = (string)item["name"],
                        CustomerId = (string)item["customerId"],
                        ConfigurationName = (string)item["configurationName"],
                        Status = (string)item["status"],
                    });
                }
            }
            return list;
        }

        public async Task<List<CustomerInfo>> GetCustomersAsync(CancellationToken ct)
        {
            var json = await GetJsonAsync("/customers", ct).ConfigureAwait(false);
            var list = new List<CustomerInfo>();

            if (json is JArray arr)
            {
                foreach (var item in arr)
                {
                    list.Add(new CustomerInfo
                    {
                        Id = (string)item["id"],
                        Name = (string)item["name"],
                        Inn = (string)item["inn"],
                        Kpp = (string)item["kpp"],
                        Email = (string)item["email"],
                        Phone = (string)item["phone"],
                    });
                }
            }
            return list;
        }

        public async Task<List<BackupInfo>> GetBackupsAsync(string appId, CancellationToken ct)
        {
            var json = await GetJsonAsync(
                $"/applications/{appId}/backups", ct).ConfigureAwait(false);

            var list = new List<BackupInfo>();

            if (json is JArray arr)
            {
                foreach (var item in arr)
                {
                    list.Add(new BackupInfo
                    {
                        Id = (string)item["id"],
                        Date = ParseDate((string)item["date"]),
                        Size = (long?)item["size"] ?? 0L,
                        BackupType = (string)item["backupType"],
                        Link = (string)item["link"],
                        HashSum = (string)item["hashSum"],
                        Status = (string)item["status"],
                    });
                }
            }
            return list;
        }

        // ============================= Скачивание =============================

        public async Task DownloadToFileAsync(
            string url,
            string path,
            IProgress<int> progress,
            CancellationToken ct)
        {
            using (var resp = await _downloadHttp.GetAsync(
                       url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
            {
                if (!resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

                    var hint = "";
                    var lower = body.ToLowerInvariant();
                    if (lower.Contains("expired"))
                        hint = " Ссылка истекла — получите список бэкапов заново.";
                    else if (lower.Contains("signature") || lower.Contains("authorization"))
                        hint = " Проблема с подписью URL.";
                    else if (lower.Contains("nosuchkey") || lower.Contains("not found"))
                        hint = " Объект не найден в хранилище.";

                    throw new Exception(
                        $"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}.{hint} " +
                        $"Ответ сервера: {Truncate(body, 500)}");
                }

                long total = resp.Content.Headers.ContentLength ?? -1L;

                using (var src = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var dst = new FileStream(
                           path, FileMode.Create, FileAccess.Write,
                           FileShare.None, bufferSize: 81920, useAsync: true))
                {
                    var buffer = new byte[81920];
                    long done = 0;
                    int lastPct = -2;
                    int read;

                    while ((read = await src.ReadAsync(buffer, 0, buffer.Length, ct)
                                         .ConfigureAwait(false)) > 0)
                    {
                        await dst.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
                        done += read;

                        int pct = total > 0 ? (int)(done * 100 / total) : -1;
                        if (pct != lastPct)
                        {
                            progress?.Report(pct);
                            lastPct = pct;
                        }
                    }
                }
            }
        }

        // ============================= Утилиты =============================

        private static DateTime ParseDate(string s)
        {
            if (string.IsNullOrEmpty(s)) return DateTime.MinValue;

            if (DateTime.TryParse(
                    s, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                    out var dt))
                return dt;

            return DateTime.MinValue;
        }

        private static string Truncate(string s, int n)
            => string.IsNullOrEmpty(s) ? "" : (s.Length <= n ? s : s.Substring(0, n) + "…");

        public void Dispose()
        {
            try { _http?.Dispose(); } catch { }
            try { _downloadHttp?.Dispose(); } catch { }
        }
    }
}