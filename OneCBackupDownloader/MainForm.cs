using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    public partial class MainForm : Form
    {
        private const string IdleProgressTitle = "Нет активных загрузок";
        private const string IdleProgressSub = "Отметьте базы в таблице выше или копии ниже — прогресс появится здесь";

        // ===== Состояние =====
        private OneCApiClient _client;
        private CancellationTokenSource _cts;
        private readonly List<AppInfo> _apps = new List<AppInfo>();
        private List<AppInfo> _visibleApps = new List<AppInfo>();
        private readonly Dictionary<string, List<BackupInfo>> _backupsCache =
            new Dictionary<string, List<BackupInfo>>();
        private readonly HashSet<string> _backupsLoading = new HashSet<string>();
        private readonly Dictionary<string, CustomerInfo> _customers =
            new Dictionary<string, CustomerInfo>();
        private readonly HashSet<string> _checkedApps = new HashSet<string>();
        private readonly HashSet<string> _selectedBackups = new HashSet<string>();
        // Фактические размеры скачанных архивов (backupId → байты). Размер из API — это размер копии до сжатия,
        // он не совпадает с длиной скачанного файла, поэтому для контроля локальных файлов храним реальный размер.
        private readonly Dictionary<string, long> _downloadedSizes = new Dictionary<string, long>();

        private string _selectedAppId;
        private string _backupsDir;
        private string _searchQuery = "";
        private int _tab; // 0 — «Все», 1 — «Отмеченные»
        private bool _busy;
        private bool _tokenSaved;
        private bool _layingOut;

        private static readonly string AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OneCBackupDownloader");
        private static readonly string TokenFile = Path.Combine(AppDataDir, "token.txt");
        private static readonly string SelectionFile = Path.Combine(AppDataDir, "selected_apps.txt");
        private static readonly string SelectedBackupsFile = Path.Combine(AppDataDir, "selected_backups.txt");
        private static readonly string DownloadedSizesFile = Path.Combine(AppDataDir, "downloaded_sizes.txt");
        private static readonly string SettingsFile = Path.Combine(AppDataDir, "settings.txt");
        private static readonly string ThemeFile = Path.Combine(AppDataDir, "theme.txt");
        private static readonly string DefaultBackupsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "1C Backups");

        // ===== Контролы =====
        private SidebarPanel _sidebar;
        private SegmentedTabs _tabs;
        private SearchBox _search;
        private UpdatedLabel _updated;
        private UiButton _reloadAppsBtn;
        private AppsPanel _appsPanel;
        private BackupsPanel _backupsPanel;
        private ProgressCard _progress;
        private LogPanel _log;
        private UiToolTip _tip;

        // ============================= Конструктор =============================

        public MainForm()
        {
            InitializeComponent();
            Text = "1C Backup Downloader " + AppVersion.Display;
            LoadTheme();
            BuildUi();
            WireEvents();
            LoadSettings();
            LoadSelectedApps();
            LoadSelectedBackups();
            LoadDownloadedSizes();
            UpdateFolderDisplay();
            _progress.ShowIdle(IdleProgressTitle, IdleProgressSub);
            _log.Append("Приложение запущено. Укажите токен и нажмите «Обновить список баз».");
            RefreshAppsView();
            RefreshBackupsView();
            UpdateUiState();
            LayoutUi();
        }

        private void BuildUi()
        {
            BackColor = Theme.Bg;
            KeyPreview = true;

            _tip = new UiToolTip();

            _sidebar = new SidebarPanel { ToolTip = _tip };

            _tabs = new SegmentedTabs();
            _tabs.SetItems(new[] { "Все", "Отмеченные" }, new[] { 0, 0 });
            _tabs.SelectedIndex = 0;

            _search = new SearchBox { Placeholder = "Поиск: организация, база, ИНН…" };

            _updated = new UpdatedLabel { Value = "—" };

            _reloadAppsBtn = new UiButton
            {
                Kind = ButtonKind.Secondary,
                Glyph = Glyph.Refresh,
                GlyphSize = 14,
                Font = Fonts.BtnSmall,
                Text = "Обновить",
                Height = 34,
                Surface = Surface.Bg
            };
            _reloadAppsBtn.FitWidth(10, 0, 34);

            _appsPanel = new AppsPanel();
            _backupsPanel = new BackupsPanel();
            _progress = new ProgressCard();
            _log = new LogPanel { ToolTip = _tip };

            Controls.AddRange(new Control[]
            {
                _sidebar, _tabs, _search, _updated, _reloadAppsBtn,
                _appsPanel, _backupsPanel, _progress, _log
            });
        }

        private void WireEvents()
        {
            _sidebar.LoadAppsBtn.Click += async (s, e) => await LoadApplicationsAsync();
            _reloadAppsBtn.Click += async (s, e) => await LoadApplicationsAsync();
            _sidebar.TokenBox.EnterPressed += async (s, e) => await LoadApplicationsAsync();
            _sidebar.TokenBox.TextChanged += (s, e) => UpdateTokenState();
            _sidebar.TokenBox.PasswordVisibilityChanged += (s, e) => _sidebar.UpdateTokenTooltip();
            _sidebar.OpenFolderLink.Click += (s, e) => OpenBackupsFolder();
            _sidebar.OpenFolderBtn.Click += (s, e) => OpenBackupsFolder();
            _sidebar.ChangeFolderBtn.Click += (s, e) => ChooseBackupsFolder();
            _sidebar.ToggleLogLink.Click += (s, e) => _log.ToggleCollapsed();
            _sidebar.ThemeBtn.Click += (s, e) => ToggleTheme();

            _tabs.SelectedIndexChanged += (s, e) =>
            {
                _tab = _tabs.SelectedIndex;
                RefreshAppsView();
            };
            _search.QueryChanged += (s, e) =>
            {
                _searchQuery = _search.Query;
                RefreshAppsView();
            };

            var appsTable = _appsPanel.Table;
            appsTable.CheckedProvider = a => !string.IsNullOrEmpty(a.Id) && _checkedApps.Contains(a.Id);
            appsTable.CheckToggled += OnAppCheckToggled;
            appsTable.AppSelected += OnAppSelected;
            appsTable.HeaderCheckToggled += OnAllAppsCheckToggled;
            appsTable.ContextRequested += OnAppsContextRequested;

            _appsPanel.TypeFilter.SelectedIndexChanged += (s, e) =>
            {
                Log("Тип свежей копии: " + _appsPanel.TypeFilter.SelectedItem.ToLowerInvariant() + ".");
            };
            _appsPanel.DownloadBtn.Click += async (s, e) => await DownloadLatestForCheckedAsync();

            var backupsTable = _backupsPanel.Table;
            backupsTable.CheckedProvider = b => !string.IsNullOrEmpty(_selectedAppId) && _selectedBackups.Contains(Key(_selectedAppId, b.Id));
            backupsTable.LocalProvider = b => GetLocalState(CurrentApp(), b);
            backupsTable.CheckToggled += OnBackupCheckToggled;
            backupsTable.HeaderCheckToggled += OnAllBackupsCheckToggled;

            _backupsPanel.ClearBtn.Click += (s, e) => ClearAllBackupSelection();
            _backupsPanel.ReloadBtn.Click += async (s, e) => await ReloadBackupsForSelectedAsync();
            _backupsPanel.DownloadBtn.Click += async (s, e) => await DownloadSelectedBackupsAsync();

            _progress.CancelBtn.Click += (s, e) => { try { _cts?.Cancel(); } catch { } };
            _log.CollapseToggled += (s, e) => LayoutUi();

            _tip.SetToolTip(_sidebar.ToggleLogLink, "Свернуть или развернуть журнал (Ctrl+L)");
            _tip.SetToolTip(_sidebar.OpenFolderLink, "Открыть папку загрузок в проводнике");
            _tip.SetToolTip(_sidebar.OpenFolderBtn, "Открыть папку в проводнике");
            _tip.SetToolTip(_sidebar.ChangeFolderBtn, "Выбрать другую папку для скачивания");
            _tip.SetToolTip(_reloadAppsBtn, "Обновить список баз и организаций");
            _tip.SetToolTip(_appsPanel.TypeFilter, "Какой тип копии считается свежим");
            _tip.SetToolTip(_search, "Поиск по организации, ИНН, названию базы и конфигурации (Ctrl+F)");
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _sidebar.UpdateTokenTooltip();
            _sidebar.UpdateThemeLink();
            UpdateUiState();
        }

        // ============================= Разметка =============================

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_sidebar != null) LayoutUi();
        }

        private void LayoutUi()
        {
            if (_layingOut || _sidebar == null) return;
            _layingOut = true;
            try
            {
                int w = ClientSize.Width;
                int h = ClientSize.Height;
                int sbW = SidebarPanel.SidebarWidth;
                _sidebar.SetBounds(0, 0, sbW, h);

                int mainX = sbW + 16;
                int mainW = Math.Max(100, w - sbW - 32);
                bool narrow = w < 1280;
                bool shortWin = h <= 760;

                // --- Верхняя строка ---
                const int topY = 13;
                const int topH = 38;
                _tabs.Location = new Point(mainX, topY + (topH - _tabs.Height) / 2);

                _reloadAppsBtn.FitWidth(10, 0, 34);
                _reloadAppsBtn.Location = new Point(mainX + mainW - _reloadAppsBtn.Width, topY + (topH - 34) / 2);

                int searchW = narrow ? 230 : 264;
                _search.SetBounds(_tabs.Right + 10, topY + (topH - 34) / 2, searchW, 34);

                _updated.Visible = !narrow;
                if (!narrow)
                {
                    int updW = _updated.PreferredWidth;
                    _updated.SetBounds(_reloadAppsBtn.Left - 10 - updW, topY + (topH - 34) / 2, updW, 34);
                }

                // --- Журнал (прижат к низу) ---
                int logH = _log.Collapsed ? LogPanel.HeightCollapsed : (shortWin ? LogPanel.HeightCompact : LogPanel.HeightExpanded);
                int logY = h - 14 - logH;
                _log.SetBounds(mainX, logY, mainW, logH);

                // --- Карточка прогресса ---
                int progH = ProgressCard.PreferredHeight;
                int progY = logY - 11 - progH;
                _progress.SetBounds(mainX, progY, mainW, progH);

                // --- Шаг 1: базы ---
                int appsY = topY + topH + 11;
                int appsH = shortWin
                    ? Math.Max(170, Math.Min(220, (int)Math.Round(h * 0.28)))
                    : Math.Max(190, Math.Min(282, (int)Math.Round(h * 0.31)));
                _appsPanel.SetBounds(mainX, appsY, mainW, appsH);

                // --- Шаг 2: резервные копии ---
                int backupsY = appsY + appsH + 11;
                int backupsH = Math.Max(120, progY - 11 - backupsY);
                _backupsPanel.SetBounds(mainX, backupsY, mainW, backupsH);
            }
            finally
            {
                _layingOut = false;
            }
        }

        // ============================= Тема и заголовок окна =============================

        private void LoadTheme()
        {
            ThemeKind kind = ThemeKind.Dark;
            try
            {
                if (File.Exists(ThemeFile))
                {
                    var s = File.ReadAllText(ThemeFile).Trim().ToLowerInvariant();
                    if (s == "light") kind = ThemeKind.Light;
                }
            }
            catch { }
            Theme.Set(kind);
        }

        private void ToggleTheme()
        {
            ThemeKind next = Theme.Kind == ThemeKind.Dark ? ThemeKind.Light : ThemeKind.Dark;
            Theme.Set(next);
            try
            {
                Directory.CreateDirectory(AppDataDir);
                File.WriteAllText(ThemeFile, next == ThemeKind.Light ? "light" : "dark");
            }
            catch { }
            _sidebar.UpdateThemeLink();
            BackColor = Theme.Bg;
            ApplyTitleBarTheme();
            Invalidate(true);
            LayoutUi();
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private static int ColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

        private void ApplyTitleBarTheme()
        {
            try
            {
                if (!IsHandleCreated) return;
                int dark = Theme.Kind == ThemeKind.Dark ? 1 : 0;
                int hr = DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
                if (hr != 0) DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
                // Windows 11 22H2+: подкрашиваем заголовок окна под тему (на старых ОС вызовы игнорируются)
                int caption = ColorRef(Theme.Bg);
                DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));
                int captionText = ColorRef(Theme.Text);
                DwmSetWindowAttribute(Handle, 36, ref captionText, sizeof(int));
                int border = ColorRef(Theme.Border);
                DwmSetWindowAttribute(Handle, 34, ref border, sizeof(int));
                SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBarTheme();
        }

        // ============================= Горячие клавиши =============================

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.L))
            {
                _log.ToggleCollapsed();
                return true;
            }
            if (keyData == (Keys.Control | Keys.F))
            {
                _search.FocusSearch();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ============================= Настройки =============================

        private void LoadSettings()
        {
            try
            {
                if (File.Exists(TokenFile))
                {
                    string stored = File.ReadAllText(TokenFile);
                    string token;
                    if (TokenProtector.TryUnprotect(stored, out token))
                    {
                        _sidebar.TokenBox.Text = token.Trim();
                        _tokenSaved = true;

                        // Старый файл с открытым токеном — сразу пересохраняем в зашифрованном виде (DPAPI).
                        if (!TokenProtector.IsProtected(stored))
                            SaveTokenToDisk(token.Trim());
                    }
                    else if (TokenProtector.IsProtected(stored))
                    {
                        // Файл зашифрован DPAPI, но расшифровать его текущим пользователем не удалось
                        // (другой пользователь Windows / другой компьютер). Файл не затираем.
                        _tokenSaved = false;
                        Log("⚠ не удалось расшифровать сохранённый токен (файл создан другим пользователем Windows?) — введите токен заново.");
                    }
                }
            }
            catch (Exception ex)
            {
                Log("⚠ не удалось прочитать сохранённый токен: " + ex.Message);
            }
            UpdateTokenState();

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
                if (string.IsNullOrEmpty(token)) return;
                Directory.CreateDirectory(AppDataDir);
                // Токен шифруется Windows DPAPI (CurrentUser): в token.txt попадает только "dpapi:" + Base64.
                File.WriteAllText(TokenFile, TokenProtector.Protect(token));
                _tokenSaved = true;
            }
            catch (Exception ex)
            {
                Log("⚠ не удалось сохранить токен: " + ex.Message);
            }
        }

        /// <summary>Проверяет, что в token.txt лежит зашифрованный актуальный токен.</summary>
        private bool IsTokenFileCurrent(string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token) || !File.Exists(TokenFile)) return false;
                string stored = File.ReadAllText(TokenFile);
                if (!TokenProtector.IsProtected(stored)) return false;
                string saved;
                if (!TokenProtector.TryUnprotect(stored, out saved)) return false;
                return saved.Trim() == token;
            }
            catch { return false; }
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

        private void UpdateTokenState()
        {
            bool has = _sidebar.TokenBox != null && !string.IsNullOrWhiteSpace(_sidebar.TokenBox.Text);
            _sidebar.TokenSaved = _tokenSaved && has;
        }

        // ============================= Сохранение выбранных =============================

        private void LoadSelectedApps()
        {
            try
            {
                if (!File.Exists(SelectionFile)) return;
                foreach (var line in File.ReadAllLines(SelectionFile))
                {
                    var s = line.Trim();
                    if (!string.IsNullOrEmpty(s)) _checkedApps.Add(s);
                }
            }
            catch { }
        }

        private void SaveSelection()
        {
            try
            {
                Directory.CreateDirectory(AppDataDir);
                File.WriteAllLines(SelectionFile, GetCheckedApps().Select(a => a.Id));
            }
            catch { }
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

        // ============================= Учёт размеров скачанных файлов =============================

        private void LoadDownloadedSizes()
        {
            try
            {
                if (!File.Exists(DownloadedSizesFile)) return;
                foreach (var line in File.ReadAllLines(DownloadedSizesFile))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string id = line.Substring(0, eq).Trim();
                    long size;
                    if (id.Length > 0
                        && long.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out size)
                        && size > 0)
                    {
                        _downloadedSizes[id] = size;
                    }
                }
            }
            catch { }
        }

        /// <summary>Запоминает фактический размер скачанного архива для контроля локальных файлов.</summary>
        private void RememberDownloadedSize(BackupInfo backup, long size)
        {
            if (backup == null || string.IsNullOrEmpty(backup.Id) || size <= 0) return;
            long old;
            if (_downloadedSizes.TryGetValue(backup.Id, out old) && old == size) return;

            _downloadedSizes[backup.Id] = size;
            try
            {
                Directory.CreateDirectory(AppDataDir);
                var sb = new StringBuilder();
                foreach (var kv in _downloadedSizes)
                    sb.AppendLine(kv.Key + "=" + kv.Value.ToString(CultureInfo.InvariantCulture));
                File.WriteAllText(DownloadedSizesFile, sb.ToString());
            }
            catch { }
        }

        /// <summary>
        /// Проверяет, что локальный файл копии целый. Размер из API — это размер копии до сжатия,
        /// поэтому сравниваем с фактическим размером скачанного архива (если он уже известен).
        /// Для файлов, скачанных более ранними версиями (нет записи учёта), достаточно ненулевого размера.
        /// </summary>
        private bool IsLocalFileComplete(BackupInfo backup, long localSize)
        {
            if (backup == null || localSize <= 0) return false;
            long known;
            if (!string.IsNullOrEmpty(backup.Id) && _downloadedSizes.TryGetValue(backup.Id, out known))
                return known == localSize;
            return true;
        }

        private static string Key(string appId, string backupId) => appId + "|" + backupId;

        private static (string appId, string backupId) ParseKey(string key)
        {
            var i = key.IndexOf('|');
            if (i < 0) return (null, null);
            return (key.Substring(0, i), key.Substring(i + 1));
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
                UpdateFolderDisplay();
                Log("Папка для скачивания: " + _backupsDir);

                RefreshBackupsIfSelected();
            }
        }

        private void UpdateFolderDisplay()
        {
            _sidebar.FolderPath = string.IsNullOrEmpty(_backupsDir) ? "" : _backupsDir;
        }

        private void OpenBackupsFolder()
        {
            try
            {
                if (string.IsNullOrEmpty(_backupsDir))
                {
                    MessageBox.Show(this, "Папка не задана.", "Папка загрузок", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Directory.CreateDirectory(_backupsDir);
                Process.Start("explorer.exe", "\"" + _backupsDir + "\"");
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Папка загрузок", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        // ============================= API =============================

        private OneCApiClient EnsureClient()
        {
            var token = _sidebar.TokenBox.Text.Trim();
            if (string.IsNullOrEmpty(token))
                throw new InvalidOperationException("Укажите токен в боковой панели.");

            if (_client == null || _client.Token != token)
            {
                _client?.Dispose();
                _client = new OneCApiClient(token);
            }
            return _client;
        }

        private static bool AppMatches(AppInfo a, string q)
        {
            return ContainsText(a.CustomerName, q) || ContainsText(a.CustomerInn, q)
                || ContainsText(a.Name, q) || ContainsText(a.ConfigurationName, q);
        }

        private static bool ContainsText(string s, string q)
        {
            return !string.IsNullOrEmpty(s) && s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsReadyBackup(BackupInfo b)
        {
            return string.Equals(b.Status, "ready", StringComparison.OrdinalIgnoreCase);
        }

        public static string BackupTypeLabel(string type)
        {
            if (string.Equals(type, "regular", StringComparison.OrdinalIgnoreCase)) return "Плановая";
            if (string.Equals(type, "manual", StringComparison.OrdinalIgnoreCase)) return "Ручная";
            if (string.Equals(type, "technical", StringComparison.OrdinalIgnoreCase)) return "Техническая";
            return string.IsNullOrEmpty(type) ? "—" : type;
        }

        private AppInfo CurrentApp()
        {
            if (string.IsNullOrEmpty(_selectedAppId)) return null;
            for (int i = 0; i < _apps.Count; i++)
                if (_apps[i].Id == _selectedAppId) return _apps[i];
            return null;
        }

        private List<AppInfo> GetCheckedApps()
        {
            var result = new List<AppInfo>();
            foreach (var a in _apps)
                if (!string.IsNullOrEmpty(a.Id) && _checkedApps.Contains(a.Id))
                    result.Add(a);
            return result;
        }

        private int CountCheckedApps()
        {
            int n = 0;
            foreach (var a in _apps)
                if (!string.IsNullOrEmpty(a.Id) && _checkedApps.Contains(a.Id)) n++;
            return n;
        }

        // ============================= Загрузка приложений =============================

        private async Task LoadApplicationsAsync()
        {
            if (_busy) return;
            try
            {
                var client = EnsureClient();
                SetBusy(true);

                Log("Загрузка списка приложений…");
                var apps = await client.GetApplicationsAsync(CancellationToken.None);

                var tokenNow = _sidebar.TokenBox.Text.Trim();
                if (!_tokenSaved || !IsTokenFileCurrent(tokenNow)) SaveTokenToDisk(tokenNow);
                UpdateTokenState();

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
                    .ThenBy(a => a.Name ?? "", StringComparer.OrdinalIgnoreCase));

                _backupsCache.Clear();
                _selectedAppId = null;
                _appsPanel.Table.SetSelected(null);

                _updated.Value = DateTime.Now.ToString("HH:mm:ss");
                LayoutUi();

                Log($"Загружено приложений: {_apps.Count}, организаций: {_customers.Count}", LogLevel.Ok);

                RefreshAppsView();
                RefreshBackupsView();

                // Автоматически открываем копии первой базы из видимого списка
                if (_visibleApps.Count > 0)
                    await SelectAppAsync(_visibleApps[0]);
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

        private void RefreshAppsView(bool preserveScroll = false)
        {
            string q = (_searchQuery ?? "").Trim().ToLowerInvariant();
            var list = new List<AppInfo>(_apps.Count);
            foreach (var a in _apps)
            {
                if (_tab == 1 && !(a.Id != null && _checkedApps.Contains(a.Id))) continue;
                if (q.Length > 0 && !AppMatches(a, q)) continue;
                list.Add(a);
            }
            _visibleApps = list;

            var table = _appsPanel.Table;
            table.EmptyGlyph = Glyph.Search;
            if (_apps.Count == 0)
                table.EmptyText = "Список баз пуст — нажмите «Обновить список баз»";
            else if (_tab == 1 && CountCheckedApps() == 0)
                table.EmptyText = "Пока не отмечено ни одной базы — поставьте галочки в списке «Все»";
            else
                table.EmptyText = "Ничего не найдено — измените поисковый запрос";

            table.SetSelected(_selectedAppId);
            table.SetItems(list, preserveScroll);

            UpdateUiState();
        }

        private void OnAppCheckToggled(AppInfo app, bool on)
        {
            if (on) _checkedApps.Add(app.Id); else _checkedApps.Remove(app.Id);
            SaveSelection();
            Log((on ? "Отмечена база: " : "Снята отметка с базы: ") + app.Name);
            RefreshAppsView(true);
        }

        private void OnAllAppsCheckToggled(bool on)
        {
            if (_visibleApps.Count == 0) return;
            foreach (var a in _visibleApps)
            {
                if (a.Id == null) continue;
                if (on) _checkedApps.Add(a.Id); else _checkedApps.Remove(a.Id);
            }
            SaveSelection();
            Log(on
                ? $"Отмечены все видимые базы ({_visibleApps.Count})."
                : $"Снята отметка со всех видимых баз ({_visibleApps.Count}).");
            RefreshAppsView(true);
        }

        private async void OnAppSelected(AppInfo app)
        {
            await SelectAppAsync(app);
        }

        private async Task SelectAppAsync(AppInfo app)
        {
            if (app == null) return;
            _selectedAppId = app.Id;
            _appsPanel.Table.SetSelected(app.Id);
            RefreshBackupsView();
            if (!_backupsCache.ContainsKey(app.Id))
                await LoadBackupsForAppAsync(app);
            else
                UpdateUiState();
        }

        private async Task LoadBackupsForAppAsync(AppInfo app)
        {
            if (app == null || string.IsNullOrEmpty(app.Id) || _backupsLoading.Contains(app.Id)) return;
            _backupsLoading.Add(app.Id);
            try
            {
                var client = EnsureClient();
                var backups = await client.GetBackupsAsync(app.Id, CancellationToken.None);
                _backupsCache[app.Id] = backups;
                Log($"«{app.Name}»: загружено копий {backups.Count}");
                if (_selectedAppId == app.Id)
                {
                    RefreshBackupsView();
                    UpdateUiState();
                }
            }
            catch (Exception ex)
            {
                Log("✖ не удалось загрузить копии: " + ex.Message);
                if (_selectedAppId == app.Id)
                {
                    _backupsPanel.ShowErrorHeader(app);
                    var table = _backupsPanel.Table;
                    table.EmptyGlyph = Glyph.Warn;
                    table.EmptyText = "Не удалось загрузить список копий — нажмите «Обновить список»";
                    table.SetItems(null);
                    UpdateUiState();
                }
            }
            finally
            {
                _backupsLoading.Remove(app.Id);
            }
        }

        private async Task ReloadBackupsForSelectedAsync()
        {
            if (_busy) return;
            var app = CurrentApp();
            if (app == null)
            {
                MessageBox.Show(this, "Выберите базу в таблице «Базы».", "Резервные копии",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            await ReloadBackupsForAppAsync(app);
        }

        private async Task ReloadBackupsForAppAsync(AppInfo app)
        {
            if (app == null || _busy) return;
            if (_selectedAppId != app.Id)
            {
                _selectedAppId = app.Id;
                _appsPanel.Table.SetSelected(app.Id);
                RefreshBackupsView();
            }

            try
            {
                var client = EnsureClient();
                SetBusy(true);
                Log($"Перезагрузка копий для «{app.Name}»…");
                _backupsPanel.ShowLoadingHeader(app);
                var backups = await client.GetBackupsAsync(app.Id, CancellationToken.None);
                _backupsCache[app.Id] = backups;
                if (_selectedAppId == app.Id) RefreshBackupsView();
                Log($"  найдено копий: {backups.Count}", LogLevel.Ok);
            }
            catch (Exception ex)
            {
                Log("✖ " + ex.Message);
                if (_selectedAppId == app.Id)
                {
                    if (_backupsCache.TryGetValue(app.Id, out var cached))
                        RenderBackups(cached, app);
                    else
                    {
                        _backupsPanel.ShowErrorHeader(app);
                        var table = _backupsPanel.Table;
                        table.EmptyGlyph = Glyph.Warn;
                        table.EmptyText = "Не удалось загрузить список копий — нажмите «Обновить список»";
                        table.SetItems(null);
                    }
                }
            }
            finally
            {
                SetBusy(false);
            }
        }

        // ============================= Отображение копий =============================

        private void RefreshBackupsView(bool preserveScroll = false)
        {
            var table = _backupsPanel.Table;
            var app = CurrentApp();
            if (app == null)
            {
                _backupsPanel.ShowNoAppHeader();
                table.EmptyGlyph = Glyph.Folder;
                table.EmptyText = "Выберите базу в таблице выше";
                table.SetItems(null);
                UpdateUiState();
                return;
            }

            if (_backupsCache.TryGetValue(app.Id, out var list))
            {
                RenderBackups(list, app, preserveScroll);
                return;
            }

            _backupsPanel.ShowLoadingHeader(app);
            table.EmptyGlyph = Glyph.Folder;
            table.EmptyText = "Загрузка списка копий…";
            table.SetItems(null);
            UpdateUiState();
        }

        private void RenderBackups(List<BackupInfo> backups, AppInfo app, bool preserveScroll = false)
        {
            var table = _backupsPanel.Table;
            var sorted = backups.OrderByDescending(x => x.Date).ToList();
            table.EmptyGlyph = Glyph.Folder;
            table.EmptyText = "В этой базе пока нет резервных копий";
            table.SetItems(sorted, preserveScroll);
            UpdateBackupsMeta();
            UpdateUiState();
        }

        private void UpdateBackupsMeta()
        {
            var app = CurrentApp();
            if (app == null) return;
            if (!_backupsCache.TryGetValue(app.Id, out var list)) return;

            int ready = 0, here = 0;
            foreach (var b in list)
            {
                if (!IsReadyBackup(b)) continue;
                ready++;
                if (_selectedBackups.Contains(Key(app.Id, b.Id))) here++;
            }
            _backupsPanel.ShowLoadedHeader(app, list.Count, ready, here);
        }

        private void RefreshBackupsIfSelected()
        {
            var app = CurrentApp();
            if (app == null) return;
            if (_backupsCache.TryGetValue(app.Id, out var list))
                RefreshBackupsView(true);
        }

        private LocalState GetLocalState(AppInfo app, BackupInfo b)
        {
            if (app == null || b == null || string.IsNullOrEmpty(_backupsDir)) return LocalState.None;
            try
            {
                if (string.IsNullOrEmpty(b.Link)) return LocalState.None;
                var rawName = GetFilenameFromUrl(b.Link, b.Id);
                var filename = BuildLocalFilename(app, rawName);
                var path = Path.Combine(_backupsDir, filename);
                if (!File.Exists(path)) return LocalState.None;
                var sz = new FileInfo(path).Length;
                return IsLocalFileComplete(b, sz) ? LocalState.Ok : LocalState.Warn;
            }
            catch { return LocalState.None; }
        }

        private void OnBackupCheckToggled(BackupInfo b, bool on)
        {
            if (string.IsNullOrEmpty(_selectedAppId)) return;
            var key = Key(_selectedAppId, b.Id);
            if (on) _selectedBackups.Add(key); else _selectedBackups.Remove(key);
            SaveSelectedBackups();
            UpdateBackupsMeta();
            UpdateUiState();
        }

        private void OnAllBackupsCheckToggled(bool on)
        {
            var app = CurrentApp();
            if (app == null) return;
            if (!_backupsCache.TryGetValue(app.Id, out var list)) return;
            foreach (var b in list)
            {
                if (!IsReadyBackup(b)) continue;
                var key = Key(app.Id, b.Id);
                if (on) _selectedBackups.Add(key); else _selectedBackups.Remove(key);
            }
            SaveSelectedBackups();
            RenderBackups(list, app, true);
        }

        private void ClearAllBackupSelection()
        {
            if (_selectedBackups.Count == 0) return;
            var confirm = MessageBox.Show(this,
                $"Снять все галочки с {_selectedBackups.Count} копий?",
                "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            int n = _selectedBackups.Count;
            _selectedBackups.Clear();
            SaveSelectedBackups();
            Log($"Выбор копий сброшен (снято галочек: {n}).", LogLevel.Warn);

            var app = CurrentApp();
            if (app != null && _backupsCache.TryGetValue(app.Id, out var list))
                RenderBackups(list, app, true);
            UpdateUiState();
        }

        // ============================= Скачивание «свежих» =============================

        private string TypeFilterValue()
        {
            switch (_appsPanel.TypeFilter.SelectedIndex)
            {
                case 1: return "regular";
                case 2: return "manual";
                case 3: return "technical";
                default: return "any";
            }
        }

        private async Task DownloadLatestForCheckedAsync()
        {
            if (_busy) return;
            var checkedApps = GetCheckedApps();
            if (checkedApps.Count == 0)
            {
                MessageBox.Show(this, "Отметьте галочками базы в таблице «Базы».",
                    "Скачивание свежих копий", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            await DownloadLatestForAppsAsync(checkedApps, false);
        }

        /// <summary>Скачивание свежих копий для списка баз (single = одна база из контекстного меню).</summary>
        private async Task DownloadLatestForAppsAsync(IList<AppInfo> apps, bool single)
        {
            if (_busy || apps == null || apps.Count == 0) return;
            const string title = "Скачивание свежих копий";
            if (string.IsNullOrEmpty(_backupsDir))
            {
                MessageBox.Show(this, "Не выбрана папка для скачивания.",
                    title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            OneCApiClient client;
            try { client = EnsureClient(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var typeFilter = TypeFilterValue();
            var typeLabel = _appsPanel.TypeFilter.SelectedItem.ToLowerInvariant();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            SetBusy(true);
            try { Directory.CreateDirectory(_backupsDir); }
            catch (Exception ex)
            {
                _cts.Dispose(); _cts = null;
                SetBusy(false);
                MessageBox.Show(this, "Не удалось создать папку: " + ex.Message,
                    title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            int ok = 0, fail = 0, skipped = 0;
            int currentIndex = -1;
            int total = apps.Count;

            try
            {
                if (single)
                {
                    var a0 = apps[0];
                    string org0 = a0.CustomerName ?? "";
                    Log($"=== Скачивание свежей копии: {a0.Name}{(org0.Length > 0 ? " — " + org0 : "")} · тип: {typeLabel} ===", LogLevel.Head);
                }
                else
                {
                    Log($"=== Пакетное скачивание свежих копий: баз {total}, тип: {typeLabel} ===", LogLevel.Head);
                }

                for (int i = 0; i < total; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    currentIndex = i;
                    var app = apps[i];
                    string org = app.CustomerName ?? "";
                    string count = single ? "" : $"[{i + 1}/{total}]";

                    if (!single)
                        Log($"=== {count} {app.Name}{(org.Length > 0 ? " — " + org : "")} ===", LogLevel.Head);
                    _progress.ShowActive(count, app.Name, org, "Получение списка резервных копий…", 0, marquee: true);

                    List<BackupInfo> backups;
                    try
                    {
                        backups = await client.GetBackupsAsync(app.Id, ct);
                        _backupsCache[app.Id] = backups;
                        if (_selectedAppId == app.Id) RefreshBackupsView();
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        Log("  ✖ не удалось получить список: " + ex.Message);
                        fail++;
                        continue;
                    }

                    var latest = backups
                        .Where(b => IsReadyBackup(b) && !string.IsNullOrEmpty(b.Link))
                        .Where(b => typeFilter == "any" || string.Equals(b.BackupType, typeFilter, StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(b => b.Date)
                        .FirstOrDefault();

                    if (latest == null)
                    {
                        Log("  ⚠ нет подходящих готовых копий");
                        fail++;
                        continue;
                    }

                    Log($"  → выбрана: {latest.Date.ToLocalTime():dd.MM.yyyy HH:mm} · {BackupTypeLabel(latest.BackupType)} · {BackupsTable.FormatSize(latest.Size)}");

                    var result = await DownloadOneBackupAsync(client, app, latest, count, i, total, ct);
                    switch (result)
                    {
                        case DownloadResult.Success: ok++; break;
                        case DownloadResult.Skipped: skipped++; break;
                        case DownloadResult.Failed: fail++; break;
                    }
                }

                _progress.ShowDone(
                    $"Готово: скачано {ok}, уже было {skipped}" + (fail > 0 ? $", ошибок {fail}" : ""),
                    $"Обработано файлов: {total} · {(single ? "свежая копия базы" : "свежие копии отмеченных баз")} · {DateTime.Now:HH:mm:ss}");
                Log($"Готово. Скачано: {ok}, уже было: {skipped}, ошибок: {fail}.", LogLevel.Ok);
            }
            catch (OperationCanceledException)
            {
                Log("--- Прервано пользователем ---", LogLevel.Head);
                _progress.ShowStopped("Загрузка прервана",
                    $"Успели скачать: {ok} · уже было: {skipped} · осталось в очереди: {total - Math.Max(0, currentIndex)}");
            }
            catch (Exception ex)
            {
                Log("✖ " + ex.Message);
                _progress.ShowStopped("Ошибка загрузки", ex.Message);
            }
            finally
            {
                _cts?.Dispose(); _cts = null;
                SetBusy(false);
                RefreshBackupsIfSelected();
            }
        }

        // ============================= Скачивание отмеченных =============================

        private async Task DownloadSelectedBackupsAsync()
        {
            if (_busy) return;
            if (_selectedBackups.Count == 0)
            {
                MessageBox.Show(this,
                    "Ни одна копия не отмечена. Поставьте галочки в таблице «Резервные копии» (можно у разных баз).",
                    "Скачивание отмеченных копий", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (string.IsNullOrEmpty(_backupsDir))
            {
                MessageBox.Show(this, "Не выбрана папка для скачивания.",
                    "Скачивание отмеченных копий", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            OneCApiClient client;
            try { client = EnsureClient(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Скачивание отмеченных копий", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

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
                MessageBox.Show(this, "Не удалось разобрать список отмеченных копий.",
                    "Скачивание отмеченных копий", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            SetBusy(true);
            try { Directory.CreateDirectory(_backupsDir); }
            catch (Exception ex)
            {
                _cts.Dispose(); _cts = null;
                SetBusy(false);
                MessageBox.Show(this, "Не удалось создать папку: " + ex.Message,
                    "Скачивание отмеченных копий", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            int ok = 0, fail = 0, skipped = 0, stale = 0;
            int currentIndex = -1;
            var toDownload = new List<(AppInfo app, BackupInfo backup)>();
            bool queueReady = false;

            try
            {
                Log($"=== Пакетное скачивание: отмечено {_selectedBackups.Count} копий, баз: {byApp.Count} ===", LogLevel.Head);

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

                    _progress.ShowActive("", "Подготовка очереди", app.Name,
                        $"Обновляю список копий: база {g} из {byApp.Count}…", 0, marquee: true);

                    List<BackupInfo> fresh;
                    try
                    {
                        Log($"[{g}/{byApp.Count}] {app.Name}: обновляю список…");
                        fresh = await client.GetBackupsAsync(app.Id, ct);
                        _backupsCache[app.Id] = fresh;
                        if (_selectedAppId == app.Id) RefreshBackupsView(true);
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
                        if (!IsReadyBackup(b) || string.IsNullOrEmpty(b.Link)) { stale++; continue; }
                        toDownload.Add((app, b));
                    }
                }

                toDownload = toDownload
                    .OrderBy(x => x.app.CustomerName ?? "", StringComparer.OrdinalIgnoreCase)
                    .ThenBy(x => x.app.Name ?? "", StringComparer.OrdinalIgnoreCase)
                    .ThenBy(x => x.backup.Date)
                    .ToList();
                queueReady = true;

                Log($"--- К скачиванию: {toDownload.Count} (устаревших/недоступных: {stale}) ---", LogLevel.Head);

                if (toDownload.Count == 0)
                {
                    _progress.ShowDone("Готово: скачивать нечего",
                        $"Устаревших или недоступных копий: {stale} · {DateTime.Now:HH:mm:ss}");
                    Log($"Готово. Скачано: 0, уже было: 0, ошибок: 0, устаревших: {stale}.", LogLevel.Ok);
                    return;
                }

                int total = toDownload.Count;
                for (int i = 0; i < total; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    currentIndex = i;
                    var (app, backup) = toDownload[i];
                    string org = app.CustomerName ?? "";
                    string count = $"[{i + 1}/{total}]";

                    Log($"=== {count} {app.Name}{(org.Length > 0 ? " — " + org : "")} | " +
                        $"{backup.Date.ToLocalTime():dd.MM.yyyy HH:mm:ss} | " +
                        $"{BackupTypeLabel(backup.BackupType)} | {BackupsTable.FormatSize(backup.Size)} ===", LogLevel.Head);

                    var result = await DownloadOneBackupAsync(client, app, backup, count, i, total, ct);
                    switch (result)
                    {
                        case DownloadResult.Success: ok++; break;
                        case DownloadResult.Skipped: skipped++; break;
                        case DownloadResult.Failed: fail++; break;
                    }
                }

                _progress.ShowDone(
                    $"Готово: скачано {ok}, уже было {skipped}"
                    + (fail > 0 ? $", ошибок {fail}" : "")
                    + (stale > 0 ? $", устаревших {stale}" : ""),
                    $"Обработано файлов: {total} · выборочные копии · {DateTime.Now:HH:mm:ss}");
                Log($"Готово. Скачано: {ok}, уже было: {skipped}, ошибок: {fail}, устаревших: {stale}.", LogLevel.Ok);
            }
            catch (OperationCanceledException)
            {
                Log("--- Прервано пользователем ---", LogLevel.Head);
                if (!queueReady)
                    _progress.ShowStopped("Загрузка прервана", "Нажмите «Скачать отмеченные», чтобы запустить заново");
                else
                    _progress.ShowStopped("Загрузка прервана",
                        $"Успели скачать: {ok} · уже было: {skipped} · осталось в очереди: {toDownload.Count - Math.Max(0, currentIndex)}");
            }
            catch (Exception ex)
            {
                Log("✖ " + ex.Message);
                _progress.ShowStopped("Ошибка загрузки", ex.Message);
            }
            finally
            {
                _cts?.Dispose(); _cts = null;
                SetBusy(false);
                RefreshBackupsIfSelected();
            }
        }

        // ============================= Одна копия =============================

        private enum DownloadResult { Success, Skipped, Failed }

        private async Task<DownloadResult> DownloadOneBackupAsync(
            OneCApiClient client, AppInfo app, BackupInfo backup, string countText,
            int queueIndex, int queueTotal, CancellationToken ct)
        {
            var rawName = GetFilenameFromUrl(backup.Link, backup.Id);
            var filename = BuildLocalFilename(app, rawName);
            var finalPath = Path.Combine(_backupsDir, filename);
            var tmpPath = finalPath + ".part";
            string org = app.CustomerName ?? "";
            string fileSub = $"Файл {queueIndex + 1} из {queueTotal}";

            if (File.Exists(finalPath))
            {
                var localSize = new FileInfo(finalPath).Length;
                if (IsLocalFileComplete(backup, localSize))
                {
                    RememberDownloadedSize(backup, localSize);
                    _progress.ShowActive(countText, app.Name, org,
                        $"{fileSub} · {BackupsTable.FormatSize(localSize)} · уже есть локально", 100);
                    Log($"  ⏭ уже есть: {filename} ({BackupsTable.FormatSize(localSize)})");
                    return DownloadResult.Skipped;
                }
                long expected;
                string detail = !string.IsNullOrEmpty(backup.Id)
                                && _downloadedSizes.TryGetValue(backup.Id, out expected) && expected > 0
                    ? $"{BackupsTable.FormatSize(localSize)} ≠ {BackupsTable.FormatSize(expected)}"
                    : BackupsTable.FormatSize(localSize);
                Log($"  ⚠ размер не совпадает ({detail}), перекачиваю");
            }

            _progress.ShowActive(countText, app.Name, org, $"{fileSub} · загрузка…", 0, marquee: true);

            bool downloaded = false;
            for (int attempt = 1; attempt <= DownloadMaxAttempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var prog = new Progress<DownloadProgress>(p =>
                    {
                        string sub;
                        if (p.Total > 0)
                        {
                            string tail;
                            if (p.Bytes >= p.Total) tail = "завершение…";
                            else if (p.Remaining.HasValue) tail = "осталось " + FormatEta(p.Remaining);
                            else tail = "расчёт оставшегося времени…";
                            sub = $"{fileSub} · {BackupsTable.FormatSize(p.Bytes)} из {BackupsTable.FormatSize(p.Total)} · {tail}";
                        }
                        else
                        {
                            sub = $"{fileSub} · {BackupsTable.FormatSize(p.Bytes)} · осталось неизвестно";
                        }
                        _progress.UpdateProgress(p.Percent < 0 ? 0 : p.Percent, sub);
                    });

                    await client.DownloadToFileAsync(backup.Link, tmpPath, prog, ct);
                    downloaded = true;
                    break;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    TryDelete(tmpPath);
                    throw;
                }
                catch (Exception ex)
                {
                    bool transient = IsTransientDownloadError(ex);
                    if (attempt >= DownloadMaxAttempts || !transient)
                    {
                        if (!transient) TryDelete(tmpPath);
                        Log("  ✖ ошибка скачивания: " + ex.Message
                            + (transient ? " (частично скачанный файл сохранён — при следующей попытке загрузка продолжится)" : ""));
                        return DownloadResult.Failed;
                    }

                    int delayMs = GetDownloadRetryDelayMs(attempt);
                    Log($"  ↻ попытка {attempt}/{DownloadMaxAttempts} не удалась: {ex.Message}. Повтор через {delayMs / 1000} с…");
                    _progress.ShowActive(countText, app.Name, org,
                        $"{fileSub} · повтор {attempt + 1}/{DownloadMaxAttempts} через {delayMs / 1000} с…", 0, marquee: true);
                    try
                    {
                        await Task.Delay(delayMs, ct);
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        TryDelete(tmpPath);
                        throw;
                    }
                    _progress.ShowActive(countText, app.Name, org, $"{fileSub} · загрузка…", 0, marquee: true);
                }
            }

            if (!downloaded)
            {
                TryDelete(tmpPath);
                return DownloadResult.Failed;
            }

            try
            {
                string expectedHash = NormalizeSha256(backup.HashSum);
                if (!string.IsNullOrWhiteSpace(backup.HashSum) && expectedHash.Length == 0)
                    Log("  ⚠ API вернул хеш неизвестного формата — проверка SHA-256 пропущена");

                if (expectedHash.Length > 0)
                {
                    _progress.ShowActive(countText, app.Name, org, $"{fileSub} · проверка SHA-256…", 0, marquee: true);
                    string actualHash = await ComputeSha256Async(tmpPath, ct);
                    if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                    {
                        TryDelete(tmpPath);
                        Log("  ✖ контрольная сумма SHA-256 не совпадает — файл повреждён, загрузка отменена");
                        return DownloadResult.Failed;
                    }
                    Log("  ✔ SHA-256 совпадает");
                }

                if (File.Exists(finalPath)) File.Delete(finalPath);
                File.Move(tmpPath, finalPath);
                RememberDownloadedSize(backup, new FileInfo(finalPath).Length);

                Log("  ✔ скачано: " + filename);
                return DownloadResult.Success;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                TryDelete(tmpPath);
                throw;
            }
            catch (Exception ex)
            {
                Log("  ✖ не удалось сохранить файл: " + ex.Message);
                return DownloadResult.Failed;
            }
        }

        // ============================= Повторы, ETA, проверка целостности =============================

        private const int DownloadMaxAttempts = 5;
        private static readonly int[] DownloadRetryDelayMs = { 2000, 5000, 15000, 30000 };

        private static bool IsTransientDownloadError(Exception ex)
        {
            var http = ex as OneCApiHttpException;
            if (http != null)
            {
                int code = http.StatusCode;
                return code == 408 || code == 425 || code == 429 || code >= 500;
            }
            if (ex is TimeoutException || ex is TaskCanceledException) return true;
            return ex is System.Net.Http.HttpRequestException
                || ex is IOException
                || ex is System.Net.WebException
                || ex is System.Net.Sockets.SocketException;
        }

        private static int GetDownloadRetryDelayMs(int failedAttempt)
        {
            int i = Math.Min(Math.Max(0, failedAttempt - 1), DownloadRetryDelayMs.Length - 1);
            return DownloadRetryDelayMs[i];
        }

        private static string FormatEta(TimeSpan? remaining)
        {
            if (!remaining.HasValue) return "оценка…";
            double totalSeconds = remaining.Value.TotalSeconds;
            if (double.IsNaN(totalSeconds) || double.IsInfinity(totalSeconds) || totalSeconds < 0) return "оценка…";

            long sec = (long)Math.Ceiling(totalSeconds);
            if (sec <= 0) return "0 с";
            if (sec < 60) return sec + " с";

            long min = sec / 60, s = sec % 60;
            if (min < 60) return s > 0 ? $"{min} мин {s} с" : $"{min} мин";

            long h = min / 60; min %= 60;
            if (h < 24) return min > 0 ? $"{h} ч {min} мин" : $"{h} ч";

            long d = h / 24; h %= 24;
            return h > 0 ? $"{d} д {h} ч" : $"{d} д";
        }

        private static string NormalizeSha256(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            string t = s.Trim();
            if (t.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) t = t.Substring(7).Trim();
            t = t.Replace("-", "").Replace(" ", "").Replace(":", "");
            if (t.Length != 64) return "";
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return "";
            }
            return t.ToLowerInvariant();
        }

        private static async Task<string> ComputeSha256Async(string path, CancellationToken ct)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, useAsync: true))
            {
                var buffer = new byte[1 << 20];
                int read;
                while ((read = await fs.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    sha.TransformBlock(buffer, 0, read, null, 0);
                }
                sha.TransformFinalBlock(new byte[0], 0, 0);
                return BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
            }
        }

        // ============================= Контекстное меню базы =============================

        private void OnAppsContextRequested(AppInfo app, Point screenPoint)
        {
            if (app == null) return;
            bool isChecked = !string.IsNullOrEmpty(app.Id) && _checkedApps.Contains(app.Id);
            bool hasOrg = !string.IsNullOrWhiteSpace(app.CustomerName);

            var items = new List<UiMenuItem>
            {
                new UiMenuItem("Открыть резервные копии", Glyph.ChevronRight, async () => await SelectAppAsync(app)) { Bold = true },
                new UiMenuItem("Скачать свежую копию", Glyph.Download, async () => await DownloadLatestForAppsAsync(new List<AppInfo> { app }, true), !_busy)
                {
                    Shortcut = _appsPanel.TypeFilter.SelectedItem
                },
                new UiMenuItem(isChecked ? "Снять отметку" : "Отметить галочкой", Glyph.Check, () => OnAppCheckToggled(app, !isChecked)),
                UiMenuItem.Sep(),
                new UiMenuItem("Обновить список копий", Glyph.Refresh, async () => await ReloadBackupsForAppAsync(app), !_busy),
                new UiMenuItem("Найти все базы организации", Glyph.Search, () => FindAppsOfOrganization(app), hasOrg),
                UiMenuItem.Sep(),
                new UiMenuItem("Информация о базе…", Glyph.Info, () => ShowAppInfo(app)),
                new UiMenuItem("Открыть папку загрузок", Glyph.Folder, OpenBackupsFolder),
                UiMenuItem.Sep(),
                new UiMenuItem("Копировать ID базы", Glyph.Copy, () => CopyToClipboard(app.Id, "ID базы"), !string.IsNullOrEmpty(app.Id)),
                new UiMenuItem("Копировать название базы", Glyph.Copy, () => CopyToClipboard(app.Name, "название базы"), !string.IsNullOrEmpty(app.Name)),
                new UiMenuItem("Копировать реквизиты", Glyph.Copy, () => CopyToClipboard(BuildAppDetailsText(app), "реквизиты базы"))
            };
            UiContextMenu.Show(_appsPanel.Table, screenPoint, items);
        }

        private void FindAppsOfOrganization(AppInfo app)
        {
            string org = (app.CustomerName ?? "").Trim();
            if (org.Length == 0) return;
            if (_tab != 0) _tabs.SelectedIndex = 0;
            _search.Query = org;
            _search.FocusSearch();
            Log($"Поиск баз организации: {org}");
        }

        private CustomerInfo GetCustomer(AppInfo app)
        {
            CustomerInfo customer = null;
            if (app != null && !string.IsNullOrEmpty(app.CustomerId))
                _customers.TryGetValue(app.CustomerId, out customer);
            return customer;
        }

        private static string AppStatusLabel(string status)
        {
            string st = status ?? "";
            if (string.Equals(st, "active", StringComparison.OrdinalIgnoreCase)) return "Активна";
            if (string.Equals(st, "suspended", StringComparison.OrdinalIgnoreCase)) return "Приостановлена";
            return st.Length > 0 ? st : "—";
        }

        private static string Dash(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "—" : s.Trim();
        }

        private string BuildAppDetailsText(AppInfo app)
        {
            if (app == null) return "";
            CustomerInfo customer = GetCustomer(app);
            string org = !string.IsNullOrWhiteSpace(app.CustomerName) ? app.CustomerName : (customer != null ? customer.Name : "");
            string inn = !string.IsNullOrWhiteSpace(app.CustomerInn) ? app.CustomerInn : (customer != null ? customer.Inn : "");
            string kpp = customer != null ? customer.Kpp : "";

            var contacts = new List<string>();
            if (customer != null)
            {
                if (!string.IsNullOrWhiteSpace(customer.Email)) contacts.Add(customer.Email.Trim());
                if (!string.IsNullOrWhiteSpace(customer.Phone)) contacts.Add(customer.Phone.Trim());
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("База: " + Dash(app.Name));
            sb.AppendLine("Организация: " + Dash(org));
            sb.AppendLine("ИНН: " + Dash(inn));
            if (!string.IsNullOrWhiteSpace(kpp)) sb.AppendLine("КПП: " + kpp.Trim());
            if (contacts.Count > 0) sb.AppendLine("Контакты: " + string.Join(", ", contacts));
            sb.AppendLine("Конфигурация: " + Dash(app.ConfigurationName));
            sb.AppendLine("Статус: " + AppStatusLabel(app.Status));
            sb.AppendLine("ID базы: " + Dash(app.Id));
            sb.AppendLine("ID организации: " + Dash(app.CustomerId));
            return sb.ToString().TrimEnd();
        }

        private void CopyToClipboard(string text, string what)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                Clipboard.SetText(text);
                Log($"Скопировано в буфер обмена: {what}.");
            }
            catch (Exception ex)
            {
                Log("⚠ не удалось скопировать в буфер обмена: " + ex.Message);
                MessageBox.Show(this, "Не удалось скопировать в буфер обмена: " + ex.Message,
                    "Буфер обмена", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowAppInfo(AppInfo app)
        {
            if (app == null) return;
            CustomerInfo customer = GetCustomer(app);
            bool loaded = _backupsCache.TryGetValue(app.Id, out var list);
            int total = loaded ? list.Count : 0;
            int ready = 0;
            BackupInfo lastReady = null, lastAny = null;
            if (loaded)
            {
                foreach (var b in list)
                {
                    if (IsReadyBackup(b)) ready++;
                    if (lastAny == null || b.Date > lastAny.Date) lastAny = b;
                    if (IsReadyBackup(b) && !string.IsNullOrEmpty(b.Link) && (lastReady == null || b.Date > lastReady.Date))
                        lastReady = b;
                }
            }
            BackupInfo last = lastReady ?? lastAny;
            using (var dlg = new AppInfoDialog(app, customer, last, total, ready, loaded,
                       () => CopyToClipboard(BuildAppDetailsText(app), "реквизиты базы")))
            {
                dlg.ShowDialog(this);
            }
        }

        // ============================= Состояние интерфейса =============================

        private void SetBusy(bool busy)
        {
            _busy = busy;
            UseWaitCursor = busy;
            UpdateUiState();
        }

        private static void SetButtonCaption(UiButton b, string text, int height)
        {
            if (b.Text == text) return;
            b.Text = text;
            b.FitWidth(14, 0, height);
        }

        private void UpdateUiState()
        {
            if (_appsPanel == null) return;

            int checkedApps = CountCheckedApps();
            int selectedBackups = _selectedBackups.Count;
            bool hasApp = CurrentApp() != null;

            _sidebar.LoadAppsBtn.Enabled = !_busy;
            _reloadAppsBtn.Enabled = !_busy;
            _sidebar.TokenBox.SetInputEnabled(!_busy);
            _sidebar.ChangeFolderBtn.Enabled = !_busy;
            _sidebar.ThemeBtn.Enabled = true;
            _sidebar.OpenFolderLink.Enabled = true;

            _appsPanel.TypeFilter.Enabled = !_busy;
            _appsPanel.DownloadBtn.Enabled = !_busy && checkedApps > 0;
            SetButtonCaption(_appsPanel.DownloadBtn, $"Скачать свежие ({checkedApps})", 36);

            _backupsPanel.DownloadBtn.Enabled = !_busy && selectedBackups > 0;
            SetButtonCaption(_backupsPanel.DownloadBtn, $"Скачать отмеченные ({selectedBackups})", 36);
            _backupsPanel.ReloadBtn.Enabled = !_busy && hasApp;
            _backupsPanel.ClearBtn.Enabled = !_busy && selectedBackups > 0;

            _appsPanel.Table.Busy = _busy;
            _backupsPanel.Table.Busy = _busy;
            _progress.CancelBtn.Enabled = _cts != null;

            _sidebar.SetStats(_apps.Count, checkedApps, selectedBackups);

            int oldTabW = _tabs.Width;
            _tabs.SetCount(0, _apps.Count);
            _tabs.SetCount(1, checkedApps);
            if (_tabs.Width != oldTabW) LayoutUi();

            _tip.SetToolTip(_appsPanel.DownloadBtn, checkedApps == 0
                ? "Сначала отметьте галочками нужные базы в таблице"
                : "Скачать самую свежую готовую копию для каждой отмеченной базы");
            _tip.SetToolTip(_backupsPanel.DownloadBtn, selectedBackups == 0
                ? "Отметьте нужные копии в таблице ниже"
                : "Скачать все отмеченные копии одной очередью");
            _tip.SetToolTip(_backupsPanel.ClearBtn, selectedBackups == 0
                ? "Нет отмеченных копий"
                : $"Снять все отмеченные копии ({selectedBackups})");
            _tip.SetToolTip(_backupsPanel.ReloadBtn, "Заново получить список резервных копий выбранной базы");
        }

        private static LogLevel DetectLevel(string msg)
        {
            string t = (msg ?? "").TrimStart();
            if (t.StartsWith("✖")) return LogLevel.Error;
            if (t.StartsWith("⚠") || t.StartsWith("⏭")) return LogLevel.Warn;
            if (t.StartsWith("✔")) return LogLevel.Ok;
            if (t.StartsWith("===") || t.StartsWith("---")) return LogLevel.Head;
            return LogLevel.Info;
        }

        private void Log(string msg, LogLevel? level = null)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, LogLevel?>(Log), msg, level); } catch { }
                return;
            }
            if (IsDisposed || _log == null) return;
            _log.Append(msg, level ?? DetectLevel(msg));
        }

        // ============================= Вспомогательное =============================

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
                var token = _sidebar.TokenBox.Text.Trim();
                if (!string.IsNullOrEmpty(token)
                    && (!_tokenSaved || !IsTokenFileCurrent(token)))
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
