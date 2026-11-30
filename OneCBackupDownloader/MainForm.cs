using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    public partial class MainForm : Form
    {
        // ===== Цвета =====
        private static readonly Color AccentColor = Color.FromArgb(0, 120, 212);
        private static readonly Color AccentHover = Color.FromArgb(16, 108, 190);
        private static readonly Color BorderColorSoft = Color.FromArgb(212, 212, 212);
        private static readonly Color ButtonHoverSoft = Color.FromArgb(243, 243, 243);
        private static readonly Color SubtleBackColor = Color.FromArgb(250, 250, 250);

        // ===== Состояние =====
        private OneCApiClient _client;
        private CancellationTokenSource _cts;
        private readonly List<AppInfo> _apps = new List<AppInfo>();
        private readonly Dictionary<string, List<BackupInfo>> _backupsCache =
            new Dictionary<string, List<BackupInfo>>();
        private readonly Dictionary<string, CustomerInfo> _customers =
            new Dictionary<string, CustomerInfo>();
        private readonly HashSet<string> _selectedBackups = new HashSet<string>();

        private bool _suppressSelectionSave;
        private bool _suppressBackupCheck;
        private bool _tokenSaved;

        private string _backupsDir;

        private static readonly string AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OneCBackupDownloader");
        private static readonly string TokenFile = Path.Combine(AppDataDir, "token.txt");
        private static readonly string SelectionFile = Path.Combine(AppDataDir, "selected_apps.txt");
        private static readonly string SelectedBackupsFile = Path.Combine(AppDataDir, "selected_backups.txt");
        private static readonly string SettingsFile = Path.Combine(AppDataDir, "settings.txt");
        private static readonly string DefaultBackupsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "1C Backups");

        // ============================= Конструктор =============================

        public MainForm()
        {
            InitializeComponent();
            ApplyModernStyling();
            WireEvents();
            LoadSettings();
            LoadSelectedBackups();
            UpdateFolderLabel();
            UpdateSelectedBackupsButton();
        }

        private void WireEvents()
        {
            _loadAppsBtn.Click += async (s, e) => await LoadApplicationsAsync();
            _showTokenBtn.Click += (s, e) => ToggleTokenVisibility();
            _downloadLatestBtn.Click += async (s, e) => await DownloadLatestForCheckedAsync();
            _downloadSelectedBtn.Click += async (s, e) => await DownloadSelectedBackupsAsync();
            _reloadBackupsBtn.Click += async (s, e) => await ReloadBackupsForSelectedAsync();
            _clearSelectionBtn.Click += (s, e) => ClearAllBackupSelection();
            _cancelBtn.Click += (s, e) => _cts?.Cancel();
            _openFolderBtn.Click += (s, e) => OpenBackupsFolder();
            _changeFolderBtn.Click += (s, e) => ChooseBackupsFolder();
            _clearLogBtn.Click += (s, e) => _logBox.Clear();
            _folderLabel.Click += (s, e) => OpenBackupsFolder();

            _appsList.ItemCheck += AppsListItemCheck;
            _appsList.SelectedIndexChanged += async (s, e) => await ShowBackupsForSelectedAsync();
            _backupsList.ItemCheck += BackupsListOnItemCheck;

            _typeFilter.Items.Clear();
            _typeFilter.Items.AddRange(new object[] { "regular", "manual", "technical", "любой" });
            _typeFilter.SelectedIndex = 0;
        }

        private void ApplyModernStyling()
        {
            BackColor = Color.White;
            _logBox.BackColor = SubtleBackColor;

            StylePrimary(_loadAppsBtn);
            StylePrimary(_downloadLatestBtn);
            StylePrimary(_downloadSelectedBtn);

            StyleSecondary(_reloadBackupsBtn);
            StyleSecondary(_clearSelectionBtn);
            StyleSecondary(_cancelBtn);
            StyleSecondary(_openFolderBtn);
            StyleSecondary(_changeFolderBtn);
            StyleSecondary(_clearLogBtn);
            StyleSecondary(_showTokenBtn);

            _appsList.BackColor = Color.White;
            _backupsList.BackColor = Color.White;
        }

        private static void StylePrimary(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = AccentHover;
            b.BackColor = AccentColor;
            b.ForeColor = Color.White;
            b.Cursor = Cursors.Hand;
            b.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            b.UseVisualStyleBackColor = false;
        }

        private static void StyleSecondary(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = BorderColorSoft;
            b.FlatAppearance.MouseOverBackColor = ButtonHoverSoft;
            b.BackColor = Color.White;
            b.ForeColor = Color.FromArgb(50, 50, 50);
            b.Cursor = Cursors.Hand;
            b.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            b.UseVisualStyleBackColor = false;
        }

        private void ToggleTokenVisibility()
        {
            _tokenBox.UseSystemPasswordChar = !_tokenBox.UseSystemPasswordChar;
            _showTokenBtn.Text = _tokenBox.UseSystemPasswordChar ? "◉" : "◯";
        }

        // ============================= Настройки =============================

        private void LoadSettings()
        {
            try
            {
                if (File.Exists(TokenFile))
                {
                    _tokenBox.Text = File.ReadAllText(TokenFile).Trim();
                    _tokenSaved = true;
                }
            }
            catch { }

            try
            {
                if (File.Exists(SettingsFile))
                {
                    var saved = File.ReadAllText(SettingsFile).Trim();
                    if (!string.IsNullOrEmpty(saved))
                    {
                        _backupsDir = saved;
                        return;
                    }
                }
            }
            catch { }

            _backupsDir = DefaultBackupsDir;
        }

        private void SaveTokenToDisk(string token)
        {
            try
            {
                Directory.CreateDirectory(AppDataDir);
                File.WriteAllText(TokenFile, token);
                _tokenSaved = true;
            }
            catch (Exception ex)
            {
                Log("⚠ не удалось сохранить токен: " + ex.Message);
            }
        }

        private void SaveBackupsDir()
        {
            try
            {
                Directory.CreateDirectory(AppDataDir);
                File.WriteAllText(SettingsFile, _backupsDir);
            }
            catch (Exception ex) { Log("⚠ не удалось сохранить настройки: " + ex.Message); }
        }

        // ============================= Сохранение выбранных =============================

        private HashSet<string> LoadSelection()
        {
            try
            {
                if (File.Exists(SelectionFile))
                    return new HashSet<string>(
                        File.ReadAllLines(SelectionFile)
                            .Where(s => !string.IsNullOrWhiteSpace(s))
                            .Select(s => s.Trim()));
            }
            catch { }
            return new HashSet<string>();
        }

        private void SaveSelection()
        {
            try
            {
                Directory.CreateDirectory(AppDataDir);
                var ids = GetCheckedApps().Select(a => a.Id);
                File.WriteAllLines(SelectionFile, ids);
            }
            catch { }
        }

        private void AppsListItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_suppressSelectionSave) return;
            BeginInvoke(new Action(SaveSelection));
        }

        private void LoadSelectedBackups()
        {
            try
            {
                if (!File.Exists(SelectedBackupsFile)) return;
                foreach (var line in File.ReadAllLines(SelectedBackupsFile))
                {
                    var s = line.Trim();
                    if (!string.IsNullOrEmpty(s) && s.Contains("|"))
                        _selectedBackups.Add(s);
                }
            }
            catch { }
        }

        private void SaveSelectedBackups()
        {
            try
            {
                Directory.CreateDirectory(AppDataDir);
                File.WriteAllLines(SelectedBackupsFile, _selectedBackups);
            }
            catch { }
        }

        private static string Key(string appId, string backupId) => appId + "|" + backupId;
        private static (string appId, string backupId) ParseKey(string key)
        {
            var i = key.IndexOf('|');
            if (i < 0) return (null, null);
            return (key.Substring(0, i), key.Substring(i + 1));
        }

        private void UpdateSelectedBackupsButton()
        {
            _downloadSelectedBtn.Text = $"Скачать отмеченные ({_selectedBackups.Count})";
        }

        private void ClearAllBackupSelection()
        {
            if (_selectedBackups.Count == 0) return;
            var confirm = MessageBox.Show(this,
                $"Снять все галочки с {_selectedBackups.Count} копий?",
                "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            _selectedBackups.Clear();
            SaveSelectedBackups();
            UpdateSelectedBackupsButton();

            var app = GetSelectedApp();
            if (app != null && _backupsCache.TryGetValue(app.Id, out var list))
                RenderBackups(list, app);

            Log("Выбор копий сброшен.");
        }

        // ============================= Папка =============================

        private void ChooseBackupsFolder()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Выберите папку, куда складывать резервные копии";
                dlg.ShowNewFolderButton = true;

                if (!string.IsNullOrEmpty(_backupsDir) && Directory.Exists(_backupsDir))
                    dlg.SelectedPath = _backupsDir;
                else if (Directory.Exists(DefaultBackupsDir))
                    dlg.SelectedPath = DefaultBackupsDir;

                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                _backupsDir = dlg.SelectedPath;
                SaveBackupsDir();
                UpdateFolderLabel();
                Log("Папка для скачивания: " + _backupsDir);

                var app = GetSelectedApp();
                if (app != null && _backupsCache.TryGetValue(app.Id, out var list))
                    RenderBackups(list, app);
            }
        }

        private void UpdateFolderLabel()
        {
            if (string.IsNullOrEmpty(_backupsDir))
                _folderLabel.Text = "📁 Папка: (не задана)";
            else
                _folderLabel.Text = "📁 " + _backupsDir;
        }

        // ============================= API =============================

        private OneCApiClient EnsureClient()
        {
            var token = _tokenBox.Text.Trim();
            if (string.IsNullOrEmpty(token))
                throw new InvalidOperationException("Укажите токен в верхнем поле.");

            if (_client == null || _client.Token != token)
            {
                _client?.Dispose();
                _client = new OneCApiClient(token);
            }
            return _client;
        }

        private async Task LoadApplicationsAsync()
        {
            try
            {
                var client = EnsureClient();
                SetBusy(true);

                Log("Загрузка списка приложений…");
                var apps = await client.GetApplicationsAsync(CancellationToken.None);

                var tokenNow = _tokenBox.Text.Trim();
                bool needSave = !_tokenSaved
                                || !File.Exists(TokenFile)
                                || File.ReadAllText(TokenFile).Trim() != tokenNow;
                if (needSave) SaveTokenToDisk(tokenNow);

                Log("Загрузка справочника организаций…");
                try
                {
                    var customers = await client.GetCustomersAsync(CancellationToken.None);
                    _customers.Clear();
                    foreach (var c in customers)
                        _customers[c.Id] = c;
                    Log($"  загружено организаций: {_customers.Count}");
                }
                catch (Exception ex)
                {
                    Log("  ⚠ не удалось получить список организаций: " + ex.Message);
                    _customers.Clear();
                }

                foreach (var a in apps)
                {
                    if (!string.IsNullOrEmpty(a.CustomerId)
                        && _customers.TryGetValue(a.CustomerId, out var c))
                    {
                        a.CustomerName = c.Name;
                        a.CustomerInn = c.Inn;
                    }
                }

                _apps.Clear();
                _apps.AddRange(apps
                    .OrderBy(a => a.CustomerName ?? "", StringComparer.OrdinalIgnoreCase)
                    .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase));

                var selected = LoadSelection();

                _suppressSelectionSave = true;
                _appsList.BeginUpdate();
                _appsList.Items.Clear();
                foreach (var a in _apps)
                {
                    var lvi = new ListViewItem(a.CustomerName ?? "");
                    lvi.SubItems.Add(a.CustomerInn ?? "");
                    lvi.SubItems.Add(a.Name ?? "");
                    lvi.SubItems.Add(a.ConfigurationName ?? "");
                    lvi.SubItems.Add(a.Status ?? "");
                    lvi.SubItems.Add(a.Id ?? "");
                    lvi.Tag = a;
                    if (selected.Contains(a.Id))
                        lvi.Checked = true;
                    _appsList.Items.Add(lvi);
                }
                _appsList.EndUpdate();
                _suppressSelectionSave = false;

                _backupsCache.Clear();
                _backupsList.Items.Clear();
                backupsTitleLabel.Text = "Резервные копии (выберите базу слева)";

                Log($"Загружено приложений: {_apps.Count}");
                _statusLabel.Text = $"Готов. Приложений: {_apps.Count}, отмечено баз: {GetCheckedApps().Count}";
            }
            catch (Exception ex)
            {
                Log("✖ " + ex.Message);
                MessageBox.Show(this, ex.Message, "Ошибка загрузки приложений",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private AppInfo GetSelectedApp()
        {
            if (_appsList.SelectedItems.Count == 0) return null;
            return _appsList.SelectedItems[0].Tag as AppInfo;
        }

        private List<AppInfo> GetCheckedApps()
        {
            var result = new List<AppInfo>();
            foreach (ListViewItem lvi in _appsList.CheckedItems)
                if (lvi.Tag is AppInfo a)
                    result.Add(a);
            return result;
        }

        private async Task ShowBackupsForSelectedAsync()
        {
            var app = GetSelectedApp();
            if (app == null)
            {
                _backupsList.Items.Clear();
                backupsTitleLabel.Text = "Резервные копии (выберите базу слева)";
                return;
            }

            backupsTitleLabel.Text = BuildBackupsTitle(app);

            if (_backupsCache.TryGetValue(app.Id, out var cached))
            {
                RenderBackups(cached, app);
                return;
            }

            _backupsList.Items.Clear();
            _statusLabel.Text = $"Загрузка копий для «{app.Name}»…";

            try
            {
                var client = EnsureClient();
                var backups = await client.GetBackupsAsync(app.Id, CancellationToken.None);
                _backupsCache[app.Id] = backups;

                var current = GetSelectedApp();
                if (current?.Id == app.Id)
                    RenderBackups(backups, app);

                Log($"«{app.Name}»: загружено копий {backups.Count}");
                _statusLabel.Text = $"Копий у «{app.Name}»: {backups.Count}";
            }
            catch (Exception ex)
            {
                Log("✖ не удалось загрузить копии: " + ex.Message);
                _statusLabel.Text = "Ошибка загрузки";
            }
        }

        private static string BuildBackupsTitle(AppInfo app)
        {
            var org = string.IsNullOrEmpty(app.CustomerName) ? app.Name : app.CustomerName + " / " + app.Name;
            return "Резервные копии: " + org;
        }

        private async Task ReloadBackupsForSelectedAsync()
        {
            var app = GetSelectedApp();
            if (app == null)
            {
                MessageBox.Show(this, "Выберите базу в таблице слева.");
                return;
            }

            try
            {
                var client = EnsureClient();
                SetBusy(true);
                Log($"Перезагрузка копий для «{app.Name}»…");
                var backups = await client.GetBackupsAsync(app.Id, CancellationToken.None);
                _backupsCache[app.Id] = backups;
                RenderBackups(backups, app);
                Log($"  найдено: {backups.Count}");
                _statusLabel.Text = $"Копий у «{app.Name}»: {backups.Count}";
            }
            catch (Exception ex)
            {
                Log("✖ " + ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void RenderBackups(List<BackupInfo> backups, AppInfo app)
        {
            _suppressBackupCheck = true;
            _backupsList.BeginUpdate();
            try
            {
                _backupsList.Items.Clear();
                foreach (var b in backups.OrderByDescending(x => x.Date))
                {
                    var lvi = new ListViewItem(b.Date == DateTime.MinValue
                        ? ""
                        : b.Date.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"));
                    lvi.SubItems.Add(b.BackupType ?? "");
                    lvi.SubItems.Add(FormatSize(b.Size));
                    lvi.SubItems.Add(b.Status ?? "");
                    lvi.SubItems.Add(GetLocalState(app, b));
                    lvi.SubItems.Add(b.HashSum ?? "");
                    lvi.Tag = b;

                    if (_selectedBackups.Contains(Key(app.Id, b.Id)))
                        lvi.Checked = true;

                    _backupsList.Items.Add(lvi);
                }
            }
            finally
            {
                _backupsList.EndUpdate();
                _suppressBackupCheck = false;
            }
        }

        private string GetLocalState(AppInfo app, BackupInfo b)
        {
            if (string.IsNullOrEmpty(_backupsDir)) return "—";
            try
            {
                var rawName = GetFilenameFromUrl(b.Link, b.Id);
                var filename = BuildLocalFilename(app, rawName);
                var path = Path.Combine(_backupsDir, filename);
                if (!File.Exists(path)) return "—";
                var sz = new FileInfo(path).Length;
                if (b.Size > 0 && sz == b.Size) return "✔";
                return "⚠";
            }
            catch { return "—"; }
        }

        private void BackupsListOnItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_suppressBackupCheck) return;

            var app = GetSelectedApp();
            if (app == null) return;

            var lvi = _backupsList.Items[e.Index];
            if (!(lvi.Tag is BackupInfo b)) return;

            var key = Key(app.Id, b.Id);
            if (e.NewValue == CheckState.Checked)
                _selectedBackups.Add(key);
            else
                _selectedBackups.Remove(key);

            BeginInvoke(new Action(() =>
            {
                SaveSelectedBackups();
                UpdateSelectedBackupsButton();
            }));
        }

        // ============================= Скачивание «свежих» =============================

        private async Task DownloadLatestForCheckedAsync()
        {
            var checkedApps = GetCheckedApps();
            if (checkedApps.Count == 0)
            {
                MessageBox.Show(this, "Отметьте галочками базы в таблице слева.");
                return;
            }
            if (string.IsNullOrEmpty(_backupsDir))
            {
                MessageBox.Show(this, "Не выбрана папка для скачивания.");
                return;
            }

            OneCApiClient client;
            try { client = EnsureClient(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message); return; }

            var typeFilter = _typeFilter.SelectedItem?.ToString() ?? "любой";
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            SetBusy(true);
            try { Directory.CreateDirectory(_backupsDir); }
            catch (Exception ex)
            {
                SetBusy(false);
                MessageBox.Show(this, "Не удалось создать папку: " + ex.Message);
                return;
            }

            int ok = 0, fail = 0, skipped = 0;

            try
            {
                SetProgressLabel(0, checkedApps.Count);

                for (int i = 0; i < checkedApps.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();

                    var app = checkedApps[i];
                    var orgSuffix = string.IsNullOrEmpty(app.CustomerName) ? "" : $" — {app.CustomerName}";
                    _statusLabel.Text = $"[{i + 1}/{checkedApps.Count}] {app.Name}{orgSuffix}";
                    SetProgressLabel(i + 1, checkedApps.Count);
                    Log($"=== [{i + 1}/{checkedApps.Count}] {app.Name}{orgSuffix}  ({app.Id}) ===");

                    List<BackupInfo> backups;
                    try
                    {
                        backups = await client.GetBackupsAsync(app.Id, ct);
                        _backupsCache[app.Id] = backups;
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        Log("  ✖ не удалось получить список: " + ex.Message);
                        fail++;
                        continue;
                    }

                    var latest = backups
                        .Where(b => string.Equals(b.Status, "ready", StringComparison.OrdinalIgnoreCase)
                                    && !string.IsNullOrEmpty(b.Link))
                        .Where(b => typeFilter == "любой"
                                    || string.Equals(b.BackupType, typeFilter, StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(b => b.Date)
                        .FirstOrDefault();

                    if (latest == null)
                    {
                        Log("  ⚠ нет подходящих готовых копий");
                        fail++;
                        continue;
                    }

                    Log($"  → выбрана: {latest.Date.ToLocalTime():yyyy-MM-dd HH:mm:ss}  " +
                        $"{latest.BackupType}  {FormatSize(latest.Size)}");

                    var result = await DownloadOneBackupAsync(client, app, latest, ct);
                    switch (result)
                    {
                        case DownloadResult.Success: ok++; break;
                        case DownloadResult.Skipped: skipped++; break;
                        case DownloadResult.Failed: fail++; break;
                    }
                }
            }
            catch (OperationCanceledException) { Log("--- Прервано пользователем ---"); }
            finally
            {
                _cts?.Dispose(); _cts = null;
                SetBusy(false);
                ClearProgressLabel();
                _statusLabel.Text = $"Готово. Скачано: {ok}, уже было: {skipped}, ошибок: {fail}.";
                Log(_statusLabel.Text);

                var app = GetSelectedApp();
                if (app != null && _backupsCache.TryGetValue(app.Id, out var list))
                    RenderBackups(list, app);
            }
        }

        // ============================= Скачивание отмеченных =============================

        private async Task DownloadSelectedBackupsAsync()
        {
            if (_selectedBackups.Count == 0)
            {
                MessageBox.Show(this,
                    "Ни одна копия не отмечена. Поставьте галочки в правой таблице (можно у разных баз).");
                return;
            }
            if (string.IsNullOrEmpty(_backupsDir))
            {
                MessageBox.Show(this, "Не выбрана папка для скачивания.");
                return;
            }

            OneCApiClient client;
            try { client = EnsureClient(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message); return; }

            var byApp = new Dictionary<string, List<string>>();
            foreach (var key in _selectedBackups)
            {
                var (appId, backupId) = ParseKey(key);
                if (string.IsNullOrEmpty(appId) || string.IsNullOrEmpty(backupId)) continue;
                if (!byApp.TryGetValue(appId, out var lst))
                {
                    lst = new List<string>();
                    byApp[appId] = lst;
                }
                lst.Add(backupId);
            }
            if (byApp.Count == 0)
            {
                MessageBox.Show(this, "Не удалось разобрать список отмеченных копий.");
                return;
            }

            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            SetBusy(true);
            try { Directory.CreateDirectory(_backupsDir); }
            catch (Exception ex)
            {
                SetBusy(false);
                MessageBox.Show(this, "Не удалось создать папку: " + ex.Message);
                return;
            }

            Log($"=== Пакетное скачивание: отмечено {_selectedBackups.Count} копий, баз: {byApp.Count} ===");

            var toDownload = new List<(AppInfo app, BackupInfo backup)>();
            int stale = 0;

            try
            {
                int g = 0;
                foreach (var kv in byApp)
                {
                    ct.ThrowIfCancellationRequested();
                    g++;

                    var app = _apps.Find(a => a.Id == kv.Key);
                    if (app == null)
                    {
                        Log($"  ⚠ база {kv.Key} не найдена — пропуск {kv.Value.Count} копий");
                        stale += kv.Value.Count;
                        continue;
                    }

                    List<BackupInfo> fresh;
                    try
                    {
                        Log($"[{g}/{byApp.Count}] {app.Name}: обновляю список…");
                        fresh = await client.GetBackupsAsync(app.Id, ct);
                        _backupsCache[app.Id] = fresh;
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        Log($"  ✖ не удалось получить список: {ex.Message}");
                        stale += kv.Value.Count;
                        continue;
                    }

                    var byId = fresh.ToDictionary(b => b.Id, b => b);
                    foreach (var bid in kv.Value)
                    {
                        if (!byId.TryGetValue(bid, out var b)) { stale++; continue; }
                        if (!string.Equals(b.Status, "ready", StringComparison.OrdinalIgnoreCase)
                            || string.IsNullOrEmpty(b.Link))
                        {
                            stale++; continue;
                        }
                        toDownload.Add((app, b));
                    }
                }
            }
            catch (OperationCanceledException)
            {
                Log("--- Прервано пользователем ---");
                _cts?.Dispose(); _cts = null;
                SetBusy(false);
                return;
            }

            toDownload = toDownload
                .OrderBy(x => x.app.CustomerName ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.app.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.backup.Date)
                .ToList();

            Log($"--- К скачиванию: {toDownload.Count} (устаревших/недоступных: {stale}) ---");

            int ok = 0, fail = 0, skipped = 0;

            try
            {
                SetProgressLabel(0, toDownload.Count);

                for (int i = 0; i < toDownload.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var (app, backup) = toDownload[i];

                    var orgSuffix = string.IsNullOrEmpty(app.CustomerName) ? "" : $" — {app.CustomerName}";
                    _statusLabel.Text = $"[{i + 1}/{toDownload.Count}] {app.Name}{orgSuffix} " +
                                        $"{backup.Date.ToLocalTime():yyyy-MM-dd HH:mm}";
                    SetProgressLabel(i + 1, toDownload.Count);

                    Log($"=== [{i + 1}/{toDownload.Count}] {app.Name}{orgSuffix} | " +
                        $"{backup.Date.ToLocalTime():yyyy-MM-dd HH:mm:ss} | " +
                        $"{backup.BackupType} | {FormatSize(backup.Size)} ===");

                    var result = await DownloadOneBackupAsync(client, app, backup, ct);
                    switch (result)
                    {
                        case DownloadResult.Success: ok++; break;
                        case DownloadResult.Skipped: skipped++; break;
                        case DownloadResult.Failed: fail++; break;
                    }
                }
            }
            catch (OperationCanceledException) { Log("--- Прервано пользователем ---"); }
            finally
            {
                _cts?.Dispose(); _cts = null;
                SetBusy(false);
                ClearProgressLabel();
                _statusLabel.Text = $"Готово. Скачано: {ok}, уже было: {skipped}, ошибок: {fail}, " +
                                    $"устаревших: {stale}.";
                Log(_statusLabel.Text);

                var app = GetSelectedApp();
                if (app != null && _backupsCache.TryGetValue(app.Id, out var list))
                    RenderBackups(list, app);
            }
        }

        // ============================= Одна копия =============================

        private enum DownloadResult { Success, Skipped, Failed }

        private async Task<DownloadResult> DownloadOneBackupAsync(
            OneCApiClient client, AppInfo app, BackupInfo backup, CancellationToken ct)
        {
            var rawName = GetFilenameFromUrl(backup.Link, backup.Id);
            var filename = BuildLocalFilename(app, rawName);
            var finalPath = Path.Combine(_backupsDir, filename);
            var tmpPath = finalPath + ".part";

            if (File.Exists(finalPath))
            {
                var localSize = new FileInfo(finalPath).Length;
                if (backup.Size > 0 && localSize == backup.Size)
                {
                    Log($"  ⏭ уже есть: {filename} ({FormatSize(localSize)})");
                    return DownloadResult.Skipped;
                }
                Log($"  ⚠ размер не совпадает ({FormatSize(localSize)} ≠ {FormatSize(backup.Size)}), перекачиваю");
            }

            try
            {
                var prog = new Progress<int>(p =>
                {
                    if (p < 0)
                    {
                        if (_progress.Style != ProgressBarStyle.Marquee)
                            _progress.Style = ProgressBarStyle.Marquee;
                    }
                    else
                    {
                        if (_progress.Style != ProgressBarStyle.Continuous)
                            _progress.Style = ProgressBarStyle.Continuous;
                        _progress.Value = Math.Max(0, Math.Min(100, p));
                    }
                });

                await client.DownloadToFileAsync(backup.Link, tmpPath, prog, ct);

                if (File.Exists(finalPath)) File.Delete(finalPath);
                File.Move(tmpPath, finalPath);

                Log("  ✔ скачано: " + finalPath);
                return DownloadResult.Success;
            }
            catch (OperationCanceledException)
            {
                TryDelete(tmpPath);
                throw;
            }
            catch (Exception ex)
            {
                TryDelete(tmpPath);
                Log("  ✖ ошибка скачивания: " + ex.Message);
                return DownloadResult.Failed;
            }
            finally
            {
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Value = 0;
            }
        }

        // ============================= Прогресс/статус =============================

        private void SetProgressLabel(int current, int total)
        {
            if (total <= 0) { _progressLabel.Text = ""; return; }
            _progressLabel.Text = $"Файл {current} из {total}";
        }

        private void ClearProgressLabel() => _progressLabel.Text = "";

        // ============================= Вспомогательное =============================

        private void SetBusy(bool busy)
        {
            _loadAppsBtn.Enabled = !busy;
            _downloadLatestBtn.Enabled = !busy;
            _downloadSelectedBtn.Enabled = !busy;
            _reloadBackupsBtn.Enabled = !busy;
            _clearSelectionBtn.Enabled = !busy;
            _cancelBtn.Enabled = busy;
            _typeFilter.Enabled = !busy;
            _changeFolderBtn.Enabled = !busy;
            _showTokenBtn.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private void Log(string msg)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), msg); return; }
            _logBox.AppendText(msg + Environment.NewLine);
        }

        private void OpenBackupsFolder()
        {
            try
            {
                if (string.IsNullOrEmpty(_backupsDir))
                {
                    MessageBox.Show(this, "Папка не задана.");
                    return;
                }
                Directory.CreateDirectory(_backupsDir);
                Process.Start("explorer.exe", "\"" + _backupsDir + "\"");
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message); }
        }

        private static string FormatSize(long n)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double d = n;
            int u = 0;
            while (d >= 1024 && u < units.Length - 1) { d /= 1024; u++; }
            return $"{d:0.##} {units[u]}";
        }

        private static string GetFilenameFromUrl(string url, string fallbackId)
        {
            try
            {
                var uri = new Uri(url);
                var segs = uri.AbsolutePath.TrimEnd('/').Split('/');
                var name = Uri.UnescapeDataString(segs[segs.Length - 1]);
                if (!string.IsNullOrEmpty(name)) return name;
            }
            catch { }
            return $"backup_{fallbackId}.bak";
        }

        private static string BuildLocalFilename(AppInfo app, string originalName)
        {
            var org = app.CustomerName;
            if (string.IsNullOrWhiteSpace(org))
                return SanitizeFilename(originalName);

            var prefix = SanitizeFilename(org);
            if (prefix.Length > 80) prefix = prefix.Substring(0, 80);

            return prefix + "__" + SanitizeFilename(originalName);
        }

        private static string SanitizeFilename(string s)
        {
            if (string.IsNullOrEmpty(s)) return "file";
            var invalid = Path.GetInvalidFileNameChars();
            var chars = s.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (Array.IndexOf(invalid, chars[i]) >= 0)
                    chars[i] = '_';
            return new string(chars).Trim();
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        // ============================= Освобождение =============================

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try
            {
                var token = _tokenBox.Text.Trim();
                if (!string.IsNullOrEmpty(token)
                    && (!_tokenSaved
                        || !File.Exists(TokenFile)
                        || File.ReadAllText(TokenFile).Trim() != token))
                {
                    SaveTokenToDisk(token);
                }
            }
            catch { }

            try { _cts?.Cancel(); } catch { }
            try { _client?.Dispose(); } catch { }
            base.OnFormClosed(e);
        }
    }
}