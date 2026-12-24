using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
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

    /// <summary>HTTP-ошибка API или хранилища; код ответа используется для решения о повторе запроса.</summary>
    public class OneCApiHttpException : Exception
    {
        public int StatusCode { get; }

        public OneCApiHttpException(int statusCode, string message) : base(message)
        {
            StatusCode = statusCode;
        }
    }

    public class BackupInfo
    {
        public string Id { get; set; }
        public DateTime Date { get; set; }
        /// <summary>Размер резервной копии в байтах. API отдаёт размер в мегабайтах (например, 1174.66), здесь он пересчитан в байты.</summary>
        public long Size { get; set; }
        public string BackupType { get; set; }
        public string Link { get; set; }
        public string HashSum { get; set; }
        public string Status { get; set; }
    }

    /// <summary>Сведения о прогрессе скачивания файла.</summary>
    public class DownloadProgress
    {
        public long Bytes { get; set; }
        /// <summary>Полный размер файла или -1, если сервер его не сообщил.</summary>
        public long Total { get; set; }
        /// <summary>Процент 0..100 или -1, если размер неизвестен.</summary>
        public int Percent { get; set; }
        /// <summary>Оставшееся время (оценка) или null, пока скорость ещё не посчитана.</summary>
        public TimeSpan? Remaining { get; set; }
        /// <summary>Средняя скорость текущей попытки загрузки, байт/с.</summary>
        public double BytesPerSecond { get; set; }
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
        private const int ApiMaxAttempts = 3;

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

            for (int attempt = 1; ; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using (var resp = await _http.GetAsync(url, ct).ConfigureAwait(false))
                    {
                        var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

                        if (!resp.IsSuccessStatusCode)
                        {
                            int code = (int)resp.StatusCode;
                            var ex = new OneCApiHttpException(
                                code, $"HTTP {code} {resp.ReasonPhrase}: {Truncate(body, 500)}");

                            if (attempt < ApiMaxAttempts && IsTransientStatusCode(code))
                            {
                                await DelayApiRetryAsync(attempt, ct).ConfigureAwait(false);
                                continue;
                            }
                            throw ex;
                        }

                        if (string.IsNullOrWhiteSpace(body))
                            return new JArray();

                        return JToken.Parse(body);
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (OperationCanceledException)
                {
                    // Таймаут HttpClient — это не отмена пользователем, поэтому пробуем ещё раз.
                    if (attempt < ApiMaxAttempts)
                    {
                        await DelayApiRetryAsync(attempt, ct).ConfigureAwait(false);
                        continue;
                    }
                    throw new TimeoutException("Превышено время ожидания ответа API.");
                }
                catch (Exception ex) when (attempt < ApiMaxAttempts && IsTransientNetworkError(ex))
                {
                    await DelayApiRetryAsync(attempt, ct).ConfigureAwait(false);
                }
            }
        }

        private static bool IsTransientStatusCode(int code)
            => code == 408 || code == 425 || code == 429 || code >= 500;

        private static bool IsTransientNetworkError(Exception ex)
            => ex is HttpRequestException
            || ex is IOException
            || ex is System.Net.WebException
            || ex is System.Net.Sockets.SocketException;

        private static Task DelayApiRetryAsync(int failedAttempt, CancellationToken ct)
        {
            int delayMs = failedAttempt <= 1 ? 2000 : 5000;
            return Task.Delay(delayMs, ct);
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
                        Size = ParseSizeBytes(item["size"]),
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

        /// <summary>
        /// Скачивает файл в path. Если path (.part) уже частично заполнен, продолжает загрузку
        /// через HTTP Range; если сервер не поддерживает Range — начинает заново.
        /// По завершении проверяет, что получено ровно столько байт, сколько сообщил сервер
        /// (Content-Length / Content-Range). В DownloadProgress передаёт оценку оставшегося времени.
        /// </summary>
        public async Task DownloadToFileAsync(
            string url,
            string path,
            IProgress<DownloadProgress> progress,
            CancellationToken ct)
        {
            long existing = 0;
            try { if (File.Exists(path)) existing = new FileInfo(path).Length; } catch { existing = 0; }
            bool restarted = false;

            while (true)
            {
                ct.ThrowIfCancellationRequested();

                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    if (existing > 0)
                        req.Headers.Range = new RangeHeaderValue(existing, null);

                    using (var resp = await _downloadHttp.SendAsync(
                               req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                    {
                        if (existing > 0 && resp.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable && !restarted)
                        {
                            // .part уже полный (например, оборвался после загрузки, но до переименования)
                            // либо больше файла на сервере — уточняем реальный размер.
                            long remote = await TryGetRemoteSizeAsync(url, ct).ConfigureAwait(false);
                            if (remote > 0 && existing == remote)
                            {
                                ReportProgress(progress, existing, remote, 0, TimeSpan.Zero);
                                return;
                            }
                            TryDeleteFile(path);
                            existing = 0;
                            restarted = true;
                            continue;
                        }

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

                            throw new OneCApiHttpException(
                                (int)resp.StatusCode,
                                $"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}.{hint} " +
                                $"Ответ сервера: {Truncate(body, 500)}");
                        }

                        long total = -1;
                        long offset = existing;
                        var range = resp.Content.Headers.ContentRange;

                        if (resp.StatusCode == HttpStatusCode.PartialContent && range != null)
                        {
                            // Сервер продолжил загрузку с запрошенной позиции.
                            long from = range.From ?? offset;
                            if (existing > 0 && from != existing)
                            {
                                if (!restarted)
                                {
                                    TryDeleteFile(path);
                                    existing = 0;
                                    restarted = true;
                                    continue;
                                }
                                throw new IOException(
                                    $"Сервер вернул диапазон с позиции {from}, ожидалась позиция {existing}.");
                            }
                            offset = from;
                            if (range.Length.HasValue)
                                total = range.Length.Value;
                            else if (resp.Content.Headers.ContentLength.HasValue)
                                total = offset + resp.Content.Headers.ContentLength.Value;
                        }
                        else
                        {
                            // Полный ответ 200 OK: если .part был, сервер проигнорировал Range — начинаем заново.
                            offset = 0;
                            total = resp.Content.Headers.ContentLength ?? -1L;
                        }

                        // Если сервер не сообщил полный размер, узнаём его запросом диапазона 0-0.
                        if (total <= 0)
                            total = await TryGetRemoteSizeAsync(url, ct).ConfigureAwait(false);

                        if (total > 0 && offset > total)
                        {
                            if (!restarted)
                            {
                                TryDeleteFile(path);
                                existing = 0;
                                restarted = true;
                                continue;
                            }
                            throw new IOException(
                                $"Локальный .part больше файла на сервере ({offset} > {total} байт).");
                        }

                        if (total > 0 && offset == total)
                        {
                            // .part уже содержит файл целиком.
                            ReportProgress(progress, offset, total, 0, TimeSpan.Zero);
                            return;
                        }

                        existing = offset;

                        var sw = Stopwatch.StartNew();
                        long done = offset;
                        int lastPct = -2;
                        int lastTick = Environment.TickCount;
                        if (total > 0)
                        {
                            int p0 = (int)Math.Min(100L, done * 100 / total);
                            ReportProgress(progress, done, total, 0, null);
                            lastPct = p0;
                        }

                        using (var src = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (var dst = new FileStream(
                                   path, offset > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write,
                                   FileShare.None, bufferSize: 81920, useAsync: true))
                        {
                            var buffer = new byte[81920];
                            int read;

                            while ((read = await src.ReadAsync(buffer, 0, buffer.Length, ct)
                                                 .ConfigureAwait(false)) > 0)
                            {
                                await dst.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
                                done += read;

                                int pct = total > 0 ? (int)Math.Min(100L, done * 100 / total) : -1;
                                int now = Environment.TickCount;
                                bool finished = total > 0 && done >= total;
                                if (finished || pct != lastPct || unchecked(now - lastTick) >= 200)
                                {
                                    ReportProgressForAttempt(progress, done, total, offset, sw, ct);
                                    lastPct = pct;
                                    lastTick = now;
                                }
                            }
                        }

                        if (done <= 0)
                            throw new IOException("Сервер вернул пустой файл.");

                        if (total > 0 && done != total)
                            throw new IOException($"Загрузка неполная: получено {done} из {total} байт.");

                        ReportProgressForAttempt(progress, done, total, offset, sw, ct);
                        return;
                    }
                }
            }
        }

        private async Task<long> TryGetRemoteSizeAsync(string url, CancellationToken ct)
        {
            try
            {
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    req.Headers.Range = new RangeHeaderValue(0, 0);
                    using (var resp = await _downloadHttp.SendAsync(
                               req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                    {
                        var range = resp.Content.Headers.ContentRange;
                        if (resp.StatusCode == HttpStatusCode.PartialContent && range != null && range.Length.HasValue)
                            return range.Length.Value;

                        if (resp.IsSuccessStatusCode && resp.Content.Headers.ContentLength.HasValue)
                            return resp.Content.Headers.ContentLength.Value;
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch { }
            return -1;
        }

        private static void ReportProgress(
            IProgress<DownloadProgress> progress, long bytes, long total,
            double bytesPerSecond, TimeSpan? remaining)
        {
            if (progress == null) return;
            progress.Report(new DownloadProgress
            {
                Bytes = bytes,
                Total = total,
                Percent = total > 0 ? (int)Math.Min(100L, bytes * 100 / total) : -1,
                BytesPerSecond = bytesPerSecond,
                Remaining = remaining
            });
        }

        private static void ReportProgressForAttempt(
            IProgress<DownloadProgress> progress, long done, long total, long attemptOffset,
            Stopwatch sw, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            double seconds = sw.Elapsed.TotalSeconds;
            long attemptBytes = done - attemptOffset;
            double speed = (seconds > 0.05 && attemptBytes > 0) ? attemptBytes / seconds : 0;

            TimeSpan? remaining = null;
            if (total > 0)
            {
                if (done >= total)
                {
                    remaining = TimeSpan.Zero;
                }
                else if (speed > 0)
                {
                    double etaSeconds = (total - done) / speed;
                    if (!double.IsNaN(etaSeconds) && !double.IsInfinity(etaSeconds) && etaSeconds >= 0)
                        remaining = TimeSpan.FromSeconds(Math.Min(etaSeconds, TimeSpan.MaxValue.TotalSeconds));
                }
            }

            ReportProgress(progress, done, total, speed, remaining);
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        // ============================= Утилиты =============================

        /// <summary>
        /// Поле "size" в ответе API задано в мегабайтах (может быть дробным: 1174.66).
        /// Переводим в байты, чтобы форматирование и сравнение размеров работали в одних единицах.
        /// </summary>
        private static long ParseSizeBytes(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
                return 0L;

            double mb;
            if (token.Type == JTokenType.Float || token.Type == JTokenType.Integer)
                mb = token.Value<double>();
            else if (!double.TryParse(token.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out mb))
                return 0L;

            if (double.IsNaN(mb) || double.IsInfinity(mb) || mb <= 0)
                return 0L;

            return (long)Math.Round(mb * 1024.0 * 1024.0, MidpointRounding.AwayFromZero);
        }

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