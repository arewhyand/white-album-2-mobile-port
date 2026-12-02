# Import PC saves

Use `tools/convert_pc_saves.py` to convert supported Windows saves for the Apple port. Close the game and back up the source and destination saves first.

```powershell
python tools/convert_pc_saves.py --source "D:\WA2-PC-saves" --resources "D:\Games\WHITE ALBUM2" --output "D:\WA2-converted-saves" --quick-slot 99
```

- Choose the game resource folder that matches your saves. It should contain `IC/` and the main game archives.
- Use a new output folder. The converter validates the inputs before creating it and leaves the PC files alone.
- The converter accepts `save_00.sav` through `save_99.sav` and already renamed `sav00.sav` through `sav99.sav`. It rejects duplicate destination slots.
- The optional `--quick-slot 99` converts `save_Q.sav` to numbered slot 100. Omit it to leave the quick save out.
- Keep the conversion manifest private because it contains your reading position and route data.

On iPhone, use **Options → Mobile → System → Save transfers** to import a converted numbered save into the corresponding edition and language. You can also copy the numbered saves while the app is closed to `Documents/saves/<language>/`. Special Contents has its own folder under `Documents/saves/special/`. Use empty slots or make a backup before replacing an existing save.

## Compatibility

The converter supports verified PC v2 saves from the CK-GAL main game with VM version 1.00 and a file size of 348,112 bytes. It preserves the reading position, choices, route variables, thumbnail, scene state, and looping audio. It rejects unsupported save layouts and unresolved resource references.

Backlog, current voice playback, temporary effects, and system-wide progress are outside the conversion. `sys.sav` and `SYSTEM.ini` stay in place. After importing, load the slot, advance the story, and save again in the app.
