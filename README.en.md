# MacroPad Studio 0.1.0 Beta 7

MacroPad Studio configures key assignments, macros and RGB lighting on the SDCX D18A USB macro pad on Windows 11 x64. It supports 16 keys, two knobs and two large dials. Each knob and dial supports a press and rotation in either direction.

## Getting started

1. Exit any running copy of MacroPad Studio. Extract the full archive and run `MacroPadStudio.exe`. Keep `MacroPadStudio.exe.config` beside the executable for per-monitor display scaling.
2. Connect one SDCX D18A pad with USB ID `0817:D18A`. Studio reads the active profile using the standard Windows HID driver.
3. Choose **Assignments → Import / Export → Create backup** before editing. Studio backs up all six profiles and restores the original active profile.
4. Use **Menu → Language / Язык** to switch between English and Russian. Studio restarts and remembers the choice.

## Assignments and macros

Choose a control on the pad layout or open **Assignments → List**. Hover over a control to see its action. The tooltip closes when the pointer leaves. Click an arc above a knob or dial to configure that rotation direction, or click the center circle to configure a press. Double-click the description column or press **F2** to edit a description stored on this computer.

Choose a layout under **Assignments → Preset**, review the draft, and click **Write layout to pad**. **Export CSV…** and **Import CSV…** exchange assignments and descriptions. Keep the IDs in the first column. Enter a key with optional `Ctrl + Shift + Alt + Win` modifiers, or enter the four HID bytes.

On **Macros**, record a sequence or add individual events, review it, save it to the pad and assign it to a key or dial.

## Automatic profiles and website shortcuts

The **Preset** selector displays the original layout. **Reset** restores that layout after you confirm the write.

**Auto** sits after profile 6 and toggles automatic switching. Choose **Configure** to assign profiles to applications and set the fallback profile for other windows. Selecting a profile manually pauses Auto. Applying a lighting preset saves it on this computer for the current profile. Studio restores that lighting on a manual or automatic profile change. The D18A firmware stores profile changes in the controller's persistent memory.

To assign a link, select a key, choose **Open website**, and enter an HTTP or HTTPS address. Studio opens the link in your default browser while running in the window or tray. The URL is stored on this computer. **Test website** opens it immediately, and **Save website** updates the chosen key. The Windows startup checkbox is next to **Import / Export** in **Assignments**.

## Lighting and Chroma

The gallery shows six animated previews per row. Select a lighting preset to apply it. Software effects have a ten-step speed slider and keep playing while Studio runs, including when minimized to the tray. Inactive keys can go fully dark in software effects with no configured background.

To mirror a software effect to compatible Razer devices, choose **Integration → Enable Chroma sync**. Chroma SDK must be running with Chroma Apps enabled. [Chroma SDK documentation](https://assets.razerzone.com/dev_portal/REST/html/index.html)

## Compatibility and builds

Editing requires the verified D18A v100 firmware layout with six profiles and one layer. Other recognized layouts may be available for reading. The release contains no drivers or firmware.

Beta data is stored in `%LOCALAPPDATA%\MacroPadStudio.Beta`. Backups and drafts are associated with each device. Please include the firmware version, whether you use a USB hub and steps to reproduce when reporting a problem.

Build on Windows with .NET Framework 4.8 by running `.\build.ps1 -PublicBeta`. See `THIRD-PARTY-LICENSE.txt` for notices.

Run tests with ".\scripts\test.ps1". Application source is in "src", automated tests in "tests", and UI assets in "assets".

## Screenshots

[Lighting](docs/screenshots/lighting-ru.png) · [Assignments](docs/screenshots/assignments-en.png). These screenshots use a test profile.
