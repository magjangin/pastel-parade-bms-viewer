[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# pastel-parade-bms-viewer

**Pastel☆Parade** 专用的独立 BMS 查看器与导出工具。

## 主要功能
- 曲目列表：像游戏里一样在最左侧显示封面，并显示关卡名和曲名；可按标题或文件搜索。
- 从 `PastelParade_Data\sharedassets*.assets` 等文件扫描 **75 个**官方 `MornBeatScore` 关卡谱面
- 支持解码并预览 `sharedassets1.assets` 中的 `Thumbnail_*`（`1600×900`）官方关卡封面图
- 解析小节文本（`0` 空 tick，`[1f]` 同时事件），并转换为 `#BMSEDITER_PROFILE pastel_parade` 格式的 `.bms`
- 支持单独保存转换后的 `.bms`、原始 `score.txt` 和封面 `cover.png`，也支持整个文件夹导出

## 使用提示
- 用 **폴더 찾기…**（浏览）选择游戏文件夹，或直接把文件夹拖到窗口上。
- 快捷键：`Ctrl+F` 搜索，`Ctrl+E` 整个文件夹导出，`Ctrl+S` 导出 `.bms`，`F5` 重新扫描

## BMS 输出规则
- 通道: `11`（基本/左侧动作）、`14`（辅助/右侧动作）、`18`（演出/结束标记），其他字符为 `12`。每个使用的字符分配一个 `#WAVxx action_<字符>.wav`。
- 音频偏移: `MornBeatScore` 没有音频基准点，因此不写入 `#BMSEDITER_OFFSET`。
- 元数据行（`bpm 150`、`title: ...` 等）不计为小节。
- 冲突处理: 落在同一通道同一位置（每小节 768 分）的事件不会被覆盖。长按结尾优先，紧随其后的长按开头/音符后移 1/768 小节；因取整而重叠的不同时刻按时间顺序放到相邻位置。同时音符不会丢弃，而是放到相邻最多 3/768 小节的空位。只有这些位置也被占用时才会合并，状态栏显示“N 个音符重叠已合并”警告。
- 文件名: 资源包/资源名中的 Windows 非法字符（`<>:"/\|?*`、控制字符）替换为 `_`，去除末尾的点和空格，保留名（`CON`、`PRN`、`AUX`、`NUL`、`CONIN$`、`CONOUT$`、`COM1~9`、`LPT1~9`）前加 `_`；同一次文件夹导出中重名的文件保存为 `名称 (2).bms`。

## 已知限制
- 不表达音频偏移和 BPM 变化，需要在编辑器中手动对齐。
- 像 `[12]` 这样映射到同一通道的同时事件会变成相差 1/768 小节的两个音符（没有备用通道）。

## 构建与运行
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet test PastelParadeBmsViewer.Tests\PastelParadeBmsViewer.Tests.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
