# ROG Cetra Open Wireless support for G-Helper

This adds the ROG Cetra Open Wireless (USB dongle, 0B05:1CAC) to the original [G-Helper](https://github.com/seerge/g-helper), for any laptop G-Helper supports. It contains nothing else from Z-Helper. Z-Helper already has it built in.

- **Shows:** battery and firmware version
- **Changes:** sound profile, equalizer of the Customize profiles, Phantom Bass, Immersion, Auto Volume, lighting, sleep timer, voice prompts, low battery light and sound
- **Leaves alone:** firmware, reset and pairing commands are not included; the firmware button opens ASUS Gear Link

Made against G-Helper commit `ddece35f` (0.295 in development). The same change is on the [`cetra-open`](https://github.com/thatzinger/Z-Helper/tree/cetra-open) branch, which is G-Helper plus this one commit.

This is source code, not a ready-made program. With Git and the .NET 10 SDK installed:

    git clone https://github.com/seerge/g-helper.git
    cd g-helper
    git checkout ddece35f
    git apply --whitespace=nowarn path/to/cetra-open.patch
    dotnet publish app/GHelper.sln -c Release -r win-x64 -p:PublishSingleFile=true --no-self-contained

The earphone code was tested in Z-Helper on one pair with firmware 4.0.19. The patched G-Helper builds, but was not tried with earphones.

License: [GPL-3.0](../LICENSE), like G-Helper.
