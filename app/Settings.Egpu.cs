using GHelper.Gpu.NVidia;
using GHelper.Helpers;
using GHelper.UI;

namespace GHelper
{
    // XG Mobile section of the main window, visible only while the card is there
    public partial class SettingsForm
    {
        private Panel panelEgpu = null!;
        private Label labelEgpu = null!;
        private Label labelEgpuSensors = null!;
        private RButton buttonEgpuFan = null!;
        private RButton buttonEgpuClocks = null!;
        private EgpuClocks? egpuClocks;

        // Called from InitializeComponent, so it scales with the rest of the window
        private void InitEgpuPanel()
        {
            var picture = new PictureBox
            {
                BackgroundImage = Properties.Resources.icons8_video_card_32,
                BackgroundImageLayout = ImageLayout.Zoom,
                Location = new Point(8, 0),
                Size = new Size(32, 32),
                TabStop = false,
            };

            labelEgpu = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(40, 0),
                Name = "labelEgpu",
                Text = "XG Mobile",
            };

            labelEgpuSensors = new Label
            {
                Dock = DockStyle.Right,
                Name = "labelEgpuSensors",
                Size = new Size(400, 40),
                TextAlign = ContentAlignment.TopRight,
            };

            var title = new Panel { Dock = DockStyle.Top, Name = "panelEgpuTitle", Size = new Size(787, 44) };
            title.Controls.Add(picture);
            title.Controls.Add(labelEgpu);
            title.Controls.Add(labelEgpuSensors);

            buttonEgpuFan = EgpuButton("Fan Curve");
            buttonEgpuFan.Click += (s, e) => FansToggle();
            buttonEgpuClocks = EgpuButton("Clock Offsets");
            buttonEgpuClocks.Click += ButtonEgpuClocks_Click;

            var table = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Dock = DockStyle.Top, Name = "tableEgpu", Size = new Size(787, 80) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            table.Controls.Add(buttonEgpuFan, 0, 0);
            table.Controls.Add(buttonEgpuClocks, 1, 0);

            panelEgpu = new Panel
            {
                AccessibleName = "XG Mobile",
                AccessibleRole = AccessibleRole.Grouping,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                Margin = new Padding(0),
                Name = "panelEgpu",
                Padding = new Padding(20, 0, 20, 11),
                Size = new Size(827, 135),
                TabIndex = 1,
                TabStop = true,
                Visible = false,
            };
            panelEgpu.Controls.Add(table);
            panelEgpu.Controls.Add(title);
            Controls.Add(panelEgpu);
        }

        private static RButton EgpuButton(string text) => new()
        {
            BorderColor = Color.Transparent,
            BorderRadius = 5,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(4),
            Secondary = true,
            Text = text,
            UseVisualStyleBackColor = false,
        };

        private void RefreshEgpu()
        {
            if (!EgpuMonitor.Refresh()) return;
            if (!IsHandleCreated || IsDisposed) return;
            try { BeginInvoke(VisualiseEgpu); } catch (InvalidOperationException) { }
        }

        private void VisualiseEgpu()
        {
            EgpuState? state = EgpuMonitor.State;
            if (state is null)
            {
                panelEgpu.Visible = false;
                egpuClocks?.Close();
                return;
            }

            var parts = new List<string>();
            if (state.Use is int use) parts.Add("Use: " + use + "%");
            if (state.Power is float power) parts.Add(Math.Round(power) + "W");
            if (state.Temperature is int temp) parts.Add(TempHelper.FormatTemp(temp));

            labelEgpu.Text = "XG Mobile: " + state.Name;
            labelEgpuSensors.Text = string.Join("  ", parts);
            panelEgpu.Visible = true;
        }

        private void ButtonEgpuClocks_Click(object? sender, EventArgs e)
        {
            if (egpuClocks is not null)
            {
                egpuClocks.Close();
                return;
            }
            egpuClocks = new EgpuClocks { TopMost = AppConfig.Is("topmost") };
            egpuClocks.FormClosed += (s, a) => egpuClocks = null;
            egpuClocks.Show(this);
        }
    }
}
