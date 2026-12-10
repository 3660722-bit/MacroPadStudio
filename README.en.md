# MacroPad Studio 0.1.0 Beta 8

MacroPad Studio configures key assignments, macros and RGB lighting on the SDCX D18A USB macro pad on Windows 11 x64. It supports 16 keys, two knobs and two large dials. Each knob and dial supports a press and rotation in either direction.

## What's new in Beta 8

- On **Assignments**, click the thumbnail below the pad to change the current profile’s lighting. The picker shows four columns and six rows. Use the mouse wheel to browse presets.
- Auto switches the layout when you hover over an application window. Profile 1 sets the shared scene. Profiles 2–6 can change the pad’s lighting. Each layout supplies the associated application.
- On **Integration**, choose a scene for compatible Razer devices and the built-in Lenovo Legion keyboard. Bind scenes to a pad control or a PC keyboard shortcut.
- Corrected 141 English action labels and fixed untranslated editor messages.

## Update from Beta 7

1. Exit Studio from its menu. Extract the update ZIP and run `Update-MacroPadStudio.exe`. If prompted, select `MacroPadStudio.exe` from the official portable Beta 7. For a first installation, extract [Beta 7](https://github.com/3660722-bit/MacroPadStudio/releases/tag/v0.1.0-beta.7) first.
2. Open the updated `MacroPadStudio.exe` in its original folder. The updater leaves a backup of Beta 7 with a `.bak` extension alongside it.
3. Connect one SDCX D18A pad with USB ID `0817:D18A`. Studio reads the active profile using the standard Windows HID driver.
4. Choose **Assignments → Import / Export → Create backup** before editing. Studio backs up all six profiles and restores the original active profile.
5. Use **Menu → Language / Язык** to switch between English and Russian. Studio restarts and remembers the choice.

## Assignments and macros

Choose a control on the pad layout or open **Assignments → List**. Hover over a control to see its action. The tooltip closes when the pointer leaves. Click an arc above a knob or dial to configure that rotation direction, or click the center circle to configure a press. Double-click the description column or press **F2** to edit a description stored on this computer.

Choose a layout under **Assignments → Preset**, review the draft, and click **Write layout to pad**. **Export CSV…** and **Import CSV…** exchange assignments and descriptions. Keep the IDs in the first column. Enter a key with optional `Ctrl + Shift + Alt + Win` modifiers, or enter the four HID bytes.

On **Macros**, record a sequence or add individual events, review it, save it to the pad and assign it to a key or dial.

## Automatic profiles and website shortcuts

The **Preset** selector displays the original layout. **Reset** restores that layout after you confirm the write.

Use profile 1 for the layout and lighting you want in other windows. Assign application layouts to profiles 2–6 and write those layouts to the pad. Click **Auto** after profile 6. Hover over an application window to switch the pad to its profile while the other devices keep playing the scene from profile 1. To edit the process binding, open **Assignments → List**. Selecting a profile manually pauses Auto.

To assign a link, select a key, choose **Open website**, and enter an HTTP or HTTPS address. Studio opens the link in your default browser while running in the window or tray. The URL is stored on this computer. **Test website** opens it immediately, and **Save website** updates the chosen key. The Windows startup checkbox is next to **Import / Export** in **Assignments**.

## Lighting and Chroma

The gallery shows six animated previews per row. Select a lighting preset to apply it. Software effects have a ten-step speed slider and keep playing while Studio runs, including when minimized to the tray. Inactive keys can go fully dark in software effects with no configured background.

In **Integration → Shared lighting scene**, choose a scene to play on the enabled devices. Compatible Razer and Lenovo Legion keyboards play animations designed for their layouts. You can start a scene with the pad disconnected.

Open **Device settings** to choose the participating devices and the Razer keyboard layout. Razer requires a running Chroma SDK with Chroma Apps enabled in Synapse. Use **Lighting shortcuts…** to bind a scene to a pad key or a PC keyboard shortcut. [Chroma SDK documentation](https://assets.razerzone.com/dev_portal/REST/html/index.html)

## Compatibility and builds

Editing requires the verified D18A v100 firmware layout with six profiles and one layer. Other recognized layouts may be available for reading. The release contains no drivers or firmware.

Beta data is stored in `%LOCALAPPDATA%\MacroPadStudio.Beta`. Backups and drafts are associated with each device. Please include the firmware version, whether you use a USB hub and steps to reproduce when reporting a problem.

For builds from downloaded source archives, extract the Beta 8 source archive over the Beta 7 sources. A Git checkout of the Beta 8 tag is self-contained.

Build on Windows with .NET Framework 4.8 by running `.\build.ps1 -PublicBeta`. See `THIRD-PARTY-LICENSE.txt` for notices.

Run tests with ".\scripts\test.ps1". Application source is in "src", automated tests in "tests", and UI assets in "assets".

## Screenshots

[Lighting](docs/screenshots/lighting-ru.png) · [Assignments](docs/screenshots/assignments-en.png). These screenshots use a test profile.
