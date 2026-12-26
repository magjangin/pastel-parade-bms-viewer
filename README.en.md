[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# pastel-parade-bms-viewer

A standalone BMS viewer & exporter for **Pastel☆Parade**.

## Features
- Song list: jackets on the left like the in-game list, with stage and song titles; search by title or file
- Scans **75** official `MornBeatScore` stage charts from `PastelParade_Data\sharedassets*.assets` and other files
- Decodes and previews the official stage cover art `Thumbnail_*` (`1600×900`) from `sharedassets1.assets`
- Parses measure text (`0` empty tick, `[1f]` simultaneous events) and converts it to `.bms` in the `#BMSEDITER_PROFILE pastel_parade` format
- Saves the converted `.bms`, the original `score.txt` and the `cover.png` cover individually, or exports the whole folder

## Tips
- Pick the game folder with **폴더 찾기…** (Browse) or drop it onto the window.
- Shortcuts: `Ctrl+F` search, `Ctrl+E` extract to a folder, `Ctrl+S` export `.bms`, `F5` rescan

## BMS Output Rules
- Channels: `11` (main/left action), `14` (sub/right action), `18` (effect/end marker), other characters `12`. Each character used gets its own `#WAVxx action_<char>.wav`.
- Audio offset: `MornBeatScore` has no audio anchor, so `#BMSEDITER_OFFSET` is not written.
- Metadata lines (`bpm 150`, `title: ...`, etc.) are not counted as measures.
- Collisions: events that land on the same channel and slot (768 per measure) are never overwritten. A hold end wins and the following hold start/note is moved 1/768 measure later; distinct times that round to the same slot go to neighboring slots in time order. Simultaneous notes are kept by moving them to free slots up to 3/768 measure away. Only when those slots are also taken are they merged, and the status bar shows a "N notes overlapped and were merged" warning.
- File names: Windows-invalid characters in bundle/asset names (`<>:"/\|?*`, control characters) become `_`, trailing dots/spaces are removed, reserved names (`CON`, `PRN`, `AUX`, `NUL`, `CONIN$`, `CONOUT$`, `COM1-9`, `LPT1-9`) get a `_` prefix, and duplicates within one folder export become `name (2).bms`.

## Known Limitations
- Audio offset and BPM changes are not expressed, so sync must be adjusted in the editor.
- Simultaneous events mapped to the same channel, such as `[12]`, become two notes 1/768 measure apart (no spare channel).

## Build & Run
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet test PastelParadeBmsViewer.Tests\PastelParadeBmsViewer.Tests.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
