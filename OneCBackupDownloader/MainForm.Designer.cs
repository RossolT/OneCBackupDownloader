namespace OneCBackupDownloader
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        // --- Верх ---
        private System.Windows.Forms.TableLayoutPanel topPanel;
        private System.Windows.Forms.Label tokenLabel;
        private System.Windows.Forms.TextBox _tokenBox;
        private System.Windows.Forms.Button _showTokenBtn;
        private System.Windows.Forms.Button _loadAppsBtn;

        // --- Сплит ---
        private System.Windows.Forms.SplitContainer mainSplit;

        // --- Левая часть (базы) ---
        private System.Windows.Forms.TableLayoutPanel appsLayout;
        private System.Windows.Forms.TableLayoutPanel appsHeaderPanel;
        private System.Windows.Forms.Label appsTitleLabel;
        private System.Windows.Forms.Button _downloadLatestBtn;
        private System.Windows.Forms.ListView _appsList;
        private System.Windows.Forms.TableLayoutPanel appsFooterPanel;
        private System.Windows.Forms.Label typeLabel;
        private System.Windows.Forms.ComboBox _typeFilter;

        // --- Правая часть (бэкапы) ---
        private System.Windows.Forms.TableLayoutPanel backupsLayout;
        private System.Windows.Forms.TableLayoutPanel backupsHeaderPanel;
        private System.Windows.Forms.Label backupsTitleLabel;
        private System.Windows.Forms.Button _downloadSelectedBtn;
        private System.Windows.Forms.ListView _backupsList;
        private System.Windows.Forms.TableLayoutPanel backupsFooterPanel;
        private System.Windows.Forms.Button _reloadBackupsBtn;
        private System.Windows.Forms.Button _clearSelectionBtn;

        // --- Прогресс ---
        private System.Windows.Forms.TableLayoutPanel progressPanel;
        private System.Windows.Forms.Label _statusLabel;
        private System.Windows.Forms.Label _progressLabel;
        private System.Windows.Forms.Button _cancelBtn;
        private System.Windows.Forms.ProgressBar _progress;

        // --- Лог ---
        private System.Windows.Forms.TableLayoutPanel logHeaderPanel;
        private System.Windows.Forms.Label logTitleLabel;
        private System.Windows.Forms.Button _clearLogBtn;
        private System.Windows.Forms.TextBox _logBox;

        // --- Футер ---
        private System.Windows.Forms.TableLayoutPanel footerPanel;
        private System.Windows.Forms.Label _folderLabel;
        private System.Windows.Forms.Button _changeFolderBtn;
        private System.Windows.Forms.Button _openFolderBtn;

        // --- Корень ---
        private System.Windows.Forms.TableLayoutPanel rootLayout;

        // --- Колонки баз ---
        private System.Windows.Forms.ColumnHeader colAppCustomer;
        private System.Windows.Forms.ColumnHeader colAppInn;
        private System.Windows.Forms.ColumnHeader colAppName;
        private System.Windows.Forms.ColumnHeader colAppConfig;
        private System.Windows.Forms.ColumnHeader colAppStatus;
        private System.Windows.Forms.ColumnHeader colAppId;

        // --- Колонки бэкапов ---
        private System.Windows.Forms.ColumnHeader colDate;
        private System.Windows.Forms.ColumnHeader colType;
        private System.Windows.Forms.ColumnHeader colSize;
        private System.Windows.Forms.ColumnHeader colStatus;
        private System.Windows.Forms.ColumnHeader colLocal;
        private System.Windows.Forms.ColumnHeader colHash;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.rootLayout = new System.Windows.Forms.TableLayoutPanel();
            this.topPanel = new System.Windows.Forms.TableLayoutPanel();
            this.tokenLabel = new System.Windows.Forms.Label();
            this._tokenBox = new System.Windows.Forms.TextBox();
            this._showTokenBtn = new System.Windows.Forms.Button();
            this._loadAppsBtn = new System.Windows.Forms.Button();
            this.mainSplit = new System.Windows.Forms.SplitContainer();
            this.appsLayout = new System.Windows.Forms.TableLayoutPanel();
            this.appsHeaderPanel = new System.Windows.Forms.TableLayoutPanel();
            this.appsTitleLabel = new System.Windows.Forms.Label();
            this._downloadLatestBtn = new System.Windows.Forms.Button();
            this._appsList = new System.Windows.Forms.ListView();
            this.colAppCustomer = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colAppInn = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colAppName = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colAppConfig = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colAppStatus = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colAppId = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.appsFooterPanel = new System.Windows.Forms.TableLayoutPanel();
            this.typeLabel = new System.Windows.Forms.Label();
            this._typeFilter = new System.Windows.Forms.ComboBox();
            this.backupsLayout = new System.Windows.Forms.TableLayoutPanel();
            this.backupsHeaderPanel = new System.Windows.Forms.TableLayoutPanel();
            this.backupsTitleLabel = new System.Windows.Forms.Label();
            this._downloadSelectedBtn = new System.Windows.Forms.Button();
            this._backupsList = new System.Windows.Forms.ListView();
            this.colDate = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colType = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colSize = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colStatus = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colLocal = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colHash = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.backupsFooterPanel = new System.Windows.Forms.TableLayoutPanel();
            this._reloadBackupsBtn = new System.Windows.Forms.Button();
            this._clearSelectionBtn = new System.Windows.Forms.Button();
            this.progressPanel = new System.Windows.Forms.TableLayoutPanel();
            this._statusLabel = new System.Windows.Forms.Label();
            this._progressLabel = new System.Windows.Forms.Label();
            this._cancelBtn = new System.Windows.Forms.Button();
            this._progress = new System.Windows.Forms.ProgressBar();
            this.logHeaderPanel = new System.Windows.Forms.TableLayoutPanel();
            this.logTitleLabel = new System.Windows.Forms.Label();
            this._clearLogBtn = new System.Windows.Forms.Button();
            this._logBox = new System.Windows.Forms.TextBox();
            this.footerPanel = new System.Windows.Forms.TableLayoutPanel();
            this._folderLabel = new System.Windows.Forms.Label();
            this._changeFolderBtn = new System.Windows.Forms.Button();
            this._openFolderBtn = new System.Windows.Forms.Button();
            this.rootLayout.SuspendLayout();
            this.topPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.mainSplit)).BeginInit();
            this.mainSplit.Panel1.SuspendLayout();
            this.mainSplit.Panel2.SuspendLayout();
            this.mainSplit.SuspendLayout();
            this.appsLayout.SuspendLayout();
            this.appsHeaderPanel.SuspendLayout();
            this.appsFooterPanel.SuspendLayout();
            this.backupsLayout.SuspendLayout();
            this.backupsHeaderPanel.SuspendLayout();
            this.backupsFooterPanel.SuspendLayout();
            this.progressPanel.SuspendLayout();
            this.logHeaderPanel.SuspendLayout();
            this.footerPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // rootLayout
            // 
            this.rootLayout.ColumnCount = 1;
            this.rootLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.Controls.Add(this.topPanel, 0, 0);
            this.rootLayout.Controls.Add(this.mainSplit, 0, 1);
            this.rootLayout.Controls.Add(this.progressPanel, 0, 2);
            this.rootLayout.Controls.Add(this._progress, 0, 3);
            this.rootLayout.Controls.Add(this.logHeaderPanel, 0, 4);
            this.rootLayout.Controls.Add(this._logBox, 0, 5);
            this.rootLayout.Controls.Add(this.footerPanel, 0, 6);
            this.rootLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rootLayout.Location = new System.Drawing.Point(0, 0);
            this.rootLayout.Name = "rootLayout";
            this.rootLayout.Padding = new System.Windows.Forms.Padding(6);
            this.rootLayout.RowCount = 7;
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 160F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.rootLayout.Size = new System.Drawing.Size(1300, 900);
            this.rootLayout.TabIndex = 0;
            // 
            // topPanel
            // 
            this.topPanel.ColumnCount = 4;
            this.topPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 60F));
            this.topPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.topPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.topPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 220F));
            this.topPanel.Controls.Add(this.tokenLabel, 0, 0);
            this.topPanel.Controls.Add(this._tokenBox, 1, 0);
            this.topPanel.Controls.Add(this._showTokenBtn, 2, 0);
            this.topPanel.Controls.Add(this._loadAppsBtn, 3, 0);
            this.topPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.topPanel.Location = new System.Drawing.Point(6, 6);
            this.topPanel.Margin = new System.Windows.Forms.Padding(0);
            this.topPanel.Name = "topPanel";
            this.topPanel.RowCount = 1;
            this.topPanel.Size = new System.Drawing.Size(1288, 42);
            this.topPanel.TabIndex = 0;
            // 
            // tokenLabel
            // 
            this.tokenLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tokenLabel.Location = new System.Drawing.Point(3, 0);
            this.tokenLabel.Name = "tokenLabel";
            this.tokenLabel.Size = new System.Drawing.Size(54, 42);
            this.tokenLabel.TabIndex = 0;
            this.tokenLabel.Text = "Токен:";
            this.tokenLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _tokenBox
            // 
            this._tokenBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this._tokenBox.Location = new System.Drawing.Point(60, 8);
            this._tokenBox.Margin = new System.Windows.Forms.Padding(0, 8, 4, 8);
            this._tokenBox.Name = "_tokenBox";
            this._tokenBox.Size = new System.Drawing.Size(964, 23);
            this._tokenBox.TabIndex = 1;
            this._tokenBox.UseSystemPasswordChar = true;
            // 
            // _showTokenBtn
            // 
            this._showTokenBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._showTokenBtn.Location = new System.Drawing.Point(1028, 8);
            this._showTokenBtn.Margin = new System.Windows.Forms.Padding(0, 8, 6, 8);
            this._showTokenBtn.Name = "_showTokenBtn";
            this._showTokenBtn.Size = new System.Drawing.Size(34, 26);
            this._showTokenBtn.TabIndex = 2;
            this._showTokenBtn.Text = "◉";
            // 
            // _loadAppsBtn
            // 
            this._loadAppsBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._loadAppsBtn.Location = new System.Drawing.Point(1068, 7);
            this._loadAppsBtn.Margin = new System.Windows.Forms.Padding(0, 7, 0, 7);
            this._loadAppsBtn.Name = "_loadAppsBtn";
            this._loadAppsBtn.Size = new System.Drawing.Size(220, 28);
            this._loadAppsBtn.TabIndex = 3;
            this._loadAppsBtn.Text = "Обновить список баз";
            // 
            // mainSplit
            // 
            this.mainSplit.Dock = System.Windows.Forms.DockStyle.Fill;
            this.mainSplit.Location = new System.Drawing.Point(6, 48);
            this.mainSplit.Margin = new System.Windows.Forms.Padding(0);
            this.mainSplit.Name = "mainSplit";
            // 
            // mainSplit.Panel1
            // 
            this.mainSplit.Panel1.Controls.Add(this.appsLayout);
            this.mainSplit.Panel1MinSize = 150;
            // 
            // mainSplit.Panel2
            // 
            this.mainSplit.Panel2.Controls.Add(this.backupsLayout);
            this.mainSplit.Panel2MinSize = 150;
            this.mainSplit.Size = new System.Drawing.Size(1288, 558);
            this.mainSplit.SplitterDistance = 641;
            this.mainSplit.SplitterWidth = 6;
            this.mainSplit.TabIndex = 1;
            // 
            // appsLayout
            // 
            this.appsLayout.ColumnCount = 1;
            this.appsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.appsLayout.Controls.Add(this.appsHeaderPanel, 0, 0);
            this.appsLayout.Controls.Add(this._appsList, 0, 1);
            this.appsLayout.Controls.Add(this.appsFooterPanel, 0, 2);
            this.appsLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.appsLayout.Location = new System.Drawing.Point(0, 0);
            this.appsLayout.Margin = new System.Windows.Forms.Padding(0);
            this.appsLayout.Name = "appsLayout";
            this.appsLayout.RowCount = 3;
            this.appsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.appsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.appsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.appsLayout.Size = new System.Drawing.Size(641, 558);
            this.appsLayout.TabIndex = 0;
            // 
            // appsHeaderPanel
            // 
            this.appsHeaderPanel.ColumnCount = 2;
            this.appsHeaderPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.appsHeaderPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 220F));
            this.appsHeaderPanel.Controls.Add(this.appsTitleLabel, 0, 0);
            this.appsHeaderPanel.Controls.Add(this._downloadLatestBtn, 1, 0);
            this.appsHeaderPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.appsHeaderPanel.Location = new System.Drawing.Point(0, 0);
            this.appsHeaderPanel.Margin = new System.Windows.Forms.Padding(0);
            this.appsHeaderPanel.Name = "appsHeaderPanel";
            this.appsHeaderPanel.RowCount = 1;
            this.appsHeaderPanel.Size = new System.Drawing.Size(641, 40);
            this.appsHeaderPanel.TabIndex = 0;
            // 
            // appsTitleLabel
            // 
            this.appsTitleLabel.AutoEllipsis = true;
            this.appsTitleLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.appsTitleLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.appsTitleLabel.Location = new System.Drawing.Point(3, 0);
            this.appsTitleLabel.Name = "appsTitleLabel";
            this.appsTitleLabel.Size = new System.Drawing.Size(415, 40);
            this.appsTitleLabel.TabIndex = 0;
            this.appsTitleLabel.Text = "Базы  (галочка = скачивать свежие,  клик по строке = показать копии)";
            this.appsTitleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _downloadLatestBtn
            // 
            this._downloadLatestBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._downloadLatestBtn.Location = new System.Drawing.Point(425, 6);
            this._downloadLatestBtn.Margin = new System.Windows.Forms.Padding(4, 6, 0, 6);
            this._downloadLatestBtn.Name = "_downloadLatestBtn";
            this._downloadLatestBtn.Size = new System.Drawing.Size(216, 28);
            this._downloadLatestBtn.TabIndex = 1;
            this._downloadLatestBtn.Text = "Скачать свежие";
            // 
            // _appsList
            // 
            this._appsList.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._appsList.CheckBoxes = true;
            this._appsList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.colAppCustomer,
            this.colAppInn,
            this.colAppName,
            this.colAppConfig,
            this.colAppStatus,
            this.colAppId});
            this._appsList.Dock = System.Windows.Forms.DockStyle.Fill;
            this._appsList.FullRowSelect = true;
            this._appsList.HideSelection = false;
            this._appsList.Location = new System.Drawing.Point(0, 40);
            this._appsList.Margin = new System.Windows.Forms.Padding(0);
            this._appsList.MultiSelect = false;
            this._appsList.Name = "_appsList";
            this._appsList.Size = new System.Drawing.Size(641, 478);
            this._appsList.TabIndex = 1;
            this._appsList.UseCompatibleStateImageBehavior = false;
            this._appsList.View = System.Windows.Forms.View.Details;
            // 
            // colAppCustomer
            // 
            this.colAppCustomer.Text = "Организация";
            this.colAppCustomer.Width = 200;
            // 
            // colAppInn
            // 
            this.colAppInn.Text = "ИНН";
            this.colAppInn.Width = 100;
            // 
            // colAppName
            // 
            this.colAppName.Text = "Название базы";
            this.colAppName.Width = 220;
            // 
            // colAppConfig
            // 
            this.colAppConfig.Text = "Конфигурация";
            this.colAppConfig.Width = 150;
            // 
            // colAppStatus
            // 
            this.colAppStatus.Text = "Статус";
            this.colAppStatus.Width = 80;
            // 
            // colAppId
            // 
            this.colAppId.Text = "ID";
            this.colAppId.Width = 240;
            // 
            // appsFooterPanel
            // 
            this.appsFooterPanel.ColumnCount = 3;
            this.appsFooterPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 80F));
            this.appsFooterPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 140F));
            this.appsFooterPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.appsFooterPanel.Controls.Add(this.typeLabel, 0, 0);
            this.appsFooterPanel.Controls.Add(this._typeFilter, 1, 0);
            this.appsFooterPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.appsFooterPanel.Location = new System.Drawing.Point(0, 518);
            this.appsFooterPanel.Margin = new System.Windows.Forms.Padding(0);
            this.appsFooterPanel.Name = "appsFooterPanel";
            this.appsFooterPanel.RowCount = 1;
            this.appsFooterPanel.Size = new System.Drawing.Size(641, 40);
            this.appsFooterPanel.TabIndex = 2;
            // 
            // typeLabel
            // 
            this.typeLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.typeLabel.Location = new System.Drawing.Point(0, 0);
            this.typeLabel.Margin = new System.Windows.Forms.Padding(0);
            this.typeLabel.Name = "typeLabel";
            this.typeLabel.Size = new System.Drawing.Size(80, 40);
            this.typeLabel.TabIndex = 0;
            this.typeLabel.Text = "Тип копии:";
            this.typeLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _typeFilter
            // 
            this._typeFilter.Dock = System.Windows.Forms.DockStyle.Fill;
            this._typeFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._typeFilter.Location = new System.Drawing.Point(80, 8);
            this._typeFilter.Margin = new System.Windows.Forms.Padding(0, 8, 0, 8);
            this._typeFilter.Name = "_typeFilter";
            this._typeFilter.Size = new System.Drawing.Size(140, 23);
            this._typeFilter.TabIndex = 1;
            // 
            // backupsLayout
            // 
            this.backupsLayout.ColumnCount = 1;
            this.backupsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.backupsLayout.Controls.Add(this.backupsHeaderPanel, 0, 0);
            this.backupsLayout.Controls.Add(this._backupsList, 0, 1);
            this.backupsLayout.Controls.Add(this.backupsFooterPanel, 0, 2);
            this.backupsLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.backupsLayout.Location = new System.Drawing.Point(0, 0);
            this.backupsLayout.Margin = new System.Windows.Forms.Padding(0);
            this.backupsLayout.Name = "backupsLayout";
            this.backupsLayout.RowCount = 3;
            this.backupsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.backupsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.backupsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.backupsLayout.Size = new System.Drawing.Size(641, 558);
            this.backupsLayout.TabIndex = 0;
            // 
            // backupsHeaderPanel
            // 
            this.backupsHeaderPanel.ColumnCount = 2;
            this.backupsHeaderPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.backupsHeaderPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 220F));
            this.backupsHeaderPanel.Controls.Add(this.backupsTitleLabel, 0, 0);
            this.backupsHeaderPanel.Controls.Add(this._downloadSelectedBtn, 1, 0);
            this.backupsHeaderPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.backupsHeaderPanel.Location = new System.Drawing.Point(0, 0);
            this.backupsHeaderPanel.Margin = new System.Windows.Forms.Padding(0);
            this.backupsHeaderPanel.Name = "backupsHeaderPanel";
            this.backupsHeaderPanel.RowCount = 1;
            this.backupsHeaderPanel.Size = new System.Drawing.Size(641, 40);
            this.backupsHeaderPanel.TabIndex = 0;
            // 
            // backupsTitleLabel
            // 
            this.backupsTitleLabel.AutoEllipsis = true;
            this.backupsTitleLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.backupsTitleLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.backupsTitleLabel.Location = new System.Drawing.Point(3, 0);
            this.backupsTitleLabel.Name = "backupsTitleLabel";
            this.backupsTitleLabel.Size = new System.Drawing.Size(415, 40);
            this.backupsTitleLabel.TabIndex = 0;
            this.backupsTitleLabel.Text = "Резервные копии (выберите базу слева)";
            this.backupsTitleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _downloadSelectedBtn
            // 
            this._downloadSelectedBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._downloadSelectedBtn.Location = new System.Drawing.Point(425, 6);
            this._downloadSelectedBtn.Margin = new System.Windows.Forms.Padding(4, 6, 0, 6);
            this._downloadSelectedBtn.Name = "_downloadSelectedBtn";
            this._downloadSelectedBtn.Size = new System.Drawing.Size(216, 28);
            this._downloadSelectedBtn.TabIndex = 1;
            this._downloadSelectedBtn.Text = "Скачать отмеченные (0)";
            // 
            // _backupsList
            // 
            this._backupsList.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._backupsList.CheckBoxes = true;
            this._backupsList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.colDate,
            this.colType,
            this.colSize,
            this.colStatus,
            this.colLocal,
            this.colHash});
            this._backupsList.Dock = System.Windows.Forms.DockStyle.Fill;
            this._backupsList.FullRowSelect = true;
            this._backupsList.HideSelection = false;
            this._backupsList.Location = new System.Drawing.Point(0, 40);
            this._backupsList.Margin = new System.Windows.Forms.Padding(0);
            this._backupsList.Name = "_backupsList";
            this._backupsList.Size = new System.Drawing.Size(641, 478);
            this._backupsList.TabIndex = 1;
            this._backupsList.UseCompatibleStateImageBehavior = false;
            this._backupsList.View = System.Windows.Forms.View.Details;
            // 
            // colDate
            // 
            this.colDate.Text = "Дата";
            this.colDate.Width = 150;
            // 
            // colType
            // 
            this.colType.Text = "Тип";
            this.colType.Width = 80;
            // 
            // colSize
            // 
            this.colSize.Text = "Размер";
            this.colSize.Width = 90;
            // 
            // colStatus
            // 
            this.colStatus.Text = "Статус";
            this.colStatus.Width = 80;
            // 
            // colLocal
            // 
            this.colLocal.Text = "Локально";
            this.colLocal.Width = 80;
            // 
            // colHash
            // 
            this.colHash.Text = "Hash";
            this.colHash.Width = 200;
            // 
            // backupsFooterPanel
            // 
            this.backupsFooterPanel.ColumnCount = 3;
            this.backupsFooterPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.backupsFooterPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 200F));
            this.backupsFooterPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 180F));
            this.backupsFooterPanel.Controls.Add(this._reloadBackupsBtn, 1, 0);
            this.backupsFooterPanel.Controls.Add(this._clearSelectionBtn, 2, 0);
            this.backupsFooterPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.backupsFooterPanel.Location = new System.Drawing.Point(0, 518);
            this.backupsFooterPanel.Margin = new System.Windows.Forms.Padding(0);
            this.backupsFooterPanel.Name = "backupsFooterPanel";
            this.backupsFooterPanel.RowCount = 1;
            this.backupsFooterPanel.Size = new System.Drawing.Size(641, 40);
            this.backupsFooterPanel.TabIndex = 2;
            // 
            // _reloadBackupsBtn
            // 
            this._reloadBackupsBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._reloadBackupsBtn.Location = new System.Drawing.Point(261, 6);
            this._reloadBackupsBtn.Margin = new System.Windows.Forms.Padding(0, 6, 4, 6);
            this._reloadBackupsBtn.Name = "_reloadBackupsBtn";
            this._reloadBackupsBtn.Size = new System.Drawing.Size(196, 28);
            this._reloadBackupsBtn.TabIndex = 0;
            this._reloadBackupsBtn.Text = "Перезагрузить список";
            // 
            // _clearSelectionBtn
            // 
            this._clearSelectionBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._clearSelectionBtn.Location = new System.Drawing.Point(461, 6);
            this._clearSelectionBtn.Margin = new System.Windows.Forms.Padding(0, 6, 0, 6);
            this._clearSelectionBtn.Name = "_clearSelectionBtn";
            this._clearSelectionBtn.Size = new System.Drawing.Size(180, 28);
            this._clearSelectionBtn.TabIndex = 1;
            this._clearSelectionBtn.Text = "Снять все галочки";
            // 
            // progressPanel
            // 
            this.progressPanel.ColumnCount = 3;
            this.progressPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.progressPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 170F));
            this.progressPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110F));
            this.progressPanel.Controls.Add(this._statusLabel, 0, 0);
            this.progressPanel.Controls.Add(this._progressLabel, 1, 0);
            this.progressPanel.Controls.Add(this._cancelBtn, 2, 0);
            this.progressPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.progressPanel.Location = new System.Drawing.Point(6, 606);
            this.progressPanel.Margin = new System.Windows.Forms.Padding(0);
            this.progressPanel.Name = "progressPanel";
            this.progressPanel.RowCount = 1;
            this.progressPanel.Size = new System.Drawing.Size(1288, 30);
            this.progressPanel.TabIndex = 2;
            // 
            // _statusLabel
            // 
            this._statusLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._statusLabel.Location = new System.Drawing.Point(0, 0);
            this._statusLabel.Margin = new System.Windows.Forms.Padding(0);
            this._statusLabel.Name = "_statusLabel";
            this._statusLabel.Size = new System.Drawing.Size(1008, 31);
            this._statusLabel.TabIndex = 0;
            this._statusLabel.Text = "Готов";
            this._statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _progressLabel
            // 
            this._progressLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._progressLabel.Location = new System.Drawing.Point(1008, 0);
            this._progressLabel.Margin = new System.Windows.Forms.Padding(0);
            this._progressLabel.Name = "_progressLabel";
            this._progressLabel.Size = new System.Drawing.Size(170, 31);
            this._progressLabel.TabIndex = 1;
            this._progressLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // _cancelBtn
            // 
            this._cancelBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._cancelBtn.Enabled = false;
            this._cancelBtn.Location = new System.Drawing.Point(1182, 4);
            this._cancelBtn.Margin = new System.Windows.Forms.Padding(4, 4, 0, 4);
            this._cancelBtn.Name = "_cancelBtn";
            this._cancelBtn.Size = new System.Drawing.Size(106, 23);
            this._cancelBtn.TabIndex = 2;
            this._cancelBtn.Text = "Прервать";
            // 
            // _progress
            // 
            this._progress.Dock = System.Windows.Forms.DockStyle.Fill;
            this._progress.Location = new System.Drawing.Point(6, 636);
            this._progress.Margin = new System.Windows.Forms.Padding(0);
            this._progress.Name = "_progress";
            this._progress.Size = new System.Drawing.Size(1288, 22);
            this._progress.TabIndex = 3;
            // 
            // logHeaderPanel
            // 
            this.logHeaderPanel.ColumnCount = 2;
            this.logHeaderPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.logHeaderPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 150F));
            this.logHeaderPanel.Controls.Add(this.logTitleLabel, 0, 0);
            this.logHeaderPanel.Controls.Add(this._clearLogBtn, 1, 0);
            this.logHeaderPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.logHeaderPanel.Location = new System.Drawing.Point(6, 658);
            this.logHeaderPanel.Margin = new System.Windows.Forms.Padding(0);
            this.logHeaderPanel.Name = "logHeaderPanel";
            this.logHeaderPanel.RowCount = 1;
            this.logHeaderPanel.Size = new System.Drawing.Size(1288, 34);
            this.logHeaderPanel.TabIndex = 4;
            // 
            // logTitleLabel
            // 
            this.logTitleLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.logTitleLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.logTitleLabel.Location = new System.Drawing.Point(0, 0);
            this.logTitleLabel.Margin = new System.Windows.Forms.Padding(0);
            this.logTitleLabel.Name = "logTitleLabel";
            this.logTitleLabel.Size = new System.Drawing.Size(1138, 34);
            this.logTitleLabel.TabIndex = 0;
            this.logTitleLabel.Text = "Журнал";
            this.logTitleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _clearLogBtn
            // 
            this._clearLogBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._clearLogBtn.Location = new System.Drawing.Point(1142, 4);
            this._clearLogBtn.Margin = new System.Windows.Forms.Padding(4, 4, 0, 4);
            this._clearLogBtn.Name = "_clearLogBtn";
            this._clearLogBtn.Size = new System.Drawing.Size(146, 26);
            this._clearLogBtn.TabIndex = 1;
            this._clearLogBtn.Text = "Очистить журнал";
            // 
            // _logBox
            // 
            this._logBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._logBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this._logBox.Font = new System.Drawing.Font("Consolas", 9F);
            this._logBox.Location = new System.Drawing.Point(6, 692);
            this._logBox.Margin = new System.Windows.Forms.Padding(0);
            this._logBox.Multiline = true;
            this._logBox.Name = "_logBox";
            this._logBox.ReadOnly = true;
            this._logBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this._logBox.Size = new System.Drawing.Size(1288, 160);
            this._logBox.TabIndex = 5;
            // 
            // footerPanel
            // 
            this.footerPanel.ColumnCount = 3;
            this.footerPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.footerPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110F));
            this.footerPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110F));
            this.footerPanel.Controls.Add(this._folderLabel, 0, 0);
            this.footerPanel.Controls.Add(this._changeFolderBtn, 1, 0);
            this.footerPanel.Controls.Add(this._openFolderBtn, 2, 0);
            this.footerPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.footerPanel.Location = new System.Drawing.Point(6, 852);
            this.footerPanel.Margin = new System.Windows.Forms.Padding(0);
            this.footerPanel.Name = "footerPanel";
            this.footerPanel.RowCount = 1;
            this.footerPanel.Size = new System.Drawing.Size(1288, 42);
            this.footerPanel.TabIndex = 6;
            // 
            // _folderLabel
            // 
            this._folderLabel.AutoEllipsis = true;
            this._folderLabel.Cursor = System.Windows.Forms.Cursors.Hand;
            this._folderLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._folderLabel.Location = new System.Drawing.Point(0, 0);
            this._folderLabel.Margin = new System.Windows.Forms.Padding(0);
            this._folderLabel.Name = "_folderLabel";
            this._folderLabel.Size = new System.Drawing.Size(1068, 42);
            this._folderLabel.TabIndex = 0;
            this._folderLabel.Text = "📁 Папка: (не задана)";
            this._folderLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _changeFolderBtn
            // 
            this._changeFolderBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._changeFolderBtn.Location = new System.Drawing.Point(1072, 8);
            this._changeFolderBtn.Margin = new System.Windows.Forms.Padding(4, 8, 4, 8);
            this._changeFolderBtn.Name = "_changeFolderBtn";
            this._changeFolderBtn.Size = new System.Drawing.Size(102, 26);
            this._changeFolderBtn.TabIndex = 1;
            this._changeFolderBtn.Text = "Изменить";
            // 
            // _openFolderBtn
            // 
            this._openFolderBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this._openFolderBtn.Location = new System.Drawing.Point(1178, 8);
            this._openFolderBtn.Margin = new System.Windows.Forms.Padding(0, 8, 0, 8);
            this._openFolderBtn.Name = "_openFolderBtn";
            this._openFolderBtn.Size = new System.Drawing.Size(110, 26);
            this._openFolderBtn.TabIndex = 2;
            this._openFolderBtn.Text = "Открыть";
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1300, 900);
            this.Controls.Add(this.rootLayout);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MinimumSize = new System.Drawing.Size(1050, 720);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "1C Backup Downloader";
            this.rootLayout.ResumeLayout(false);
            this.rootLayout.PerformLayout();
            this.topPanel.ResumeLayout(false);
            this.topPanel.PerformLayout();
            this.mainSplit.Panel1.ResumeLayout(false);
            this.mainSplit.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.mainSplit)).EndInit();
            this.mainSplit.ResumeLayout(false);
            this.appsLayout.ResumeLayout(false);
            this.appsHeaderPanel.ResumeLayout(false);
            this.appsFooterPanel.ResumeLayout(false);
            this.backupsLayout.ResumeLayout(false);
            this.backupsHeaderPanel.ResumeLayout(false);
            this.backupsFooterPanel.ResumeLayout(false);
            this.progressPanel.ResumeLayout(false);
            this.logHeaderPanel.ResumeLayout(false);
            this.footerPanel.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion
    }
}