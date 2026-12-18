[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# pastel-parade-bms-viewer

**Pastel☆Parade** 専用のスタンドアロン BMS ビューア & エクスポーターです。

## 主な機能
- `PastelParade_Data\sharedassets*.assets` などから **51 個**の公式 `MornBeatScore` ステージ譜面をスキャン
- `sharedassets1.assets` の `Thumbnail_*`（`1600×900`）公式ステージカバー画像のデコード・プレビューに対応
- 小節テキスト（`0` 空ティック、`[1f]` 同時イベント）を解析し、`#BMSEDITER_PROFILE pastel_parade` 形式の `.bms` へ変換
- 変換した `.bms`、元の `score.txt`、カバー `cover.png` の個別保存と、フォルダごとの抽出に対応

## ビルドと実行
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
