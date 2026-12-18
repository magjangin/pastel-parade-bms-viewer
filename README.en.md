[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# pastel-parade-bms-viewer

A standalone BMS viewer & exporter for **Pastel☆Parade**.

## Features
- Scans **51** official `MornBeatScore` stage charts from `PastelParade_Data\sharedassets*.assets` and other files
- Decodes and previews the official stage cover art `Thumbnail_*` (`1600×900`) from `sharedassets1.assets`
- Parses measure text (`0` empty tick, `[1f]` simultaneous events) and converts it to `.bms` in the `#BMSEDITER_PROFILE pastel_parade` format
- Saves the converted `.bms`, the original `score.txt` and the `cover.png` cover individually, or exports the whole folder

## Build & Run
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
