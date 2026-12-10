# Import Windows saves on Android and iOS

Select a compatible original Windows `.sav` in the app. The app converts the save as part of import and leaves the file you picked in place. [Download 0.4.2 Build 62](https://github.com/arewhyand/white-album-2-mobile-port/releases/tag/v0.4.2-build.62)

## Import an original save

1. On Windows, locate and back up the saves from your own main-game installation. Numbered slots may be named `save_00.sav`, `save_01.sav`, and so on. `save_Q.sav` is the Windows quick save.
2. Copy the save to a folder you can browse on your device. On Android, **Downloads** works. On iOS, use a location available in **Files**. Keep its `.sav` extension.
3. Open **Main game** with game files and a translation that match the save. In **Options → Option 4 → Save transfers**, select **Import a save → Browse** and pick the original `.sav`.
4. The **Load** screen opens for you to choose a numbered destination slot by touch or controller. If the slot already contains a save, confirm to replace it. Then open the imported save in **Load** to check the scene and dialogue, or use **Back** to return to **Save transfers**. The same steps import a compatible PC quick save into a numbered slot.

## Supported saves

- The importer supports the verified main-game PC v2 layout with VM 1.00 (348,112 bytes), including stable dialogue and supported route choices. If a snapshot uses an unsupported script frame, make a new numbered save at a regular dialogue line on Windows.
- The matching scene, reading position, choices, route variables, and thumbnail carry over with a numbered save. Settings, backlog, and transient effects stay with the original installation. Special Contents uses a separate save profile and is outside this Windows import workflow.
- Display text that exceeds a mobile save field is shortened to fit. The saved script position and route state carry over.
- If the saved passage or scene fails validation, check the game edition, revision, and translation in Game Setup. If an existing slot is selected, the app asks for confirmation before replacing it.

## Transfer gallery and ending progress

The separate Windows `Sys.sav` contains gallery and clear records. In the Windows Documents folder, look under `Leaf/WHITE ALBUM2`. Back up this file before copying it to your Android or iOS device.

1. Open the main game in the mobile language profile you want to update. Choose **Options → Option 4 → Save transfers** and find **Gallery & Progress** below **Numbered saves**.
2. Select **Import Sys.sav → Browse** and pick the Windows file. Review the additions, then choose **Merge**. Import adds missing gallery items and story records. Existing mobile unlocks, numbered saves, settings, and read history are preserved.
3. Use **Export Sys.sav** to create a Windows-format copy of the profile's gallery unlocks and story records. The file covers CG variations, music, scene replays, chapter clears and endings. Export only writes the file you save through the picker. Back up any existing Windows file before replacing it, since the export carries only these supported records.
4. Choose **Reset progress** and confirm to clear those same unlocks and records in the active mobile main-game profile. Chapter and replay access can lock again. Numbered saves, Quick Save, read history and settings stay in place.

The supported Windows file is 2,528,384 bytes and comes from the main game. Choose the main-game file when transferring from an installation that also has Special Contents. Keep `SYSTEM.ini` with the Windows game.

**Reset all app data** is a separate action under **All Profiles** on the same screen. After confirmation, it erases every mobile save profile, including saves, Quick Save, read history, gallery unlocks, ending records, and settings. The app returns to setup with imported game and translation files still available.

## Export and reimport a mobile save

Choose **Export a save** in **Save transfers** and select a numbered slot. To restore the `.sav` on Android or iOS, choose **Import a save** from the same menu. Use the matching game edition and exact translation. Mobile exports are intended for the mobile app. Earlier `.wa2save` backups can still be imported as they are.

## Optional PC converter

The Windows tool can convert a folder of supported saves into portable `.sav` files. From the extracted source folder, run the command below with Python 3 and paths for your installation. The output folder must be new. [Download the source ZIP](https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.4.2-build.62/WA2-Mobile-0.4.2-build62-source.zip)

```powershell
python .\tools\convert_pc_saves.py --source "D:\WA2-PC-saves" --resources "D:\Games\WHITE ALBUM2" --output "D:\WA2-transfers" --portable en
```

Use `--portable ja` for Japanese. For English, the tool uses the installation’s `en.pak` unless you pass the exact mobile translation archive with `--patch`. The Windows and mobile script bytecode must match. Add `--quick-slot 99` if you want to include `save_Q.sav` and index 99 is free. Keep the conversion manifest private because it records route data.

Import the resulting `.sav` files using the same picker. Open the exact translation used to create them, since portable transfers check both code and text. [Translation profiles](docs/TRANSLATION_PROFILES.txt)
