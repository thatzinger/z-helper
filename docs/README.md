<div align="center">

# Z-Helper

**A light control app for the ROG Flow Z13 (2025) and its XG Mobile, without Armoury Crate**

Free and open source, made from [G-Helper](https://github.com/seerge/g-helper)

### [⬇ Download Z-Helper](https://github.com/thatzinger/Z-Helper/releases/latest/download/Z-Helper.zip)

[What's new](https://github.com/thatzinger/Z-Helper/releases) · [Install](#install) · [Tour](#tour) · [Questions](#questions) · [Report a problem](https://github.com/thatzinger/Z-Helper/issues)

</div>

> [!IMPORTANT]
> Z-Helper opens only on the **ROG Flow Z13 (2025), model GZ302**. For any other ASUS laptop, use the original [G-Helper](https://github.com/seerge/g-helper).

## What it adds to G-Helper

| Feature | What you get |
|---|---|
| **XG Mobile (2025)** | Use, power, temperature, fan curve, clock offsets and lighting |
| **Monitor window** | Readings of the processor, both graphics chips, fans, memory and storage in one place |
| **Made for the Z13** | Both chips by name, left and right fan by name, and one section for all the lights |
| **Desktop mode** | Can stay in desktop mode when you detach the keyboard |
| **Less ASUS software** | Can stop the Armoury Crate install pop-ups and ASUS's background services |
| **ROG Cetra Open Wireless** | Battery, sound, lighting and power settings of the earphones |

## Works with

| Device | Status |
|---|---|
| ROG Flow Z13 (2025), GZ302EA | ✅ Tested |
| XG Mobile (2025) GC34R, RTX 5070 Ti | ✅ Tested |
| XG Mobile (2025) GC34X, RTX 5090 | ❔ Should work the same way, not tested yet. [Tell me how it goes](https://github.com/thatzinger/Z-Helper/issues) |
| XG Mobile from before 2025 | ❌ Uses a connector this laptop doesn't have |
| ROG Cetra Open Wireless | ✅ Tested |

## Install

1. Install the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64).
2. Download [Z-Helper.zip](https://github.com/thatzinger/Z-Helper/releases/latest/download/Z-Helper.zip) and unpack it into a folder of its own.
3. Quit G-Helper if it is running, then open `Z-Helper.exe`.

The program is not signed, so Windows may warn you the first time. Keep the **ASUS System Control Interface** driver installed; Armoury Crate is not needed.

## Tour

### Main window

<img src="images/main.png" width="430" alt="Main window of Z-Helper, with its sections numbered 1 to 9">

| | Section | What it does |
|:-:|---|---|
| **1** | Chips | Name, use and temperature of the processor and the built-in graphics |
| **2** | Mode | Silent, Balanced or Turbo. **Fans + Power** opens the [fan curves and power limits](#fans--power) |
| **3** | XG Mobile | Use, power and temperature of its graphics card, with its fan curve and [clock offsets](#clock-offsets). Shown while the card is connected |
| **4** | Screen | Refresh rate. **OD** is overdrive, which makes pixels change faster. Below it: colour mode, colour temperature and gamut |
| **5** | Tools | [Monitor](#monitor), an [overlay](#overlay) for games, FN-Lock and [Extra settings](#extra-settings) |
| **6** | Lighting | Effect and colour of the rear light, the keyboard or the XG Mobile |
| **7** | Devices | Connected ASUS devices, such as the [Cetra Open earphones](#rog-cetra-open-wireless) |
| **8** | Charge Limit | Stops charging at the level you choose, to spare the battery |
| **9** | Footer | Version, [BIOS and driver updates](#updates), and Quit |

### Fans + Power

<img src="images/fans.png" width="680" alt="Fans and Power window with curves for the left fan, right fan and XG Mobile">

Drag the points to choose how fast each fan runs at each temperature. The left fan, the right fan and the XG Mobile each have their own curve, and every mode keeps its own set. Nothing changes until you tick **Apply Fan Curve**.

On the left are the power limits: **SPL** is what the processor may use all the time, **sPPT** for longer boosts and **fPPT** for short ones.

### Monitor

<table>
<tr>
<td valign="top"><img src="images/monitor.png" width="360" alt="Monitor window with processor, graphics, fan and memory readings"></td>
<td valign="top"><img src="images/monitor-xgm.png" width="360" alt="XG Mobile part of the Monitor window"></td>
</tr>
<tr>
<td>The laptop: both chips, fans, memory and storage</td>
<td>Added while an XG Mobile is connected: clocks, power, voltage, fan speed, fan noise and video memory</td>
</tr>
</table>

### Overlay

<img src="images/overlay.png" width="680" alt="The four overlay styles: Light, Default, Full and Complete">

Shows readings on top of your game. There are four styles, from only the basics to everything. The large number on the left is the frame rate, which shows as dashes while no game is running. It needs Z-Helper to run as administrator.

<img src="images/overlay-settings.png" width="400" alt="Overlay settings window">

Click **Overlay** in the main window to choose what each style shows, its size, transparency and colours. **Ctrl + Shift + Alt + O** turns it on or off.

### Clock offsets

<img src="images/clocks.png" width="360" alt="Clock offsets window with core and memory sliders">

Raises or lowers the core and memory clocks of the XG Mobile's card. The line below the sliders is what the card itself reports. **Set both to 0** puts it back to normal.

> [!WARNING]
> Raising clocks can make games or Windows crash. Go up in small steps.

### Extra settings

<img src="images/extra.png" width="520" alt="Extra Settings window">

| Section | What you find there |
|---|---|
| **Key Bindings** | What the FN shortcuts and the side button do |
| **Laptop Backlight** | When the keyboard and logo are lit, how fast effects move, and when the light goes off |
| **Power and startup** | Power saving, network in standby, memory for the built-in graphics, hibernation and the boot sound |
| **Screen and window** | **Stay in desktop mode** when the keyboard is detached, overdrive, and keeping the window on top |
| **ASUS software** | Stop ASUS's background services, keep them from starting with Windows, and stop the **Armoury Crate pop-ups** |

Options marked **(admin)** need Z-Helper to run as administrator.

### Updates

<img src="images/updates.png" width="560" alt="BIOS and driver updates window">

Lists the BIOS, firmware and drivers that ASUS offers for your Z13, next to what you have. **Green** is up to date, **red** has an update and **grey** can't be checked. Click a version number to download it from ASUS; nothing is installed by itself.

### ROG Cetra Open Wireless

<img src="images/earphones.png" width="400" alt="Settings of the ROG Cetra Open Wireless earphones">

Shows the battery of each earphone and the case. You can change the lighting, sound profile, equalizer, Phantom Bass, voice prompts, sleep timer and low battery warnings. Firmware updates stay with ASUS: the button opens Gear Link.

Using the original G-Helper on another laptop? The earphone support is also available [as a separate patch](../cetra-open-patch/README.md).

## Questions

<details>
<summary><b>Do I need Armoury Crate?</b></summary>

No. Only the ASUS System Control Interface driver must stay installed.
</details>

<details>
<summary><b>Can I use it together with G-Helper?</b></summary>

Not at the same time, because both control the same hardware. Quit G-Helper before you open Z-Helper.
</details>

<details>
<summary><b>How does it update?</b></summary>

Z-Helper asks before it installs a new version, and checks the download against the SHA-256 that GitHub lists.
</details>

<details>
<summary><b>Where are my settings?</b></summary>

In the `data` folder next to the program.
</details>

<details>
<summary><b>How do I remove it?</b></summary>

If you used the options under **ASUS software**, turn them off first. Then untick **Run on Startup**, choose **Quit** and delete the folder.
</details>

## Credit and license

Z-Helper is a modified version (since 24 December 2026) of G-Helper 0.295 by [seerge](https://github.com/seerge) and its contributors, who did by far the most of the work.

**[Donate to G-Helper](https://g-helper.com/support)** if Z-Helper is useful to you. The money goes to the author of G-Helper, not to Z-Helper.

Z-Helper is a separate project, so please report its problems [here](https://github.com/thatzinger/Z-Helper/issues) and not to G-Helper.

License: [GPL-3.0](../LICENSE), the same as G-Helper. Not connected with ASUS. No warranty: fan, power and clock settings are used at your own risk.
