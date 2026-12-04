# Import Windows saves on iOS and Android

Build 62 can load supported Windows saves after conversion. The Windows converter produces numbered mobile `.sav` files. On iPhone or iPad, copy them into the active save folder. For Android, use the iOS app to export each converted slot as a portable `.wa2save` file. The Android release accepts portable transfers through its file picker.

## 1. Convert the saves on Windows

1. Close the Windows game and back up the folder containing your `save_00.sav` through `save_99.sav` files. If your saves are already named `sav00.sav` through `sav99.sav`, the converter accepts those names too.
2. Extract the Build 62 source ZIP and open PowerShell in the extracted folder that contains `tools`. You’ll need Python 3 installed. [Download the Build 62 source ZIP](https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.4.0-build.62/WA2-Mobile-0.4.0-build62-source.zip)
3. Run the command below with your own paths. Point `--source` to the save folder and `--resources` to the matching **Windows game installation** containing `ck-gal.pak`, `bak.pak`, `grp.pak`, and the `IC` folder. Choose an output folder that does not exist yet.

```powershell
python .\tools\convert_pc_saves.py --source "D:\WA2-PC-saves" --resources "D:\Games\WHITE ALBUM2" --output "D:\WA2-converted-saves"
```

The converter leaves your originals in place. The output folder contains files such as `sav00.sav` for slot 1 and a conversion manifest with reading positions and route data. Keep the manifest private.

To bring over `save_Q.sav`, add `--quick-slot 99` to place it in numbered slot 100. Choose a different unused index from 0 to 99 if that index already belongs to a numbered save.

## 2. Copy the converted saves to iPhone or iPad

1. In **Game Setup**, choose **Main game** and the language and patch that match your Windows saves. Open the game and make a numbered save if you need to create the save folder. Note which slots are free, then close the app.
2. In **Files**, open **On My iPhone** or **On My iPad** → **WHITE ALBUM 2** → **saves**. Open **en** for the main game in English or **ja** for Japanese. Back up that folder before copying the converted files. [Finder File Sharing](https://support.apple.com/en-us/119585) · [Apple Devices for Windows](https://support.apple.com/en-us/120402)
3. Copy the converted numbered `.sav` files into that folder. Use empty slots. For example, rename a **converted** `sav00.sav` to `sav09.sav` to place it in slot 10.
4. Reopen the app, find the slot in **Load**, and check that the expected scene and dialogue appear. Advance a line and save again in the app.

## 3. Transfer a converted save to Android

1. On iPhone or iPad, open **Options → Mobile → System → Save transfers → Export a save**. Choose the numbered slot you checked and save its `.wa2save` file to Files.
2. Copy the `.wa2save` to a location available on Android, such as **Downloads**. Open the same game edition, language, and translation revision used to export it.
3. On Android, open **Options → Mobile → System → Save transfers → Import a save → Browse**. Pick the `.wa2save`, choose an empty numbered slot, then open it in **Load**.

You can start at step 2 if you already have a matching `.wa2save`. Build 62’s Android file picker cannot import Windows saves or the converter’s numbered `.sav` output directly. The portable file must come from the app’s export feature. Renaming a `.sav` to `.wa2save` leaves its format unchanged.

## Compatibility and troubleshooting

- The converter supports the verified **CK-GAL main-game PC v2 / VM 1.00** single-script save layout (348,112 bytes). It rejects unsupported layouts and unresolved resources. Special Contents PC saves are outside this conversion workflow.
- The reading position, choices, route variables, thumbnail, scene state, and looping audio carry over. Backlog, voice playback in progress, transient effects, and system-wide unlocks stay with the original installation. Leave `sys.sav` and `SYSTEM.ini` in place.
- If conversion fails, read the filename and error the converter reports. Check that you selected the original Windows installation with the archives listed above and backed up the correct save folder.
- If a copied slot is missing on iOS, check the active edition and the `saves/en` or `saves/ja` folder. If a portable transfer reports a script mismatch, match the exact patch used for export before retrying. The portable check includes script text, even when the verified English patches share main-game slots. [Translation profiles](docs/TRANSLATION_PROFILES.txt)
