[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# pastel-parade-bms-viewer

**Pastel☆Parade** 专用的独立 BMS 查看器与导出工具。

## 主要功能
- 从 `PastelParade_Data\sharedassets*.assets` 等文件扫描 **51 个**官方 `MornBeatScore` 关卡谱面
- 支持解码并预览 `sharedassets1.assets` 中的 `Thumbnail_*`（`1600×900`）官方关卡封面图
- 解析小节文本（`0` 空 tick，`[1f]` 同时事件），并转换为 `#BMSEDITER_PROFILE pastel_parade` 格式的 `.bms`
- 支持单独保存转换后的 `.bms`、原始 `score.txt` 和封面 `cover.png`，也支持整个文件夹导出

## 构建与运行
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
