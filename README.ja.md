[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# pastel-parade-bms-viewer

**Pastel☆Parade** 専用のスタンドアロン BMS ビューア & エクスポーターです。

## 主な機能
- 曲リスト：ゲーム画面のように左端にジャケットを表示し、ステージ名と曲名で表示します。タイトル・ファイルで検索できます。
- `PastelParade_Data\sharedassets*.assets` などから **75 個**の公式 `MornBeatScore` ステージ譜面をスキャン
- `sharedassets1.assets` の `Thumbnail_*`（`1600×900`）公式ステージカバー画像のデコード・プレビューに対応
- 小節テキスト（`0` 空ティック、`[1f]` 同時イベント）を解析し、`#BMSEDITER_PROFILE pastel_parade` 形式の `.bms` へ変換
- 変換した `.bms`、元の `score.txt`、カバー `cover.png` の個別保存と、フォルダごとの抽出に対応

## 使い方のヒント
- ゲームフォルダーは **폴더 찾기…**（参照）で選ぶか、ウィンドウにドロップします。
- ショートカット: `Ctrl+F` 検索、`Ctrl+E` フォルダーごと抽出、`Ctrl+S` `.bms` 書き出し、`F5` 再スキャン

## BMS 出力ルール
- チャンネル: `11`（基本/左アクション）、`14`（補助/右アクション）、`18`（演出/終了マーカー）、その他の文字は `12`。使われた文字ごとに `#WAVxx action_<文字>.wav` を割り当てます。
- オーディオオフセット: `MornBeatScore` には音源の基準点がないため、`#BMSEDITER_OFFSET` は書き込みません。
- メタデータ行（`bpm 150`、`title: ...` など）は小節として数えません。
- 衝突処理: 同じチャンネル・同じ位置（1 小節 768 分割）に重なったイベントは上書きしません。ホールド終端を優先し、直後のホールド始点/ノートは 1/768 小節後ろへずらし、丸めで重なった別時刻のイベントは時刻順に隣の位置へ置きます。同時ノートは捨てずに最大 3/768 小節隣までの空き位置に置きます。そこも埋まっている場合だけ 1 つにまとめられ、ステータスバーに「N個のノートが重なってまとめられました」という警告が表示されます。
- ファイル名: バンドル/アセット名の Windows 禁止文字（`<>:"/\|?*`、制御文字）は `_` に置換し、末尾のドット・空白を削除、予約名（`CON`、`PRN`、`AUX`、`NUL`、`CONIN$`、`CONOUT$`、`COM1〜9`、`LPT1〜9`）には先頭に `_` を付けます。1 回のフォルダ抽出内で同名の場合は `名前 (2).bms` のように番号を付けます。

## 既知の制限
- オーディオオフセットと BPM 変化を表現しないため、エディタで同期を手動で合わせる必要があります。
- `[12]` のように同じチャンネルへ行く同時イベントは 1/768 小節間隔の 2 つのノートになります（予備チャンネルなし）。

## ビルドと実行
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet test PastelParadeBmsViewer.Tests\PastelParadeBmsViewer.Tests.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
