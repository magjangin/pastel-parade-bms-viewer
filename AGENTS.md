# pastel-parade-bms-viewer (`AGENTS.md`)

**Pastel☆Parade (Steam App ID `2685840`)** 전용 독립 BMS 뷰어 & 추출기(`.NET 10.0` + `Avalonia 12.2.1` + `AssetsTools.NET 3.0.2`).

- **대상 경로:** `H:\steam\steamapps\common\PastelParade` (Steam Build `23822152`, LastUpdated `2026-06-22`, Unity `6000.0.62f1`, `TypeTreeEnabled=false`, `AutoUpdateBehavior=0` 미고정)
- **에셋 스캔:** `PastelParade_Data\sharedassets*.assets`, `resources.assets`, `StreamingAssets\aa\StandaloneWindows64\*.bundle`에서 Unity 6 TypeTree 미포함 `TextAsset` 직접 바이너리 리더로 **51개** 공식 `MornBeatScore`(`Score_1-1` 등, `0` 빈 틱 + `[1f]` 동시 틱) 채보를 스캔한다.
- **커버 디코딩:** `sharedassets1.assets`(+ `.resS`)의 `Thumbnail_<Stage>` (`1600×900`, `DXT5Crunched`)를 Unity 6 `Texture2D` 직접 바이너리 리더 + `AssetsTools.NET.Texture`로 디코딩해 미리보기 및 `cover.png` 추출을 지원한다(`X`/`Y`/`Z` 변형은 기본 스테이지 썸네일로 폴백).
- **BMS 규격:** `#BMSEDITER_PROFILE pastel_parade` (채널 `11` 기본/좌측, `14` 보조/우측, `18` 연출/종료 마커, 원본 컨버터 문자를 `#WAVxx action_<ch>.wav`로 보존).

```powershell
dotnet build "H:\source\repos\pastel-parade-bms-viewer\PastelParadeBmsViewer.csproj" -c Release
dotnet test "H:\source\repos\pastel-parade-bms-viewer\PastelParadeBmsViewer.Tests\PastelParadeBmsViewer.Tests.csproj" -c Release
dotnet run --project "H:\source\repos\pastel-parade-bms-viewer\PastelParadeBmsViewer.csproj" -c Release
dotnet "H:\source\repos\pastel-parade-bms-viewer\bin\Release\net10.0\PastelParadeBmsViewer.dll" --verify "H:\steam\steamapps\common\PastelParade"
```
