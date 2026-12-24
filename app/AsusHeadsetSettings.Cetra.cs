using GHelper.Peripherals.Headset.Models;
using GHelper.UI;
using System.Diagnostics;

namespace GHelper
{
    // Extra rows for the ROG Cetra Open, hidden for every other headset
    public partial class AsusHeadsetSettings
    {
        private const string GearLink = "https://gearlink.asus.com/en";

        private Panel panelCetraProfile = null!;
        private Panel panelCetraToggles = null!;
        private Panel panelCetraFirmware = null!;
        private RComboBox comboBoxAudioProfile = null!;
        private CheckBox checkBoxPhantomBass = null!;
        private CheckBox checkBoxImmersion = null!;
        private CheckBox checkBoxAutoVolume = null!;
        private CheckBox checkBoxLowBatterySound = null!;
        private Label labelFirmware = null!;

        // Both are called from InitializeComponent, so they scale with the rest of the window
        private void InitCetraAudio()
        {
            comboBoxAudioProfile = new RComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(490, 8),
                Name = "comboBoxAudioProfile",
                Size = new Size(378, 40),
            };
            comboBoxAudioProfile.Items.AddRange(CetraOpen.AudioProfiles);
            comboBoxAudioProfile.DropDownClosed += (s, e) =>
            {
                if (comboBoxAudioProfile.SelectedIndex >= 0) ChangeCetra(c => c.SetAudioProfile(comboBoxAudioProfile.SelectedIndex));
            };

            panelCetraProfile = new Panel { Dock = DockStyle.Top, Name = "panelCetraProfile", Size = new Size(872, 56) };
            panelCetraProfile.Controls.Add(comboBoxAudioProfile);
            panelCetraProfile.Controls.Add(new Label { Location = new Point(10, 8), Size = new Size(422, 44), Text = "Audio Profile" });

            checkBoxPhantomBass = CetraCheck("Phantom Bass", 10);
            checkBoxImmersion = CetraCheck("Immersion Mode", 300);
            checkBoxAutoVolume = CetraCheck("Auto Volume", 610);
            checkBoxPhantomBass.CheckedChanged += (s, e) => ChangeCetra(c => c.SetPhantomBass(checkBoxPhantomBass.Checked));
            checkBoxImmersion.CheckedChanged += (s, e) => ChangeCetra(c => c.SetImmersion(checkBoxImmersion.Checked));
            checkBoxAutoVolume.CheckedChanged += (s, e) => ChangeCetra(c => c.SetAutoVolume(checkBoxAutoVolume.Checked));

            panelCetraToggles = new Panel { Dock = DockStyle.Top, Name = "panelCetraToggles", Size = new Size(872, 56) };
            panelCetraToggles.Controls.AddRange(new Control[] { checkBoxPhantomBass, checkBoxImmersion, checkBoxAutoVolume });

            panelAudioContent.Controls.Add(panelCetraToggles);
            panelAudioContent.Controls.Add(panelCetraProfile);
            // docked rows show in reverse order: toggles last, profile first
            panelAudioContent.Controls.SetChildIndex(panelCetraToggles, 0);
        }

        private void InitCetraFirmware()
        {
            checkBoxLowBatterySound = CetraCheck("Low battery sound", 10);
            checkBoxLowBatterySound.Name = "checkBoxLowBatterySound";
            checkBoxLowBatterySound.Top = 160;
            checkBoxLowBatterySound.Visible = false;
            checkBoxLowBatterySound.CheckedChanged += (s, e) => ChangeCetra(c => c.SetLowBatterySound(checkBoxLowBatterySound.Checked));
            panelEnergy.Controls.Add(checkBoxLowBatterySound);

            labelFirmware = new Label { AutoSize = false, Location = new Point(10, 18), Name = "labelFirmware", Size = new Size(440, 44) };

            var button = new RButton
            {
                BorderColor = Color.Transparent,
                BorderRadius = 2,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(490, 10),
                Name = "buttonGearLink",
                Secondary = true,
                Size = new Size(378, 50),
                Text = "Update in Gear Link",
            };
            button.Click += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo(GearLink) { UseShellExecute = true }); }
                catch (Exception ex) { Logger.WriteLine("Gear Link: " + ex.Message); }
            };

            panelCetraFirmware = new Panel { Dock = DockStyle.Top, Name = "panelCetraFirmware", Size = new Size(872, 70) };
            panelCetraFirmware.Controls.Add(button);
            panelCetraFirmware.Controls.Add(labelFirmware);
            panelMain.Controls.Add(panelCetraFirmware);
            panelMain.Controls.SetChildIndex(panelCetraFirmware, 0);
        }

        private static CheckBox CetraCheck(string text, int left) => new()
        {
            AutoSize = true,
            Location = new Point(left, 13),
            Text = text,
            UseVisualStyleBackColor = true,
        };

        // Sends one setting, then shows what the earphones report back
        private void ChangeCetra(Action<CetraOpen> change)
        {
            if (loadingSettings || headset is not CetraOpen cetra) return;
            change(cetra);
            loadingSettings = true;
            VisualizeAudio();
            loadingSettings = false;
        }

        private void VisualizeCetra()
        {
            var cetra = headset as CetraOpen;
            panelCetraProfile.Visible = panelCetraToggles.Visible = panelCetraFirmware.Visible = checkBoxLowBatterySound.Visible = cetra is not null;
            if (cetra is null) return;

            comboBoxAudioProfile.SelectedIndex = cetra.AudioProfile;
            checkBoxPhantomBass.Checked = cetra.PhantomBass;
            checkBoxImmersion.Checked = cetra.Immersion;
            checkBoxAutoVolume.Checked = cetra.AutoVolume;
            checkBoxLowBatterySound.Checked = cetra.LowBatterySound;
            labelLowBatteryWarning.Text = "Low Battery Light at"; // Gear Link: "Lighting Alert"
            labelFirmware.Text = "Earphone firmware " + cetra.Firmware;

            // The profile list replaces G-Helper's own presets, and only Customize profiles can be edited
            comboBoxEqualizerPreset.Visible = false;
            panelEqualizerBands.Enabled = cetra.CanEditEqualizer;
        }
    }
}
