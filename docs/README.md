# Z-Helper

A light control app for the **ROG Flow Z13 (2025), model GZ302**, made from [G-Helper](https://github.com/seerge/g-helper). It opens only on this model. For any other ASUS laptop, use the original G-Helper.

**[Download Z-Helper.zip](https://github.com/thatzinger/Z-Helper/releases/latest/download/Z-Helper.zip)**

<img src="screenshot.png" width="410" alt="Main window of Z-Helper">

## What it adds to G-Helper

- **Made for the Z13:** both chips with their use and temperature, and the left and right fan by name
- **XG Mobile (2025):** use, power, temperature, fan curve, saved clock offsets and lighting
- **Monitor:** a window with the readings of the processor, both graphics chips, fans, memory and storage
- **Desktop mode when the keyboard is detached**, if you prefer it over tablet mode
- **No more Armoury Crate install pop-ups** when you plug in the XG Mobile: turn it on under Extra
- **ASUS's background services are optional:** stop them, and keep them from starting with Windows, under Extra
- **ROG Cetra Open Wireless earphones:** battery, sound and lighting settings

## XG Mobile models

| Model | Card | Status |
|---|---|---|
| GC34R | RTX 5070 Ti | Tested |
| GC34X | RTX 5090 | Should work the same way, **not tested yet** |

XG Mobiles from before 2025 use a connector that this laptop doesn't have.

## Install

1. Install the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64).
2. Download [Z-Helper.zip](https://github.com/thatzinger/Z-Helper/releases/latest/download/Z-Helper.zip) and unpack it into a folder of its own.
3. Quit G-Helper if it is running, then open `Z-Helper.exe`.

The program is not signed, so Windows may warn you the first time. Z-Helper asks before it installs a new version, and checks the download against the SHA-256 that GitHub lists.

Settings are kept in the `data` folder next to the program. The ASUS System Control Interface driver must stay installed; Armoury Crate is not needed.

## Cetra Open support for the original G-Helper

Using G-Helper on another laptop? The earphone support is also available [as a separate patch](../cetra-open-patch/README.md).

## Credit and license

Z-Helper is a modified version (since 24 December 2026) of G-Helper 0.295 by [seerge](https://github.com/seerge) and its contributors, who did by far the most of the work.

**[Donate to G-Helper](https://g-helper.com/support)** if Z-Helper is useful to you. The money goes to the author of G-Helper, not to Z-Helper.

Z-Helper is a separate project: please don't report its problems to G-Helper.

License: [GPL-3.0](../LICENSE), the same as G-Helper. Not connected with ASUS. No warranty: fan, power and clock settings are used at your own risk.
