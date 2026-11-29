using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Data.SqlTypes;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace AlAmeenPriceGrid
{
    internal static class UiStyle
    {
        public static readonly Font Font = new Font("Tahoma", 8.25F, FontStyle.Regular, GraphicsUnit.Point);

        // Standard button sizes for consistent UI
        public static readonly Size ButtonSizeStandard = new Size(100, 30);      // Standard action buttons
        public static readonly Size ButtonSizeSmall = new Size(80, 28);          // Compact buttons (search, close)
        public static readonly Size ButtonSizeLarge = new Size(120, 34);         // Primary actions (OK, Save)
        public static readonly Size ButtonSizeIconOnly = new Size(34, 30);       // Icon-only buttons (lookup arrows)
        public static readonly Size ButtonSizeDialog = new Size(96, 32);         // Dialog buttons (OK/Cancel)

        public static void Apply(Control root)
        {
            if (root == null) return;
            root.Font = Font;
            if (root is Form form) ApplyFormIcon(form);
            foreach (Control child in root.Controls) Apply(child);
        }

        public static void ApplyFormIcon(Form form)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppIcon.ico");
                if (File.Exists(path)) form.Icon = new Icon(path);
            }
            catch { }
        }

        public static Bitmap CreateAppIconBitmap()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppIcon.ico");
            try
            {
                if (File.Exists(path))
                {
                    using (var icon = new Icon(path)) return icon.ToBitmap();
                }
            }
            catch { }
            return SystemIcons.Application.ToBitmap();
        }

        public static void ApplyIconButton(Button button, ActionGlyph glyph, int iconSize)
        {
            using (var source = ActionIconFactory.Create(glyph))
            {
                var icon = new Bitmap(iconSize, iconSize);
                using (var graphics = Graphics.FromImage(icon))
                {
                    graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                    graphics.DrawImage(source, 0, 0, iconSize, iconSize);
                }
                button.Image = icon;
            }
            button.ImageAlign = ContentAlignment.MiddleRight;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            button.RightToLeft = RightToLeft.Yes;
            button.Font = Font;

            // Apply standard sizing based on icon size
            if (iconSize <= 18)
                button.Size = ButtonSizeSmall;
            else if (iconSize >= 22)
                button.Size = ButtonSizeDialog;
            else
                button.Size = ButtonSizeStandard;
            button.MinimumSize = button.MaximumSize = button.Size;
        }

        public static void ApplyStandardSize(Button button, ButtonSizeCategory category = ButtonSizeCategory.Standard)
        {
            button.Font = Font;
            button.RightToLeft = RightToLeft.Yes;
            switch (category)
            {
                case ButtonSizeCategory.Small:
                    button.Size = ButtonSizeSmall; break;
                case ButtonSizeCategory.Standard:
                    button.Size = ButtonSizeStandard; break;
                case ButtonSizeCategory.Large:
                    button.Size = ButtonSizeLarge; break;
                case ButtonSizeCategory.IconOnly:
                    button.Size = ButtonSizeIconOnly; break;
                case ButtonSizeCategory.Dialog:
                    button.Size = ButtonSizeDialog; break;
            }
            button.MinimumSize = button.MaximumSize = button.Size;
        }

        public enum ButtonSizeCategory { Small, Standard, Large, IconOnly, Dialog }

        public static void ConfigureFilterCombo(ComboBox combo, int visibleItems)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Standard;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.Font = UiStyle.Font;
            combo.ItemHeight = Math.Max(16, TextRenderer.MeasureText("الوحدة الافتراضية", UiStyle.Font).Height + 4);
            combo.IntegralHeight = false;
            combo.MaxDropDownItems = visibleItems;
            combo.MinimumSize = new Size(80, 24);

            Font itemFont = UiStyle.Font;
            bool ownsItemFont = false;
            combo.Disposed += (s, e) => { if (ownsItemFont) itemFont.Dispose(); };

            Action syncDropDownMetrics = () =>
            {
                if (combo.IsDisposed) return;
                var texts = combo.Items.Cast<object>().Select(x => combo.GetItemText(x) ?? String.Empty).ToList();
                int rows = Math.Max(1, Math.Min(texts.Count, visibleItems));
                int scrollbar = texts.Count > rows ? SystemInformation.VerticalScrollBarWidth : 0;
                int chrome = 14 + scrollbar; // 6px margin on each side plus the list border
                int available = Math.Max(60, combo.ClientSize.Width - chrome);

                // Keep the popup within the combo width when the labels allow it, and shrink the
                // list font a little before letting the popup grow wider than its control.
                float[] sizes = { UiStyle.Font.Size, 8f, 7.5f };
                int longest = 0;
                bool fits = false;
                foreach (float size in sizes)
                {
                    Font probe = Math.Abs(size - UiStyle.Font.Size) < 0.01f
                        ? UiStyle.Font
                        : new Font(UiStyle.Font.FontFamily, size, UiStyle.Font.Style, GraphicsUnit.Point);
                    longest = texts.Select(t => TextRenderer.MeasureText(t, probe).Width).DefaultIfEmpty(0).Max();
                    fits = longest <= available;
                    bool last = Math.Abs(size - sizes[sizes.Length - 1]) < 0.01f;
                    if (fits || last)
                    {
                        if (!ReferenceEquals(probe, itemFont))
                        {
                            if (ownsItemFont) itemFont.Dispose();
                            itemFont = probe;
                            ownsItemFont = !ReferenceEquals(probe, UiStyle.Font);
                        }
                        break;
                    }
                    if (!ReferenceEquals(probe, UiStyle.Font)) probe.Dispose();
                }

                int width = fits
                    ? combo.ClientSize.Width
                    : Math.Min(longest + chrome + 2, Math.Max(220, Screen.FromControl(combo).WorkingArea.Width - 32));
                combo.DropDownWidth = Math.Max(combo.ClientSize.Width, width);
                combo.ItemHeight = Math.Max(16, TextRenderer.MeasureText("الوحدة الافتراضية", itemFont).Height + 4);
                combo.DropDownHeight = rows * combo.ItemHeight + 2;
            };

            combo.SizeChanged += (s, e) => syncDropDownMetrics();
            combo.HandleCreated += (s, e) => syncDropDownMetrics();
            combo.DataSourceChanged += (s, e) => syncDropDownMetrics();
            combo.DropDown += (s, e) => syncDropDownMetrics();
            combo.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                e.Graphics.FillRectangle(selected ? SystemBrushes.Highlight : SystemBrushes.Window, e.Bounds);
                var bounds = Rectangle.Inflate(e.Bounds, -6, 0);
                TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[e.Index]), itemFont, bounds,
                    selected ? SystemColors.HighlightText : SystemColors.WindowText,
                    TextFormatFlags.RightToLeft | TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (selected) e.DrawFocusRectangle();
            };
        }
    }

    internal static class UiMessageBox
    {
        public static DialogResult Show(string text) => Show(text, "رسالة", MessageBoxButtons.OK, MessageBoxIcon.Information);
        public static DialogResult Show(string text, string caption) => Show(text, caption, MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            text = text ?? String.Empty;
            using (var dialog = new Form())
            {
                dialog.Text = String.IsNullOrWhiteSpace(caption) ? "رسالة" : caption;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.ShowInTaskbar = false;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.RightToLeft = RightToLeft.Yes;
                dialog.RightToLeftLayout = false;
                dialog.Font = UiStyle.Font;
                dialog.BackColor = SystemColors.Window;
                UiStyle.ApplyFormIcon(dialog);

                const int width = 420;
                const int textWidth = 350;
                var measured = TextRenderer.MeasureText(text, UiStyle.Font, new Size(textWidth, 360),
                    TextFormatFlags.WordBreak | TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding);
                int contentHeight = Math.Max(40, Math.Min(300, measured.Height + 8));
                dialog.ClientSize = new Size(width, Math.Max(130, contentHeight + 66));

                var messageArea = new Panel { Dock = DockStyle.Fill, BackColor = SystemColors.Window, RightToLeft = RightToLeft.No };
                var messageIcon = new PictureBox { Size = new Size(32, 32), Location = new Point(18, 18), SizeMode = PictureBoxSizeMode.CenterImage, Image = IconFor(icon).ToBitmap() };
                var messageText = new Label
                {
                    Text = text,
                    Location = new Point(62, 14),
                    Size = new Size(width - 78, contentHeight),
                    TextAlign = ContentAlignment.MiddleRight,
                    RightToLeft = RightToLeft.Yes,
                    AutoEllipsis = false
                };
                messageArea.Controls.Add(messageText);
                messageArea.Controls.Add(messageIcon);

                var footer = new Panel { Dock = DockStyle.Bottom, Height = 42, BackColor = SystemColors.Control, RightToLeft = RightToLeft.No };
                var buttonsPanel = new FlowLayoutPanel
                {
                    Dock = DockStyle.Right,
                    AutoSize = true,
                    FlowDirection = FlowDirection.RightToLeft,
                    WrapContents = false,
                    Padding = new Padding(0, 6, 12, 0),
                    RightToLeft = RightToLeft.Yes
                };
                Button affirmative = null;
                Button negative = null;
                if (buttons == MessageBoxButtons.YesNo)
                {
                    negative = MakeButton("لا", DialogResult.No);
                    affirmative = MakeButton("نعم", DialogResult.Yes);
                    buttonsPanel.Controls.Add(negative);
                    buttonsPanel.Controls.Add(affirmative);
                }
                else if (buttons == MessageBoxButtons.OKCancel)
                {
                    negative = MakeButton("إلغاء", DialogResult.Cancel);
                    affirmative = MakeButton("موافق", DialogResult.OK);
                    buttonsPanel.Controls.Add(negative);
                    buttonsPanel.Controls.Add(affirmative);
                }
                else
                {
                    affirmative = MakeButton("موافق", DialogResult.OK);
                    buttonsPanel.Controls.Add(affirmative);
                }
                footer.Controls.Add(buttonsPanel);
                dialog.Controls.Add(messageArea);
                dialog.Controls.Add(footer);
                dialog.AcceptButton = affirmative;
                dialog.CancelButton = negative ?? affirmative;
                if (buttons == MessageBoxButtons.YesNo) dialog.CancelButton = negative;

                var owner = Form.ActiveForm;
                return owner != null && !owner.IsDisposed ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            }
        }

        private static Button MakeButton(string text, DialogResult result)
        {
            var button = new Button { Text = text, DialogResult = result, Margin = new Padding(3, 0, 3, 0), Font = UiStyle.Font };
            UiStyle.ApplyStandardSize(button, UiStyle.ButtonSizeCategory.Dialog);
            return button;
        }

        private static Icon IconFor(MessageBoxIcon icon)
        {
            switch (icon)
            {
                case MessageBoxIcon.Error: return SystemIcons.Error;
                case MessageBoxIcon.Warning: return SystemIcons.Warning;
                case MessageBoxIcon.Question: return SystemIcons.Question;
                default: return SystemIcons.Information;
            }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ReportUnhandled(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ReportUnhandled(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        private static void ReportUnhandled(Exception error)
        {
            try
            {
                UiMessageBox.Show("حدث خطأ غير متوقع وأُوقفت العملية الحالية.\n\n" + (error == null ? "خطأ غير معروف." : error.Message),
                    "خطأ غير متوقع", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }
    }

    internal sealed class MainForm : Form
    {
        private CompanyProfile selectedProfile;
        private Guid? selectedUserGuid;
        private string selectedUserName;
        private readonly Label welcome = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "اختر قاعدة الشركة من نافذة الاتصال، ثم افتح تعديل الأسعار أو قائمة الفواتير من القوائم العلوية.",
            AutoSize = false
        };
        private readonly Label connectionStatus = new Label { AutoSize = true, Text = "غير متصل" };

        public MainForm()
        {
            Text = "إدارة أسعار المواد";
            ClientSize = new Size(1100, 700);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            WindowState = FormWindowState.Maximized;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;

            var menu = new MenuStrip { Dock = DockStyle.Top, RightToLeft = RightToLeft.Yes, ImageScalingSize = new Size(18, 18) };
            menu.Font = UiStyle.Font;
            var fileMenu = new ToolStripMenuItem("ملف");
            var connectionItem = new ToolStripMenuItem("اتصال قاعدة البيانات...") { Image = ActionIconFactory.Create(ActionGlyph.Database) };
            var exitItem = new ToolStripMenuItem("خروج");
            fileMenu.DropDownItems.Add(connectionItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(exitItem);
            var materialsMenu = new ToolStripMenuItem("مواد");
            var pricesItem = new ToolStripMenuItem("تعديل الأسعار") { Image = ActionIconFactory.Create(ActionGlyph.New) };
            var historyItem = new ToolStripMenuItem("سجل التعديل") { Image = ActionIconFactory.Create(ActionGlyph.Search) };
            materialsMenu.DropDownItems.Add(pricesItem);
            materialsMenu.DropDownItems.Add(historyItem);
            var invoicesMenu = new ToolStripMenuItem("فواتير");
            var invoiceListItem = new ToolStripMenuItem("قائمة الفواتير") { Image = ActionIconFactory.Create(ActionGlyph.Browse) };
            invoicesMenu.DropDownItems.Add(invoiceListItem);
            var toolsMenu = new ToolStripMenuItem("أدوات");
            var settingsMenu = new ToolStripMenuItem("إعدادات");
            var materialFieldsItem = new ToolStripMenuItem("تعديل أسماء حقول المواد") { Image = ActionIconFactory.Create(ActionGlyph.Edit) };
            settingsMenu.DropDownItems.Add(materialFieldsItem);
            toolsMenu.DropDownItems.Add(settingsMenu);
            var helpMenu = new ToolStripMenuItem("مساعدة");
            var aboutItem = new ToolStripMenuItem("حول البرنامج") { Image = UiStyle.CreateAppIconBitmap() };
            helpMenu.DropDownItems.Add(aboutItem);
            menu.Items.Add(fileMenu);
            menu.Items.Add(materialsMenu);
            menu.Items.Add(invoicesMenu);
            menu.Items.Add(toolsMenu);
            menu.Items.Add(helpMenu);

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 32, Padding = new Padding(10, 5, 10, 0) };
            footer.Controls.Add(connectionStatus);
            Controls.Add(welcome);
            Controls.Add(footer);
            Controls.Add(menu);
            MainMenuStrip = menu;
            UiStyle.Apply(this);

            connectionItem.Click += (s, e) => ChooseConnection();
            pricesItem.Click += (s, e) => OpenPriceEditor();
            historyItem.Click += (s, e) => OpenMaterialHistory();
            invoiceListItem.Click += (s, e) => OpenInvoiceList();
            materialFieldsItem.Click += (s, e) => OpenMaterialFieldSettings();
            aboutItem.Click += (s, e) => { using (var about = new AboutDialog()) about.ShowDialog(this); };
            exitItem.Click += (s, e) => Close();
            Shown += (s, e) => BeginInvoke(new Action(ChooseConnection));
        }

        private void ChooseConnection()
        {
            using (var dialog = new CompanyChooserDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                CompanyProfile candidate = dialog.SelectedProfile;
                try
                {
                    string connectionString = candidate.BuildConnectionString();
                    using (var connection = new SqlConnection(connectionString)) connection.Open();
                    using (var login = new UserLoginDialog())
                    {
                        if (login.ShowDialog(this) != DialogResult.OK) return;
                        Guid? userGuid = PriceEditorForm.FindAmeenUser(connectionString, login.LoginName);
                        if (!userGuid.HasValue)
                        {
                            UiMessageBox.Show("لم يتم العثور على اسم المستخدم في جدول مستخدمي قاعدة الأمين المحددة. تحقق من اختيار الشركة والاسم.", "رفض تسجيل الدخول", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        selectedUserGuid = userGuid;
                        selectedUserName = login.LoginName;
                    }
                    selectedProfile = candidate;
                    connectionStatus.Text = "متصل بقاعدة البيانات: " + candidate.Database + " — الخادم: " + candidate.Server + " — المستخدم: " + selectedUserName;
                }
                catch (Exception ex)
                {
                    UiMessageBox.Show("تعذر الاتصال بقاعدة البيانات. تحقق من الخادم وبيانات الدخول.\n\n" + ex.Message,
                        "فشل الاتصال", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OpenPriceEditor()
        {
            using (var editor = new PriceEditorForm(selectedProfile, selectedUserGuid, selectedUserName)) editor.ShowDialog(this);
        }

        private void OpenMaterialHistory()
        {
            if (selectedProfile == null)
            {
                UiMessageBox.Show("اتصل بقاعدة الشركة أولاً من قائمة «ملف».", "الاتصال مطلوب", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var history = new MaterialHistoryForm(selectedProfile)) history.ShowDialog(this);
        }

        private void OpenInvoiceList()
        {
            if (selectedProfile == null || !selectedUserGuid.HasValue)
            {
                UiMessageBox.Show("اتصل بقاعدة الشركة وسجّل الدخول أولاً من قائمة «ملف».", "الاتصال مطلوب", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var invoices = new InvoiceListForm(selectedProfile, selectedUserGuid.Value, selectedUserName)) invoices.ShowDialog(this);
        }

        private void OpenMaterialFieldSettings()
        {
            if (selectedProfile == null)
            {
                UiMessageBox.Show("اتصل بقاعدة الشركة أولاً من قائمة «ملف» حتى تُحفظ أسماء الحقول لهذه القاعدة.", "الاتصال مطلوب", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var settings = new FieldCaptionSettingsForm(selectedProfile.Server, selectedProfile.Database, selectedProfile.CompanyName))
                settings.ShowDialog(this);
        }
    }

    internal static class FieldCaptionSettings
    {
        public static string Identity(string server, string database) => (server ?? "").Trim() + "|" + (database ?? "").Trim();

        private static string SettingsPath(string identity)
        {
            byte[] bytes;
            using (var sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(identity ?? ""));
            string key = BitConverter.ToString(bytes).Replace("-", "");
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlAmeenPriceGrid", "Settings");
            return Path.Combine(directory, "field-captions-" + key + ".xml");
        }

        public static Dictionary<string, string> Load(string identity)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string path = SettingsPath(identity);
            if (!File.Exists(path)) return result;
            try
            {
                foreach (var element in XDocument.Load(path).Root.Elements("Field"))
                {
                    string key = (string)element.Attribute("key");
                    string caption = (string)element.Attribute("caption");
                    if (!String.IsNullOrWhiteSpace(key) && !String.IsNullOrWhiteSpace(caption)) result[key] = caption.Trim();
                }
            }
            catch { }
            return result;
        }

        public static void Save(string identity, IDictionary<string, string> captions)
        {
            string path = SettingsPath(identity);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var document = new XDocument(new XElement("FieldCaptions",
                captions.Where(x => !String.IsNullOrWhiteSpace(x.Value))
                    .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(x => new XElement("Field", new XAttribute("key", x.Key), new XAttribute("caption", x.Value.Trim())))));
            string temporary = path + ".tmp";
            document.Save(temporary);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }

    internal sealed class FieldCaptionSettingsForm : Form
    {
        private readonly string identity;
        private readonly DataGridView grid = new DataGridView();
        private readonly Button saveButton = new Button { Text = "موافق" };
        private readonly Button applyButton = new Button { Text = "تطبيق", Enabled = false };
        private readonly Button resetButton = new Button { Text = "استعادة الافتراضي" };
        private readonly Button cancelButton = new Button { Text = "إلغاء", DialogResult = DialogResult.Cancel };

        private static readonly string[] CardFields = {
            "Code", "Name", "LatinName", "BarCode", "Qty", "BarCode2", "BarCode3", "Dim", "Pos", "Origin", "Company", "Spec", "Color", "Provenance", "Quality", "Model", "AvgPrice", "LastPrice",
            "AvailableQty", "Unity", "Unit2", "Unit3", "AvailableQty2", "AvailableQty3", "Unit2Fact", "Unit3Fact", "Type", "CBM", "KGS", "Source", "GroupName", "GroupCode", "ModifiedDate", "LastModified", "EditDate", "Size", "Measure", "Discount"
        };
        private static readonly string[] PriceFields = {
            "Whole", "Half", "Vendor", "Export", "Retail", "EndUser", "Whole2", "Half2", "Vendor2", "Export2", "Retail2", "EndUser2", "Whole3", "Half3", "Vendor3", "Export3", "Retail3", "EndUser3"
        };

        public FieldCaptionSettingsForm(string server, string database, string companyName)
        {
            identity = FieldCaptionSettings.Identity(server, database);
            Text = "إعدادات — أسماء حقول المواد" + (String.IsNullOrWhiteSpace(companyName) ? "" : " — " + companyName);
            Size = new Size(760, 560);
            MinimumSize = new Size(620, 440);
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;
            BuildUi();
            LoadRows();
        }

        private void BuildUi()
        {
            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            grid.MultiSelect = false;
            grid.BackgroundColor = Color.White;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(190, 215, 235);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(220, 234, 243);
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Field", HeaderText = "الحقل", ReadOnly = true, FillWeight = 80 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Caption", HeaderText = "الاسم", FillWeight = 95 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Description", HeaderText = "الوصف", ReadOnly = true, FillWeight = 105 });
            grid.Columns["Field"].DisplayIndex = 0;
            grid.Columns["Caption"].DisplayIndex = 1;
            grid.Columns["Description"].DisplayIndex = 2;
            grid.CellValueChanged += (s, e) => applyButton.Enabled = true;
            grid.CurrentCellDirtyStateChanged += (s, e) => { if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit); };

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(4, 7, 4, 2) };
            buttons.Controls.AddRange(new Control[] { saveButton, applyButton, resetButton, cancelButton });
            Controls.Add(grid);
            Controls.Add(buttons);
            AcceptButton = saveButton;
            CancelButton = cancelButton;
            saveButton.Click += (s, e) => { if (Save()) DialogResult = DialogResult.OK; };
            applyButton.Click += (s, e) => Save();
            resetButton.Click += (s, e) => ResetDefaults();
            UiStyle.ApplyStandardSize(saveButton, UiStyle.ButtonSizeCategory.Dialog);
            UiStyle.ApplyStandardSize(applyButton, UiStyle.ButtonSizeCategory.Dialog);
            UiStyle.ApplyStandardSize(resetButton, UiStyle.ButtonSizeCategory.Standard);
            UiStyle.ApplyStandardSize(cancelButton, UiStyle.ButtonSizeCategory.Dialog);
            UiStyle.Apply(this);
        }

        private void LoadRows()
        {
            var saved = FieldCaptionSettings.Load(identity);
            foreach (string key in CardFields.Concat(PriceFields))
            {
                string caption = saved.ContainsKey(key) ? saved[key] : DefaultCaption(key);
                grid.Rows.Add(key, caption, PriceFields.Contains(key) ? "أسماء أسعار المواد" : "حقول بطاقة المادة");
            }
        }

        private bool Save()
        {
            try
            {
                grid.EndEdit();
                var saved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataGridViewRow row in grid.Rows)
                {
                    string key = Convert.ToString(row.Cells["Field"].Value, CultureInfo.InvariantCulture);
                    string caption = Convert.ToString(row.Cells["Caption"].Value, CultureInfo.InvariantCulture).Trim();
                    if (String.IsNullOrWhiteSpace(caption)) caption = DefaultCaption(key);
                    saved[key] = caption;
                }
                FieldCaptionSettings.Save(identity, saved);
                applyButton.Enabled = false;
                return true;
            }
            catch (Exception ex)
            {
                UiMessageBox.Show("تعذر حفظ أسماء الحقول.\n\n" + ex.Message, "فشل الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void ResetDefaults()
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                string key = Convert.ToString(row.Cells["Field"].Value, CultureInfo.InvariantCulture);
                row.Cells["Caption"].Value = DefaultCaption(key);
            }
            applyButton.Enabled = true;
        }

        private static string DefaultCaption(string key)
        {
            var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                {"Code","رمز المادة"},{"Name","المادة"},{"LatinName","الاسم اللاتيني"},{"BarCode","رمز الباركود"},{"Qty","الكمية"},
                {"BarCode2","باركود الوحدة الثانية"},{"BarCode3","باركود الوحدة الثالثة"},{"Dim","القياس"},{"Pos","مكان التواجد"},
                {"Origin","بلد المنشأ"},{"Company","الشركة المصنعة"},{"Spec","المواصفات"},{"Color","اللون"},{"Provenance","المنشأ"},
                {"Quality","النوعية"},{"Model","الطراز"},{"AvgPrice","السعر الوسطي"},{"LastPrice","سعر آخر شراء"},
                {"AvailableQty","الكمية حسب المستودع"},{"Unity","الوحدة"},{"Unit2","الوحدة الثانية"},{"Unit3","الوحدة الثالثة"},
                {"AvailableQty2","كمية 2"},{"AvailableQty3","كمية 3"},{"Unit2Fact","عامل تحويل الوحدة الثانية"},{"Unit3Fact","عامل تحويل الوحدة الثالثة"},
                {"Type","نوع المادة"},{"CBM","CBM"},{"KGS","KGS"},{"Source","المصدر"},{"GroupName","المجموعة"},{"GroupCode","رمز المجموعة"},
                {"ModifiedDate","تاريخ التعديل"},{"LastModified","تاريخ التعديل"},{"EditDate","تاريخ التعديل"},{"Size","القياس"},{"Measure","القياس"},{"Discount","الخصم"}
            };
            string baseLabel;
            if (labels.TryGetValue(key ?? "", out baseLabel)) return baseLabel;
            if (String.IsNullOrEmpty(key)) return "";
            bool unit2 = key.EndsWith("2", StringComparison.Ordinal);
            bool unit3 = key.EndsWith("3", StringComparison.Ordinal);
            string priceKey = unit2 || unit3 ? key.Substring(0, key.Length - 1) : key;
            var priceLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                {"Whole","الجملة"},{"Half","نصف الجملة"},{"Vendor","المصلح"},{"Export","سعر التاجر"},{"Retail","المفرق"},{"EndUser","المستهلك"}
            };
            return priceLabels.ContainsKey(priceKey) ? priceLabels[priceKey] + " — الوحدة " + (unit2 ? "الثانية" : unit3 ? "الثالثة" : "الأولى") : key;
        }
    }

    internal sealed class InvoiceTypeOption
    {
        public Guid? Id { get; private set; }
        public string Name { get; private set; }
        public InvoiceTypeOption(Guid? id, string name) { Id = id; Name = name ?? ""; }
        public override string ToString() => Name;
    }

    internal sealed class InvoiceListForm : Form
    {
        private readonly CompanyProfile profile;
        private readonly Guid userGuid;
        private readonly string userName;
        private readonly ComboBox sourceType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DateTimePicker fromDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Width = 125 };
        private readonly DateTimePicker toDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Width = 125 };
        private readonly TextBox searchText = new TextBox { Width = 230 };
        private readonly Button searchButton = new Button { Text = "بحث" };
        private readonly Button detailsButton = new Button { Text = "تفاصيل", Enabled = false };
        private readonly Button deleteButton = new Button { Text = "حذف الفاتورة", Enabled = false };
        private readonly Button closeButton = new Button { Text = "إغلاق" };
        private static readonly Font InvoiceListFont = new Font(UiStyle.Font.FontFamily, 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        private readonly DataGridView grid = new DataGridView();
        private readonly Label status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Text = "اختر الفترة ونوع الفاتورة ثم اضغط بحث." };
        private DataTable invoices;
        private bool loadingInvoiceDetails;
        private bool loadingInvoices;

        public InvoiceListForm(CompanyProfile companyProfile, Guid currentUserGuid, string currentUserName)
        {
            profile = companyProfile ?? throw new ArgumentNullException(nameof(companyProfile));
            userGuid = currentUserGuid;
            userName = currentUserName ?? "";
            Text = "قائمة الفواتير";
            Size = new Size(1120, 720);
            MinimumSize = new Size(900, 580);
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = true;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 3, RightToLeft = RightToLeft.Yes };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 8, RowCount = 1, RightToLeft = RightToLeft.Yes, Padding = new Padding(3) };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 74));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 74));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            AddInvoiceFilter(filters, "نوع الفاتورة", sourceType, 0, 0);
            AddInvoiceFilter(filters, "من تاريخ", fromDate, 2, 0);
            AddInvoiceFilter(filters, "إلى تاريخ", toDate, 4, 0);
            AddInvoiceFilter(filters, "بحث", searchText, 6, 0);
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoGenerateColumns = true;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            grid.BackgroundColor = Color.White;
            grid.RightToLeft = RightToLeft.Yes;
            grid.DataBindingComplete += (s, e) => ConfigureInvoiceGrid();
            grid.SelectionChanged += (s, e) => UpdateInvoiceActionState();
            grid.CellDoubleClick += (s, e) => ShowInvoiceItems();

            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, RightToLeft = RightToLeft.Yes };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 470));
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            footer.Controls.Add(status, 0, 0);
            footer.SetColumnSpan(status, 2);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, RightToLeft = RightToLeft.Yes, Padding = new Padding(0, 2, 0, 0) };
            actions.Controls.Add(closeButton);
            actions.Controls.Add(detailsButton);
            actions.Controls.Add(deleteButton);
            actions.Controls.Add(searchButton);
            footer.Controls.Add(actions, 1, 1);
            layout.Controls.Add(filters, 0, 0);
            layout.Controls.Add(grid, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            Controls.Add(layout);
            UiStyle.Apply(this);
            UiStyle.ApplyIconButton(searchButton, ActionGlyph.Search, 18);
            UiStyle.ApplyIconButton(detailsButton, ActionGlyph.Browse, 18);
            UiStyle.ApplyIconButton(deleteButton, ActionGlyph.Delete, 18);
            UiStyle.ApplyIconButton(closeButton, ActionGlyph.Cancel, 18);
            ApplyInvoiceListFont(this);
            fromDate.Value = new DateTime(DateTime.Today.Year, 1, 1);
            toDate.Value = DateTime.Today;
            searchButton.Click += (s, e) => LoadInvoices();
            detailsButton.Click += (s, e) => ShowInvoiceItems();
            deleteButton.Click += (s, e) => DeleteSelectedInvoice();
            closeButton.Click += (s, e) => Close();
            searchText.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; LoadInvoices(); } };
            Shown += (s, e) => LoadInvoiceTypes();
            AcceptButton = searchButton;
        }

        private static void AddInvoiceFilter(TableLayoutPanel panel, string title, Control control, int labelColumn, int row)
        {
            panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(2, 0, 4, 0) }, labelColumn, row);
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(2, 3, 2, 2);
            panel.Controls.Add(control, labelColumn + 1, row);
        }

        private static void ApplyInvoiceListFont(Control control)
        {
            control.Font = InvoiceListFont;
            var dataGrid = control as DataGridView;
            if (dataGrid != null)
            {
                dataGrid.DefaultCellStyle.Font = InvoiceListFont;
                dataGrid.ColumnHeadersDefaultCellStyle.Font = InvoiceListFont;
            }
            foreach (Control child in control.Controls) ApplyInvoiceListFont(child);
        }

        private async void LoadInvoiceTypes()
        {
            searchButton.Enabled = false;
            status.Text = "جارٍ تحميل أنواع الفواتير...";
            try
            {
                string connectionString = profile.BuildConnectionString();
                List<InvoiceTypeOption> types = await Task.Run(() =>
                {
                    var result = new List<InvoiceTypeOption> { new InvoiceTypeOption(null, "كل الأنواع") };
                    using (var connection = new SqlConnection(connectionString))
                    using (var command = new SqlCommand(
                        "SELECT bt.GUID, COALESCE(NULLIF(bt.Name,N''), NULLIF(bt.LatinName,N''), bt.Abbrev, N'') AS TypeName " +
                        "FROM dbo.bt000 bt INNER JOIN dbo.fnGetBillsTypesList(NULL,@userGuid) sec ON sec.GUID=bt.GUID " +
                        "ORDER BY ISNULL(bt.SortNum,2147483647), bt.Name", connection) { CommandTimeout = 120 })
                    {
                        command.Parameters.Add("@userGuid", SqlDbType.UniqueIdentifier).Value = userGuid;
                        connection.Open();
                        using (var reader = command.ExecuteReader())
                            while (reader.Read()) result.Add(new InvoiceTypeOption(reader.GetGuid(0), reader.IsDBNull(1) ? "" : reader.GetString(1)));
                    }
                    return result;
                });
                if (IsDisposed) return;
                sourceType.Items.Clear();
                sourceType.Items.AddRange(types.ToArray());
                sourceType.SelectedIndex = 0;
                UiStyle.ConfigureFilterCombo(sourceType, 18);
                LoadInvoices();
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                searchButton.Enabled = false;
                status.Text = "تعذر تحميل أنواع الفواتير من قاعدة الشركة.";
                UiMessageBox.Show("تعذر قراءة أنواع الفواتير أو صلاحيات المستخدم من القاعدة.\n\n" + ex.Message,
                    "تعذر تحميل الفواتير", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void LoadInvoices()
        {
            if (loadingInvoices) return;
            loadingInvoices = true;
            searchButton.Enabled = false;
            detailsButton.Enabled = false;
            deleteButton.Enabled = false;
            Cursor = Cursors.WaitCursor;
            status.Text = "جارٍ تحميل قائمة الفواتير...";
            try
            {
                Guid? typeId = (sourceType.SelectedItem as InvoiceTypeOption)?.Id;
                string term = searchText.Text.Trim();
                DateTime startDate = fromDate.Value.Date;
                DateTime endDate = toDate.Value.Date.AddDays(1);
                string connectionString = profile.BuildConnectionString();
                DataTable loaded = await Task.Run(() =>
                {
                    const string sql =
                        "SELECT b.GUID AS BillGuid, b.TypeGUID AS TypeGuid, b.PayType AS PayType, b.Date AS BillDate, b.Number AS BillNumber, " +
                        "v.BillType_Name AS BillType, v.Bill_CustomerName AS CustomerName, v.Bill_StoreName AS StoreName, " +
                        "CASE WHEN dbo.fnGetUserBillSec_ReadPrice(@userGuid,b.TypeGUID)>=b.Security THEN v.Bill_NetTotal ELSE NULL END AS BillTotal, " +
                        "v.Bill_CurrencyName AS CurrencyName, v.Bill_CurrencyVal AS CurrencyVal, v.Bill_CustAccountDesc AS CustomerAccount, " +
                        "b.FirstPay AS FirstPay, v.Bill_Notes AS Notes, b.IsPosted AS IsPosted, " +
                        "CASE WHEN dbo.fnGetUserBillSec_Delete(@userGuid,b.TypeGUID)>=b.Security THEN 1 ELSE 0 END AS CanDelete " +
                        "FROM dbo.bu000 b INNER JOIN dbo.vo_bill v ON v.Bill_Guid=b.GUID " +
                        "INNER JOIN dbo.fnGetBillsTypesList(NULL,@userGuid) sec ON sec.GUID=b.TypeGUID " +
                        "WHERE b.Date>=@fromDate AND b.Date<@toDate AND (@typeGuid IS NULL OR b.TypeGUID=@typeGuid) " +
                        "AND dbo.fnGetUserBillSec_Browse(@userGuid,b.TypeGUID)>=b.Security " +
                        "AND (@term=N'' OR CONVERT(nvarchar(30),b.Number) LIKE N'%'+@term+N'%' OR ISNULL(v.Bill_CustomerName,N'') LIKE N'%'+@term+N'%' OR ISNULL(v.Bill_Notes,N'') LIKE N'%'+@term+N'%') " +
                        "ORDER BY b.Date DESC,b.Number DESC";
                    using (var connection = new SqlConnection(connectionString))
                    using (var command = new SqlCommand(sql, connection) { CommandTimeout = 120 })
                    {
                        command.Parameters.Add("@userGuid", SqlDbType.UniqueIdentifier).Value = userGuid;
                        command.Parameters.Add("@fromDate", SqlDbType.DateTime).Value = startDate;
                        command.Parameters.Add("@toDate", SqlDbType.DateTime).Value = endDate;
                        command.Parameters.Add("@typeGuid", SqlDbType.UniqueIdentifier).Value = typeId.HasValue ? (object)typeId.Value : DBNull.Value;
                        command.Parameters.Add("@term", SqlDbType.NVarChar, 250).Value = term;
                        connection.Open();
                        var result = new DataTable();
                        using (var adapter = new SqlDataAdapter(command)) adapter.Fill(result);
                        return result;
                    }
                });
                if (IsDisposed) return;
                invoices = loaded;
                grid.DataSource = invoices;
                ConfigureInvoiceGrid();
                status.Text = "عدد الفواتير: " + invoices.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) + " — قاعدة البيانات: " + profile.Database + " — المستخدم: " + userName;
                UpdateInvoiceActionState();
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                invoices = null;
                grid.DataSource = null;
                deleteButton.Enabled = false;
                status.Text = "تعذر تحميل قائمة الفواتير.";
                UiMessageBox.Show("تعذر قراءة قائمة الفواتير أو الفواتير المرتبطة.\n\n" + ex.Message,
                    "تعذر تحميل الفواتير", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                loadingInvoices = false;
                if (!IsDisposed)
                {
                    Cursor = Cursors.Default;
                    searchButton.Enabled = true;
                }
            }
        }

        private void ConfigureInvoiceGrid()
        {
            if (!grid.Columns.Contains("BillGuid")) return;
            foreach (string hidden in new[] { "BillGuid", "TypeGuid", "PayType", "CanDelete" }) grid.Columns[hidden].Visible = false;
            SetInvoiceColumn("BillNumber", "رقم الفاتورة", 85);
            SetInvoiceColumn("BillDate", "التاريخ", 105, "yyyy-MM-dd");
            SetInvoiceColumn("BillType", "نوع الفاتورة", 155);
            SetInvoiceColumn("CustomerName", "اسم العميل", 190);
            SetInvoiceColumn("StoreName", "المستودع", 130);
            SetInvoiceColumn("BillTotal", "الإجمالي", 115, "N4");
            SetInvoiceColumn("CurrencyName", "العملة", 95);
            SetInvoiceColumn("IsPosted", "مرحّلة", 65);
            SetInvoiceColumn("Notes", "البيان", 240);
            grid.Columns["Notes"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }

        private void SetInvoiceColumn(string key, string title, int width, string format = null)
        {
            if (!grid.Columns.Contains(key)) return;
            var column = grid.Columns[key];
            column.HeaderText = title;
            column.Width = width;
            if (format != null) column.DefaultCellStyle.Format = format;
        }

        private DataRow SelectedInvoiceRow()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.DataBoundItem == null) return null;
            return (grid.CurrentRow.DataBoundItem as DataRowView)?.Row;
        }

        private void UpdateInvoiceActionState()
        {
            DataRow row = SelectedInvoiceRow();
            detailsButton.Enabled = row != null;
            deleteButton.Enabled = row != null && row.Table.Columns.Contains("CanDelete") && row["CanDelete"] != DBNull.Value && Convert.ToInt32(row["CanDelete"], CultureInfo.InvariantCulture) == 1;
        }

        private async void ShowInvoiceItems()
        {
            DataRow row = SelectedInvoiceRow();
            if (row == null) return;
            Guid billGuid = (Guid)row["BillGuid"];
            if (loadingInvoiceDetails) return;
            loadingInvoiceDetails = true;
            detailsButton.Enabled = false;
            Cursor = Cursors.WaitCursor;
            status.Text = "جارٍ تحميل تفاصيل الفاتورة...";
            try
            {
                string connectionString = profile.BuildConnectionString();
                DataTable lines = await Task.Run(() =>
                {
                    const string sql =
                        "SELECT bi.Number AS LineNumber, mt.Code AS MaterialCode, mt.Name AS MaterialName, " +
                        "bi.Qty, bi.Qty2, bi.Qty3, mt.Unity AS Unit1, mt.Unit2, mt.Unit3, bi.Unity AS UnitFactor, " +
                        "bi.Price, CAST(ISNULL(bi.Qty,0)*ISNULL(bi.Price,0) AS float) AS LineTotal, " +
                        "bi.Discount, bi.Extra, bi.VAT, st.Name AS StoreName, bi.Notes " +
                        "FROM dbo.bi000 bi LEFT JOIN dbo.mt000 mt ON mt.GUID=bi.MatGUID " +
                        "LEFT JOIN dbo.st000 st ON st.GUID=bi.StoreGUID WHERE bi.ParentGUID=@guid ORDER BY bi.Number";
                    using (var connection = new SqlConnection(connectionString))
                    using (var command = new SqlCommand(sql, connection) { CommandTimeout = 120 })
                    {
                        command.Parameters.Add("@guid", SqlDbType.UniqueIdentifier).Value = billGuid;
                        connection.Open();
                        var result = new DataTable();
                        using (var adapter = new SqlDataAdapter(command)) adapter.Fill(result);
                        return result;
                    }
                });
                if (IsDisposed) return;
                using (var dialog = new InvoiceViewDialog(row, lines)) dialog.ShowDialog(this);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    UiMessageBox.Show("تعذر عرض تفاصيل الفاتورة.\n\n" + ex.Message, "تعذر قراءة التفاصيل", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                loadingInvoiceDetails = false;
                if (!IsDisposed)
                {
                    Cursor = Cursors.Default;
                    UpdateInvoiceActionState();
                }
            }
        }

        private void DeleteSelectedInvoice()
        {
            DataRow row = SelectedInvoiceRow();
            if (row == null || row["BillGuid"] == DBNull.Value || row["TypeGuid"] == DBNull.Value) return;

            Guid billGuid = (Guid)row["BillGuid"];
            Guid typeGuid = (Guid)row["TypeGuid"];
            string invoiceNumber = Convert.ToString(row["BillNumber"], CultureInfo.CurrentCulture);
            string billType = Convert.ToString(row["BillType"], CultureInfo.CurrentCulture);
            DialogResult answer = UiMessageBox.Show(
                "سيتم حذف الفاتورة رقم " + invoiceNumber + " من نوع «" + billType + "» نهائياً من قاعدة الأمين. " +
                "إذا كانت مرحّلة فسيُلغي إجراء الأمين ترحيلها أولاً. لا يمكن التراجع عن الحذف.\n\nهل تريد المتابعة؟",
                "تأكيد حذف الفاتورة", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes) return;

            bool deleted = false;
            try
            {
                using (var connection = new SqlConnection(profile.BuildConnectionString()))
                {
                    connection.Open();
                    using (var register = new SqlCommand("EXEC dbo.prcConnections_Add @userGuid, 0", connection))
                    {
                        register.Parameters.Add("@userGuid", SqlDbType.UniqueIdentifier).Value = userGuid;
                        register.ExecuteNonQuery();
                    }

                    try
                    {
                        using (var permission = new SqlCommand(
                            "SELECT COUNT(*) FROM dbo.bu000 b WHERE b.GUID=@billGuid AND b.TypeGUID=@typeGuid " +
                            "AND dbo.fnGetUserBillSec_Delete(@userGuid,b.TypeGUID)>=b.Security", connection))
                        {
                            permission.Parameters.Add("@billGuid", SqlDbType.UniqueIdentifier).Value = billGuid;
                            permission.Parameters.Add("@typeGuid", SqlDbType.UniqueIdentifier).Value = typeGuid;
                            permission.Parameters.Add("@userGuid", SqlDbType.UniqueIdentifier).Value = userGuid;
                            if (Convert.ToInt32(permission.ExecuteScalar(), CultureInfo.InvariantCulture) != 1)
                                throw new UnauthorizedAccessException("الفاتورة لم تعد موجودة أو أن المستخدم لا يملك صلاحية حذفها.");
                        }

                        using (var tx = connection.BeginTransaction(IsolationLevel.ReadCommitted))
                        {
                            try
                            {
                                // Same order as Al-Ameen's own delete flow: unpost (lets the
                                // posted-bill triggers clean entries), remove the lines, then the bill.
                                using (var unpost = new SqlCommand("UPDATE dbo.bu000 SET IsPosted=0 WHERE GUID=@billGuid", connection, tx))
                                {
                                    unpost.Parameters.Add("@billGuid", SqlDbType.UniqueIdentifier).Value = billGuid;
                                    unpost.ExecuteNonQuery();
                                }
                                using (var lines = new SqlCommand("DELETE dbo.bi000 WHERE ParentGUID=@billGuid", connection, tx))
                                {
                                    lines.CommandTimeout = 120;
                                    lines.Parameters.Add("@billGuid", SqlDbType.UniqueIdentifier).Value = billGuid;
                                    lines.ExecuteNonQuery();
                                }
                                using (var delete = new SqlCommand("dbo.prcBill_delete", connection, tx))
                                {
                                    delete.CommandType = CommandType.StoredProcedure;
                                    delete.CommandTimeout = 120;
                                    delete.Parameters.Add("@GUID", SqlDbType.UniqueIdentifier).Value = billGuid;
                                    delete.ExecuteNonQuery();
                                }

                                using (var verify = new SqlCommand(
                                    "SELECT (SELECT COUNT(*) FROM dbo.bu000 WHERE GUID=@billGuid) + (SELECT COUNT(*) FROM dbo.bi000 WHERE ParentGUID=@billGuid)", connection, tx))
                                {
                                    verify.Parameters.Add("@billGuid", SqlDbType.UniqueIdentifier).Value = billGuid;
                                    if (Convert.ToInt32(verify.ExecuteScalar(), CultureInfo.InvariantCulture) != 0)
                                        throw new InvalidOperationException("لم يؤكد التحقق إزالة الفاتورة وبنودها من قاعدة البيانات.");
                                }
                                tx.Commit();
                            }
                            catch
                            {
                                try { tx.Rollback(); } catch { }
                                throw;
                            }
                        }
                        deleted = true;
                    }
                    finally
                    {
                        try { using (var cleanup = new SqlCommand("EXEC dbo.prcConnections_Clean 1", connection)) cleanup.ExecuteNonQuery(); }
                        catch { }
                    }
                }

                status.Text = "تم حذف الفاتورة رقم " + invoiceNumber + ".";
                UiMessageBox.Show("تم حذف الفاتورة رقم " + invoiceNumber + " بنجاح.",
                    "اكتمل الحذف", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadInvoices();
            }
            catch (Exception ex)
            {
                status.Text = deleted ? "حُذفت الفاتورة؛ تعذر تحديث القائمة." : "تعذر تأكيد نتيجة حذف الفاتورة.";
                UiMessageBox.Show(
                    (deleted
                        ? "تم حذف الفاتورة، لكن تعذر إكمال تحديث الشاشة. حدّث القائمة للتحقق."
                        : "تعذر تأكيد نتيجة الحذف. حدّث القائمة قبل إعادة المحاولة لتجنب تكرار الإجراء.") +
                    "\n\n" + ex.Message,
                    "تعذر تأكيد الحذف", MessageBoxButtons.OK, MessageBoxIcon.Error);
                if (deleted) LoadInvoices();
            }
        }


    }

    internal sealed class InvoiceViewDialog : Form
    {
        public InvoiceViewDialog(DataRow invoice, DataTable lines)
        {
            string invoiceNumber = Convert.ToString(invoice["BillNumber"], CultureInfo.CurrentCulture);
            Text = "عرض الفاتورة رقم " + invoiceNumber;
            Size = new Size(1080, 700);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 4, RightToLeft = RightToLeft.Yes };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));

            var title = new Label
            {
                Dock = DockStyle.Fill,
                Text = Convert.ToString(invoice["BillType"]) + " — فاتورة رقم " + invoiceNumber +
                       (Posted(invoice) ? " — مرحلة" : " — غير مرحلة"),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font(UiStyle.Font, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 79, 145),
                Padding = new Padding(4, 0, 6, 0)
            };

            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 3, RightToLeft = RightToLeft.Yes, Padding = new Padding(2) };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            for (int i = 0; i < 3; i++) header.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            AddInvoiceHeaderField(header, "العميل", Value(invoice, "CustomerName"), 0, 0);
            AddInvoiceHeaderField(header, "الحساب", Value(invoice, "CustomerAccount"), 2, 0);
            AddInvoiceHeaderField(header, "التاريخ", DateValue(invoice, "BillDate"), 4, 0);
            AddInvoiceHeaderField(header, "المستودع", Value(invoice, "StoreName"), 0, 1);
            AddInvoiceHeaderField(header, "العملة", Value(invoice, "CurrencyName"), 2, 1);
            AddInvoiceHeaderField(header, "التعادل", NumberValue(invoice, "CurrencyVal"), 4, 1);
            AddInvoiceHeaderField(header, "الدفع", PayTypeName(invoice), 0, 2);
            AddInvoiceHeaderField(header, "الدفعة الأولى", NumberValue(invoice, "FirstPay"), 2, 2);
            AddInvoiceHeaderField(header, "البيان", Value(invoice, "Notes"), 4, 2);
            header.SetColumnSpan(header.GetControlFromPosition(5, 2), 1);

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                BackgroundColor = Color.White,
                RightToLeft = RightToLeft.Yes,
                DataSource = lines
            };
            ConfigureColumn(grid, "LineNumber", "#", 42);
            ConfigureColumn(grid, "MaterialCode", "رمز المادة", 110);
            ConfigureColumn(grid, "MaterialName", "المادة", 260);
            ConfigureColumn(grid, "Qty3", "كمية 3", 75, "N3");
            ConfigureColumn(grid, "Qty2", "كمية 2", 75, "N3");
            ConfigureColumn(grid, "Qty", "الكمية", 82, "N3");
            ConfigureColumn(grid, "Unit1", "الوحدة", 85);
            ConfigureColumn(grid, "Price", "الإفرادي", 95, "N4");
            ConfigureColumn(grid, "LineTotal", "الإجمالي", 105, "N4");
            ConfigureColumn(grid, "Discount", "الحسم", 85, "N4");
            ConfigureColumn(grid, "Extra", "الإضافات", 85, "N4");
            ConfigureColumn(grid, "VAT", "الضريبة", 85, "N4");
            ConfigureColumn(grid, "StoreName", "مستودع القلم", 130);
            ConfigureColumn(grid, "Notes", "البيان", 180);
            foreach (string hidden in new[] { "Unit2", "Unit3", "UnitFactor" })
                if (grid.Columns.Contains(hidden)) grid.Columns[hidden].Visible = false;

            var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, RightToLeft = RightToLeft.Yes, Padding = new Padding(0, 4, 0, 0) };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 164));
            var summaryPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, RightToLeft = RightToLeft.Yes };
            summaryPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            summaryPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            var summary = new Label
            {
                Dock = DockStyle.Fill,
                Text = "عدد الأقلام: " + lines.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) +
                       "     العملة: " + Value(invoice, "CurrencyName") +
                       "     حالة الترحيل: " + (Posted(invoice) ? "مرحّلة" : "غير مرحلة"),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.FromArgb(218, 232, 247),
                Padding = new Padding(8, 0, 8, 0)
            };
            var totalPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, RightToLeft = RightToLeft.Yes, BackColor = Color.FromArgb(0, 143, 220), Margin = new Padding(3) };
            totalPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            totalPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            totalPanel.Controls.Add(new Label { Dock = DockStyle.Fill, Text = "الإجمالي", ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(5, 0, 5, 0) }, 0, 0);
            totalPanel.Controls.Add(new Label { Dock = DockStyle.Fill, Text = NumberValue(invoice, "BillTotal"), ForeColor = Color.White, Font = new Font(UiStyle.Font.FontFamily, 18, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter }, 0, 1);
            var close = new Button { Text = "إغلاق", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Right | AnchorStyles.Top };
            UiStyle.ApplyIconButton(close, ActionGlyph.Cancel, 18);
            summaryPanel.Controls.Add(summary, 0, 0);
            summaryPanel.Controls.Add(close, 0, 1);
            bottom.Controls.Add(summaryPanel, 0, 0);
            bottom.Controls.Add(totalPanel, 1, 0);

            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(header, 0, 1);
            layout.Controls.Add(grid, 0, 2);
            layout.Controls.Add(bottom, 0, 3);
            Controls.Add(layout);
            UiStyle.Apply(this);
            AcceptButton = close;
            CancelButton = close;
        }

        private static string Value(DataRow row, string field)
        {
            return !row.Table.Columns.Contains(field) || row[field] == DBNull.Value ? "" : Convert.ToString(row[field], CultureInfo.CurrentCulture);
        }

        private static string DateValue(DataRow row, string field)
        {
            return !row.Table.Columns.Contains(field) || row[field] == DBNull.Value ? "" : Convert.ToDateTime(row[field], CultureInfo.CurrentCulture).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private static string NumberValue(DataRow row, string field)
        {
            if (!row.Table.Columns.Contains(field) || row[field] == DBNull.Value) return "";
            return Convert.ToDecimal(row[field], CultureInfo.InvariantCulture).ToString("N4", CultureInfo.CurrentCulture);
        }

        private static string PayTypeName(DataRow row)
        {
            if (!row.Table.Columns.Contains("PayType") || row["PayType"] == DBNull.Value) return "";
            switch (Convert.ToInt32(row["PayType"], CultureInfo.InvariantCulture))
            {
                case 0: return "نقداً";
                case 1: return "آجل";
                case 2: return "شيكات";
                default: return Convert.ToString(row["PayType"], CultureInfo.CurrentCulture);
            }
        }

        private static bool Posted(DataRow row)
        {
            return row.Table.Columns.Contains("IsPosted") && row["IsPosted"] != DBNull.Value &&
                Convert.ToInt32(row["IsPosted"], CultureInfo.InvariantCulture) == 1;
        }

        private static void AddInvoiceHeaderField(TableLayoutPanel panel, string label, string value, int labelColumn, int row)
        {
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(2, 0, 4, 0) }, labelColumn, row);
            panel.Controls.Add(new TextBox { Text = value ?? "", Dock = DockStyle.Fill, ReadOnly = true, TextAlign = HorizontalAlignment.Right, BackColor = Color.White, Margin = new Padding(2, 4, 2, 3) }, labelColumn + 1, row);
        }

        private static void ConfigureColumn(DataGridView grid, string name, string caption, int width, string format = null)
        {
            if (!grid.Columns.Contains(name)) return;
            DataGridViewColumn column = grid.Columns[name];
            column.HeaderText = caption;
            column.Width = width;
            if (format != null) column.DefaultCellStyle.Format = format;
        }
    }

    internal sealed class AboutDialog : Form
    {
        public AboutDialog()
        {
            Text = "حول البرنامج";
            ClientSize = new Size(390, 150);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 2, RowCount = 2, RightToLeft = RightToLeft.Yes };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            var picture = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = UiStyle.CreateAppIconBitmap(), Margin = new Padding(2, 4, 8, 4) };
            var details = new Label { Dock = DockStyle.Fill, Text = "محرر أسعار المواد\r\nتطوير: حسن شاكر\r\nالإصدار: " + Application.ProductVersion, TextAlign = ContentAlignment.MiddleRight, RightToLeft = RightToLeft.Yes };
            layout.Controls.Add(picture, 0, 0);
            layout.Controls.Add(details, 1, 0);
            var close = new Button { Text = "موافق", Anchor = AnchorStyles.None };
            UiStyle.ApplyIconButton(close, ActionGlyph.Accept, 20);
            layout.Controls.Add(close, 0, 1);
            layout.SetColumnSpan(close, 2);
            Controls.Add(layout);
            UiStyle.Apply(this);
            AcceptButton = close;
            close.Click += (s, e) => Close();
        }
    }

    internal sealed class MaterialHistoryForm : Form
    {
        private readonly CompanyProfile profile;
        private readonly TextBox codeText = new TextBox { Width = 135 };
        private readonly TextBox nameText = new TextBox { Width = 250 };
        private readonly TextBox groupText = new TextBox { Width = 230, ReadOnly = true };
        private readonly Button materialLookup = new Button { Width = 30, Height = 25, Margin = new Padding(2) };
        private readonly Button groupLookup = new Button { Width = 30, Height = 25, Margin = new Padding(2) };
        private readonly Button clearGroup = new Button { Text = "×", Width = 26, Height = 25, Margin = new Padding(2) };
        private readonly DateTimePicker fromDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "d-M-yyyy", Width = 145 };
        private readonly DateTimePicker toDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "d-M-yyyy", Width = 145 };
        private readonly ComboBox price = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button searchButton = new Button { Text = "بحث", Margin = new Padding(2) };
        private readonly Button previewButton = new Button { Text = "معاينة", Margin = new Padding(2), Enabled = false };
        private readonly Button printButton = new Button { Text = "طباعة", Margin = new Padding(2), Enabled = false };
        private readonly Button exportButton = new Button { Text = "تصدير", Margin = new Padding(2), Enabled = false };
        private readonly Button closeButton = new Button { Text = "إغلاق", Margin = new Padding(2) };
        private readonly CheckBox showUser = new CheckBox { Text = "إظهار المستخدم", AutoSize = true, Checked = true };
        private readonly CheckBox showStatement = new CheckBox { Text = "إظهار البيان", AutoSize = true, Checked = true };
        private readonly CheckBox showPriceDetails = new CheckBox { Text = "إظهار تفاصيل السعر", AutoSize = true, Checked = true };
        private readonly DataGridView grid = new DataGridView();
        private readonly Label status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Text = "ابحث برمز المادة أو اسمها، ويمكنك تحديد المجموعة." };
        private DataTable currentResults;
        private Guid? selectedMaterialId;
        private Guid? selectedMaterialGroupId;
        private Guid? selectedGroupId;
        private bool settingMaterialText;
        private bool historySchemaValid;
        private string currentHeading;

        public MaterialHistoryForm(CompanyProfile companyProfile)
        {
            profile = companyProfile ?? throw new ArgumentNullException(nameof(companyProfile));
            Text = "سجل تعديل المواد";
            Size = new Size(1030, 720);
            MinimumSize = new Size(900, 580);
            MaximizeBox = true;
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 3, RightToLeft = RightToLeft.Yes };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));

            var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, RightToLeft = RightToLeft.Yes, Padding = new Padding(0) };
            // TableLayoutPanel mirrors its columns in RTL: commands stay at the far right,
            // report options at the far left, like the reference report window.
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));

            var reportPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, RightToLeft = RightToLeft.Yes, Padding = new Padding(0) };
            reportPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            reportPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var reportSources = new GroupBox { Text = "مصادر التقرير", Dock = DockStyle.Fill, Padding = new Padding(6) };
            reportSources.Controls.Add(new Label { Text = "سجل تعديل الأسعار", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight });
            var reportOptions = new GroupBox { Text = "خيارات التقرير", Dock = DockStyle.Fill, Padding = new Padding(7) };
            var optionList = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, RightToLeft = RightToLeft.Yes, Padding = new Padding(2) };
            optionList.Controls.AddRange(new Control[] { showUser, showStatement, showPriceDetails });
            reportOptions.Controls.Add(optionList);
            reportPanel.Controls.Add(reportSources, 0, 0);
            reportPanel.Controls.Add(reportOptions, 0, 1);

            var periodBox = new GroupBox { Text = "الفترة ومستوى السعر", Dock = DockStyle.Fill, Padding = new Padding(7) };
            var periodLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, RightToLeft = RightToLeft.Yes, Padding = new Padding(2) };
            periodLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            periodLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) periodLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
            AddHistoryRow(periodLayout, "من تاريخ", fromDate, 0);
            AddHistoryRow(periodLayout, "إلى تاريخ", toDate, 1);
            AddHistoryRow(periodLayout, "السعر", price, 2);
            periodBox.Controls.Add(periodLayout);

            var materialBox = new GroupBox { Text = "البحث عن المادة", Dock = DockStyle.Fill, Padding = new Padding(7) };
            var materialLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3, RightToLeft = RightToLeft.Yes, Padding = new Padding(2) };
            materialLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            materialLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            materialLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34));
            materialLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
            for (int i = 0; i < 3; i++) materialLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
            AddHistoryRow(materialLayout, "رمز المادة", codeText, 0);
            AddHistoryRow(materialLayout, "اسم المادة", nameText, 1);
            AddHistoryRow(materialLayout, "المجموعة", groupText, 2);
            materialLayout.Controls.Add(materialLookup, 2, 1);
            materialLayout.Controls.Add(groupLookup, 2, 2);
            materialLayout.Controls.Add(clearGroup, 3, 2);
            materialBox.Controls.Add(materialLayout);

            var commands = new GroupBox { Text = "أوامر", Dock = DockStyle.Fill, Padding = new Padding(4) };
            var commandList = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, RightToLeft = RightToLeft.Yes, Padding = new Padding(0) };
            commandList.Controls.Add(previewButton);
            commandList.Controls.Add(printButton);
            commandList.Controls.Add(exportButton);
            commands.Controls.Add(commandList);
            filters.Controls.Add(commands, 0, 0);
            filters.Controls.Add(materialBox, 1, 0);
            filters.Controls.Add(periodBox, 2, 0);
            filters.Controls.Add(reportPanel, 3, 0);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Margin = new Padding(0), Padding = new Padding(0, 2, 0, 0) };
            buttons.Controls.Add(searchButton);
            buttons.Controls.Add(closeButton);
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            grid.BackgroundColor = SystemColors.Window;
            grid.RightToLeft = RightToLeft.Yes;
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
            grid.DataBindingComplete += (s, e) => ConfigureHistoryGrid();
            layout.Controls.Add(filters, 0, 0);
            layout.Controls.Add(grid, 0, 1);
            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, RightToLeft = RightToLeft.Yes };
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            footer.Controls.Add(status, 0, 0);
            footer.Controls.Add(buttons, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            Controls.Add(layout);
            UiStyle.Apply(this);
            ActionIconFactory.Apply(materialLookup, ActionGlyph.Search, UiStyle.ButtonSizeCategory.IconOnly);
            ActionIconFactory.Apply(groupLookup, ActionGlyph.Search, UiStyle.ButtonSizeCategory.IconOnly);
            UiStyle.ApplyIconButton(searchButton, ActionGlyph.Search, 18);
            UiStyle.ApplyIconButton(previewButton, ActionGlyph.Search, 18);
            UiStyle.ApplyIconButton(printButton, ActionGlyph.Browse, 18);
            UiStyle.ApplyIconButton(exportButton, ActionGlyph.Save, 18);
            UiStyle.ApplyIconButton(closeButton, ActionGlyph.Cancel, 18);
            UiStyle.ApplyStandardSize(clearGroup, UiStyle.ButtonSizeCategory.IconOnly);
            fromDate.Value = new DateTime(DateTime.Today.Year, 1, 1);
            toDate.Value = DateTime.Today;
            price.Items.Add(new HistoryPriceOption("", "كل الأسعار"));
            foreach (var option in HistoryPriceOption.Known()) price.Items.Add(option);
            price.SelectedIndex = 0;
            UiStyle.ConfigureFilterCombo(price, 18);
            codeText.TextChanged += (s, e) => { if (!settingMaterialText) { selectedMaterialId = null; selectedMaterialGroupId = null; InvalidateSearch(); } };
            nameText.TextChanged += (s, e) => { if (!settingMaterialText) { selectedMaterialId = null; selectedMaterialGroupId = null; InvalidateSearch(); } };
            materialLookup.Click += (s, e) => ChooseMaterial();
            groupLookup.Click += (s, e) => ChooseGroup();
            clearGroup.Click += (s, e) => { selectedGroupId = null; groupText.Clear(); InvalidateSearch(); };
            fromDate.ValueChanged += (s, e) => InvalidateSearch();
            toDate.ValueChanged += (s, e) => InvalidateSearch();
            price.SelectedIndexChanged += (s, e) => InvalidateSearch();
            searchButton.Click += (s, e) => SearchHistory();
            previewButton.Click += (s, e) => PreviewHistory();
            printButton.Click += (s, e) => PrintHistory();
            exportButton.Click += (s, e) => ExportHistory();
            closeButton.Click += (s, e) => Close();
            showUser.CheckedChanged += (s, e) => ConfigureHistoryGrid();
            showStatement.CheckedChanged += (s, e) => ConfigureHistoryGrid();
            showPriceDetails.CheckedChanged += (s, e) => ConfigureHistoryGrid();
            AcceptButton = searchButton;
            searchButton.Enabled = false;
            status.Text = "جارٍ التحقق من قاعدة البيانات...";
            Shown += async (s, e) => await ValidateHistorySchemaAsync();
        }

        private static Label CreateHistoryLabel(string title)
        {
            return new Label { Text = title, AutoSize = true, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(2, 7, 2, 0), Margin = new Padding(8, 1, 2, 2) };
        }

        private static void AddHistoryRow(TableLayoutPanel panel, string title, Control control, int row)
        {
            panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(2, 0, 4, 0) }, 0, row);
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(2, 2, 2, 2);
            panel.Controls.Add(control, 1, row);
        }

        private void ChooseMaterial()
        {
            string initialSearch = selectedMaterialId.HasValue ? codeText.Text.Trim()
                : !String.IsNullOrWhiteSpace(codeText.Text) ? codeText.Text.Trim() : nameText.Text.Trim();
            using (var chooser = new HistoryLookupDialog(profile, true, selectedGroupId, initialSearch))
            {
                if (chooser.ShowDialog(this) != DialogResult.OK || chooser.SelectedItem == null) return;
                selectedMaterialId = chooser.SelectedItem.Id;
                selectedMaterialGroupId = chooser.SelectedItem.GroupId;
                settingMaterialText = true;
                try
                {
                    codeText.Text = chooser.SelectedItem.Code;
                    nameText.Text = chooser.SelectedItem.Name;
                }
                finally { settingMaterialText = false; }
                InvalidateSearch();
            }
        }

        private void ChooseGroup()
        {
            using (var chooser = new HistoryLookupDialog(profile, false, null, ""))
            {
                if (chooser.ShowDialog(this) != DialogResult.OK || chooser.SelectedItem == null) return;
                selectedGroupId = chooser.SelectedItem.Id;
                groupText.Text = chooser.SelectedItem.Code + " — " + chooser.SelectedItem.Name;
                if (selectedMaterialId.HasValue && chooser.SelectedItem.Id != selectedMaterialGroupId)
                {
                    selectedMaterialId = null;
                    selectedMaterialGroupId = null;
                    settingMaterialText = true;
                    try { codeText.Clear(); nameText.Clear(); }
                    finally { settingMaterialText = false; }
                }
                InvalidateSearch();
            }
        }

        private void InvalidateSearch()
        {
            currentResults = null;
            if (grid != null) grid.DataSource = null;
            previewButton.Enabled = false;
            printButton.Enabled = false;
            exportButton.Enabled = false;
            if (status != null) status.Text = "تغيّرت معايير البحث؛ اضغط «بحث» لتحديث السجل.";
        }

        private void ConfigureHistoryGrid()
        {
            if (!grid.Columns.Contains("LogTime")) return;
            grid.Columns["LogTime"].HeaderText = "تاريخ ووقت التعديل";
            grid.Columns["LogTime"].Width = 155;
            grid.Columns["LogTime"].DefaultCellStyle.Format = "yyyy-MM-dd HH:mm:ss";
            grid.Columns["Code"].HeaderText = "رمز المادة"; grid.Columns["Code"].Width = 100;
            grid.Columns["Name"].HeaderText = "اسم المادة"; grid.Columns["Name"].Width = 190;
            grid.Columns["LoginName"].HeaderText = "المستخدم"; grid.Columns["LoginName"].Width = 110;
            grid.Columns["Notes"].HeaderText = "البيان"; grid.Columns["Notes"].Width = 230;
            grid.Columns["PriceDetails"].HeaderText = "تفاصيل السعر";
            grid.Columns["PriceDetails"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            grid.Columns["LoginName"].Visible = showUser.Checked;
            grid.Columns["Notes"].Visible = showStatement.Checked;
            grid.Columns["PriceDetails"].Visible = showPriceDetails.Checked;
        }

        private void PreviewHistory()
        {
            if (currentResults == null)
            {
                UiMessageBox.Show("اضغط «بحث» أولاً لعرض النتائج قبل فتح المعاينة.", "لا توجد نتائج جاهزة", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var report = new MaterialHistoryReportForm(profile.CompanyName, currentHeading, CreateVisibleResults())) report.ShowDialog(this);
        }

        private void PrintHistory()
        {
            if (currentResults == null)
            {
                UiMessageBox.Show("اضغط «بحث» أولاً لعرض النتائج قبل الطباعة.", "لا توجد نتائج جاهزة", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var report = new MaterialHistoryReportForm(profile.CompanyName, currentHeading, CreateVisibleResults()))
                report.ShowPrintPreview(this);
        }

        private DataTable CreateVisibleResults()
        {
            var result = currentResults.Copy();
            if (!showUser.Checked) result.Columns.Remove("LoginName");
            if (!showStatement.Checked) result.Columns.Remove("Notes");
            if (!showPriceDetails.Checked) result.Columns.Remove("PriceDetails");
            return result;
        }

        private void ExportHistory()
        {
            if (currentResults == null)
            {
                UiMessageBox.Show("اضغط «بحث» أولاً لتحميل سجل التعديل قبل التصدير.", "لا توجد نتائج جاهزة", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dialog = new SaveFileDialog { Filter = "ملف CSV قابل للفتح في Excel|*.csv", FileName = "سجل_تعديل_الأسعار_" + DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".csv", OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var data = CreateVisibleResults();
                using (var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                {
                    writer.WriteLine(String.Join(",", data.Columns.Cast<DataColumn>().Select(c => CsvField(HistoryColumnTitle(c.ColumnName)))));
                    foreach (DataRow row in data.Rows)
                        writer.WriteLine(String.Join(",", data.Columns.Cast<DataColumn>().Select(c => CsvField(Convert.ToString(row[c], CultureInfo.CurrentCulture)))));
                }
                UiMessageBox.Show("تم تصدير " + data.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) + " عملية تعديل.", "اكتمل التصدير", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static string CsvField(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

        private static string HistoryColumnTitle(string column)
        {
            switch (column)
            {
                case "LogTime": return "تاريخ ووقت التعديل";
                case "Code": return "رمز المادة";
                case "Name": return "اسم المادة";
                case "LoginName": return "المستخدم";
                case "Notes": return "البيان";
                case "PriceDetails": return "تفاصيل السعر";
                default: return column;
            }
        }

        private async void SearchHistory()
        {
            if (fromDate.Value.Date > toDate.Value.Date)
            {
                UiMessageBox.Show("تاريخ البداية يجب أن يكون قبل تاريخ النهاية أو مساوياً له.", "نطاق التاريخ غير صحيح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!selectedMaterialId.HasValue && String.IsNullOrWhiteSpace(codeText.Text) && String.IsNullOrWhiteSpace(nameText.Text) && !selectedGroupId.HasValue)
            {
                UiMessageBox.Show("حدد مادة أو مجموعة، أو اكتب رمز المادة أو اسمها قبل البحث.", "حدد مادة للبحث", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            searchButton.Enabled = false;
            codeText.Enabled = false;
            nameText.Enabled = false;
            groupText.Enabled = false;
            fromDate.Enabled = false;
            toDate.Enabled = false;
            price.Enabled = false;
            materialLookup.Enabled = false;
            groupLookup.Enabled = false;
            clearGroup.Enabled = false;
            status.Text = "جارٍ قراءة سجل التعديلات...";
            try
            {
                Guid? groupId = selectedGroupId;
                DateTime searchFromDate = fromDate.Value.Date;
                DateTime searchToDate = toDate.Value.Date;
                Guid? materialId = selectedMaterialId;
                string searchCode = materialId.HasValue ? "" : codeText.Text.Trim();
                string searchName = materialId.HasValue ? "" : nameText.Text.Trim();
                string connectionString = profile.BuildConnectionString();
                DataTable raw = await Task.Run(() => ReadHistoryRows(connectionString, searchFromDate, searchToDate,
                    materialId, searchCode, searchName, groupId));
                if (IsDisposed) return;
                bool limitedResults = raw.Rows.Count > 2000;
                if (limitedResults) raw.Rows.RemoveAt(raw.Rows.Count - 1);

                var priceOption = price.SelectedItem as HistoryPriceOption;
                string priceField = priceOption == null ? "" : priceOption.FieldKey;
                status.Text = "جارٍ تحليل فروق الأسعار...";
                DataTable reportRows = await Task.Run(() => BuildHistoryResults(raw, priceField));
                if (IsDisposed) return;

                string materialTitle = selectedMaterialId.HasValue ? codeText.Text.Trim() + " — " + nameText.Text.Trim()
                    : String.IsNullOrWhiteSpace(codeText.Text + nameText.Text) ? "كل مواد المجموعة المحددة"
                    : "الرمز: " + codeText.Text.Trim() + "؛ المادة: " + nameText.Text.Trim();
                string groupTitle = String.IsNullOrWhiteSpace(groupText.Text) ? "كل المجموعات" : groupText.Text.Trim();
                string heading = "المادة: " + materialTitle + "     المجموعة: " + groupTitle +
                    "     مستوى السعر: " + (priceOption == null ? "كل الأسعار" : priceOption.Title) +
                    "     الفترة: " + fromDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " إلى " + toDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                currentResults = reportRows;
                currentHeading = heading;
                grid.DataSource = currentResults;
                previewButton.Enabled = true;
                printButton.Enabled = true;
                exportButton.Enabled = true;
                status.Text = "عدد عمليات التعديل: " + reportRows.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) +
                    (limitedResults ? " — عُرضت أحدث 2000 نتيجة؛ ضيّق البحث لرؤية نتائج أقدم." : "");
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    UiMessageBox.Show("تعذر إنشاء معاينة سجل الأسعار. تحقق من صلاحيات قراءة log000 ولقطات المادة.\n\n" + ex.Message,
                        "خطأ في المعاينة", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed)
                {
                    searchButton.Enabled = historySchemaValid;
                    codeText.Enabled = nameText.Enabled = groupText.Enabled = fromDate.Enabled = toDate.Enabled = price.Enabled = true;
                    materialLookup.Enabled = groupLookup.Enabled = clearGroup.Enabled = true;
                }
            }
        }

        private static DataTable ReadHistoryRows(string connectionString, DateTime from, DateTime to,
            Guid? materialId, string code, string name, Guid? groupId)
        {
            const string sql = @"
SELECT TOP (2001) l.[LogTime], m.[Code], m.[Name], u.[LoginName], l.[Notes], oldlog.[RecContent] AS [BeforeContent], l.[RecContent] AS [AfterContent]
FROM [dbo].[log000] AS l
LEFT JOIN [dbo].[mt000] AS m ON m.[GUID]=l.[RecGUID]
LEFT JOIN [dbo].[us000] AS u ON u.[GUID]=l.[UserGUID]
OUTER APPLY (
    SELECT TOP (1) p.[RecContent]
    FROM [dbo].[log000] AS p
    WHERE p.[RecGUID]=l.[RecGUID] AND p.[OperationType]=100 AND p.[LogTime]<l.[LogTime]
    ORDER BY p.[LogTime] DESC
) AS oldlog
WHERE ISNULL(l.[OperationType],-1)<>100
  AND l.[LogTime]>=@fromDate AND l.[LogTime]<DATEADD(day,1,@toDate)
  AND (@materialId IS NULL OR m.[GUID]=@materialId)
  AND (@code=N'' OR m.[Code] LIKE N'%' + @code + N'%')
  AND (@name=N'' OR m.[Name] LIKE N'%' + @name + N'%')
  AND (@groupId IS NULL OR m.[GroupGUID]=@groupId)
ORDER BY l.[LogTime] DESC";
            var raw = new DataTable();
            raw.Columns.Add("LogTime", typeof(DateTime));
            raw.Columns.Add("Code", typeof(string));
            raw.Columns.Add("Name", typeof(string));
            raw.Columns.Add("LoginName", typeof(string));
            raw.Columns.Add("Notes", typeof(string));
            raw.Columns.Add("BeforeContent", typeof(string));
            raw.Columns.Add("AfterContent", typeof(string));
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(sql, connection) { CommandTimeout = 120 })
            {
                command.Parameters.Add("@fromDate", SqlDbType.DateTime).Value = from;
                command.Parameters.Add("@toDate", SqlDbType.DateTime).Value = to;
                command.Parameters.Add("@materialId", SqlDbType.UniqueIdentifier).Value = materialId.HasValue ? (object)materialId.Value : DBNull.Value;
                command.Parameters.Add("@code", SqlDbType.NVarChar, 100).Value = code;
                command.Parameters.Add("@name", SqlDbType.NVarChar, 250).Value = name;
                command.Parameters.Add("@groupId", SqlDbType.UniqueIdentifier).Value = groupId.HasValue ? (object)groupId.Value : DBNull.Value;
                connection.Open();
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                    {
                        var row = raw.NewRow();
                        row["LogTime"] = reader.IsDBNull(0) ? DBNull.Value : reader.GetDateTime(0);
                        row["Code"] = reader.IsDBNull(1) ? "" : Convert.ToString(reader.GetValue(1), CultureInfo.CurrentCulture);
                        row["Name"] = reader.IsDBNull(2) ? "" : Convert.ToString(reader.GetValue(2), CultureInfo.CurrentCulture);
                        row["LoginName"] = reader.IsDBNull(3) ? "" : Convert.ToString(reader.GetValue(3), CultureInfo.CurrentCulture);
                        row["Notes"] = reader.IsDBNull(4) ? "" : Convert.ToString(reader.GetValue(4), CultureInfo.CurrentCulture);
                        row["BeforeContent"] = ReadXmlText(reader, 5);
                        row["AfterContent"] = ReadXmlText(reader, 6);
                        raw.Rows.Add(row);
                    }
            }
            return raw;
        }

        private static DataTable BuildHistoryResults(DataTable raw, string priceField)
        {
            var reportRows = new DataTable();
            reportRows.Columns.Add("LogTime", typeof(DateTime));
            reportRows.Columns.Add("Code", typeof(string));
            reportRows.Columns.Add("Name", typeof(string));
            reportRows.Columns.Add("LoginName", typeof(string));
            reportRows.Columns.Add("Notes", typeof(string));
            reportRows.Columns.Add("PriceDetails", typeof(string));
            foreach (DataRow row in raw.Rows)
            {
                List<PriceChange> changes = ReadPriceChanges(row["BeforeContent"], row["AfterContent"], priceField);
                if (changes.Count == 0) continue;
                string details = String.Join(Environment.NewLine, changes.Select(x => x.Title + " — قديم: " + x.OldValue + "؛ جديد: " + x.NewValue));
                reportRows.Rows.Add(row["LogTime"], row["Code"] == DBNull.Value ? "" : row["Code"],
                    row["Name"] == DBNull.Value ? "" : row["Name"], row["LoginName"] == DBNull.Value ? "" : row["LoginName"],
                    row["Notes"] == DBNull.Value ? "" : row["Notes"], details);
            }
            return reportRows;
        }

        private async Task ValidateHistorySchemaAsync()
        {
            try
            {
                string connectionString = profile.BuildConnectionString();
                await Task.Run(() => ValidateHistorySchema(connectionString));
                if (IsDisposed) return;
                historySchemaValid = true;
                status.Text = "حدد مادة أو مجموعة ثم اضغط بحث لعرض سجل تعديل الأسعار.";
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    printButton.Enabled = false;
                    previewButton.Enabled = false;
                    status.Text = "تعذر التحقق من بنية سجل التعديل.";
                    UiMessageBox.Show("لا يمكن فتح سجل التعديل قبل التحقق من أعمدة log000 المطلوبة.\n\n" + ex.Message,
                        "تعذر قراءة السجل", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!IsDisposed) searchButton.Enabled = historySchemaValid;
            }
        }

        private void ValidateHistorySchema(string connectionString)
        {
            var required = new[] { "LogTime", "RecGUID", "Operation", "OperationType", "UserGUID", "Notes", "RecContent" };
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT TOP (0) * FROM [dbo].[log000]", connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader(CommandBehavior.SchemaOnly))
                {
                    var actual = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
                    var missing = required.Where(x => !actual.Contains(x, StringComparer.OrdinalIgnoreCase)).ToList();
                    if (missing.Count > 0) throw new InvalidOperationException("الأعمدة غير الموجودة في log000: " + String.Join("، ", missing));
                }
            }
        }

        private static List<PriceChange> ReadPriceChanges(object beforeValue, object afterValue, string selectedField)
        {
            var before = FlattenHistorySnapshot(beforeValue);
            var after = FlattenHistorySnapshot(afterValue);
            var known = new HashSet<string>(HistoryPriceOption.Known().Select(x => x.FieldKey), StringComparer.OrdinalIgnoreCase);
            var keys = before.Keys.Union(after.Keys, StringComparer.OrdinalIgnoreCase);
            var result = new List<PriceChange>();
            foreach (string path in keys)
            {
                string field = path.Split('/').Last().TrimEnd(']');
                int bracket = field.IndexOf('[');
                if (bracket >= 0) field = field.Substring(0, bracket);
                if (!known.Contains(field) || (!String.IsNullOrEmpty(selectedField) && !field.Equals(selectedField, StringComparison.OrdinalIgnoreCase))) continue;
                string oldRaw = before.ContainsKey(path) ? before[path] : "";
                string newRaw = after.ContainsKey(path) ? after[path] : "";
                if (String.Equals(oldRaw, newRaw, StringComparison.Ordinal)) continue;
                result.Add(new PriceChange(HistoryPriceOption.LabelFor(field), FormatPriceValue(oldRaw), FormatPriceValue(newRaw)));
            }
            return result;
        }

        private static Dictionary<string, string> FlattenHistorySnapshot(object raw)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (raw == null || raw == DBNull.Value) return values;
            try
            {
                string xml = raw is SqlXml ? ((SqlXml)raw).Value : Convert.ToString(raw, CultureInfo.InvariantCulture);
                var document = XDocument.Parse(xml);
                if (document.Root != null) FlattenHistoryElement(document.Root, document.Root.Name.LocalName, values);
            }
            catch { }
            return values;
        }

        private static void FlattenHistoryElement(XElement element, string path, Dictionary<string, string> values)
        {
            foreach (var attribute in element.Attributes()) values[path + "/@" + attribute.Name.LocalName] = attribute.Value.Trim();
            var children = element.Elements().ToList();
            if (children.Count == 0) { values[path] = (element.Value ?? "").Trim(); return; }
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var child in children)
            {
                int count = counts.ContainsKey(child.Name.LocalName) ? counts[child.Name.LocalName] + 1 : 1;
                counts[child.Name.LocalName] = count;
                string childPath = path + "/" + child.Name.LocalName + (count > 1 ? "[" + count.ToString(CultureInfo.InvariantCulture) + "]" : "");
                FlattenHistoryElement(child, childPath, values);
            }
        }

        private static string FormatPriceValue(string value)
        {
            decimal number;
            if (Decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number)) return number.ToString("N4", CultureInfo.CurrentCulture);
            if (Decimal.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out number)) return number.ToString("N4", CultureInfo.CurrentCulture);
            return String.IsNullOrEmpty(value) ? "—" : value;
        }

        private static string ReadXmlText(SqlDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal)) return "";
            object value = reader.GetValue(ordinal);
            return value is SqlXml ? ((SqlXml)value).Value : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private sealed class PriceChange
        {
            public string Title; public string OldValue; public string NewValue;
            public PriceChange(string title, string oldValue, string newValue) { Title = title; OldValue = oldValue; NewValue = newValue; }
        }
    }

    internal sealed class HistoryLookupDialog : Form
    {
        private readonly CompanyProfile profile;
        private readonly bool materials;
        private readonly Guid? groupId;
        private readonly TextBox query = new TextBox { Dock = DockStyle.Fill };
        private readonly Button find = new Button { Text = "بحث" };
        private readonly Button choose = new Button { Text = "اختيار" };
        private readonly DataGridView grid = new DataGridView();
        private bool loadingRows;
        public HistoryLookupItem SelectedItem { get; private set; }

        public HistoryLookupDialog(CompanyProfile companyProfile, bool materialMode, Guid? filterGroupId, string initialQuery)
        {
            profile = companyProfile;
            materials = materialMode;
            groupId = filterGroupId;
            Text = materials ? "اختيار مادة" : "اختيار مجموعة";
            Size = new Size(720, 500);
            MinimumSize = new Size(580, 380);
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;
            query.Text = initialQuery ?? "";
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(6), ColumnCount = 1, RowCount = 3, RightToLeft = RightToLeft.Yes };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            var searchRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, RightToLeft = RightToLeft.Yes };
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            searchRow.Controls.Add(find, 0, 0);
            searchRow.Controls.Add(query, 1, 0);
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = SystemColors.Window;
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, RightToLeft = RightToLeft.Yes, WrapContents = false };
            var cancel = new Button { Text = "إلغاء", DialogResult = DialogResult.Cancel };
            buttons.Controls.Add(choose); buttons.Controls.Add(cancel);
            layout.Controls.Add(searchRow, 0, 0); layout.Controls.Add(grid, 0, 1); layout.Controls.Add(buttons, 0, 2);
            Controls.Add(layout);
            UiStyle.Apply(this);
            UiStyle.ApplyStandardSize(find, UiStyle.ButtonSizeCategory.Standard);
            UiStyle.ApplyStandardSize(choose, UiStyle.ButtonSizeCategory.Standard);
            UiStyle.ApplyStandardSize(cancel, UiStyle.ButtonSizeCategory.Dialog);
            find.Click += (s, e) => LoadRows();
            query.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { LoadRows(); e.Handled = true; e.SuppressKeyPress = true; } };
            choose.Click += (s, e) => ChooseCurrent();
            grid.CellDoubleClick += (s, e) => ChooseCurrent();
            AcceptButton = find;
            CancelButton = cancel;
            Shown += (s, e) => { if (!materials || !String.IsNullOrWhiteSpace(initialQuery)) LoadRows(); };
        }

        private async void LoadRows()
        {
            if (loadingRows) return;
            if (materials && String.IsNullOrWhiteSpace(query.Text) && !groupId.HasValue)
            {
                grid.DataSource = null;
                return;
            }
            loadingRows = true;
            find.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                bool materialQuery = materials;
                string searchText = query.Text.Trim();
                Guid? selectedGroup = groupId;
                string connectionString = profile.BuildConnectionString();
                string sql = materialQuery
                    ? @"SELECT TOP (500) m.[GUID] AS [Id],m.[Code],m.[Name],g.[Name] AS [GroupName],m.[GroupGUID] AS [GroupId]
FROM [dbo].[mt000] AS m LEFT JOIN [dbo].[gr000] AS g ON g.[GUID]=m.[GroupGUID]
WHERE (@q=N'' OR m.[Code] LIKE N'%' + @q + N'%' OR m.[Name] LIKE N'%' + @q + N'%') AND (@groupId IS NULL OR m.[GroupGUID]=@groupId)
ORDER BY m.[Code]"
                    : @"SELECT [GUID] AS [Id],[Code],[Name],CAST(NULL AS nvarchar(250)) AS [GroupName],CAST(NULL AS uniqueidentifier) AS [GroupId]
FROM [dbo].[gr000] WHERE (@q=N'' OR [Code] LIKE N'%' + @q + N'%' OR [Name] LIKE N'%' + @q + N'%) ORDER BY [Name]";
                DataTable data = await Task.Run(() =>
                {
                    using (var connection = new SqlConnection(connectionString))
                    using (var command = new SqlCommand(sql, connection) { CommandTimeout = 120 })
                    {
                        command.Parameters.Add("@q", SqlDbType.NVarChar, 250).Value = searchText;
                        command.Parameters.Add("@groupId", SqlDbType.UniqueIdentifier).Value = selectedGroup.HasValue ? (object)selectedGroup.Value : DBNull.Value;
                        connection.Open();
                        var result = new DataTable();
                        using (var adapter = new SqlDataAdapter(command)) adapter.Fill(result);
                        return result;
                    }
                });
                if (IsDisposed) return;
                grid.DataSource = data;
                foreach (string hidden in new[] { "Id", "GroupId" }) if (grid.Columns.Contains(hidden)) grid.Columns[hidden].Visible = false;
                if (grid.Columns.Contains("Code")) grid.Columns["Code"].HeaderText = materials ? "رمز المادة" : "رمز المجموعة";
                if (grid.Columns.Contains("Name")) grid.Columns["Name"].HeaderText = materials ? "اسم المادة" : "اسم المجموعة";
                if (grid.Columns.Contains("GroupName")) grid.Columns["GroupName"].HeaderText = "المجموعة";
            }
            catch (Exception ex)
            {
                if (!IsDisposed) UiMessageBox.Show("تعذر البحث في قاعدة الشركة.\n\n" + ex.Message, "فشل البحث", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                loadingRows = false;
                if (!IsDisposed)
                {
                    find.Enabled = true;
                    Cursor = Cursors.Default;
                }
            }
        }

        private void ChooseCurrent()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.DataBoundItem == null) return;
            var rowView = grid.CurrentRow.DataBoundItem as DataRowView;
            if (rowView == null) return;
            var row = rowView.Row;
            SelectedItem = new HistoryLookupItem
            {
                Id = (Guid)row["Id"],
                Code = row["Code"] == DBNull.Value ? "" : Convert.ToString(row["Code"], CultureInfo.CurrentCulture).Trim(),
                Name = row["Name"] == DBNull.Value ? "" : Convert.ToString(row["Name"], CultureInfo.CurrentCulture).Trim(),
                GroupId = row["GroupId"] == DBNull.Value ? (Guid?)null : (Guid)row["GroupId"]
            };
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal sealed class MaterialHistoryReportForm : Form
    {
        private readonly string reportHeading;
        private readonly DataTable reportData;

        public MaterialHistoryReportForm(string companyName, string heading, DataTable reportData)
        {
            this.reportHeading = heading ?? "";
            this.reportData = reportData ?? new DataTable();
            Text = "معاينة سجل تعديل الأسعار";
            Size = new Size(1250, 760);
            MinimumSize = new Size(900, 550);
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8), RightToLeft = RightToLeft.Yes };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            var titleBar = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(0, 112, 192) };
            titleBar.Controls.Add(new Label { Dock = DockStyle.Fill, Text = "سجل تعديل الأسعار — " + companyName, ForeColor = Color.White, Font = new Font(UiStyle.Font, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter });
            var details = new Label { Dock = DockStyle.Fill, Text = heading, TextAlign = ContentAlignment.MiddleRight, BackColor = Color.FromArgb(232, 237, 243), Padding = new Padding(8, 0, 8, 0), AutoEllipsis = true };
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                BackgroundColor = SystemColors.Window, RightToLeft = RightToLeft.Yes,
                DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders
            };
            grid.DataSource = this.reportData;
            if (grid.Columns.Contains("LogTime")) { grid.Columns["LogTime"].HeaderText = "تاريخ ووقت التعديل"; grid.Columns["LogTime"].Width = 155; grid.Columns["LogTime"].DefaultCellStyle.Format = "yyyy-MM-dd HH:mm:ss"; }
            if (grid.Columns.Contains("Code")) { grid.Columns["Code"].HeaderText = "رمز المادة"; grid.Columns["Code"].Width = 100; }
            if (grid.Columns.Contains("Name")) { grid.Columns["Name"].HeaderText = "اسم المادة"; grid.Columns["Name"].Width = 190; }
            if (grid.Columns.Contains("LoginName")) { grid.Columns["LoginName"].HeaderText = "المستخدم"; grid.Columns["LoginName"].Width = 110; }
            if (grid.Columns.Contains("Notes")) { grid.Columns["Notes"].HeaderText = "البيان"; grid.Columns["Notes"].Width = 240; }
            if (grid.Columns.Contains("PriceDetails")) { grid.Columns["PriceDetails"].HeaderText = "تفاصيل السعر"; grid.Columns["PriceDetails"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; }
            var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, RightToLeft = RightToLeft.Yes };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            bottom.Controls.Add(new Label { Dock = DockStyle.Fill, Text = "عدد عمليات التعديل: " + this.reportData.Rows.Count.ToString("N0", CultureInfo.CurrentCulture), TextAlign = ContentAlignment.MiddleRight }, 0, 0);
            var close = new Button { Text = "إغلاق", Dock = DockStyle.Fill, DialogResult = DialogResult.Cancel };
            bottom.Controls.Add(close, 1, 0);
            layout.Controls.Add(titleBar, 0, 0); layout.Controls.Add(details, 0, 1); layout.Controls.Add(grid, 0, 2); layout.Controls.Add(bottom, 0, 3);
            Controls.Add(layout);
            UiStyle.Apply(this);
            AcceptButton = close; CancelButton = close;
        }

        public void ShowPrintPreview(IWin32Window owner)
        {
            using (var document = new PrintDocument())
            {
                document.DocumentName = Text;
                document.DefaultPageSettings.Landscape = true;
                int nextRow = 0;
                document.PrintPage += (s, e) =>
                {
                    float left = e.MarginBounds.Left;
                    float top = e.MarginBounds.Top;
                    float width = e.MarginBounds.Width;
                    float bottom = e.MarginBounds.Bottom;
                    using (var titleFont = new Font(UiStyle.Font, FontStyle.Bold))
                    using (var bodyFont = new Font(UiStyle.Font.FontFamily, 9f, FontStyle.Regular))
                    using (var rtl = new StringFormat { FormatFlags = StringFormatFlags.DirectionRightToLeft, Alignment = StringAlignment.Far })
                    using (var centered = new StringFormat { Alignment = StringAlignment.Center })
                    {
                        e.Graphics.DrawString("سجل تعديل الأسعار", titleFont, Brushes.Black, new RectangleF(left, top, width, 28), centered);
                        top += 34;
                        e.Graphics.DrawString(reportHeading, bodyFont, Brushes.Black, new RectangleF(left, top, width, 38), rtl);
                        top += 44;
                        e.Graphics.DrawLine(Pens.Gray, left, top, left + width, top);
                        top += 8;
                        while (nextRow < reportData.Rows.Count)
                        {
                            var row = reportData.Rows[nextRow];
                            string time = row["LogTime"] == DBNull.Value ? "" : Convert.ToDateTime(row["LogTime"], CultureInfo.CurrentCulture).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                            string text = time + "    |    " + Convert.ToString(row["Code"], CultureInfo.CurrentCulture) + "    |    " +
                                Convert.ToString(row["Name"], CultureInfo.CurrentCulture) + "    |    " + Convert.ToString(row["LoginName"], CultureInfo.CurrentCulture) +
                                Environment.NewLine + "البيان: " + Convert.ToString(row["Notes"], CultureInfo.CurrentCulture) +
                                Environment.NewLine + "تفاصيل السعر: " + Convert.ToString(row["PriceDetails"], CultureInfo.CurrentCulture);
                            SizeF measured = e.Graphics.MeasureString(text, bodyFont, (int)width, rtl);
                            float rowHeight = Math.Max(44, measured.Height + 8);
                            if (top + rowHeight > bottom)
                            {
                                e.HasMorePages = true;
                                return;
                            }
                            e.Graphics.DrawString(text, bodyFont, Brushes.Black, new RectangleF(left, top, width, rowHeight), rtl);
                            top += rowHeight;
                            e.Graphics.DrawLine(Pens.Gainsboro, left, top, left + width, top);
                            top += 5;
                            nextRow++;
                        }
                        e.HasMorePages = false;
                    }
                };
                using (var dialog = new PrintPreviewDialog { Document = document, Width = 1100, Height = 800, UseAntiAlias = true })
                    dialog.ShowDialog(owner);
            }
        }
    }

    internal sealed class HistoryLookupItem
    {
        public Guid Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public Guid? GroupId { get; set; }
    }

    internal sealed class HistoryPriceOption
    {
        public string FieldKey { get; private set; }
        public string Title { get; private set; }
        public HistoryPriceOption(string fieldKey, string title) { FieldKey = fieldKey; Title = title; }
        public override string ToString() => Title;

        public static List<HistoryPriceOption> Known() => new List<HistoryPriceOption>
        {
            new HistoryPriceOption("Whole", "جملة — الوحدة 1"), new HistoryPriceOption("Half", "نصف الجملة — الوحدة 1"),
            new HistoryPriceOption("Vendor", "مصلح — الوحدة 1"), new HistoryPriceOption("Export", "سعر التاجر — الوحدة 1"),
            new HistoryPriceOption("Retail", "المفرق — الوحدة 1"), new HistoryPriceOption("EndUser", "المستهلك — الوحدة 1"),
            new HistoryPriceOption("Whole2", "جملة — الوحدة 2"), new HistoryPriceOption("Half2", "نصف الجملة — الوحدة 2"),
            new HistoryPriceOption("Vendor2", "مصلح — الوحدة 2"), new HistoryPriceOption("Export2", "سعر التاجر — الوحدة 2"),
            new HistoryPriceOption("Retail2", "المفرق — الوحدة 2"), new HistoryPriceOption("EndUser2", "المستهلك — الوحدة 2"),
            new HistoryPriceOption("Whole3", "جملة — الوحدة 3"), new HistoryPriceOption("Half3", "نصف الجملة — الوحدة 3"),
            new HistoryPriceOption("Vendor3", "مصلح — الوحدة 3"), new HistoryPriceOption("Export3", "سعر التاجر — الوحدة 3"),
            new HistoryPriceOption("Retail3", "المفرق — الوحدة 3"), new HistoryPriceOption("EndUser3", "المستهلك — الوحدة 3")
        };

        public static string LabelFor(string field)
        {
            var option = Known().FirstOrDefault(x => x.FieldKey.Equals(field, StringComparison.OrdinalIgnoreCase));
            return option == null ? field : option.Title;
        }
    }

    internal sealed class PriceEditorForm : Form
    {
        private readonly Button reloadButton = new Button { Text = "تحديث المواد", Margin = new Padding(2), Enabled = false };
        private readonly Button editButton = new Button { Text = "تفعيل التعديل", Margin = new Padding(2), Enabled = false };
        private readonly Button adjustButton = new Button { Text = "تعديل جماعي", Margin = new Padding(2), Enabled = false };
        private readonly Button saveButton = new Button { Text = "معاينة وحفظ", Margin = new Padding(2), Enabled = false };
        private readonly Button searchButton = new Button { Text = "بحث", Margin = new Padding(2) };
        private readonly ComboBox storeFilter = new ComboBox { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList, Enabled = false };
        private readonly ComboBox groupFilter = new ComboBox { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList, Enabled = false };
        private readonly ComboBox unitFilter = new ComboBox { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox currencyFilter = new ComboBox { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList, Enabled = false };
        private readonly RadioButton searchContains = new RadioButton { Text = "يحتوي على", Checked = true };
        private readonly RadioButton searchStartsWith = new RadioButton { Text = "يبدأ بـ" };
        private readonly RadioButton searchTextEquals = new RadioButton { Text = "يساوي" };
        private readonly RadioButton searchNumberGreater = new RadioButton { Text = "أكبر من" };
        private readonly RadioButton searchNumberLess = new RadioButton { Text = "أصغر من" };
        private readonly RadioButton searchNumberEquals = new RadioButton { Text = "يساوي", Checked = true };
        private readonly ComboBox sortFilter = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly FlowLayoutPanel searchInputsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, RightToLeft = RightToLeft.Yes, Padding = new Padding(0), Margin = new Padding(0) };
        private readonly Dictionary<string, TextBox> searchInputs = new Dictionary<string, TextBox>(StringComparer.OrdinalIgnoreCase);
        private readonly Timer searchDebounce = new Timer { Interval = 350 };
        private readonly CheckBox detailWarehouses = new CheckBox { Text = "تفصيل المستودعات", AutoSize = true, Enabled = false };
        private readonly CheckBox showEmpty = new CheckBox { Text = "إظهار المواد الفارغة", AutoSize = true, Checked = true, Enabled = false };
        private readonly CheckBox totalQty = new CheckBox { Text = "إظهار مجموع الكميات", AutoSize = true, Checked = true, Enabled = false };
        private readonly CheckBox autoSearch = new CheckBox { Text = "بحث آلي", AutoSize = true, Checked = true };
        private readonly CheckBox ignoreWordOrder = new CheckBox { Text = "تجاهل ترتيب الكلمات", AutoSize = true };
        private readonly CheckBox showAlternatives = new CheckBox { Text = "إظهار المواد البديلة", AutoSize = true, Enabled = false };
        private readonly CheckedListBox displayFieldList = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, ItemHeight = 17 };
        private readonly CheckedListBox searchFieldList = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, ItemHeight = 17 };
        private readonly Button closeButton = new Button { Text = "إغلاق", Margin = new Padding(2) };
        private readonly DataGridView grid = new DataGridView();
        private readonly Label status = new Label { AutoSize = true, Text = "غير متصل" };
        private readonly Label quantitySummary = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, BackColor = SystemColors.GradientActiveCaption, Visible = false, Padding = new Padding(6, 0, 8, 0) };
        private readonly Label mode = new Label { AutoSize = true, Text = "وضع القراءة فقط", ForeColor = Color.DarkRed, BackColor = Color.MistyRose, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(6, 3, 6, 3) };

        private string connectionString;
        private DataTable items;
        private DataView view;
        private bool editing;
        private bool loadingLookups;
        private bool loadingFieldOptions;
        private bool loadingFilterState;
        private bool loadingCurrencies;
        private bool lastTotalQty;
        private bool lastDetailWarehouses;
        private double selectedCurrencyRate = 1d;
        private double editingCellCurrencyRate = 1d;
        private Guid? baseCurrencyGuid;
        private TableLayoutPanel mainLayout;
        private int highlightedRowIndex = -1;
        private Guid? lastStoreFilter;
        private Guid? lastGroupFilter;
        private Guid? activeUserGuid;
        private string activeUserName;
        private readonly List<string> priceFields = new List<string>();
        private readonly List<string> availableCardFields = new List<string>();
        private readonly Dictionary<string, string> captionOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private string captionSettingsIdentity;
        private readonly List<CurrencyOption> currencies = new List<CurrencyOption>();
        private readonly CompanyProfile startupProfile;
        private readonly Guid? startupUserGuid;
        private readonly string startupUserName;
        private static readonly string[] KnownPriceFields = {
            "Whole", "Half", "Vendor", "Export", "Retail", "EndUser",
            "Whole2", "Half2", "Vendor2", "Export2", "Retail2", "EndUser2",
            "Whole3", "Half3", "Vendor3", "Export3", "Retail3", "EndUser3"
        };
        private static readonly string[] MtySnapshotFields = {
            "High", "OrderLimit", "Low", "Name", "PriceType", "VAT", "Whole", "Half", "Vendor", "Export", "Retail", "EndUser", "LastPrice",
            "Whole2", "Half2", "Vendor2", "Export2", "Retail2", "EndUser2", "LastPrice2",
            "Whole3", "Half3", "Vendor3", "Export3", "Retail3", "EndUser3", "LastPrice3"
        };
        private static readonly string[] CardColumnCandidates = {
            "Code", "LatinName", "BarCode", "Name", "Qty", "BarCode2", "BarCode3", "Dim", "Pos", "Origin", "Company", "Spec", "Color", "Provenance", "Quality", "Model",
            "Unity", "Unit2", "Unit3", "Unit2Fact", "Unit3Fact", "Type", "CBM", "KGS",
            "AvgPrice", "LastPrice", "Qty2", "Qty3", "Size", "Measure", "Source", "Discount", "VATPercent", "VatPercent",
            "TaxPercent", "ModifiedDate", "LastModified", "EditDate"
        };
        private static readonly string[] QuickSearchFieldOrder = {
            "Code", "LatinName", "BarCode", "Name", "Qty", "BarCode2", "BarCode3", "Dim", "Pos", "Origin", "Company", "Spec", "Color", "Provenance", "Quality", "Model", "AvgPrice", "LastPrice"
        };
        private static readonly string[] CardDisplayOrder = {
            "Code", "Name", "LatinName", "BarCode", "BarCode2", "BarCode3", "Qty", "AvailableQty", "Unity",
            "Type", "Spec", "Dim", "Source", "Pos", "Company", "GroupName", "GroupCode", "Color", "Origin", "Quality", "ModifiedDate", "Model",
            "CBM", "KGS", "Provenance", "AvgPrice", "LastPrice", "Qty2", "AvailableQty2", "Qty3", "AvailableQty3", "Unit2", "Unit3", "Unit2Fact", "Unit3Fact"
        };

        public PriceEditorForm(CompanyProfile initialProfile = null, Guid? initialUserGuid = null, string initialUserName = null)
        {
            startupProfile = initialProfile;
            startupUserGuid = initialUserGuid;
            startupUserName = initialUserName;
            Text = "تعديل الأسعار";
            Size = new Size(940, 720);
            MinimumSize = new Size(900, 650);
            MaximizeBox = true;
            WindowState = FormWindowState.Normal;
            StartPosition = FormStartPosition.CenterScreen;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = UiStyle.Font;
            BuildUi();
            Shown += (s, e) => { if (startupProfile == null) Connect(); else ConnectProfile(startupProfile, startupUserGuid, startupUserName); };
        }

        private void BuildUi()
        {
            ActionIconFactory.Apply(reloadButton, ActionGlyph.Refresh);
            ActionIconFactory.Apply(editButton, ActionGlyph.Edit);
            ActionIconFactory.Apply(adjustButton, ActionGlyph.Bulk);
            ActionIconFactory.Apply(saveButton, ActionGlyph.Save);
            ActionIconFactory.Apply(closeButton, ActionGlyph.Cancel);
            ActionIconFactory.Apply(searchButton, ActionGlyph.Search);
            CompactActionButton(reloadButton, ActionGlyph.Refresh);
            CompactActionButton(editButton, ActionGlyph.Edit);
            CompactActionButton(adjustButton, ActionGlyph.Bulk);
            CompactActionButton(saveButton, ActionGlyph.Save);
            CompactActionButton(closeButton, ActionGlyph.Cancel);
            CompactActionButton(searchButton, ActionGlyph.Search);
            foreach (var button in new[] { reloadButton, editButton, adjustButton, saveButton, closeButton, searchButton })
            {
                button.Size = new Size(100, 28);
                button.MinimumSize = button.MaximumSize = button.Size;
            }
            reloadButton.Font = editButton.Font = adjustButton.Font = saveButton.Font = closeButton.Font = searchButton.Font = Font;
            closeButton.Click += (s, e) => Close();
            mainLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 4, Padding = new Padding(8), RightToLeft = RightToLeft.Yes };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 320));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            var searchSide = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(0), RightToLeft = RightToLeft.Yes };
            // The options box needs room for three readable rows per column, not just its title.
            searchSide.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); searchSide.RowStyles.Add(new RowStyle(SizeType.Absolute, 100)); searchSide.RowStyles.Add(new RowStyle(SizeType.Absolute, 58)); searchSide.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            var searchFieldsBox = new GroupBox { Text = "حقول البحث", Dock = DockStyle.Fill, Padding = new Padding(6) };
            searchFieldsBox.Controls.Add(searchFieldList);
            var searchOptionsBox = new GroupBox { Text = "خيارات البحث", Dock = DockStyle.Fill, Padding = new Padding(6) };
            var searchOptionsLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0), Padding = new Padding(0), RightToLeft = RightToLeft.Yes };
            searchOptionsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            searchOptionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            searchOptionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 9));
            searchOptionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var searchDivider = new Panel { Dock = DockStyle.Fill, BackColor = SystemColors.ControlDarkDark, Margin = new Padding(4, 3, 4, 3) };
            // Text-match choices sit in the right column, numeric comparisons in the left one.
            RadioButton[] textSearchOptions = { searchStartsWith, searchContains, searchTextEquals };
            RadioButton[] numericSearchOptions = { searchNumberGreater, searchNumberLess, searchNumberEquals };
            var textSearchPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0), Padding = new Padding(0), RightToLeft = RightToLeft.No };
            var numericSearchPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0), Padding = new Padding(0), RightToLeft = RightToLeft.No };
            textSearchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            numericSearchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int row = 0; row < 3; row++)
            {
                textSearchPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
                numericSearchPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
            }
            foreach (var option in textSearchOptions.Concat(numericSearchOptions))
            {
                option.Dock = DockStyle.Fill;
                option.Margin = new Padding(0);
                option.Padding = new Padding(2, 0, 2, 0);
                option.AutoSize = false;
                option.AutoEllipsis = true;
                option.CheckedChanged += (s, e) => { if (option.Checked) ApplySearch(); };
            }
            searchContains.Text = "يحتوي";
            searchStartsWith.Text = "يبدأ بـ";
            for (int row = 0; row < 3; row++)
            {
                textSearchOptions[row].TextAlign = ContentAlignment.MiddleRight;
                numericSearchOptions[row].TextAlign = ContentAlignment.MiddleLeft;
                textSearchPanel.Controls.Add(textSearchOptions[row], 0, row);
                numericSearchPanel.Controls.Add(numericSearchOptions[row], 0, row);
            }
            searchOptionsLayout.Controls.Add(textSearchPanel, 0, 0);
            searchOptionsLayout.Controls.Add(searchDivider, 1, 0);
            searchOptionsLayout.Controls.Add(numericSearchPanel, 2, 0);
            searchOptionsBox.Controls.Add(searchOptionsLayout);
            var currencyBox = new GroupBox { Text = "العملة", Dock = DockStyle.Fill, Padding = new Padding(6) };
            currencyFilter.Dock = DockStyle.Fill; currencyFilter.Margin = new Padding(2, 4, 2, 1);
            currencyBox.Controls.Add(currencyFilter);
            var unitBox = new GroupBox { Text = "استخدام الوحدة", Dock = DockStyle.Fill, Padding = new Padding(6) };
            unitFilter.Dock = DockStyle.Fill; unitFilter.Margin = new Padding(2, 4, 2, 1);
            unitBox.Controls.Add(unitFilter);
            searchSide.Controls.Add(searchFieldsBox, 0, 0); searchSide.Controls.Add(searchOptionsBox, 0, 1); searchSide.Controls.Add(currencyBox, 0, 2); searchSide.Controls.Add(unitBox, 0, 3);

            var displaySide = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(0), RightToLeft = RightToLeft.Yes };
            displaySide.RowStyles.Add(new RowStyle(SizeType.Absolute, 96)); displaySide.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); displaySide.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            var displayFieldsBox = new GroupBox { Text = "حقول الإظهار", Dock = DockStyle.Fill, Padding = new Padding(6) };
            displayFieldsBox.Controls.Add(displayFieldList);
            var displayOptionsBox = new GroupBox { Text = "خيارات", Dock = DockStyle.Fill, Padding = new Padding(6) };
            var displayOptions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, RightToLeft = RightToLeft.Yes, Padding = new Padding(0) };
            displayOptions.Controls.AddRange(new Control[] { detailWarehouses, showEmpty, totalQty, autoSearch, ignoreWordOrder, showAlternatives });
            displayOptionsBox.Controls.Add(displayOptions);
            var sortBox = new GroupBox { Text = "فرز", Dock = DockStyle.Fill, Padding = new Padding(6) };
            sortFilter.Items.AddRange(new object[] { "حسب الإدخال", "كود المادة", "المادة", "الكمية الأكبر أولاً" }); sortFilter.SelectedIndex = 0;
            sortFilter.Dock = DockStyle.Fill; sortFilter.Margin = new Padding(2, 3, 2, 1);
            sortBox.Controls.Add(sortFilter);
            displaySide.Controls.Add(displayFieldsBox, 0, 0); displaySide.Controls.Add(displayOptionsBox, 0, 1); displaySide.Controls.Add(sortBox, 0, 2);

            var criteria = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(4), RightToLeft = RightToLeft.Yes };
            criteria.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            criteria.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            criteria.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            criteria.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            criteria.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            criteria.Controls.Add(searchInputsPanel, 0, 0);
            criteria.SetColumnSpan(searchInputsPanel, 2);
            criteria.Controls.Add(new Label { Text = "المستودع", AutoSize = true, Anchor = AnchorStyles.Right, Padding = new Padding(0, 4, 0, 0) }, 0, 1);
            storeFilter.Dock = DockStyle.Fill; storeFilter.Margin = new Padding(2, 1, 2, 1);
            criteria.Controls.Add(storeFilter, 1, 1);
            criteria.Controls.Add(new Label { Text = "المجموعة", AutoSize = true, Anchor = AnchorStyles.Right, Padding = new Padding(0, 4, 0, 0) }, 0, 2);
            groupFilter.Dock = DockStyle.Fill; groupFilter.Margin = new Padding(2, 1, 2, 1);
            criteria.Controls.Add(groupFilter, 1, 2);
            unitFilter.Items.AddRange(new object[] { "الوحدة الافتراضية", "الوحدة الأولى", "الوحدة الثانية", "الوحدة الثالثة" }); unitFilter.SelectedIndex = 0;
            UiStyle.ConfigureFilterCombo(unitFilter, 4);
            UiStyle.ConfigureFilterCombo(currencyFilter, 18);
            UiStyle.ConfigureFilterCombo(sortFilter, 4);
            UiStyle.ConfigureFilterCombo(storeFilter, 18);
            UiStyle.ConfigureFilterCombo(groupFilter, 26);

            mainLayout.Controls.Add(searchSide, 0, 0);
            mainLayout.Controls.Add(criteria, 1, 0);
            mainLayout.Controls.Add(displaySide, 2, 0);
            mainLayout.Controls.Add(grid, 0, 1); mainLayout.SetColumnSpan(grid, 3);
            var bottom = new Panel { Dock = DockStyle.Fill };
            var actions = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, RightToLeft = RightToLeft.Yes, Padding = new Padding(0, 3, 0, 0) };
            actions.Controls.AddRange(new Control[] { searchButton, saveButton, adjustButton, editButton, reloadButton, closeButton });
            var state = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(2, 4, 2, 0) };
            status.Dock = DockStyle.None; status.Padding = new Padding(4, 8, 8, 0);
            mode.Margin = new Padding(2, 4, 2, 0);
            state.Controls.Add(mode); state.Controls.Add(status);
            bottom.Controls.Add(actions); bottom.Controls.Add(state);
            mainLayout.Controls.Add(quantitySummary, 0, 2); mainLayout.SetColumnSpan(quantitySummary, 3);
            mainLayout.Controls.Add(bottom, 0, 3); mainLayout.SetColumnSpan(bottom, 3);

            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.ScrollBars = ScrollBars.Both;
            grid.Cursor = Cursors.Hand;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            grid.MultiSelect = true;
            grid.RowHeadersWidth = 46;
            grid.RowTemplate.Height = 22;
            grid.ColumnHeadersHeight = 24;
            grid.DefaultCellStyle.Font = UiStyle.Font;
            grid.ColumnHeadersDefaultCellStyle.Font = UiStyle.Font;
            grid.RowHeadersDefaultCellStyle.Font = UiStyle.Font;
            grid.BackgroundColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 218, 112);
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.RowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 218, 112);
            grid.RowsDefaultCellStyle.SelectionForeColor = Color.Black;
            grid.RowHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 218, 112);
            grid.CellEnter += (s, e) => HighlightActiveRow();
            grid.CurrentCellChanged += (s, e) => HighlightActiveRow();
            grid.DataBindingComplete += (s, e) => { highlightedRowIndex = -1; HighlightActiveRow(); };
            grid.DataError += (s, e) => { e.ThrowException = false; UiMessageBox.Show("القيمة المدخلة غير صالحة لهذا الحقل.", "تحقق من القيمة", MessageBoxButtons.OK, MessageBoxIcon.Warning); };
            grid.CellFormatting += FormatPriceInSelectedCurrency;
            grid.CellBeginEdit += (s, e) => { editingCellCurrencyRate = selectedCurrencyRate; };
            grid.CellParsing += ParsePriceInSelectedCurrency;
            grid.CellEndEdit += (s, e) => { editingCellCurrencyRate = selectedCurrencyRate; };

            Controls.Add(mainLayout);
            searchInputsPanel.SizeChanged += (s, e) => ResizeSearchInputRows();
            searchDebounce.Tick += (s, e) => { searchDebounce.Stop(); ApplySearch(); };
            UiStyle.Apply(this);
            reloadButton.Click += (s, e) => { if (ConfirmDiscardChanges()) LoadItems(); };
            editButton.Click += (s, e) => SetEditMode();
            adjustButton.Click += (s, e) => BulkAdjust();
            saveButton.Click += (s, e) => SaveChanges();
            searchButton.Click += (s, e) => { searchDebounce.Stop(); ApplySearch(); };
            showEmpty.CheckedChanged += (s, e) => ApplySearch();
            detailWarehouses.CheckedChanged += (s, e) => { if (!loadingFilterState) ChangeWarehouseMode(detailWarehouses.Checked); };
            ignoreWordOrder.CheckedChanged += (s, e) => { if (autoSearch.Checked) QueueDebouncedSearch(); };
            autoSearch.CheckedChanged += (s, e) => { if (autoSearch.Checked) QueueDebouncedSearch(); };
            storeFilter.SelectionChangeCommitted += (s, e) => StoreFilterSelectionChanged();
            groupFilter.SelectionChangeCommitted += (s, e) => QueueLookupFilterRefresh();
            totalQty.CheckedChanged += (s, e) => { if (!loadingFilterState) ChangeWarehouseMode(!totalQty.Checked); };
            showAlternatives.CheckedChanged += (s, e) => ApplySearch();
            unitFilter.SelectedIndexChanged += (s, e) => ApplySearch();
            currencyFilter.SelectionChangeCommitted += (s, e) => ChangeCurrency();
            sortFilter.SelectedIndexChanged += (s, e) => ApplySearch();
            displayFieldList.ItemCheck += (s, e) => QueueDisplayFieldSelectionChange(e);
            searchFieldList.ItemCheck += (s, e) => QueueSearchFieldSelectionChange(e);
            FormClosing += (s, e) => { searchDebounce.Stop(); ConfirmDiscard(e); };
        }

        private void CompactActionButton(Button button, ActionGlyph glyph)
        {
            var original = button.Image;
            var source = ActionIconFactory.Create(glyph);
            var icon = new Bitmap(20, 20);
            using (var graphics = Graphics.FromImage(icon))
            {
                graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                graphics.DrawImage(source, 0, 0, 20, 20);
            }
            source.Dispose();
            if (original != null) original.Dispose();
            button.Image = icon;
            button.ImageAlign = ContentAlignment.MiddleRight;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            button.RightToLeft = RightToLeft.Yes;
            button.Font = Font;
            UiStyle.ApplyStandardSize(button, UiStyle.ButtonSizeCategory.Standard);
        }

        private void Connect()
        {
            if (!ConfirmDiscardChanges()) return;
            using (var dialog = new CompanyChooserDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                ConnectProfile(dialog.SelectedProfile);
            }
        }

        private void ConnectProfile(CompanyProfile profile, Guid? prevalidatedUserGuid = null, string prevalidatedUserName = null)
        {
            if (profile == null) return;
            string selectedConnection = profile.BuildConnectionString();
            try
            {
                if (prevalidatedUserGuid.HasValue)
                {
                    activeUserGuid = prevalidatedUserGuid;
                    activeUserName = prevalidatedUserName;
                }
                else
                {
                    using (var login = new UserLoginDialog())
                    {
                        if (login.ShowDialog(this) != DialogResult.OK) return;
                        Guid? userGuid = FindAmeenUser(selectedConnection, login.LoginName);
                        if (!userGuid.HasValue)
                        {
                            UiMessageBox.Show("لم يتم العثور على اسم المستخدم في جدول مستخدمي قاعدة الأمين المحددة. تحقق من اختيار الشركة والاسم.", "رفض تسجيل الدخول", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        activeUserGuid = userGuid;
                        activeUserName = login.LoginName;
                    }
                }
                connectionString = selectedConnection;
                captionSettingsIdentity = FieldCaptionSettings.Identity(profile.Server, profile.Database);
                captionOverrides.Clear();
                foreach (var caption in FieldCaptionSettings.Load(captionSettingsIdentity)) captionOverrides[caption.Key] = caption.Value;
                LoadLookups();
                LoadItems();
                Text = "تعديل الأسعار — " + profile.CompanyName + " (" + profile.Database + ")";
                status.Text = "متصل بالشركة: " + profile.CompanyName + " — المستخدم: " + activeUserName;
            }
            catch (Exception ex)
            {
                UiMessageBox.Show("تعذر الاتصال. تحقق من اسم الخادم وقاعدة البيانات والصلاحيات.\n\n" + ex.Message,
                    "فشل الاتصال", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        internal static Guid? FindAmeenUser(string cs, string loginName)
        {
            string normalized = (loginName ?? "").Normalize(NormalizationForm.FormKC).Trim();
            normalized = new string(normalized.Where(ch => ch != '\u200E' && ch != '\u200F' && ch != '\u202A' && ch != '\u202B' && ch != '\u202C' && ch != '\u202D' && ch != '\u202E' && ch != '\u2066' && ch != '\u2067' && ch != '\u2068' && ch != '\u2069' && ch != '\uFEFF').ToArray());
            using (var c = new SqlConnection(cs))
            using (var cmd = new SqlCommand("SELECT TOP (1) [GUID] FROM [dbo].[us000] WHERE LTRIM(RTRIM([LoginName]))=@login", c))
            {
                // LoginName can contain Arabic. Keep the parameter Unicode so the
                // client machine code page cannot corrupt the entered name.
                cmd.Parameters.Add("@login", SqlDbType.NVarChar, 128).Value = normalized;
                c.Open();
                object value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? (Guid?)null : (Guid)value;
            }
        }

        private void LoadLookups()
        {
            loadingLookups = true;
            storeFilter.Enabled = groupFilter.Enabled = false;
            try
            {
                using (var c = new SqlConnection(connectionString))
                {
                    c.Open();
                    storeFilter.DisplayMember = groupFilter.DisplayMember = "Title";
                    storeFilter.ValueMember = groupFilter.ValueMember = "Id";
                    storeFilter.DataSource = ReadLookup(c, "[dbo].[st000]", "كل المستودعات");
                    groupFilter.DataSource = ReadLookup(c, "[dbo].[gr000]", "كل المجموعات");
                    LoadCurrencies(c);
                }
            }
            finally { loadingLookups = false; }
            storeFilter.Enabled = groupFilter.Enabled = true;
            lastStoreFilter = SelectedGuid(storeFilter);
            lastGroupFilter = SelectedGuid(groupFilter);
        }

        private void LoadCurrencies(SqlConnection connection)
        {
            Guid? previousId = (currencyFilter.SelectedItem as CurrencyOption)?.Id;
            var loaded = new List<CurrencyOption>();
            const string sql = @"SELECT my.[GUID], my.[Code], my.[Name],
COALESCE(NULLIF(hist.[CurrencyVal], 0), my.[CurrencyVal]) AS [CurrentRate]
FROM [dbo].[my000] AS my
OUTER APPLY (SELECT TOP (1) h.[CurrencyVal] FROM [dbo].[mh000] AS h
             WHERE h.[CurrencyGUID] = my.[GUID] AND h.[Date] <= GETDATE()
             ORDER BY h.[Date] DESC) AS hist
WHERE COALESCE(NULLIF(hist.[CurrencyVal], 0), my.[CurrencyVal]) <> 0
ORDER BY my.[Number], my.[Name]";
            using (var cmd = new SqlCommand(sql, connection))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (reader.IsDBNull(3)) continue;
                    var option = new CurrencyOption
                    {
                        Id = reader.GetGuid(0),
                        Code = reader.IsDBNull(1) ? "" : reader.GetString(1).Trim(),
                        Name = reader.IsDBNull(2) ? "" : reader.GetString(2).Trim(),
                        Rate = Convert.ToDouble(reader.GetValue(3), CultureInfo.InvariantCulture)
                    };
                    if (option.Rate > 0 && !Double.IsNaN(option.Rate) && !Double.IsInfinity(option.Rate)) loaded.Add(option);
                }
            }
            var baseCurrency = loaded.FirstOrDefault(x => Math.Abs(x.Rate - 1d) < 0.0000001d);
            if (baseCurrency == null)
                throw new InvalidOperationException("لم أجد في dbo.my000 العملة الأساسية ذات سعر صرف يساوي 1؛ أوقفت تحويل الأسعار كي لا تُحفظ بقيمة خاطئة.");

            loadingCurrencies = true;
            try
            {
                currencies.Clear();
                currencies.AddRange(loaded);
                currencyFilter.DataSource = null;
                currencyFilter.DisplayMember = "DisplayName";
                currencyFilter.DataSource = currencies;
                baseCurrencyGuid = baseCurrency.Id;
                var selected = previousId.HasValue ? currencies.FirstOrDefault(x => x.Id == previousId.Value) : null;
                currencyFilter.SelectedItem = selected ?? baseCurrency;
                UpdateSelectedCurrencyRate();
                currencyFilter.Enabled = true;
            }
            finally { loadingCurrencies = false; }
        }

        private void UpdateSelectedCurrencyRate()
        {
            var selected = currencyFilter.SelectedItem as CurrencyOption;
            selectedCurrencyRate = selected == null || selected.Id == baseCurrencyGuid || selected.Rate <= 0 ? 1d : selected.Rate;
        }

        private void ChangeCurrency()
        {
            if (loadingCurrencies) return;
            if (grid.IsCurrentCellInEditMode) grid.EndEdit();
            UpdateSelectedCurrencyRate();
            grid.Invalidate();
            ApplySearch();
        }

        private void FormatPriceInSelectedCurrency(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || selectedCurrencyRate == 0 ||
                !IsCurrencyPriceField(grid.Columns[e.ColumnIndex].Name) || e.Value == null || e.Value == DBNull.Value) return;
            double storedUsd;
            if (!Double.TryParse(Convert.ToString(e.Value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out storedUsd)) return;
            // Al-Ameen stores CurrencyVal as the divisor used by fnCurrency_Fix:
            // convert from the USD base by dividing for display, then multiply on parse.
            e.Value = storedUsd / selectedCurrencyRate;
            e.FormattingApplied = false;
        }

        private void ParsePriceInSelectedCurrency(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || editingCellCurrencyRate == 0 ||
                !IsPriceField(grid.Columns[e.ColumnIndex].Name) || e.Value == null || e.Value == DBNull.Value) return;
            decimal entered;
            string raw = Convert.ToString(e.Value, CultureInfo.CurrentCulture);
            if (!Decimal.TryParse(raw, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.CurrentCulture, out entered) &&
                !Decimal.TryParse(raw, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out entered)) return;
            e.Value = Convert.ToDouble(entered) * editingCellCurrencyRate;
            e.ParsingApplied = true;
        }

        private bool IsPriceField(string field)
        {
            return field != null && priceFields.Any(p => p.Equals(field, StringComparison.OrdinalIgnoreCase));
        }

        private bool IsCurrencyPriceField(string field)
        {
            return IsPriceField(field) || field.Equals("AvgPrice", StringComparison.OrdinalIgnoreCase) ||
                field.Equals("LastPrice", StringComparison.OrdinalIgnoreCase) || field.Equals("LastPrice2", StringComparison.OrdinalIgnoreCase) ||
                field.Equals("LastPrice3", StringComparison.OrdinalIgnoreCase);
        }

        private static DataTable ReadLookup(SqlConnection connection, string table, string allLabel)
        {
            var result = new DataTable();
            result.Columns.Add("Id", typeof(Guid));
            result.Columns.Add("Title", typeof(string));
            var all = result.NewRow();
            all["Id"] = DBNull.Value;
            all["Title"] = allLabel;
            result.Rows.Add(all);

            using (var cmd = new SqlCommand("SELECT [GUID], [Code], [Name] FROM " + table + " ORDER BY [Name]", connection))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var row = result.NewRow();
                    row["Id"] = reader.GetGuid(0);
                    string code = reader.IsDBNull(1) ? "" : reader.GetString(1).Trim();
                    string name = reader.IsDBNull(2) ? "" : reader.GetString(2).Trim();
                    row["Title"] = String.IsNullOrEmpty(code) ? name : code + " — " + name;
                    result.Rows.Add(row);
                }
            }
            return result;
        }

        private void LoadItems()
        {
            if (String.IsNullOrWhiteSpace(connectionString)) return;
            try
            {
                string projection;
                string unit2FactorField = null;
                string unit3FactorField = null;
                using (var schemaConnection = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand("SELECT TOP (0) * FROM [dbo].[mt000]", schemaConnection))
                {
                    schemaConnection.Open();
                    using (var r = cmd.ExecuteReader(CommandBehavior.SchemaOnly))
                    {
                        var columns = Enumerable.Range(0, r.FieldCount).Select(r.GetName).ToList();
                        if (!columns.Contains("GUID", StringComparer.OrdinalIgnoreCase))
                            throw new InvalidOperationException("جدول dbo.mt000 لا يحتوي على GUID؛ أوقفت التحميل لتجنب تعديل سجلات غير محددة.");
                        if (!columns.Contains("GroupGUID", StringComparer.OrdinalIgnoreCase))
                            throw new InvalidOperationException("جدول dbo.mt000 لا يحتوي على GroupGUID اللازم لربط المواد بمجموعاتها.");
                        unit2FactorField = columns.FirstOrDefault(x => x.Equals("Unit2Fact", StringComparison.OrdinalIgnoreCase));
                        unit3FactorField = columns.FirstOrDefault(x => x.Equals("Unit3Fact", StringComparison.OrdinalIgnoreCase));
                        priceFields.Clear();
                        // Keep the real column casing so DataTable/DataGridView lookups match exactly.
                        priceFields.AddRange(KnownPriceFields
                            .Select(known => columns.FirstOrDefault(c => c.Equals(known, StringComparison.OrdinalIgnoreCase)))
                            .Where(actual => actual != null));
                        if (priceFields.Count == 0) throw new InvalidOperationException("لم أجد حقول أسعار معروفة في dbo.mt000.");
                        var missingSnapshotFields = MtySnapshotFields.Where(p => !columns.Contains(p, StringComparer.OrdinalIgnoreCase)).ToList();
                        if (missingSnapshotFields.Count > 0)
                            throw new InvalidOperationException("حقول سجل الأمين المطلوبة غير موجودة في mt000: " + String.Join(", ", missingSnapshotFields));
                        availableCardFields.Clear();
                        foreach (string key in CardDisplayOrder)
                        {
                            bool derived = key == "AvailableQty" || key == "AvailableQty2" || key == "AvailableQty3" || key == "GroupName" || key == "GroupCode";
                            if (key == "AvailableQty2" && columns.Contains("Qty2", StringComparer.OrdinalIgnoreCase)) continue;
                            if (key == "AvailableQty3" && columns.Contains("Qty3", StringComparer.OrdinalIgnoreCase)) continue;
                            if (derived || columns.Contains(key, StringComparer.OrdinalIgnoreCase)) availableCardFields.Add(key);
                        }
                        // These fields are part of the material snapshot already loaded from mt000.
                        // Offer them in the same visibility/search checklist when present in this database.
                        foreach (string key in MtySnapshotFields.Where(x => !priceFields.Contains(x, StringComparer.OrdinalIgnoreCase)))
                            if (columns.Contains(key, StringComparer.OrdinalIgnoreCase) && !availableCardFields.Contains(key, StringComparer.OrdinalIgnoreCase))
                                availableCardFields.Add(key);
                        foreach (string key in CardColumnCandidates.Where(x => columns.Contains(x, StringComparer.OrdinalIgnoreCase)))
                            if (!availableCardFields.Contains(key, StringComparer.OrdinalIgnoreCase)) availableCardFields.Add(key);
                        var cardColumns = CardColumnCandidates.Where(x => columns.Contains(x, StringComparer.OrdinalIgnoreCase));
                        var selectedColumns = new[] { "GUID", "Number" }.Concat(cardColumns).Concat(MtySnapshotFields).Concat(priceFields)
                            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                        projection = String.Join(", ", selectedColumns.Select(x => "m." + QuoteIdentifier(x)));
                    }
                }
                // Read schema first and dispose its reader before opening the data query.
                using (var dataConnection = new SqlConnection(connectionString))
                using (var command = new SqlCommand())
                {
                    command.Connection = dataConnection;
                    string baseQty = "COALESCE(q.[AvailableQty], 0)";
                    string unit2Qty = String.IsNullOrEmpty(unit2FactorField) ? baseQty : "CASE WHEN ISNULL(m." + QuoteIdentifier(unit2FactorField) + ",0)=0 THEN " + baseQty + " ELSE " + baseQty + " / NULLIF(m." + QuoteIdentifier(unit2FactorField) + ",0) END";
                    string unit3Qty = String.IsNullOrEmpty(unit3FactorField) ? baseQty : "CASE WHEN ISNULL(m." + QuoteIdentifier(unit3FactorField) + ",0)=0 THEN " + baseQty + " ELSE " + baseQty + " / NULLIF(m." + QuoteIdentifier(unit3FactorField) + ",0) END";
                    var select = "SELECT " + projection + ", g.[Name] AS [GroupName], g.[Code] AS [GroupCode], " + baseQty + " AS [AvailableQty], " + unit2Qty + " AS [AvailableQty2], " + unit3Qty + " AS [AvailableQty3], CASE WHEN EXISTS (SELECT 1 FROM [dbo].[AlternativeMatsItems000] AS alt WHERE alt.[MatGUID]=m.[GUID]) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS [IsAlternative]";
                    select += " FROM [dbo].[mt000] AS m LEFT JOIN [dbo].[gr000] AS g ON g.[GUID]=m.[GroupGUID]";
                    select += " OUTER APPLY (SELECT SUM(s.[Qty]) AS [AvailableQty], COUNT(*) AS [StockRows] FROM [dbo].[ms000] AS s WHERE s.[MatGUID]=m.[GUID] AND (@store IS NULL OR s.[StoreGUID]=@store)) AS q";
                    select += " WHERE (@group IS NULL OR m.[GroupGUID]=@group)";
                    // The store choice must narrow the material list itself, not only the quantity column.
                    select += " AND (@store IS NULL OR q.[StockRows] > 0)";
                    select += " ORDER BY m.[Code]";
                    command.CommandText = select;
                    Guid? selectedStore = totalQty.Checked ? (Guid?)null : SelectedGuid(storeFilter);
                    Guid? selectedGroup = SelectedGuid(groupFilter);
                    command.Parameters.Add("@store", SqlDbType.UniqueIdentifier).Value = selectedStore.HasValue ? (object)selectedStore.Value : DBNull.Value;
                    command.Parameters.Add("@group", SqlDbType.UniqueIdentifier).Value = selectedGroup.HasValue ? (object)selectedGroup.Value : DBNull.Value;
                    using (var data = new SqlDataAdapter(command))
                    {
                    items = new DataTable();
                    data.Fill(items);
                    }
                }
                view = items.DefaultView;
                grid.DataSource = view;
                ConfigureColumns();
                editing = false;
                editButton.Enabled = true;
                adjustButton.Enabled = false;
                saveButton.Enabled = false;
                reloadButton.Enabled = true;
                showEmpty.Enabled = true;
                lastStoreFilter = SelectedGuid(storeFilter);
                lastGroupFilter = SelectedGuid(groupFilter);
                lastTotalQty = totalQty.Checked;
                lastDetailWarehouses = detailWarehouses.Checked;
                detailWarehouses.Enabled = true;
                showAlternatives.Enabled = true;
                SetModeIndicator(false);
                ApplyEditability();
                ApplySearch();
                status.Text = "متصل — المواد المعروضة: " + items.Rows.Count + " — حقول الأسعار: " + priceFields.Count;
            }
            catch (Exception ex)
            {
                UiMessageBox.Show("تعذر قراءة جدول المواد dbo.mt000.\n\n" + ex.Message, "تعذر تحميل البيانات", MessageBoxButtons.OK, MessageBoxIcon.Error);
                status.Text = "تعذر تحميل المواد";
            }
        }

        private void ConfigureColumns()
        {
            foreach (DataGridViewColumn col in grid.Columns)
            {
                col.ReadOnly = true;
                if (col.Name.Equals("GUID", StringComparison.OrdinalIgnoreCase))
                {
                    col.Visible = false;
                    continue;
                }
                if (col.Name.Equals("IsAlternative", StringComparison.OrdinalIgnoreCase))
                {
                    col.Visible = false;
                    continue;
                }
                if (col.Name.Equals("Number", StringComparison.OrdinalIgnoreCase) ||
                    (MtySnapshotFields.Any(x => x.Equals(col.Name, StringComparison.OrdinalIgnoreCase)) && !availableCardFields.Contains(col.Name, StringComparer.OrdinalIgnoreCase) && !priceFields.Contains(col.Name, StringComparer.OrdinalIgnoreCase)))
                {
                    col.Visible = false;
                    continue;
                }
                if (col.Name.Equals("Code", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = "كود المادة"; col.MinimumWidth = 92; col.FillWeight = 92; }
                else if (col.Name.Equals("Name", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = "المادة"; col.MinimumWidth = 190; col.FillWeight = 220; }
                else if (col.Name.Equals("Unity", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = "الوحدة 1"; col.MinimumWidth = 80; col.FillWeight = 80; }
                else if (col.Name.Equals("Unit2", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = "الوحدة 2"; col.MinimumWidth = 80; col.FillWeight = 80; }
                else if (col.Name.Equals("Unit3", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = "الوحدة 3"; col.MinimumWidth = 80; col.FillWeight = 80; }
                else if (col.Name.Equals("AvailableQty", StringComparison.OrdinalIgnoreCase)) { col.HeaderText = "الكمية حسب المستودع"; col.DefaultCellStyle.Format = "N2"; col.MinimumWidth = 118; col.FillWeight = 125; }
                else if (priceFields.Contains(col.Name, StringComparer.OrdinalIgnoreCase)) { col.HeaderText = FieldTitle(col.Name); col.DefaultCellStyle.Format = "N4"; col.MinimumWidth = 78; col.FillWeight = 78; }
                else
                {
                    col.HeaderText = FieldTitle(col.Name);
                    col.MinimumWidth = 80;
                    col.FillWeight = 95;
                    if (col.Name.Equals("AvailableQty2", StringComparison.OrdinalIgnoreCase) || col.Name.Equals("AvailableQty3", StringComparison.OrdinalIgnoreCase) ||
                        col.Name.Equals("Qty", StringComparison.OrdinalIgnoreCase) || col.Name.Equals("Qty2", StringComparison.OrdinalIgnoreCase) || col.Name.Equals("Qty3", StringComparison.OrdinalIgnoreCase))
                    {
                        col.DefaultCellStyle.Format = "N2";
                        col.MinimumWidth = 96;
                    }
                    else if (col.Name.Equals("AvgPrice", StringComparison.OrdinalIgnoreCase) || col.Name.Equals("LastPrice", StringComparison.OrdinalIgnoreCase) ||
                        col.Name.Equals("Unit2Fact", StringComparison.OrdinalIgnoreCase) || col.Name.Equals("Unit3Fact", StringComparison.OrdinalIgnoreCase) ||
                        col.Name.Equals("CBM", StringComparison.OrdinalIgnoreCase) || col.Name.Equals("KGS", StringComparison.OrdinalIgnoreCase))
                    {
                        col.DefaultCellStyle.Format = "N4";
                        col.MinimumWidth = 100;
                    }
                }
            }
            var orderedColumns = new List<string> { "Code", "Name", "AvailableQty", "Unity" };
            orderedColumns.AddRange(priceFields.Where(f => !f.EndsWith("2", StringComparison.Ordinal) && !f.EndsWith("3", StringComparison.Ordinal)));
            orderedColumns.Add("Unit2");
            orderedColumns.AddRange(priceFields.Where(f => f.EndsWith("2", StringComparison.Ordinal)));
            orderedColumns.Add("Unit3");
            orderedColumns.AddRange(priceFields.Where(f => f.EndsWith("3", StringComparison.Ordinal)));
            orderedColumns.AddRange(availableCardFields.Where(f => !orderedColumns.Contains(f, StringComparer.OrdinalIgnoreCase) && !priceFields.Contains(f, StringComparer.OrdinalIgnoreCase)));
            int displayIndex = 0;
            foreach (string name in orderedColumns)
                if (grid.Columns.Contains(name) && grid.Columns[name].Visible) grid.Columns[name].DisplayIndex = displayIndex++;
            PopulateFieldLists();
            ApplyDisplayFieldSelection();
            ApplyEditability();
        }

        private void PopulateFieldLists()
        {
            var previouslyDisplayed = new HashSet<string>(displayFieldList.CheckedItems.Cast<GridFieldOption>().Select(x => x.FieldKey), StringComparer.OrdinalIgnoreCase);
            var previouslySearched = new HashSet<string>(searchFieldList.CheckedItems.Cast<GridFieldOption>().Select(x => x.FieldKey), StringComparer.OrdinalIgnoreCase);
            bool firstDisplayLoad = displayFieldList.Items.Count == 0;
            bool firstSearchLoad = searchFieldList.Items.Count == 0;
            loadingFieldOptions = true;
            try
            {
                displayFieldList.BeginUpdate(); searchFieldList.BeginUpdate();
                displayFieldList.Items.Clear(); searchFieldList.Items.Clear();
                var trailingCardFields = new HashSet<string>(new[] { "AvgPrice", "LastPrice", "Qty2", "AvailableQty2", "Qty3", "AvailableQty3", "Unit2", "Unit3", "Unit2Fact", "Unit3Fact" }, StringComparer.OrdinalIgnoreCase);
                var displayKeys = availableCardFields.Where(key => !trailingCardFields.Contains(key)).ToList();
                displayKeys.AddRange(priceFields.Where(f => !f.EndsWith("2", StringComparison.Ordinal) && !f.EndsWith("3", StringComparison.Ordinal)));
                displayKeys.AddRange(availableCardFields.Where(key => key == "AvgPrice" || key == "LastPrice" || key == "Qty2" || key == "AvailableQty2" || key == "Qty3" || key == "AvailableQty3"));
                if (availableCardFields.Contains("Unit2")) displayKeys.Add("Unit2");
                displayKeys.AddRange(priceFields.Where(f => f.EndsWith("2", StringComparison.Ordinal)));
                if (availableCardFields.Contains("Unit3")) displayKeys.Add("Unit3");
                displayKeys.AddRange(priceFields.Where(f => f.EndsWith("3", StringComparison.Ordinal)));
                displayKeys.AddRange(availableCardFields.Where(key => key == "Unit2Fact" || key == "Unit3Fact"));
                foreach (string key in displayKeys.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!grid.Columns.Contains(key)) continue;
                    bool selected = firstDisplayLoad ? (key == "Code" || key == "Name" || key == "AvailableQty" || key == "Unity" || key == "Unit2" || key == "Unit3" || IsPriceField(key)) : previouslyDisplayed.Contains(key);
                    displayFieldList.Items.Add(new GridFieldOption(key, FieldTitle(key)), selected);
                }
                var searchKeys = QuickSearchFieldOrder.Where(key => availableCardFields.Contains(key, StringComparer.OrdinalIgnoreCase)).ToList();
                foreach (string key in searchKeys.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!items.Columns.Contains(key)) continue;
                    bool selected = firstSearchLoad
                        ? key == "Code" || key == "Name" || key == "Qty"
                        : previouslySearched.Contains(key);
                    searchFieldList.Items.Add(new GridFieldOption(key, SearchFieldTitle(key)), selected);
                }
            }
            finally
            {
                displayFieldList.EndUpdate(); searchFieldList.EndUpdate(); loadingFieldOptions = false;
            }
            RebuildSearchInputs();
        }

        private string FieldTitle(string key)
        {
            string customCaption;
            if (captionOverrides.TryGetValue(key, out customCaption) && !String.IsNullOrWhiteSpace(customCaption)) return customCaption;
            if (IsPriceField(key))
            {
                string unit = key.EndsWith("2", StringComparison.Ordinal) ? "الوحدة 2" : key.EndsWith("3", StringComparison.Ordinal) ? "الوحدة 3" : "الوحدة 1";
                return PriceLabel(key) + " — " + unit;
            }
            switch (key)
            {
                case "Code": return "رمز المادة";
                case "Name": return "المادة";
                case "LatinName": return "الاسم اللاتيني";
                case "BarCode": return "رمز الباركود";
                case "BarCode2": return "باركود الوحدة الثانية";
                case "BarCode3": return "باركود الوحدة الثالثة";
                case "Qty": return "الكمية";
                case "AvailableQty": return "الكمية حسب المستودع";
                case "AvailableQty2": return "كمية 2";
                case "AvailableQty3": return "كمية 3";
                case "Unity": return "الوحدة";
                case "Unit2": return "الوحدة الثانية";
                case "Unit3": return "الوحدة الثالثة";
                case "Unit2Fact": return "عامل تحويل الوحدة الثانية";
                case "Unit3Fact": return "عامل تحويل الوحدة الثالثة";
                case "Type": return "نوع المادة";
                case "Spec": return "المواصفات";
                case "CBM": return "CBM";
                case "KGS": return "KGS";
                case "Pos": return "مكان التواجد";
                case "Company": return "الشركة المصنعة";
                case "GroupName": return "المجموعة";
                case "GroupCode": return "رمز المجموعة";
                case "Color": return "اللون";
                case "Origin": return "بلد المنشأ";
                case "Quality": return "النوعية";
                case "Model": return "الطراز";
                case "AvgPrice": return "السعر الوسطي";
                case "LastPrice": return "سعر آخر شراء";
                case "LastPrice2": return "سعر آخر شراء — الوحدة الثانية";
                case "LastPrice3": return "سعر آخر شراء — الوحدة الثالثة";
                case "VAT": return "نسبة ضريبة القيمة المضافة";
                case "High": return "الحد الأعلى";
                case "Low": return "الحد الأدنى";
                case "OrderLimit": return "حد الطلب";
                case "PriceType": return "نوع السعر";
                case "Size": return "القياس";
                case "Dim": return "القياس";
                case "Measure": return "القياس";
                case "Source": return "المصدر";
                case "Provenance": return "المنشأ";
                case "Discount": return "الخصم";
                case "VATPercent": return "نسبة ضريبة القيمة المضافة";
                case "VatPercent": return "نسبة ضريبة القيمة المضافة";
                case "TaxPercent": return "نسبة ضريبة القيمة المضافة";
                case "ModifiedDate": return "تاريخ التعديل";
                case "LastModified": return "تاريخ التعديل";
                case "EditDate": return "تاريخ التعديل";
                case "Qty2": return "كمية 2";
                case "Qty3": return "كمية 3";
                default: return key;
            }
        }

        private string SearchFieldTitle(string key)
        {
            string customCaption;
            if (captionOverrides.TryGetValue(key, out customCaption) && !String.IsNullOrWhiteSpace(customCaption)) return customCaption;
            if (key == "Name") return "اسم المادة";
            return FieldTitle(key);
        }

        private void ApplyDisplayFieldSelection()
        {
            if (grid.Columns.Count == 0 || loadingFieldOptions) return;
            var selected = new HashSet<string>(displayFieldList.CheckedItems.Cast<GridFieldOption>().Select(x => x.FieldKey), StringComparer.OrdinalIgnoreCase);
            foreach (DataGridViewColumn col in grid.Columns)
            {
                if (col.Name.Equals("GUID", StringComparison.OrdinalIgnoreCase) || col.Name.Equals("Number", StringComparison.OrdinalIgnoreCase)) col.Visible = false;
                else col.Visible = selected.Contains(col.Name);
            }
        }

        private void QueueDisplayFieldSelectionChange(ItemCheckEventArgs e)
        {
            if (loadingFieldOptions || !IsHandleCreated || e.Index < 0 || e.Index >= displayFieldList.Items.Count) return;
            BeginInvoke(new Action(() => ApplyDisplayFieldSelection()));
        }

        private void QueueSearchFieldSelectionChange(ItemCheckEventArgs e)
        {
            if (loadingFieldOptions || !IsHandleCreated || e.Index < 0 || e.Index >= searchFieldList.Items.Count) return;
            BeginInvoke(new Action(() =>
            {
                RebuildSearchInputs();
                if (autoSearch.Checked) ApplySearch();
            }));
        }

        private void RebuildSearchInputs()
        {
            var values = searchInputs.ToDictionary(x => x.Key, x => x.Value.Text, StringComparer.OrdinalIgnoreCase);
            searchInputsPanel.SuspendLayout();
            foreach (Control oldControl in searchInputsPanel.Controls.Cast<Control>().ToArray())
            {
                searchInputsPanel.Controls.Remove(oldControl);
                oldControl.Dispose();
            }
            searchInputs.Clear();
            foreach (var option in searchFieldList.CheckedItems.Cast<GridFieldOption>())
            {
                string key = option.FieldKey;
                int rowWidth = Math.Max(180, searchInputsPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
                var row = new TableLayoutPanel { Width = rowWidth, Height = 26, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 1), Padding = new Padding(0), RightToLeft = RightToLeft.Yes };
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                var label = new Label { Text = option.Title, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, AutoEllipsis = true, Margin = new Padding(2, 0, 2, 0) };
                var input = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(2, 1, 2, 1), Text = values.ContainsKey(key) ? values[key] : String.Empty };
                input.TextChanged += (s, e) => { if (autoSearch.Checked) QueueDebouncedSearch(); };
                row.Controls.Add(label, 0, 0);
                row.Controls.Add(input, 1, 0);
                searchInputsPanel.Controls.Add(row);
                searchInputs[key] = input;
            }
            searchInputsPanel.ResumeLayout(true);
        }

        private void ResizeSearchInputRows()
        {
            int rowWidth = Math.Max(180, searchInputsPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
            foreach (Control row in searchInputsPanel.Controls) row.Width = rowWidth;
        }

        private void QueueDebouncedSearch()
        {
            searchDebounce.Stop();
            searchDebounce.Start();
        }

        private void SetEditMode()
        {
            if (!editing)
            {
                var result = UiMessageBox.Show("سيُسمح بتعديل حقول الأسعار المعروضة فقط. لن يُحفظ أي تغيير حتى تضغط «معاينة وحفظ».\n\nهل تريد تفعيل التحرير؟",
                    "تفعيل تحرير الأسعار", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result != DialogResult.Yes) return;
                try { ValidateAmeenLogSchema(); }
                catch (Exception ex)
                {
                    UiMessageBox.Show("تعذر تفعيل التعديل لأن بنية سجل الأمين لا تطابق سجل تعديلات المواد المتوقع. لم تُفتح الكتابة.\n\n" + ex.Message,
                        "سجل التعديلات غير متوافق", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                editing = true;
                SetModeIndicator(true, "وضع التعديل — لم تحفظ التغييرات");
            }
            else
            {
                if (HasChanges() && UiMessageBox.Show("هناك تغييرات غير محفوظة. تجاهلها؟", "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                items.RejectChanges();
                editing = false;
                SetModeIndicator(false);
            }
            ApplyEditability();
        }

        private void ApplyEditability()
        {
            foreach (DataGridViewColumn col in grid.Columns)
                col.ReadOnly = !(editing && IsPriceField(col.Name));
            adjustButton.Enabled = editing;
            saveButton.Enabled = editing;
            reloadButton.Enabled = !editing && items != null;
            storeFilter.Enabled = !editing && !String.IsNullOrWhiteSpace(connectionString);
            groupFilter.Enabled = !editing && !String.IsNullOrWhiteSpace(connectionString);
            totalQty.Enabled = !editing && items != null;
            detailWarehouses.Enabled = !editing && items != null;
            showAlternatives.Enabled = !editing && items != null;
        }

        private void BulkAdjust()
        {
            if (!editing || grid.SelectedCells.Count == 0) return;
            var selectedPriceColumns = grid.SelectedCells.Cast<DataGridViewCell>()
                .Select(x => x.OwningColumn.Name).Where(IsPriceField).Distinct().ToList();
            if (selectedPriceColumns.Count != 1)
            {
                UiMessageBox.Show("حدد خلايا ضمن مستوى سعري واحد فقط، ثم اختر التعديل الجماعي.", "تحديد غير صالح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var d = new BulkAdjustDialog(selectedPriceColumns[0]))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                var cells = grid.SelectedCells.Cast<DataGridViewCell>().Where(x => x.OwningColumn.Name == selectedPriceColumns[0]).ToList();
                foreach (var cell in cells)
                {
                    if (cell.Value == null || cell.Value == DBNull.Value) continue;
                    decimal oldValue, next;
                    if (!Decimal.TryParse(Convert.ToString(cell.Value, CultureInfo.CurrentCulture), NumberStyles.Any, CultureInfo.CurrentCulture, out oldValue)) continue;
                    next = d.IsPercent ? oldValue * (1m + d.Amount / 100m) : oldValue + d.Amount * (decimal)selectedCurrencyRate;
                    cell.Value = Decimal.Round(next, 4, MidpointRounding.AwayFromZero);
                }
                status.Text = "تم تجهيز تعديل محلي لـ " + cells.Count + " خلية؛ لم يُحفظ بعد.";
            }
        }

        private void SaveChanges()
        {
            if (!editing || items == null) return;
            if (!activeUserGuid.HasValue) { UiMessageBox.Show("لا يوجد مستخدم أمين مسجل لهذه الجلسة.", "تسجيل الدخول مطلوب"); return; }
            grid.EndEdit();
            var changed = items.Rows.Cast<DataRow>().Where(r => r.RowState == DataRowState.Modified).ToList();
            if (changed.Count == 0) { UiMessageBox.Show("لا توجد تغييرات للحفظ."); return; }
            var changedFields = priceFields.Where(p => changed.Any(r => !Object.Equals(r[p, DataRowVersion.Original], r[p, DataRowVersion.Current]))).ToList();
            bool updateTraderModel = changedFields.Contains("Export", StringComparer.OrdinalIgnoreCase);
            if (updateTraderModel && !items.Columns.Contains("Model"))
            {
                UiMessageBox.Show("تعذر حفظ سعر التاجر لأن حقل Model غير موجود في بيانات mt000 المحمّلة.", "حقل مطلوب", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            string shownCurrency = (currencyFilter.SelectedItem as CurrencyOption)?.Name ?? "العملة المختارة";
            string baseName = currencies.FirstOrDefault(x => x.Id == baseCurrencyGuid)?.Name ?? "الدولار الأمريكي";
            var confirm = UiMessageBox.Show("عدد المواد المتغيرة: " + changed.Count + "\nحقول الأسعار المتغيرة: " + String.Join("، ", changedFields.Select(PriceLabel)) +
                "\nالعملة المعروضة: " + shownCurrency + "\nستُحفظ القيم بعد تحويلها إلى العملة الأساسية: " + baseName + "." +
                (updateTraderModel ? "\nعند تغيير سعر التاجر، سيُحدّث Model بتاريخ اليوم؛ وإذا صار السعر صفراً فستكون قيمته «لايوجد|التاريخ»." : "") +
                "\n\nسيتم حفظ التعديلات داخل معاملة واحدة. هل تريد المتابعة؟", "معاينة الحفظ", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            int saved = 0;
            try
            {
                using (var c = new SqlConnection(connectionString))
                {
                    c.Open();
                    using (var tx = c.BeginTransaction(IsolationLevel.ReadCommitted))
                    {
                        EnsureAmeenLoggingEnabled(c, tx);
                        DateTime lastLogTime = DateTime.MinValue;
                        foreach (var row in changed)
                        {
                            var dirty = changedFields.Where(p => !Object.Equals(row[p, DataRowVersion.Original], row[p, DataRowVersion.Current])).ToList();
                            if (dirty.Count == 0) continue;
                            bool updateModel = updateTraderModel && dirty.Contains("Export", StringComparer.OrdinalIgnoreCase);
                            string modelValue = null;
                            object oldModelValue = null;
                            if (updateModel)
                            {
                                decimal traderPrice = row["Export"] == DBNull.Value ? 0m : Convert.ToDecimal(row["Export"], CultureInfo.InvariantCulture);
                                string today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                                modelValue = traderPrice == 0m ? "لايوجد|" + today : today;
                                oldModelValue = row["Model", DataRowVersion.Original];
                                row["Model"] = modelValue;
                            }
                            Guid materialGuid = (Guid)row["GUID", DataRowVersion.Original];
                            LockAmeenLogPair(c, tx, materialGuid);
                            string beforeContent = GetAmeenMaterialLogContent(c, tx, materialGuid);
                            DateTime beforeLogTime = DateTime.Now;
                            if (beforeLogTime <= lastLogTime) beforeLogTime = lastLogTime.AddMilliseconds(50);
                            DateTime afterLogTime = beforeLogTime.AddMilliseconds(50);
                            InsertAmeenLogRow(c, tx, row, 100, beforeLogTime, beforeContent);
                            var setParts = dirty.Select((p, i) => QuoteIdentifier(p) + "=@v" + i).ToList();
                            var unchangedParts = dirty.Select((p, i) => "(" + QuoteIdentifier(p) + "=@o" + i + " OR (" + QuoteIdentifier(p) + " IS NULL AND @o" + i + " IS NULL))").ToList();
                            if (updateModel)
                            {
                                setParts.Add("[Model]=@newModel");
                                unchangedParts.Add("([Model]=@oldModel OR ([Model] IS NULL AND @oldModel IS NULL))");
                            }
                            var set = String.Join(", ", setParts);
                            string unchanged = String.Join(" AND ", unchangedParts);
                            using (var cmd = new SqlCommand("UPDATE [dbo].[mt000] SET " + set + " WHERE [GUID]=@id AND " + unchanged, c, tx))
                            {
                                for (int i = 0; i < dirty.Count; i++)
                                {
                                    object value = row[dirty[i], DataRowVersion.Current];
                                    cmd.Parameters.Add("@v" + i, SqlDbType.Float).Value = value ?? DBNull.Value;
                                    object oldValue = row[dirty[i], DataRowVersion.Original];
                                    cmd.Parameters.Add("@o" + i, SqlDbType.Float).Value = oldValue ?? DBNull.Value;
                                }
                                if (updateModel)
                                {
                                    cmd.Parameters.Add("@newModel", SqlDbType.NVarChar, 40).Value = modelValue;
                                    var oldModelParameter = cmd.Parameters.Add("@oldModel", SqlDbType.NVarChar, -1);
                                    oldModelParameter.Value = oldModelValue ?? DBNull.Value;
                                }
                                cmd.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = (Guid)row["GUID", DataRowVersion.Original];
                                if (cmd.ExecuteNonQuery() != 1) throw new DBConcurrencyException("تغير أحد الأسعار في قاعدة البيانات منذ تحميله، أو لم يعد السجل موجوداً: " + Convert.ToString(row["Code"]));
                            }
                            string afterContent = GetAmeenMaterialLogContent(c, tx, materialGuid);
                            InsertAmeenLogRow(c, tx, row, 3, afterLogTime, afterContent);
                            lastLogTime = afterLogTime;
                            saved++;
                        }
                        tx.Commit();
                    }
                }
                var auditFields = new List<string>(changedFields);
                if (updateTraderModel && !auditFields.Contains("Model", StringComparer.OrdinalIgnoreCase)) auditFields.Add("Model");
                try { WriteAudit(changed, auditFields); }
                catch (Exception auditError) { UiMessageBox.Show("تم حفظ الأسعار، لكن تعذر تسجيل سجل التعديلات محلياً.\n" + auditError.Message, "تنبيه سجل التعديلات", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                items.AcceptChanges();
                editing = false;
                SetModeIndicator(false);
                ApplyEditability();
                status.Text = "تم حفظ " + saved + " مادة بنجاح.";
                UiMessageBox.Show("تم حفظ " + saved + " مادة.", "اكتمل الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                status.Text = "فشل الحفظ — أُلغيت المعاملة";
                UiMessageBox.Show("فشل حفظ التغييرات، وتم إلغاء المعاملة كاملة.\n\n" + ex.Message, "فشل الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ValidateAmeenLogSchema()
        {
            if (!activeUserGuid.HasValue) throw new InvalidOperationException("يجب اختيار مستخدم أمين صالح قبل التحرير.");
            // The Al-Ameen card-history function reads dbo.log000 by RecGUID.
            var required = new[] { "GUID", "LogTime", "UserGUID", "Computer", "Operation", "OperationType", "RecGUID", "OperationTime", "RecNum", "TypeGUID", "Notes", "DrvRID", "RecContent" };
            using (var c = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand("SELECT TOP (0) * FROM [dbo].[log000]", c))
            {
                c.Open();
                using (var r = cmd.ExecuteReader(CommandBehavior.SchemaOnly))
                {
                    var actual = Enumerable.Range(0, r.FieldCount).Select(r.GetName).ToList();
                    var missing = required.Where(x => !actual.Contains(x, StringComparer.OrdinalIgnoreCase)).ToList();
                    if (missing.Count > 0) throw new InvalidOperationException("الأعمدة غير الموجودة في dbo.log000: " + String.Join(", ", missing));
                }
            }
        }

        private static void EnsureAmeenLoggingEnabled(SqlConnection connection, SqlTransaction transaction)
        {
            using (var cmd = new SqlCommand("SELECT TOP (1) [Value] FROM [dbo].[op000] WHERE [Name]=@name", connection, transaction))
            {
                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 250).Value = "AmnCfg_UseLogging";
                object value = cmd.ExecuteScalar();
                decimal enabled;
                if (value == null || value == DBNull.Value || !Decimal.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out enabled) || enabled != 1m)
                    throw new InvalidOperationException("تسجيل الأمين معطل في هذه الشركة (AmnCfg_UseLogging). لم تُحفظ الأسعار.");
            }
        }

        private static string GetAmeenMaterialLogContent(SqlConnection connection, SqlTransaction transaction, Guid materialGuid)
        {
            using (var cmd = new SqlCommand("SELECT dbo.fnLogMt(@guid)", connection, transaction))
            {
                cmd.Parameters.Add("@guid", SqlDbType.UniqueIdentifier).Value = materialGuid;
                object value = cmd.ExecuteScalar();
                if (value == null || value == DBNull.Value || String.IsNullOrWhiteSpace(Convert.ToString(value, CultureInfo.InvariantCulture)))
                    throw new InvalidOperationException("تعذر إنشاء لقطة سجل المادة من dbo.fnLogMt؛ أُلغيت معاملة الحفظ.");
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }

        private static void LockAmeenLogPair(SqlConnection connection, SqlTransaction transaction, Guid materialGuid)
        {
            // GetPrevLog pairs a visible log row with the latest type-100 row at an earlier
            // LogTime for the same RecGUID; an interleaved save from another session could
            // otherwise land between our snapshot and event rows and blank the history pair.
            using (var cmd = new SqlCommand("sp_getapplock", connection, transaction) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.Add("@Resource", SqlDbType.NVarChar, 255).Value = "APG:mt000:" + materialGuid.ToString("N");
                cmd.Parameters.Add("@LockMode", SqlDbType.NVarChar, 32).Value = "Exclusive";
                cmd.Parameters.Add("@LockOwner", SqlDbType.NVarChar, 32).Value = "Transaction";
                cmd.Parameters.Add("@LockTimeout", SqlDbType.Int).Value = 15000;
                var result = cmd.Parameters.Add("@result", SqlDbType.Int);
                result.Direction = ParameterDirection.ReturnValue;
                cmd.ExecuteNonQuery();
                int code = result.Value == null ? -999 : Convert.ToInt32(result.Value, CultureInfo.InvariantCulture);
                if (code < 0)
                    throw new InvalidOperationException("تعذر الحصول على قفل سجل المادة؛ يبدو أن مادتها قيد التعديل من جلسة أخرى. لم تُحفظ الأسعار.");
            }
        }

        private void InsertAmeenLogRow(SqlConnection connection, SqlTransaction transaction, DataRow row, int operationType, DateTime logTime, string recContent)
        {
            // Type 100 stores the old XML snapshot and is hidden from the list;
            // Type 3 is the visible event. GetPrevLog pairs them by RecGUID and LogTime.
            const string sql = "INSERT INTO [dbo].[log000] " +
                "([GUID],[LogTime],[UserGUID],[Computer],[Operation],[OperationType],[RecGUID],[OperationTime],[RecNum],[TypeGUID],[Notes],[DrvRID],[RecContent]) " +
                "VALUES (@guid,@logTime,@userGuid,@computer,1025,@operationType,@recGuid,@operationTime,@recNum,@typeGuid," +
                "LEFT(@code + N'-' + CASE dbo.fnConnections_GetLanguage() WHEN 0 THEN @name ELSE ISNULL(@latinName,@name) END + N' [APG]', 1000)," +
                "@drvRid,@recContent)";
            using (var cmd = new SqlCommand(sql, connection, transaction))
            {
                cmd.Parameters.Add("@guid", SqlDbType.UniqueIdentifier).Value = Guid.NewGuid();
                cmd.Parameters.Add("@logTime", SqlDbType.DateTime).Value = logTime;
                cmd.Parameters.Add("@userGuid", SqlDbType.UniqueIdentifier).Value = activeUserGuid.Value;
                cmd.Parameters.Add("@computer", SqlDbType.NVarChar, 250).Value = Environment.MachineName;
                cmd.Parameters.Add("@operationType", SqlDbType.Int).Value = operationType;
                cmd.Parameters.Add("@recGuid", SqlDbType.UniqueIdentifier).Value = (Guid)row["GUID", DataRowVersion.Original];
                cmd.Parameters.Add("@operationTime", SqlDbType.DateTime).Value = DateTime.Today;
                cmd.Parameters.Add("@recNum", SqlDbType.Int).Value = Convert.ToInt32(row["Number", DataRowVersion.Original], CultureInfo.InvariantCulture);
                cmd.Parameters.Add("@typeGuid", SqlDbType.UniqueIdentifier).Value = Guid.Empty;
                cmd.Parameters.Add("@drvRid", SqlDbType.BigInt).Value = -1L;
                cmd.Parameters.Add("@code", SqlDbType.NVarChar, 250).Value = Convert.ToString(row["Code", DataRowVersion.Original], CultureInfo.InvariantCulture).Trim();
                string name = Convert.ToString(row["Name", DataRowVersion.Original], CultureInfo.InvariantCulture).Trim();
                string latinName = row.Table.Columns.Contains("LatinName")
                    ? Convert.ToString(row["LatinName", DataRowVersion.Original], CultureInfo.InvariantCulture).Trim()
                    : name;
                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 1000).Value = name;
                cmd.Parameters.Add("@latinName", SqlDbType.NVarChar, 1000).Value = String.IsNullOrEmpty(latinName) ? (object)DBNull.Value : latinName;
                cmd.Parameters.Add("@recContent", SqlDbType.NVarChar, -1).Value = recContent;
                cmd.ExecuteNonQuery();
            }
        }

        private void WriteAudit(List<DataRow> rows, List<string> fields)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlAmeenPriceGrid");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "price-changes.csv");
            bool header = !File.Exists(path);
            using (var writer = new StreamWriter(path, true, new UTF8Encoding(true)))
            {
                if (header) writer.WriteLine("Timestamp,Code,Name,Field,OldValue,NewValue");
                foreach (var row in rows)
                foreach (var field in fields)
                {
                    object oldValue = row[field, DataRowVersion.Original], newValue = row[field, DataRowVersion.Current];
                    if (Object.Equals(oldValue, newValue)) continue;
                    writer.WriteLine(String.Join(",", new[] { DateTime.Now.ToString("s"), Csv(row["Code"]), Csv(row["Name"]), Csv(field), Csv(oldValue), Csv(newValue) }));
                }
            }
        }

        private void ApplySearch()
        {
            if (view == null) return;
            var conditions = new List<string>();
            foreach (var pair in searchInputs)
            {
                string field = pair.Key;
                string rawQuery = pair.Value.Text.Trim();
                if (rawQuery.Length == 0 || !items.Columns.Contains(field)) continue;
                var column = items.Columns[field];
                if (IsNumericType(column.DataType))
                {
                    decimal number;
                    if (Decimal.TryParse(rawQuery, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.CurrentCulture, out number) ||
                        Decimal.TryParse(rawQuery, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out number))
                    {
                        if (IsCurrencyPriceField(field)) number *= (decimal)selectedCurrencyRate;
                        string comparison = searchNumberGreater.Checked ? " > " : searchNumberLess.Checked ? " < " : " = ";
                        conditions.Add("([" + field + "]" + comparison + number.ToString(CultureInfo.InvariantCulture) + ")");
                    }
                    else conditions.Add("([GUID] IS NULL)");
                    continue;
                }

                var terms = ignoreWordOrder.Checked ? rawQuery.Split((char[])null, StringSplitOptions.RemoveEmptyEntries) : new[] { rawQuery };
                var fieldTerms = new List<string>();
                foreach (string token in terms)
                {
                    string q = EscapeDataViewLiteral(token);
                    string term = searchStartsWith.Checked ? " LIKE '" + q + "%'"
                        : searchTextEquals.Checked ? " = '" + q + "'"
                        : " LIKE '%" + q + "%'";
                    fieldTerms.Add("Convert([" + field + "], 'System.String')" + term);
                }
                if (fieldTerms.Count > 0) conditions.Add("(" + String.Join(" AND ", fieldTerms) + ")");
            }
            if (!showEmpty.Checked) conditions.Add("([AvailableQty] <> 0)");
            if (!showAlternatives.Checked && items.Columns.Contains("IsAlternative")) conditions.Add("([IsAlternative] = 0)");
            if (unitFilter.SelectedIndex > 0)
            {
                string unitColumn = unitFilter.SelectedIndex == 1 ? "Unity" : unitFilter.SelectedIndex == 2 ? "Unit2" : "Unit3";
                conditions.Add(items.Columns.Contains(unitColumn)
                    ? "(" + unitColumn + " IS NOT NULL AND Convert([" + unitColumn + "], 'System.String') <> '')"
                    : "([GUID] IS NULL)");
            }
            try
            {
                view.RowFilter = String.Join(" AND ", conditions);
                switch (sortFilter.SelectedIndex)
                {
                    case 1: view.Sort = items.Columns.Contains("Code") ? "[Code] ASC" : ""; break;
                    case 2: view.Sort = items.Columns.Contains("Name") ? "[Name] ASC" : ""; break;
                    case 3: view.Sort = items.Columns.Contains("AvailableQty") ? "[AvailableQty] DESC" : ""; break;
                    default: view.Sort = ""; break;
                }
            }
            catch (Exception ex) when (ex is EvaluateException || ex is SyntaxErrorException || ex is ArgumentException)
            {
                status.Text = "تعذر تطبيق شرط البحث؛ صحّح نص البحث ثم أعد المحاولة.";
                return;
            }
            UpdateQuantitySummary();
        }

        // DataView literals need one pass only; chained Replace corrupts tokens that already contain [ or ].
        private static string EscapeDataViewLiteral(string value)
        {
            var builder = new StringBuilder(value.Length + 8);
            foreach (char ch in value)
            {
                switch (ch)
                {
                    case '\'': builder.Append("''"); break;
                    case '[': builder.Append("[[]"); break;
                    case ']': builder.Append("[]]"); break;
                    case '%': builder.Append("[%]"); break;
                    case '*': builder.Append("[*]"); break;
                    default: builder.Append(ch); break;
                }
            }
            return builder.ToString();
        }

        private void UpdateQuantitySummary()
        {
            bool visible = totalQty.Checked && view != null && mainLayout != null;
            quantitySummary.Visible = visible;
            if (mainLayout != null && mainLayout.RowStyles.Count > 2)
            {
                mainLayout.RowStyles[2].Height = visible ? 24 : 0;
                mainLayout.PerformLayout();
            }
            if (!visible) return;
            decimal sum = 0m;
            foreach (DataRowView row in view)
            {
                object value = row.Row["AvailableQty"];
                decimal qty;
                if (value != null && value != DBNull.Value && Decimal.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out qty))
                    sum += qty;
            }
            string formatted = sum % 1m == 0m ? sum.ToString("N0", CultureInfo.CurrentCulture) : sum.ToString("N2", CultureInfo.CurrentCulture);
            quantitySummary.Text = "مجموع الكميات: " + formatted;
        }

        private static bool IsNumericType(Type type)
        {
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Byte: case TypeCode.SByte: case TypeCode.Int16: case TypeCode.UInt16:
                case TypeCode.Int32: case TypeCode.UInt32: case TypeCode.Int64: case TypeCode.UInt64:
                case TypeCode.Single: case TypeCode.Double: case TypeCode.Decimal:
                    return true;
                default: return false;
            }
        }

        private void HighlightActiveRow()
        {
            if (grid.CurrentCell == null) return;
            int next = grid.CurrentCell.RowIndex;
            if (next == highlightedRowIndex || next < 0 || next >= grid.Rows.Count) return;
            if (highlightedRowIndex >= 0 && highlightedRowIndex < grid.Rows.Count)
            {
                grid.Rows[highlightedRowIndex].DefaultCellStyle.BackColor = Color.Empty;
                grid.InvalidateRow(highlightedRowIndex);
            }
            grid.Rows[next].DefaultCellStyle.BackColor = Color.FromArgb(255, 218, 112);
            highlightedRowIndex = next;
            grid.InvalidateRow(next);
        }

        private void FiltersChanged()
        {
            if (loadingLookups || items == null || editing) return;
            if (HasChanges() && UiMessageBox.Show("توجد تغييرات غير محفوظة. هل تريد تجاهلها وتحديث الجدول حسب الاختيار الجديد؟", "تأكيد تحديث الجدول", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                loadingLookups = true;
                loadingFilterState = true;
                try
                {
                    RestoreFilter(storeFilter, lastStoreFilter);
                    RestoreFilter(groupFilter, lastGroupFilter);
                    totalQty.Checked = lastTotalQty;
                    detailWarehouses.Checked = lastDetailWarehouses;
                }
                finally { loadingLookups = false; loadingFilterState = false; }
                UpdateQuantitySummary();
                ApplyEditability();
                return;
            }
            LoadItems();
        }

        private void ChangeWarehouseMode(bool detailed)
        {
            if (loadingFilterState || editing) return;
            loadingFilterState = true;
            try
            {
                detailWarehouses.Checked = detailed;
                totalQty.Checked = !detailed;
                if (detailed && storeFilter.SelectedIndex == 0 && storeFilter.Items.Count > 1)
                    storeFilter.SelectedIndex = 1;
                else if (!detailed && storeFilter.Items.Count > 0)
                    storeFilter.SelectedIndex = 0;
            }
            finally { loadingFilterState = false; }
            ApplyEditability();
            UpdateQuantitySummary();
            FiltersChanged();
        }

        private static void RestoreFilter(ComboBox combo, Guid? value)
        {
            if (value.HasValue) combo.SelectedValue = value.Value;
            else if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }

        private void SetModeIndicator(bool isEditing, string text = null)
        {
            mode.Text = text ?? (isEditing ? "وضع التعديل" : "وضع القراءة فقط");
            mode.ForeColor = isEditing ? Color.DarkGreen : Color.DarkRed;
            mode.BackColor = isEditing ? Color.Honeydew : Color.MistyRose;
        }

        private bool HasChanges() => items != null && items.GetChanges() != null;

        private static Guid? SelectedGuid(ComboBox combo)
        {
            object value = combo.SelectedValue;
            if (value is Guid) return (Guid)value;
            var selected = combo.SelectedItem as DataRowView;
            if (selected != null && selected.Row.Table.Columns.Contains("Id")) value = selected["Id"];
            return value is Guid ? (Guid)value : null;
        }

        private void QueueLookupFilterRefresh()
        {
            if (loadingLookups || editing || items == null) return;
            if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(FiltersChanged));
            else FiltersChanged();
        }

        private void StoreFilterSelectionChanged()
        {
            if (loadingLookups || editing) return;
            loadingFilterState = true;
            try
            {
                bool oneStore = storeFilter.SelectedIndex > 0;
                detailWarehouses.Checked = oneStore;
                totalQty.Checked = !oneStore;
            }
            finally { loadingFilterState = false; }
            ApplyEditability();
            QueueLookupFilterRefresh();
        }

        private bool ConfirmDiscardChanges()
        {
            if (!HasChanges()) return true;
            return UiMessageBox.Show("توجد تغييرات غير محفوظة. تجاهلها والمتابعة؟", "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }

        private void ConfirmDiscard(FormClosingEventArgs e)
        {
            if (HasChanges() && UiMessageBox.Show("توجد تغييرات غير محفوظة. إغلاق الأداة وتجاهلها؟", "تأكيد الإغلاق", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                e.Cancel = true;
        }

        private static string QuoteIdentifier(string name) => "[" + name.Replace("]", "]]" ) + "]";
        private static string Csv(object value) => "\"" + Convert.ToString(value, CultureInfo.InvariantCulture).Replace("\"", "\"\"") + "\"";
        private static string PriceLabel(string field)
        {
            var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                {"Whole","جملة"},{"Half","نصف الجملة"},{"Vendor","مصلح"},{"Export","سعر التاجر"},{"Retail","المفرق"},{"EndUser","المستهلك"},
                {"Whole2","جملة"},{"Half2","نصف الجملة"},{"Vendor2","مصلح"},{"Export2","سعر التاجر"},{"Retail2","المفرق"},{"EndUser2","المستهلك"},
                {"Whole3","جملة"},{"Half3","نصف الجملة"},{"Vendor3","مصلح"},{"Export3","سعر التاجر"},{"Retail3","المفرق"},{"EndUser3","المستهلك"}
            };
            return labels.ContainsKey(field) ? labels[field] : field;
        }

        private sealed class CurrencyOption
        {
            public Guid Id { get; set; }
            public string Code { get; set; }
            public string Name { get; set; }
            public double Rate { get; set; }
            public string DisplayName => Name;
        }

        private sealed class GridFieldOption
        {
            public string FieldKey { get; private set; }
            public string Title => title;
            private readonly string title;
            public GridFieldOption(string fieldKey, string label) { FieldKey = fieldKey; title = label; }
            public override string ToString() => title;
        }
    }

    internal sealed class UserLoginDialog : Form
    {
        private readonly TextBox login = new TextBox { Width = 260 };
        public string LoginName => login.Text.Trim();

        public UserLoginDialog()
        {
            Text = "اسم المستخدم";
            Width = 440; Height = 190; FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent; MaximizeBox = false; MinimizeBox = false;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true; Font = UiStyle.Font;
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 10), ColumnCount = 2, RowCount = 3 };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.Controls.Add(new Label { Text = "أدخل اسم الدخول المسجل في الأمين:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
            panel.SetColumnSpan(panel.Controls[0], 2);
            panel.Controls.Add(new Label { Text = "اسم المستخدم", AutoSize = true, Anchor = AnchorStyles.Right, Padding = new Padding(0, 7, 0, 0) }, 0, 1);
            login.Dock = DockStyle.Fill; login.Margin = new Padding(2, 3, 2, 3);
            panel.Controls.Add(login, 1, 1);
            var buttons = new FlowLayoutPanel { Size = new Size(196, 36), Anchor = AnchorStyles.None, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, RightToLeft = RightToLeft.Yes, Padding = new Padding(0), Margin = new Padding(0) };
            var ok = new Button { Text = "موافق", Margin = new Padding(3), DialogResult = DialogResult.None };
            var cancel = new Button { Text = "إلغاء", Margin = new Padding(3), DialogResult = DialogResult.Cancel };
            UiStyle.ApplyIconButton(ok, ActionGlyph.Accept, 22);
            UiStyle.ApplyIconButton(cancel, ActionGlyph.Cancel, 22);
            ok.Click += (s, e) =>
            {
                if (String.IsNullOrWhiteSpace(LoginName)) { UiMessageBox.Show("أدخل اسم المستخدم."); return; }
                DialogResult = DialogResult.OK;
                Close();
            };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            panel.Controls.Add(buttons, 0, 2); panel.SetColumnSpan(buttons, 2);
            Controls.Add(panel);
            UiStyle.Apply(this);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    internal sealed class BulkAdjustDialog : Form
    {
        private readonly RadioButton percent = new RadioButton { Text = "نسبة مئوية", Checked = true, AutoSize = true };
        private readonly RadioButton fixedValue = new RadioButton { Text = "مبلغ ثابت", AutoSize = true };
        private readonly NumericUpDown amount = new NumericUpDown { DecimalPlaces = 2, Maximum = 1000000000, Minimum = -1000000000, Width = 150 };
        public bool IsPercent => percent.Checked;
        public decimal Amount => amount.Value;

        public BulkAdjustDialog(string field)
        {
            Text = "تعديل جماعي — " + field;
            Width = 380; Height = 210; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog;
            RightToLeft = RightToLeft.Yes; RightToLeftLayout = true;
            Font = UiStyle.Font;
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), FlowDirection = FlowDirection.TopDown };
            panel.Controls.Add(new Label { Text = "سيُطبق على الخلايا المحددة في هذا المستوى السعري.", AutoSize = true });
            panel.Controls.Add(percent); panel.Controls.Add(fixedValue); panel.Controls.Add(amount);
            var buttons = new FlowLayoutPanel { AutoSize = true };
            var apply = new Button { Text = "تطبيق", DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "إلغاء", DialogResult = DialogResult.Cancel };
            UiStyle.ApplyIconButton(apply, ActionGlyph.Accept, 20);
            UiStyle.ApplyIconButton(cancel, ActionGlyph.Cancel, 20);
            buttons.Controls.Add(apply);
            buttons.Controls.Add(cancel);
            panel.Controls.Add(buttons); Controls.Add(panel); UiStyle.Apply(this);
        }
    }
}
