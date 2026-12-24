using GHelper.UI;
using GHelper.USB;

namespace GHelper
{
    // Main window rearranged for the ROG Flow Z13: the visual mode settings are part of the screen section,
    // and rear light, keyboard and XG Mobile share one lighting section.
    // Room is reserved for the largest of the three, so choosing one never changes the size of the window.
    public partial class SettingsForm
    {
        private const int XGM_OFF = -2, XGM_KEYBOARD = -1;

        private bool sections; // false on models that keep the original layout
        private Panel panelXgmLight = null!;
        private RButton buttonRearTab = null!, buttonKeyboardTab = null!, buttonXgmTab = null!;
        private RComboBox comboXgmLight = null!;
        private RColorButton buttonXgmColor = null!;
        private Panel panelRearPage = null!, panelKeyboardPage = null!;

        // Called from InitializeComponent, so it scales with the rest of the window
        private void InitSections()
        {
            sections = AppConfig.HasRearLight() && !AppConfig.IsOLED();
            if (!sections) return;
            InitVisualRow();
            InitLighting();
        }

        private static RButton TabButton(string text) => new()
        {
            BorderColor = colorStandard,
            BorderRadius = 5,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(4),
            Secondary = true,
            Text = text,
            UseVisualStyleBackColor = false,
        };

        private static TableLayoutPanel Row(int columns, int height, string name)
        {
            var row = new TableLayoutPanel { ColumnCount = columns, RowCount = 1, Dock = DockStyle.Top, Margin = Padding.Empty, Name = name, Size = new Size(787, height) };
            for (int i = 0; i < columns; i++) row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            return row;
        }

        // Visual mode settings always stand below the refresh rate buttons; the tips of those buttons moved beside the heading
        private void InitVisualRow()
        {
            Controls.Remove(panelGamma);

            var row = new Panel { Dock = DockStyle.Top, Name = "panelVisualRow", Size = new Size(787, 60), Visible = !AppConfig.Is("hide_visual") };
            row.Controls.Add(labelVisual);
            row.Controls.Add(tableVisual);
            panelScreen.Controls.Remove(labelTipScreen);
            panelScreen.Controls.Add(row);
            panelScreen.Controls.SetChildIndex(row, 0); // lowest

            labelTipScreen.Dock = DockStyle.Right;
            labelTipScreen.Font = new Font("Segoe UI", 8F);
            labelTipScreen.Size = new Size(560, 40);
            labelTipScreen.TextAlign = ContentAlignment.TopRight;
            panelScreenTitle.Controls.Remove(labelMidFan);
            panelScreenTitle.Controls.Add(labelTipScreen);
        }

        private void InitLighting()
        {
            Controls.Remove(panelRearLight);
            panelKeyboard.Controls.Clear();
            panelKeyboardTitle.Controls.Clear();

            // Monitor, Overlay, FN-Lock and Extra belong to no light, so they stand above the section
            var tools = Row(4, 48, "tableTools");
            RButton[] toolButtons = [buttonMonitor, buttonOverlay, buttonFnLock, buttonKeyboard];
            for (int i = 0; i < toolButtons.Length; i++)
            {
                toolButtons[i].Dock = DockStyle.Fill;
                toolButtons[i].Margin = new Padding(4, 2, 4, 2);
                tools.Controls.Add(toolButtons[i], i, 0);
            }
            buttonKeyboard.Font = new Font("Segoe UI", 7.125F, FontStyle.Bold);

            pictureGamma.Location = new Point(8, 14);
            var heading = new Panel { Dock = DockStyle.Top, Name = "panelLightingTitle", Size = new Size(787, 54) };
            heading.Controls.Add(pictureGamma);
            heading.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(43, 11), Name = "labelLighting", Text = "Lighting" });

            var tabs = Row(3, 66, "tableLighting");
            tabs.Controls.Add(buttonRearTab = TabButton("Rear Light"), 0, 0);
            tabs.Controls.Add(buttonKeyboardTab = TabButton("Laptop Keyboard"), 1, 0);
            tabs.Controls.Add(buttonXgmTab = TabButton("XG Mobile"), 2, 0);
            buttonRearTab.Click += (s, e) => ShowLighting(0);
            buttonKeyboardTab.Click += (s, e) => ShowLighting(1);
            buttonXgmTab.Click += (s, e) => ShowLighting(2);

