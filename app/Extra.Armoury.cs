using GHelper.Helpers;

namespace GHelper
{
    // "Stop Armoury Crate install pop-ups" option
    public partial class Extra
    {
        private CheckBox checkArmouryPrompt = null!;

        // Called from InitializeComponent, so it scales with the rest of the window
        private void InitArmouryPrompt()
        {
            checkArmouryPrompt = new CheckBox
            {
                AutoSize = true,
                Dock = DockStyle.Top,
                Name = "checkArmouryPrompt",
                Padding = new Padding(3),
                Size = new Size(917, 42),
                TabIndex = 11,
                Text = "Stop Armoury Crate install pop-ups",
                UseVisualStyleBackColor = true,
                Checked = ArmouryPrompt.IsBlocked,
            };

            // Only an administrator can switch Windows services on or off
            if (!ProcessHelper.IsUserAdministrator()) checkArmouryPrompt.Text += " (needs administrator)";

            checkArmouryPrompt.CheckedChanged += (s, e) =>
            {
                AppConfig.Set(ArmouryPrompt.Key, checkArmouryPrompt.Checked ? 1 : 0);
                checkArmouryPrompt.Enabled = false; // until Windows is done, so quick clicks can't cross
                Task.Run(() =>
                {
                    if (ArmouryPrompt.IsBlocked) ArmouryPrompt.Apply();
                    else ArmouryPrompt.Allow();
                    if (!IsDisposed && IsHandleCreated) BeginInvoke(() => { checkArmouryPrompt.Enabled = true; InitServices(); });
                });
            };
            panelSettings.Controls.Add(checkArmouryPrompt);
        }
    }
}
