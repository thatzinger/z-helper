using System.Globalization;
using GHelper.Helpers;
using GHelper.UI;

namespace GHelper
{
    // Arranges the Extra window: options in two columns, in named groups. The controls and what they do are unchanged.
    public partial class Extra
    {
        private const int ColumnWidth = 455, RowHeight = 46, FieldWidth = 170;

        private Label labelTimeoutPlugged = null!, labelServicesTitle = null!;
        private FlowLayoutPanel panelLinks = null!;

        // Called from InitializeComponent, so everything here scales with the rest of the window
        private void ArrangeWindow()
        {
            var bindings = Group("panelKeys");
            foreach (var (label, combo, text) in Keys()) bindings.Controls.Add(KeyCell(label, combo, text));
            bindings.AccessibleRole = AccessibleRole.Grouping;

            labelTimeoutPlugged = new Label { Name = "labelTimeoutPlugged" };
            panelXGM.Dock = DockStyle.None;
            panelXGM.Margin = Padding.Empty;
            panelXGM.Size = new Size(ColumnWidth, RowHeight);
            panelXGM.Controls.Add(Tick(checkXGM));
            var backlight = Group("panelBacklightOptions",
                panelXGM, Field(null, labelSpeed, comboKeyboardSpeed),
                Field(null, labelTimeoutPlugged, numericBacklightPluggedTime), Field(null, labelBacklightTimeout, numericBacklightTime),
                Tick(checkAmbient));

            var power = Group("panelPowerOptions",
                Tick(checkAspm), Field(panelAPU, labelAPUMem, comboAPU),
                Tick(checkStandbyNetworking), Field(panelPower, labelHibernateAfter, numericHibernateAfter),
                Tick(checkBootSound), Tick(checkKeystoneSound), Tick(checkStatusLed), Tick(checkNumberPad),
                Tick(checkNVPlatform), Tick(checkGpuApps), Tick(checkUSBC));

            var screen = Group("panelScreenOptions",
                Tick(checkKeepDesktop), Tick(checkTopmost), Tick(checkNoOverdrive), Tick(checkAutoToggleClamshellMode), Tick(checkELMB));

            var asus = Group("panelAsusOptions", Tick(checkServicesOff), Tick(checkArmouryPrompt));

            // The two small pictures beside "Other" become links with names
            panelSettingsHeader.Controls.Remove(pictureLog);
            panelSettingsHeader.Controls.Remove(pictureScan);
            var linkReport = NewLink("Hardware report", PictureScan_Click);
            toolTip.SetToolTip(linkReport, "Saves everything the laptop's ASUS controls report to a text file and opens it.\nFor troubleshooting; it changes nothing.");
            panelLinks = Group("panelLinks", Link(linkServices), Link(linkReport), Link(NewLink("Open log", PictureLog_Click)));

            ArrangeServicesHeader();

            panelBacklight.Controls.Clear();
            panelBacklight.Controls.Add(backlight);
            panelBacklight.Controls.Add(tableBacklight);

            // The first one is lowest
            Control[] rows = [panelLinks, asus, panelServices, panelOptimalBrightness, screen, Header("panelScreenHeader", "Screen and window", Properties.Resources.icons8_laptop_32),
                panelCores, panelACPI, power, panelSettingsHeader, panelBacklight, panelBacklightHeader, bindings, panelBindingsHeader];
            Controls.Clear();
            Controls.AddRange(rows);
            for (int i = 0; i < rows.Length; i++) rows[i].TabIndex = rows.Length - i;
        }

        private (Label, RComboBox, TextBox)[] Keys() =>
        [
            (labelM1, comboM1, textM1), (labelM2, comboM2, textM2), (labelM3, comboM3, textM3), (labelM5, comboM5, textM5), (labelM4, comboM4, textM4),
            (labelFNF4, comboFNF4, textFNF4), (labelFNC, comboFNC, textFNC), (labelFNV, comboFNV, textFNV), (labelFNE, comboFNE, textFNE),
        ];

        // Two columns; an option that a model does not have leaves no gap
        private static FlowLayoutPanel Group(string name, params Control[] options)
        {
            var group = new FlowLayoutPanel
            {
                Name = name,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                Padding = new Padding(21, 7, 11, 9),
                MaximumSize = new Size(983, 0),
            };
            for (int i = 0; i < options.Length; i++) options[i].TabIndex = i;
            group.Controls.AddRange(options);
            return group;
        }

        private static CheckBox Tick(CheckBox check)
        {
            check.AutoSize = false;
            check.AutoEllipsis = true;
            check.Dock = DockStyle.None;
            check.Location = Point.Empty;
            check.Margin = Padding.Empty;
            check.Padding = new Padding(3);
            check.Size = new Size(ColumnWidth, RowHeight);
            return check;
        }

