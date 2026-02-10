using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace RefreshRateSwitcher
{
    public partial class Form1 : Form
    {
        // ===========================
        // DWM DARK TITLE BAR
        // ===========================

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_2004 = 19;

        // ===========================
        // UI
        // ===========================

        private Label titleLabel;
        private Panel ratesCard;
        private FlowLayoutPanel radioPanel;
        private PanelButton applyButton;
        private Label statusLabel;

        // ===========================
        // DATA
        // ===========================

        private List<int> availableRates = new();
        private int selectedRate = -1;

        public Form1()
        {
            InitializeComponent();

            // Prevent designer from trying to run runtime-only code in some scenarios
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;

            InitializeUI();
            LoadRefreshRates();
            PopulateRadioButtons();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            EnableDarkTitleBar();
        }

        private void EnableDarkTitleBar()
        {
            int useDark = 1;

            int r = DwmSetWindowAttribute(
                Handle,
                DWMWA_USE_IMMERSIVE_DARK_MODE,
                ref useDark,
                sizeof(int));

            if (r != 0)
            {
                DwmSetWindowAttribute(
                    Handle,
                    DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_2004,
                    ref useDark,
                    sizeof(int));
            }
        }

        private void InitializeUI()
        {
            Text = "Refresh Rate Switcher";
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = true;

            ClientSize = new Size(480, 320);
            MinimumSize = new Size(480, 320);
            MaximumSize = new Size(480, 720);

            BackColor = Color.FromArgb(24, 24, 24);
            ForeColor = Color.White;

            titleLabel = new Label()
            {
                Text = "Refresh Rate Switcher",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 20),
                ForeColor = Color.White
            };

            ratesCard = new Panel()
            {
                Width = ClientSize.Width - 40,
                BackColor = Color.FromArgb(32, 32, 32),
                Padding = new Padding(12)
            };

            ratesCard.Resize += (_, __) => ApplyRoundedRegion(ratesCard, 12);
            ratesCard.Paint += DrawCardBorder;

            radioPanel = new FlowLayoutPanel()
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.FromArgb(32, 32, 32)
            };

            ratesCard.Controls.Add(radioPanel);

            applyButton = new PanelButton()
            {
                Text = "Apply",
                Width = ClientSize.Width - 40,
                Height = 46,
                Location = new Point(20, 0),
                CornerRadius = 10,
                NormalBackColor = Color.FromArgb(45, 45, 45),
                HoverBackColor = Color.FromArgb(50, 50, 50),
                PressedBackColor = Color.FromArgb(55, 55, 55),
                BorderColor = Color.FromArgb(90, 90, 90),
                ForeColor = Color.White
            };
            applyButton.Click += ApplyButton_Click;

            statusLabel = new Label()
            {
                Text = "Select a refresh rate and click Apply.",
                Width = ClientSize.Width - 40,
                Height = 40,
                ForeColor = Color.Gainsboro
            };

            Controls.Add(titleLabel);
            Controls.Add(ratesCard);
            Controls.Add(applyButton);
            Controls.Add(statusLabel);
        }

        private void UpdateLayout()
        {
            int spacing = 16;

            ratesCard.Location = new Point(20, titleLabel.Bottom + spacing);
            ratesCard.Height = Math.Min(
                radioPanel.PreferredSize.Height + ratesCard.Padding.Vertical,
                260);

            applyButton.Location = new Point(20, ratesCard.Bottom + spacing);
            statusLabel.Location = new Point(20, applyButton.Bottom + 8);

            ClientSize = new Size(
                ClientSize.Width,
                Math.Min(statusLabel.Bottom + 20, 720));
        }

        private void LoadRefreshRates()
        {
            availableRates.Clear();

            DEVMODE mode = new DEVMODE();
            mode.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));

            int i = 0;
            while (EnumDisplaySettings(null, i, ref mode))
            {
                if (mode.dmDisplayFrequency > 0)
                    availableRates.Add(mode.dmDisplayFrequency);

                i++;
            }

            availableRates = availableRates
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            DEVMODE current = new DEVMODE();
            current.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref current);

            selectedRate = current.dmDisplayFrequency;
        }

        private void PopulateRadioButtons()
        {
            radioPanel.Controls.Clear();

            foreach (int rate in availableRates)
            {
                RadioButton rb = new RadioButton()
                {
                    Text = $"{rate} Hz",
                    Tag = rate,
                    AutoSize = true,
                    MaximumSize = new Size(ratesCard.Width - 40, 0),
                    Font = new Font("Segoe UI", 12),
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(32, 32, 32),
                    Padding = new Padding(12, 8, 12, 8),
                    Margin = new Padding(0, 4, 0, 4),
                    Checked = rate == selectedRate
                };

                rb.CheckedChanged += (_, __) =>
                {
                    if (rb.Checked)
                        selectedRate = (int)rb.Tag;
                };

                radioPanel.Controls.Add(rb);
            }

            UpdateLayout();
        }

        private void ApplyButton_Click(object? sender, EventArgs e)
        {
            if (selectedRate <= 0)
            {
                statusLabel.Text = "Please select a refresh rate.";
                return;
            }

            statusLabel.Text = "Applying refresh rate...";
            bool ok = SetRefreshRate(selectedRate);

            statusLabel.Text = ok
                ? $"Refresh rate changed to {selectedRate} Hz."
                : "Failed to change refresh rate.";
        }

        private bool SetRefreshRate(int hz)
        {
            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));

            if (!EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm))
                return false;

            dm.dmDisplayFrequency = hz;
            dm.dmFields = DM_DISPLAYFREQUENCY | DM_PELSWIDTH | DM_PELSHEIGHT;

            return ChangeDisplaySettings(ref dm, CDS_UPDATEREGISTRY)
                   == DISP_CHANGE_SUCCESSFUL;
        }

        // ===========================
        // ROUNDED HELPERS
        // ===========================

        private void ApplyRoundedRegion(Control c, int radius)
        {
            using GraphicsPath path = GetRoundedRectPath(
                new Rectangle(0, 0, c.Width, c.Height), radius);
            c.Region = new Region(path);
        }

        private void DrawCardBorder(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(1, 1, ratesCard.Width - 2, ratesCard.Height - 2);
            using GraphicsPath path = GetRoundedRectPath(rect, 12);
            using Pen pen = new Pen(Color.FromArgb(75, 75, 75), 1);

            e.Graphics.DrawPath(pen, path);
        }

        private static GraphicsPath GetRoundedRectPath(Rectangle rect, int radius)
        {
            int r = Math.Max(0, radius);
            int d = r * 2;

            GraphicsPath path = new GraphicsPath();
            if (r == 0)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // ===========================
        // WIN API
        // ===========================

        private const int ENUM_CURRENT_SETTINGS = -1;

        private const int DM_PELSWIDTH = 0x80000;
        private const int DM_PELSHEIGHT = 0x100000;
        private const int DM_DISPLAYFREQUENCY = 0x400000;

        private const int CDS_UPDATEREGISTRY = 0x01;
        private const int DISP_CHANGE_SUCCESSFUL = 0;

        [DllImport("user32.dll")]
        private static extern bool EnumDisplaySettings(
            string? deviceName,
            int modeNum,
            ref DEVMODE devMode);

        [DllImport("user32.dll")]
        private static extern int ChangeDisplaySettings(
            ref DEVMODE devMode,
            int flags);

        // Full DEVMODE struct (matches WinAPI)
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;

            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;

            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;

            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;

            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;

            public int dmDisplayFlags;
            public int dmDisplayFrequency;

            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;

            public int dmPanningWidth;
            public int dmPanningHeight;
        }
    }
}
