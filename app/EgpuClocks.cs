using GHelper.Gpu.NVidia;
using GHelper.UI;
using GHelper.USB;

namespace GHelper
{
    // One clock setting for the XG Mobile card, the same in every performance mode.
    // Nothing is sent to the card until Apply is pressed, and mode switches never touch it.
    public class EgpuClocks : RForm
    {
        private const int Step = 5;

        private readonly Slider sliderCore = new();
        private readonly Slider sliderMemory = new();
        private readonly Label labelCore = new();
        private readonly Label labelMemory = new();
        private readonly Label labelStatus = new();
        private readonly RButton buttonApply = new();
        private readonly RButton buttonZero = new();

        public EgpuClocks()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(192F, 192F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(700, 420);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "XG Mobile Clock Offsets";

            AddRow("Core", labelCore, sliderCore, 24, NvidiaGpuControl.MinCoreOffset, NvidiaGpuControl.MaxCoreOffset);
            AddRow("Memory", labelMemory, sliderMemory, 134, NvidiaGpuControl.MinMemoryOffset, NvidiaGpuControl.MaxMemoryOffset);

            labelStatus.Location = new Point(24, 250);
            labelStatus.Size = new Size(652, 72);
            Controls.Add(labelStatus);

            AddButton(buttonZero, "Set both to 0", 24);
            AddButton(buttonApply, "Apply", 358);
            buttonZero.Click += (s, e) => { sliderCore.Value = 0; sliderMemory.Value = 0; };
            buttonApply.Click += async (s, e) => await Run(true);
            ResumeLayout(false);

            InitTheme(true);
            SetEnabled(false);
            Shown += async (s, e) => await Run(false);
        }

        private void AddRow(string name, Label value, Slider slider, int top, int min, int max)
        {
            Controls.Add(new Label { Text = name, AutoSize = true, Location = new Point(24, top) });
            value.Location = new Point(436, top);
            value.Size = new Size(240, 36);
            value.TextAlign = ContentAlignment.TopRight;
            Controls.Add(value);

            slider.AccessibleName = name;
            slider.Location = new Point(16, top + 42);
            slider.Size = new Size(668, 40);
            slider.Max = max;
            slider.Min = min;
            slider.Step = Step;
            slider.Value = 0;
            slider.ValueChanged += (s, e) => ShowValue(value, slider);
            Controls.Add(slider);
            ShowValue(value, slider);
        }

        private void AddButton(RButton button, string text, int left)
        {
            button.BorderRadius = 5;
            button.FlatStyle = FlatStyle.Flat;
            button.Location = new Point(left, 334);
            button.Secondary = true;
            button.Size = new Size(318, 64);
            button.Text = text;
            Controls.Add(button);
        }

        private static void ShowValue(Label label, Slider slider) =>
            label.Text = (slider.Value > 0 ? "+" : "") + slider.Value + " MHz";

        private void SetEnabled(bool enabled)
        {
            sliderCore.Enabled = sliderMemory.Enabled = buttonApply.Enabled = buttonZero.Enabled = enabled;
        }

        private async Task Run(bool apply)
        {
            int core = sliderCore.Value, memory = sliderMemory.Value;
            SetEnabled(false);
            labelStatus.Text = apply ? "Applying..." : "Reading the card...";

            Task<(string text, int core, int memory, bool ok)> work = Task.Run(() => Talk(apply, core, memory));
            bool finished = await Task.WhenAny(work, Task.Delay(10_000)) == work;
            if (IsDisposed) return;
            if (!finished)
            {
                labelStatus.Text = "The card is not answering. Nothing more was sent.";
                return;
            }

            var result = await work;
            if (IsDisposed) return;
            labelStatus.Text = result.text;
            if (!result.ok) return;
            sliderCore.Value = result.core;
            sliderMemory.Value = result.memory;
            SetEnabled(true);
        }

        // NvAPI is opened for this one exchange only
        private static (string text, int core, int memory, bool ok) Talk(bool apply, int core, int memory)
        {
            if (!EgpuVoltage.Card.Wait(3000)) return ("The card is still busy with an earlier request.", 0, 0, false);
            NvidiaGpuControl? card = null;
            try
            {
                if (!XGM.IsConnected()) return ("The XG Mobile is not connected.", 0, 0, false);
                // Without this, a call after an earlier Unload would crash the program
                NvAPIWrapper.Native.GeneralApi.Initialize();
                card = new NvidiaGpuControl();
                if (!card.IsValid) return ("The card was not found.", 0, 0, false);

                int set = apply ? card.SetClocks(core, memory) : 0;
                if (!card.GetClocks(out int nowCore, out int nowMemory)) return ("The card did not report its clocks.", 0, 0, false);
                if (!card.IsClockOffsetSupported) return ("This card does not allow clock offsets.", 0, 0, false);

                string now = $"The card reports core {nowCore:+0;-0;0} MHz, memory {nowMemory:+0;-0;0} MHz.";
                if (set < 0) return ("The card refused the change. " + now, nowCore, nowMemory, true);
                if (apply) return ("Applied. " + now + " It stays when you switch modes, until a restart or reconnect.", nowCore, nowMemory, true);
                return (now, nowCore, nowMemory, true);
            }
            catch (Exception ex)
            {
                Logger.WriteLine("eGPU clocks: " + NvError.Text(ex));
                return ("The card could not be reached.", 0, 0, false);
            }
            finally
            {
                card?.Dispose();
                HardwareControl.UnloadNvAPI();
                EgpuVoltage.Card.Release();
            }
        }
    }
}
