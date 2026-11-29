using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Data.Sql;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace AlAmeenPriceGrid
{
    internal enum ActionGlyph { Accept, Browse, New, Tools, Delete, Cancel, Import, Search, Database, Refresh, Edit, Save, Bulk }

    internal static class ActionIconFactory
    {
        public static Image Create(ActionGlyph glyph)
        {
            using (var source = new Bitmap(128, 128))
            using (var g = Graphics.FromImage(source))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                using (var green = new Pen(Color.FromArgb(34, 139, 84), 13) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var blue = new Pen(Color.FromArgb(44, 116, 190), 8) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var red = new Pen(Color.FromArgb(205, 55, 55), 10) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var outline = new Pen(Color.FromArgb(60, 67, 74), 7) { LineJoin = LineJoin.Round })
                using (var purple = new Pen(Color.FromArgb(139, 83, 181), 9) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var folder = new SolidBrush(Color.FromArgb(247, 190, 64)))
                using (var pale = new SolidBrush(Color.FromArgb(255, 247, 222)))
                using (var gray = new SolidBrush(Color.FromArgb(226, 231, 236)))
                using (var white = new SolidBrush(Color.White))
                {
                    switch (glyph)
                    {
                        case ActionGlyph.Accept:
                            g.DrawLines(green, new[] { new Point(22, 66), new Point(48, 91), new Point(108, 30) }); break;
                        case ActionGlyph.Browse:
                        case ActionGlyph.Import:
                            var folderShape = new[] { new Point(12, 38), new Point(47, 38), new Point(60, 50), new Point(116, 50), new Point(108, 108), new Point(16, 108) };
                            g.FillPolygon(folder, folderShape); g.DrawPolygon(outline, folderShape);
                            if (glyph == ActionGlyph.Import) { g.DrawLine(blue, 65, 62, 65, 93); g.DrawLines(blue, new[] { new Point(49, 79), new Point(65, 95), new Point(81, 79) }); }
                            break;
                        case ActionGlyph.New:
                            g.FillRectangle(white, 25, 12, 72, 102); g.DrawRectangle(blue, 25, 12, 72, 102);
                            g.DrawLine(blue, 42, 50, 82, 50); g.DrawLine(blue, 42, 67, 82, 67); g.DrawLine(blue, 42, 84, 69, 84);
                            g.DrawLine(green, 95, 95, 120, 95); g.DrawLine(green, 107, 82, 107, 108); break;
                        case ActionGlyph.Tools:
                            g.DrawEllipse(purple, 39, 39, 50, 50); g.DrawEllipse(purple, 54, 54, 20, 20);
                            for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; g.DrawLine(purple, 64 + (int)(Math.Cos(a) * 28), 64 + (int)(Math.Sin(a) * 28), 64 + (int)(Math.Cos(a) * 49), 64 + (int)(Math.Sin(a) * 49)); }
                            break;
                        case ActionGlyph.Delete:
                            g.FillRectangle(gray, 34, 39, 60, 72); g.DrawRectangle(outline, 34, 39, 60, 72);
                            g.DrawLine(red, 24, 32, 104, 32); g.DrawLine(outline, 47, 22, 81, 22); g.DrawLine(red, 51, 53, 51, 96); g.DrawLine(red, 77, 53, 77, 96); break;
                        case ActionGlyph.Cancel:
                            g.DrawEllipse(red, 16, 16, 96, 96); g.DrawLine(red, 43, 43, 85, 85); g.DrawLine(red, 85, 43, 43, 85); break;
                        case ActionGlyph.Database:
                            g.FillEllipse(pale, 19, 20, 90, 31); g.FillRectangle(pale, 19, 35, 90, 56); g.FillEllipse(folder, 19, 77, 90, 31);
                            g.DrawEllipse(blue, 19, 20, 90, 31); g.DrawLine(blue, 19, 36, 19, 92); g.DrawLine(blue, 109, 36, 109, 92); g.DrawEllipse(blue, 19, 77, 90, 31); break;
                        case ActionGlyph.Search:
                            g.DrawEllipse(blue, 17, 14, 67, 67); g.DrawLine(blue, 71, 72, 111, 112); break;
                        case ActionGlyph.Refresh:
                            g.DrawArc(green, 20, 20, 86, 86, 40, 285); g.DrawLines(green, new[] { new Point(86, 20), new Point(111, 25), new Point(102, 48) }); break;
                        case ActionGlyph.Edit:
                            g.DrawLine(blue, 35, 94, 89, 40); g.DrawLine(blue, 48, 106, 101, 53); g.DrawLine(green, 28, 113, 48, 106); g.DrawLine(green, 28, 113, 35, 94); g.DrawLine(outline, 82, 33, 95, 46); g.DrawLine(outline, 89, 26, 102, 39); break;
                        case ActionGlyph.Save:
                            g.FillRectangle(gray, 23, 16, 82, 96); g.DrawRectangle(blue, 23, 16, 82, 96); g.FillRectangle(pale, 39, 17, 48, 32); g.DrawRectangle(blue, 39, 17, 48, 32); g.DrawRectangle(green, 38, 69, 52, 31); g.DrawLine(green, 48, 84, 58, 94); g.DrawLine(green, 58, 94, 80, 75); break;
                        case ActionGlyph.Bulk:
                            g.DrawLine(purple, 20, 38, 108, 38); g.DrawLine(purple, 20, 65, 108, 65); g.DrawLine(purple, 20, 92, 108, 92); g.FillEllipse(white, 40, 27, 22, 22); g.DrawEllipse(blue, 40, 27, 22, 22); g.FillEllipse(white, 77, 54, 22, 22); g.DrawEllipse(blue, 77, 54, 22, 22); g.FillEllipse(white, 49, 81, 22, 22); g.DrawEllipse(blue, 49, 81, 22, 22); break;
                    }
                }
                var result = new Bitmap(32, 32);
                using (var scaled = Graphics.FromImage(result)) { scaled.InterpolationMode = InterpolationMode.HighQualityBicubic; scaled.SmoothingMode = SmoothingMode.HighQuality; scaled.DrawImage(source, 0, 0, 32, 32); }
                return result;
            }
        }

        public static void Apply(Button button, ActionGlyph glyph)
        {
            button.Image = Create(glyph);
            button.ImageAlign = ContentAlignment.MiddleRight;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            button.RightToLeft = RightToLeft.Yes;
            button.Font = UiStyle.Font;
            UiStyle.ApplyStandardSize(button, UiStyle.ButtonSizeCategory.Standard);
        }

        public static void Apply(Button button, ActionGlyph glyph, UiStyle.ButtonSizeCategory sizeCategory)
        {
            button.Image = Create(glyph);
            button.ImageAlign = ContentAlignment.MiddleRight;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            button.RightToLeft = RightToLeft.Yes;
            button.Font = UiStyle.Font;
            UiStyle.ApplyStandardSize(button, sizeCategory);
        }
    }

    internal sealed class CompanyProfile
    {
        public string CompanyName { get; set; }
        public string Server { get; set; }
        public string Database { get; set; }
        public string SourcePath { get; set; }
        public bool WindowsAuth { get; set; }
        public string User { get; set; }
        public string Password { get; set; }
        public override string ToString() => String.IsNullOrWhiteSpace(CompanyName) ? Database : CompanyName;

        public string BuildConnectionString(string catalog = null)
        {
            var b = new SqlConnectionStringBuilder { DataSource = Server, InitialCatalog = catalog ?? Database, ConnectTimeout = 8, ApplicationName = "AlAmeenPriceGrid", TrustServerCertificate = true };
            if (WindowsAuth) b.IntegratedSecurity = true;
            else { b.UserID = User ?? ""; b.Password = Password ?? ""; }
            return b.ConnectionString;
        }
    }

    internal static class ProfileStore
    {
        private static string AppSettingsFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlAmeenPriceGrid");
        private static string LocationSettingPath => Path.Combine(AppSettingsFolder, "connections-location.config");
        private static string LegacyConfigPath => Path.Combine(AppSettingsFolder, "connections.config");
        private static string DefaultConfigPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "AlAmeenPriceGrid", "connections.config");
        public static string DefaultStorageFolder => Path.GetDirectoryName(DefaultConfigPath);
        private static string ConfigPath
        {
            get
            {
                try
                {
                    if (File.Exists(LocationSettingPath))
                    {
                        string selected = File.ReadAllText(LocationSettingPath, Encoding.UTF8).Trim();
                        if (!String.IsNullOrWhiteSpace(selected)) return Path.GetFullPath(selected);
                    }
                }
                catch { }
                return DefaultConfigPath;
            }
        }

        public static string CurrentConfigPath
        {
            get { try { MigrateLegacyConfigIfNeeded(); } catch { } return ConfigPath; }
        }

        public static List<CompanyProfile> Load()
        {
            try
            {
                MigrateLegacyConfigIfNeeded();
                string path = ConfigPath;
                if (!File.Exists(path)) return new List<CompanyProfile>();
                return XDocument.Load(path).Root.Elements("Company").Select(x => new CompanyProfile {
                    CompanyName = (string)x.Attribute("name"), Server = (string)x.Attribute("server"), Database = (string)x.Attribute("database"), SourcePath = (string)x.Attribute("sourcePath"),
                    WindowsAuth = (bool?)x.Attribute("windowsAuth") ?? true, User = (string)x.Attribute("user"), Password = Unprotect((string)x.Attribute("password"))
                }).ToList();
            }
            catch { return new List<CompanyProfile>(); }
        }
        public static void Save(IEnumerable<CompanyProfile> profiles)
        {
            WriteProfiles(ConfigPath, profiles);
        }

        public static string ChangeStorageFolder(string folder, IEnumerable<CompanyProfile> profiles)
        {
            if (String.IsNullOrWhiteSpace(folder)) throw new ArgumentException("اختر مجلداً صالحاً لحفظ ملفات الاتصال.", nameof(folder));
            string target = Path.Combine(Path.GetFullPath(folder), "connections.config");
            string current = CurrentConfigPath;
            if (String.Equals(target, current, StringComparison.OrdinalIgnoreCase))
            {
                Save(profiles);
                return target;
            }

            // Copy the current profile set first; keep the old file as a recovery copy.
            WriteProfiles(target, profiles);
            Directory.CreateDirectory(AppSettingsFolder);
            string temp = LocationSettingPath + ".tmp";
            File.WriteAllText(temp, target, new UTF8Encoding(false));
            ReplaceFile(temp, LocationSettingPath);
            return target;
        }

        private static void MigrateLegacyConfigIfNeeded()
        {
            if (File.Exists(LocationSettingPath) || File.Exists(DefaultConfigPath) || !File.Exists(LegacyConfigPath)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(DefaultConfigPath));
            File.Copy(LegacyConfigPath, DefaultConfigPath, false);
        }

        private static void WriteProfiles(string path, IEnumerable<CompanyProfile> profiles)
        {
            string folder = Path.GetDirectoryName(path); Directory.CreateDirectory(folder);
            var doc = new XDocument(new XElement("Companies", profiles.Select(p => new XElement("Company",
                new XAttribute("name", p.CompanyName ?? ""), new XAttribute("server", p.Server ?? ""), new XAttribute("database", p.Database ?? ""), new XAttribute("sourcePath", p.SourcePath ?? ""),
                new XAttribute("windowsAuth", p.WindowsAuth), new XAttribute("user", p.User ?? ""), new XAttribute("password", Protect(p.Password))))));
            string temp = path + ".tmp"; doc.Save(temp); ReplaceFile(temp, path);
        }

        // File.Replace swaps the file atomically; deleting first leaves a window with no config.
        private static void ReplaceFile(string temp, string path)
        {
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
        private static string Protect(string s) => String.IsNullOrEmpty(s) ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser));
        private static string Unprotect(string s)
        {
            try { return String.IsNullOrEmpty(s) ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); }
            catch { return ""; }
        }
        public static CompanyProfile ImportSdf(string path)
        {
            string text = File.ReadAllText(path, Encoding.UTF8);
            string server = ReadValue(text, "DBServer"), database = ReadValue(text, "DBName"), description = ReadValue(text, "File Desc");
            if (String.IsNullOrWhiteSpace(server) || String.IsNullOrWhiteSpace(database)) throw new InvalidDataException("ملف SDF لا يحتوي على DBServer وDBName.");
            return new CompanyProfile { CompanyName = String.IsNullOrWhiteSpace(description) ? Path.GetFileNameWithoutExtension(path) : description, Server = server, Database = database, SourcePath = path, WindowsAuth = true };
        }
        private static string ReadValue(string text, string key)
        {
            var m = Regex.Match(text, @"(?im)^\s*" + Regex.Escape(key) + @"\s*=\s*(.*?)\s*$");
            return m.Success ? m.Groups[1].Value.Trim().Trim('"') : "";
        }
    }

    internal sealed class CompanyChooserDialog : Form
    {
        private readonly List<CompanyProfile> profiles = ProfileStore.Load();
        private readonly ListBox companies = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, DisplayMember = "CompanyName" };
        private readonly TextBox fileInfo = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = true, BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.None, BackColor = SystemColors.Control, Padding = new Padding(6), RightToLeft = RightToLeft.Yes };
        public CompanyProfile SelectedProfile { get; private set; }

        public CompanyChooserDialog()
        {
            Text = "ملفات الاتصال"; Width = 760; Height = 480; StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true; Font = UiStyle.Font;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), RowCount = 2, ColumnCount = 2 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
            var listPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            listPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize)); listPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            listPanel.Controls.Add(new Label { Text = "حدد الملف الذي تريد فتحه ثم اضغط موافق:", AutoSize = true, Padding = new Padding(0, 0, 0, 6) }, 0, 0);
            listPanel.Controls.Add(companies, 0, 1); root.Controls.Add(listPanel, 1, 0);
            var infoBox = new GroupBox { Text = "معلومات الملف", Dock = DockStyle.Fill };
            infoBox.Controls.Add(fileInfo); root.Controls.Add(infoBox, 0, 1); root.SetColumnSpan(infoBox, 2);

            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(3) };
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            var commandButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 2, 0, 0), RightToLeft = RightToLeft.Yes };
            var choose = new Button { Text = "موافق" };
            var browse = new Button { Text = "استعراض…" };
            var add = new Button { Text = "جديد…" };
            var tools = new Button { Text = "أدوات  ▾" };
            var cancel = new Button { Text = "إلغاء الأمر", DialogResult = DialogResult.Cancel };
            ActionIconFactory.Apply(choose, ActionGlyph.Accept, UiStyle.ButtonSizeCategory.Large);
            ActionIconFactory.Apply(browse, ActionGlyph.Browse, UiStyle.ButtonSizeCategory.Large);
            ActionIconFactory.Apply(add, ActionGlyph.New, UiStyle.ButtonSizeCategory.Large);
            ActionIconFactory.Apply(tools, ActionGlyph.Tools, UiStyle.ButtonSizeCategory.Large);
            ActionIconFactory.Apply(cancel, ActionGlyph.Cancel, UiStyle.ButtonSizeCategory.Large);
            commandButtons.Controls.AddRange(new Control[] { choose, browse, add, tools });
            actions.Controls.Add(commandButtons, 0, 0); actions.Controls.Add(cancel, 0, 1); root.Controls.Add(actions, 0, 0);

            var toolsMenu = new ContextMenuStrip { RightToLeft = RightToLeft.Yes };
            var importItem = new ToolStripMenuItem("استيراد ملف إعداد الأمين (SDF)…") { Image = ActionIconFactory.Create(ActionGlyph.Import) };
            var deleteItem = new ToolStripMenuItem("حذف الملف المحدد") { Image = ActionIconFactory.Create(ActionGlyph.Delete) };
            var defaultFolderItem = new ToolStripMenuItem("استخدام مجلد المستندات") { Image = ActionIconFactory.Create(ActionGlyph.Browse) };
            toolsMenu.Items.AddRange(new ToolStripItem[] { importItem, deleteItem, new ToolStripSeparator(), defaultFolderItem });
            Controls.Add(root); UiStyle.Apply(this);
            choose.Click += (s, e) => SelectCurrent(); companies.DoubleClick += (s, e) => SelectCurrent();
            companies.SelectedIndexChanged += (s, e) => ShowDetails();
            add.Click += (s, e) => AddProfile(null);
            browse.Click += (s, e) => ChangeStorageLocation();
            tools.Click += (s, e) => toolsMenu.Show(tools, 0, tools.Height);
            importItem.Click += (s, e) => ImportSdfProfile();
            deleteItem.Click += (s, e) => DeleteSelectedProfile();
            defaultFolderItem.Click += (s, e) => ChangeStorageLocation(ProfileStore.DefaultStorageFolder);
            CancelButton = cancel;
            RefreshList();
        }

        private void RefreshList()
        {
            companies.DataSource = null; companies.DataSource = profiles.ToList();
            if (companies.Items.Count > 0) companies.SelectedIndex = 0;
            ShowDetails();
        }

        private void ShowDetails()
        {
            var p = companies.SelectedItem as CompanyProfile;
            fileInfo.Text = p == null ? "لا توجد ملفات شركات محفوظة." :
                "الملف:  " + (String.IsNullOrWhiteSpace(p.SourcePath) ? "اتصال محفوظ" : p.SourcePath) + Environment.NewLine +
                "قاعدة البيانات:  " + p.Database + Environment.NewLine + "المزوّد:  " + p.Server + Environment.NewLine +
                "مكان حفظ الاتصالات:" + Environment.NewLine + ProfileStore.CurrentConfigPath;
        }

        private void ChangeStorageLocation(string suggestedFolder = null)
        {
            using (var dialog = new FolderBrowserDialog
            {
                Description = "استعرض واختر المجلد الذي تريد حفظ ملفات الاتصال فيه. سيبقى الملف السابق كنسخة احتياطية.",
                SelectedPath = suggestedFolder ?? Path.GetDirectoryName(ProfileStore.CurrentConfigPath),
                ShowNewFolderButton = true
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || String.IsNullOrWhiteSpace(dialog.SelectedPath)) return;
                string target = Path.Combine(Path.GetFullPath(dialog.SelectedPath), "connections.config");
                if (File.Exists(target) && !String.Equals(target, ProfileStore.CurrentConfigPath, StringComparison.OrdinalIgnoreCase))
                {
                    var answer = UiMessageBox.Show("يوجد ملف اتصالات في هذا المجلد. هل تريد استبداله بنسخة الملفات الحالية؟", "تأكيد تغيير مكان الحفظ", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (answer != DialogResult.Yes) return;
                }
                try
                {
                    string savedPath = ProfileStore.ChangeStorageFolder(dialog.SelectedPath, profiles);
                    ShowDetails();
                    UiMessageBox.Show("تم حفظ ملفات الاتصال في:\n" + savedPath + "\n\nاحتُفظ بالملف السابق كنسخة احتياطية.", "مكان الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    UiMessageBox.Show("تعذر تغيير مكان حفظ ملفات الاتصال.\n\n" + ex.Message, "فشل تغيير المكان", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ImportSdfProfile()
        {
            using (var dialog = new OpenFileDialog { Filter = "ملفات إعداد الأمين (*.sdf)|*.sdf|كل الملفات (*.*)|*.*", Title = "استيراد ملف إعداد الأمين" })
                if (dialog.ShowDialog(this) == DialogResult.OK) AddProfile(dialog.FileName);
        }

        private void DeleteSelectedProfile()
        {
            var profile = companies.SelectedItem as CompanyProfile;
            if (profile == null) return;
            if (UiMessageBox.Show("هل تريد حذف ملف الاتصال المحدد من القائمة؟", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            profiles.Remove(profile);
            ProfileStore.Save(profiles);
            RefreshList();
        }

        private void AddProfile(string sdf)
        {
            try
            {
                CompanyProfile p;
                if (sdf != null)
                {
                    p = ProfileStore.ImportSdf(sdf);
                    using (var d = new ConnectionDialog(p)) { if (d.ShowDialog(this) != DialogResult.OK) return; p = d.Profile; }
                }
                else { using (var d = new ConnectionDialog()) { if (d.ShowDialog(this) != DialogResult.OK) return; p = d.Profile; } }
                using (var c = new SqlConnection(p.BuildConnectionString())) c.Open();
                profiles.RemoveAll(x => String.Equals(x.Server, p.Server, StringComparison.OrdinalIgnoreCase) && String.Equals(x.Database, p.Database, StringComparison.OrdinalIgnoreCase));
                profiles.Add(p); ProfileStore.Save(profiles); RefreshList(); companies.SelectedItem = p;
            }
            catch (Exception ex) { UiMessageBox.Show("تعذر حفظ ملف الشركة أو الاتصال به.\n\n" + ex.Message, "فشل الاتصال", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void SelectCurrent()
        {
            SelectedProfile = companies.SelectedItem as CompanyProfile;
            if (SelectedProfile == null) { UiMessageBox.Show("أضف ملف اتصال أو استورد ملف SDF أولاً."); return; }
            DialogResult = DialogResult.OK; Close();
        }
    }

    internal sealed class ConnectionDialog : Form
    {
        private readonly ComboBox server = new ComboBox { Width=300, DropDownStyle=ComboBoxStyle.DropDown, AutoCompleteMode=AutoCompleteMode.SuggestAppend, AutoCompleteSource=AutoCompleteSource.ListItems };
        private readonly ComboBox database = new ComboBox { Width=300, DropDownStyle=ComboBoxStyle.DropDown, AutoCompleteMode=AutoCompleteMode.SuggestAppend, AutoCompleteSource=AutoCompleteSource.ListItems };
        private readonly TextBox company = new TextBox { Width=300 };
        private readonly CheckBox windowsAuth = new CheckBox { Text="مصادقة Windows", Checked=true, AutoSize=true };
        private readonly TextBox user = new TextBox { Width=300 };
        private readonly TextBox password = new TextBox { Width=300, UseSystemPasswordChar=true };
        private readonly Label hint = new Label { AutoSize=true, Text="يمكن إدخال اسم الخادم وقاعدة البيانات يدوياً إذا لم يظهر الاكتشاف." };
        private readonly Button discover = new Button { Text="بحث عن الخوادم", AutoSize=true };
        private bool discoveringServers;
        private readonly string importedSourcePath;
        public CompanyProfile Profile { get; private set; }
        public ConnectionDialog(CompanyProfile preset = null)
        {
            Text="اتصال بقاعدة الأمين"; Width=650; Height=380; StartPosition=FormStartPosition.CenterParent; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; RightToLeft=RightToLeft.Yes; RightToLeftLayout=true; Font=UiStyle.Font;
            var panel=new TableLayoutPanel { Dock=DockStyle.Fill, Padding=new Padding(14), ColumnCount=2, RowCount=8 };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150)); panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            for (int row = 0; row < 7; row++) panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,46));
            Add(panel,0,"الاسم التعريفي للشركة",company); Add(panel,1,"خادم SQL",server); Add(panel,2,"قاعدة البيانات",database); panel.Controls.Add(windowsAuth,1,3);
            Add(panel,4,"اسم مستخدم SQL",user); Add(panel,5,"كلمة مرور SQL",password); panel.Controls.Add(hint,1,6);
            var buttons=new FlowLayoutPanel { Dock=DockStyle.Fill, AutoSize=false, FlowDirection=FlowDirection.RightToLeft, WrapContents=false, RightToLeft=RightToLeft.Yes, Margin=new Padding(0), Padding=new Padding(0,3,0,0) };
            var discover = new Button { Text="بحث عن الخوادم", AutoSize=true };
            var dbs = new Button { Text="عرض قواعد البيانات" };
            var ok = new Button { Text="حفظ" };
            var cancel = new Button { Text="إلغاء", DialogResult=DialogResult.Cancel };
            discover.Margin = dbs.Margin = ok.Margin = cancel.Margin = new Padding(2);
            ActionIconFactory.Apply(discover, ActionGlyph.Search, UiStyle.ButtonSizeCategory.Standard);
            ActionIconFactory.Apply(dbs, ActionGlyph.Database, UiStyle.ButtonSizeCategory.Standard);
            ActionIconFactory.Apply(ok, ActionGlyph.Accept, UiStyle.ButtonSizeCategory.Dialog);
            ActionIconFactory.Apply(cancel, ActionGlyph.Cancel, UiStyle.ButtonSizeCategory.Dialog);
            buttons.Controls.AddRange(new Control[]{ok,dbs,discover,cancel}); panel.Controls.Add(buttons,0,7); panel.SetColumnSpan(buttons,2); Controls.Add(panel); UiStyle.Apply(this);
            windowsAuth.CheckedChanged+=(s,e)=>{user.Enabled=password.Enabled=!windowsAuth.Checked;}; server.TextChanged+=(s,e)=>database.Items.Clear();
            discover.Click+=async (s,e)=>await DiscoverServersAsync(); dbs.Click+=(s,e)=>DiscoverDatabases(); ok.Click+=(s,e)=>{if(BuildProfile()){DialogResult=DialogResult.OK;Close();}};
            AcceptButton=ok; CancelButton=cancel;
            if(preset!=null){company.Text=preset.CompanyName;server.Text=preset.Server;database.Text=preset.Database;windowsAuth.Checked=preset.WindowsAuth;user.Text=preset.User;password.Text=preset.Password;importedSourcePath=preset.SourcePath;}
            Shown+=async (s,e)=>await DiscoverServersAsync();
        }
        private async Task DiscoverServersAsync()
        {
            if (discoveringServers) return;
            discoveringServers = true;
            discover.Enabled = false;
            hint.Text = "جارٍ البحث عن الخوادم المحفوظة والمعلنة على الشبكة…";
            try
            {
                var result = await Task.Run(() =>
                {
                    var candidates = ProfileStore.Load()
                        .Where(p => !String.IsNullOrWhiteSpace(p.Server))
                        .Select(p => p.Server.Trim())
                        .Concat(new[] { ".", "(local)", "localhost", Environment.MachineName, Environment.MachineName + "\\SQLEXPRESS" })
                        .ToList();
                    var table = SqlDataSourceEnumerator.Instance.GetDataSources();
                    int advertised = 0;
                    foreach (DataRow r in table.Rows)
                    {
                        string host = Convert.ToString(r["ServerName"]);
                        string instance = Convert.ToString(r["InstanceName"]);
                        string value = String.IsNullOrWhiteSpace(instance) ? host : host + "\\" + instance;
                        if (!String.IsNullOrWhiteSpace(value)) { candidates.Add(value); advertised++; }
                    }
                    return Tuple.Create(candidates.Distinct(StringComparer.OrdinalIgnoreCase).ToList(), advertised);
                });
                if (IsDisposed) return;
                foreach (string value in result.Item1) if (!server.Items.Contains(value)) server.Items.Add(value);
                if (server.Items.Count > 0 && String.IsNullOrWhiteSpace(server.Text)) server.SelectedIndex = 0;
                hint.Text = "الخوادم المقترحة: " + result.Item1.Count + "؛ المعلنة على الشبكة: " + result.Item2 + ". ويمكن كتابة الاسم يدوياً.";
            }
            catch(Exception ex){if(!IsDisposed)hint.Text="تعذر الاكتشاف التلقائي؛ اكتب اسم الخادم يدوياً. "+ex.Message;}
            finally { discoveringServers = false; if (!IsDisposed) discover.Enabled = true; }
        }
        private void DiscoverDatabases()
        {
            try
            {
                var b=new SqlConnectionStringBuilder { DataSource=server.Text.Trim(), InitialCatalog="master", ConnectTimeout=5, ApplicationName="AlAmeenPriceGrid" };
                if(windowsAuth.Checked)b.IntegratedSecurity=true;else{b.UserID=user.Text; b.Password=password.Text;}
                var found=new List<string>(); using(var c=new SqlConnection(b.ConnectionString)){c.Open(); using(var cmd=new SqlCommand("SELECT name FROM sys.databases WHERE state=0 AND HAS_DBACCESS(name)=1 ORDER BY name",c)) using(var r=cmd.ExecuteReader()) while(r.Read()) found.Add(r.GetString(0));}
                database.Items.Clear();
                foreach(string db in found)
                {
                    string title=db;
                    try { using(var c=new SqlConnection(b.ConnectionString)){c.Open(); string q="SELECT TOP(1) CONVERT(nvarchar(4000),value) FROM "+Quote(db)+".sys.extended_properties WHERE class=0 AND name IN (N'AmnDBLatinName',N'AmnDBName') ORDER BY CASE name WHEN N'AmnDBName' THEN 0 ELSE 1 END"; using(var cmd=new SqlCommand(q,c)){var v=cmd.ExecuteScalar();if(v!=null&&v!=DBNull.Value&&!String.IsNullOrWhiteSpace(Convert.ToString(v)))title=Convert.ToString(v)+"  ["+db+"]";}}}catch{}
                    database.Items.Add(new DatabaseOption(db,title));
                }
                database.DisplayMember="Title"; if(database.Items.Count>0)database.SelectedIndex=0; hint.Text="قواعد البيانات المتاحة: "+found.Count;
            }
            catch(Exception ex){UiMessageBox.Show("تعذر استعراض قواعد البيانات. تحقق من الخادم وبيانات الدخول.\n\n"+ex.Message,"استعراض القواعد",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
        private bool BuildProfile()
        {
            string db=(database.SelectedItem as DatabaseOption)?.Name ?? database.Text.Trim();
            if(String.IsNullOrWhiteSpace(server.Text)||String.IsNullOrWhiteSpace(db)){UiMessageBox.Show("أدخل الخادم وقاعدة البيانات أو اخترهما من القوائم.");return false;}
            Profile=new CompanyProfile { CompanyName=String.IsNullOrWhiteSpace(company.Text)?db:company.Text.Trim(), Server=server.Text.Trim(), Database=db, SourcePath=importedSourcePath ?? "", WindowsAuth=windowsAuth.Checked, User=user.Text.Trim(), Password=password.Text };
            try{using(var c=new SqlConnection(Profile.BuildConnectionString()))c.Open();}catch(Exception ex){UiMessageBox.Show("فشل الاتصال بالخادم أو القاعدة.\n\n"+ex.Message,"فشل الاتصال",MessageBoxButtons.OK,MessageBoxIcon.Error);return false;} return true;
        }
        private static string Quote(string name)=>"["+name.Replace("]", "]]" )+"]";
        private static void Add(TableLayoutPanel p,int row,string label,Control c){p.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Right,Padding=new Padding(0,6,0,0)},0,row);p.Controls.Add(c,1,row);}
        private sealed class DatabaseOption { public string Name {get;} public string Title {get;} public DatabaseOption(string n,string t){Name=n;Title=t;} public override string ToString()=>Title; }
    }
}