            comboXgmLight = new RComboBox
            {
                AccessibleName = "XG Mobile lighting",
                BorderColor = Color.White,
                ButtonColor = Color.FromArgb(255, 255, 255),
                Dock = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F),
                Margin = new Padding(7, 7, 7, 4),
                Name = "comboXgmLight",
                Size = new Size(248, 40),
            };
            buttonXgmColor = new RColorButton
            {
                BackColor = SystemColors.ButtonHighlight,
                BorderColor = Color.Transparent,
                BorderRadius = 2,
                Dock = DockStyle.Top,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(4),
                Name = "buttonXgmColor",
                Size = new Size(254, 48),
                Text = Properties.Strings.Color,
            };
            var tableXgm = Row(3, 56, "tableXgmLight");
            tableXgm.Controls.Add(comboXgmLight, 0, 0);
            tableXgm.Controls.Add(buttonXgmColor, 1, 0);

            static Panel Page(string name, params Control[] controls)
            {
                var page = new Panel { Dock = DockStyle.Fill, Name = name, Visible = false };
                page.Controls.AddRange(controls);
                return page;
            }
            panelRearPage = Page("panelRearPage", tableLayoutRearLight);
            panelKeyboardPage = Page("panelKeyboardPage", labelBacklight, tableLayoutKeyboard);
            panelXgmLight = Page("panelXgmPage", tableXgm);

            // as tall as the tallest page: the keyboard with its message line
            var slot = new Panel { Dock = DockStyle.Top, Name = "panelLightingSlot", Size = new Size(787, 90) };
            slot.Controls.AddRange([panelRearPage, panelKeyboardPage, panelXgmLight]);

            panelKeyboard.Controls.AddRange([slot, tabs, heading, tools]); // the last one is on top
            panelKeyboard.AccessibleName = "Lighting";
        }

        private void ShowLighting(int page)
        {
            AppConfig.Set("lighting_page", page);
            if (page == 2) VisualiseXgmLight();
            panelRearPage.Visible = buttonRearTab.Activated = page == 0;
            panelKeyboardPage.Visible = buttonKeyboardTab.Activated = page == 1;
            panelXgmLight.Visible = buttonXgmTab.Activated = page == 2;
        }

        // Called once the window has its settings
        private void InitSectionValues()
        {
            if (!sections) return;

            var modes = new Dictionary<int, string> { { XGM_OFF, "Off" }, { XGM_KEYBOARD, "Same as Keyboard" } };
            foreach (var mode in Aura.GetRearModes()) if (mode.Key != AuraMode.AuraRainbow) modes.Add((int)mode.Key, mode.Value);
            comboXgmLight.DisplayMember = "Value";
            comboXgmLight.ValueMember = "Key";
            comboXgmLight.DataSource = new BindingSource(modes, null);
            VisualiseXgmLight();
            comboXgmLight.SelectionChangeCommitted += (s, e) =>
            {
                if (comboXgmLight.SelectedValue is not int mode) return;
                AppConfig.Set("xmg_light", mode == XGM_OFF ? 0 : 1);
                if (mode != XGM_OFF) AppConfig.Set("xgm_light_mode", mode);
                VisualiseXgmLight();
                XGM.InitLight();
            };
            buttonXgmColor.Click += (s, e) =>
            {
                var picker = new RColorPicker(XGM.LightColor, false);
                picker.ColorChanged += c =>
                {
                    AppConfig.Set("xgm_light_color", c.ToArgb());
                    VisualiseXgmLight();
                    XGM.InitLight();
                };
                picker.ShowDialog(this);
            };

            ShowLighting(Math.Clamp(AppConfig.Get("lighting_page", 1), 0, 2));
        }

        public void RefreshXgmLight()
        {
            if (sections) VisualiseXgmLight();
        }

        private void VisualiseXgmLight()
        {
            int mode = XGM.IsLightOn ? XGM.LightOwnMode is AuraMode own ? (int)own : XGM_KEYBOARD : XGM_OFF;
            comboXgmLight.SelectedValue = mode;
            buttonXgmColor.SwatchColor = XGM.LightColor;
            // the other effects bring their own colours
            buttonXgmColor.Visible = mode is (int)AuraMode.AuraStatic or (int)AuraMode.AuraBreathe or (int)AuraMode.AuraStrobe;
        }
    }
}