        // A name with its control at the end of the column
        private static Panel Field(Panel? cell, Label label, Control control)
        {
            cell ??= new Panel { Name = "panel" + label.Name };
            cell.SuspendLayout();
            cell.Controls.Clear();
            cell.AutoSize = false;
            cell.Dock = DockStyle.None;
            cell.Margin = cell.Padding = Padding.Empty;
            cell.Size = new Size(ColumnWidth, RowHeight);

            label.AutoSize = false;
            label.AutoEllipsis = true;
            label.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            label.Font = new Font("Segoe UI", 9F);
            label.Margin = label.Padding = Padding.Empty;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.SetBounds(0, 0, ColumnWidth - FieldWidth - 25, RowHeight);

            control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            control.Margin = Padding.Empty;
            control.SetBounds(ColumnWidth - FieldWidth - 20, 3, FieldWidth, control.Height);

            cell.Controls.Add(label);
            cell.Controls.Add(control);
            cell.ResumeLayout(false);
            return cell;
        }

        // Sizes itself, so that it disappears with its key
        private static FlowLayoutPanel KeyCell(Label label, RComboBox combo, TextBox text)
        {
            const int name = 135, field = ColumnWidth - name - 20;
            var cell = new FlowLayoutPanel { Name = "panel" + combo.Name, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };

            label.AutoSize = false;
            label.Margin = label.Padding = Padding.Empty;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Size = new Size(name, RowHeight);

            combo.Dock = DockStyle.None;
            combo.Margin = new Padding(0, 3, 20, 3);
            combo.Size = new Size(field, combo.Height);

            text.Dock = DockStyle.None;
            text.Margin = new Padding(name, 0, 20, 5);
            text.Size = new Size(field, text.Height);
            text.TabStop = true;

            cell.Controls.Add(label);
            cell.Controls.Add(combo);
            cell.Controls.Add(text);
            cell.SetFlowBreak(combo, true);
            return cell;
        }

        private static Panel Header(string name, string title, Image picture)
        {
            var header = new Panel { Name = name, Dock = DockStyle.Top, Size = new Size(949, 51), BackColor = SystemColors.ControlLight };
            header.Controls.Add(new PictureBox { BackgroundImage = picture, BackgroundImageLayout = ImageLayout.Zoom, Location = new Point(21, 11), Size = new Size(32, 32), TabStop = false });
            header.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(56, 8), Text = title });
            return header;
        }

        private void ArrangeServicesHeader()
        {
            panelServices.Name = "panelServicesHeader"; // gets the colour of the other headers
            panelServices.Size = new Size(949, 55);
            pictureService.Location = new Point(21, 11);

            labelServicesTitle = new Label { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(56, 8), Name = "labelServicesTitle", Text = "ASUS software" };
            panelServices.Controls.Add(labelServicesTitle);

            labelServices.AutoSize = false;
            labelServices.Font = new Font("Segoe UI", 9F);
            labelServices.TextAlign = ContentAlignment.MiddleRight;
            labelServices.SetBounds(290, 5, 460, 41);

            buttonServices.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            buttonServices.Secondary = true;
            buttonServices.SetBounds(777, 6, 152, 43);
        }

        private LinkLabel NewLink(string text, EventHandler open)
        {
            var link = new LinkLabel { Text = text, LinkColor = colorStandard, ActiveLinkColor = colorStandard };
            link.LinkClicked += (s, e) => open(s, e);
            return link;
        }

        private static LinkLabel Link(LinkLabel link)
        {
            link.AutoSize = false;
            link.Margin = Padding.Empty;
            link.Size = new Size(303, 40);
            link.TextAlign = ContentAlignment.MiddleLeft;
            return link;
        }

        // At the end of the constructor, when every option has its translated name
        private void NameOptions()
        {
            labelSettings.Text = "Power and startup";
            labelTimeoutPlugged.Text = Properties.Strings.BacklightTimeoutPlugged;
            labelBacklightTimeout.Text = Properties.Strings.BacklightTimeoutBattery;

            bool english = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";
            string admin = ProcessHelper.IsUserAdministrator() ? "" : " (admin)";

            void Name(Control option, string text)
            {
                string full = option.Text, more = toolTip.GetToolTip(option) ?? "";
                toolTip.SetToolTip(option, more == "" || more == full ? full : full + "\n" + more);
                option.AccessibleName ??= full;
                if (english) option.Text = text;
            }

            Name(checkXGM, "XG Mobile light");
            Name(labelTimeoutPlugged, "Off when plugged in");
            Name(labelBacklightTimeout, "Off on battery");
            Name(checkAspm, "No PCIe power saving");
            Name(checkStandbyNetworking, "No network in standby");
            Name(labelAPUMem, "iGPU memory");
            Name(labelHibernateAfter, "Hibernate after");
            Name(checkNoOverdrive, "No screen overdrive");
            Name(checkTopmost, "Always on top");
            Name(checkAutoToggleClamshellMode, "Auto clamshell mode");
            Name(checkKeepDesktop, "Stay in desktop mode" + admin);
            Name(checkServicesOff, "No ASUS services at startup" + admin);
            Name(checkArmouryPrompt, "No Armoury Crate pop-ups" + admin);

            // The box for a command is only of use while its key runs one
            foreach (var (_, combo, text) in Keys())
            {
                if (!IsCommand(combo)) text.Visible = false;
                combo.SelectedValueChanged += (s, e) =>
                {
                    text.Visible = IsCommand(combo);
                    PerformLayout(); // the groups have moved by now, so the window can take its new height
                };
            }
        }

        private static bool IsCommand(RComboBox combo) => combo.SelectedValue as string == "custom";
    }
}
