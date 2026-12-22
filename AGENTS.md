# pastel-parade-bms-viewer (`AGENTS.md`)

**Pastel☆Parade (Steam App ID `2685840`)** 전용 독립 BMS 뷰어 & 추출기(`.NET 10.0` + `Avalonia 12.2.1` + `AssetsTools.NET 3.0.2`).

- **대상 경로:** `H:\steam\steamapps\common\PastelParade` (Steam Build `23822152`, LastUpdated `2026-06-22`, Unity `6000.0.62f1`, `TypeTreeEnabled=false`, `AutoUpdateBehavior=0` 미고정)
- **에셋 스캔:** `PastelParade_Data\sharedassets*.assets`, `resources.assets`, `StreamingAssets\aa\StandaloneWindows64\*.bundle`에서 Unity 6 TypeTree 미포함 `TextAsset` 직접 바이너리 리더로 **75개** 공식 `MornBeatScore`(`Score_1-1` 등, `0` 빈 틱 + `[1f]` 동시 틱) 채보를 스캔한다.
- **커버 디코딩:** `sharedassets1.assets`(+ `.resS`)의 `Thumbnail_<Stage>` (`1600×900`, `DXT5Crunched`)를 Unity 6 `Texture2D` 직접 바이너리 리더 + `AssetsTools.NET.Texture`로 디코딩해 미리보기 및 `cover.png` 추출을 지원한다(`X`/`Y`/`Z` 변형은 기본 스테이지 썸네일로 폴백).
- **BMS 규격:** `#BMSEDITER_PROFILE pastel_parade` (채널 `11` 기본/좌측, `14` 보조/우측, `18` 연출/종료 마커, 원본 컨버터 문자를 `#WAVxx action_<ch>.wav`로 보존).

```powershell
dotnet build "H:\source\repos\pastel-parade-bms-viewer\PastelParadeBmsViewer.csproj" -c Release
dotnet test "H:\source\repos\pastel-parade-bms-viewer\PastelParadeBmsViewer.Tests\PastelParadeBmsViewer.Tests.csproj" -c Release
dotnet run --project "H:\source\repos\pastel-parade-bms-viewer\PastelParadeBmsViewer.csproj" -c Release
dotnet "H:\source\repos\pastel-parade-bms-viewer\bin\Release\net10.0\PastelParadeBmsViewer.dll" --verify "H:\steam\steamapps\common\PastelParade"
```

## 동시 노트 처리 (2026-12-22)

- 같은 채널·같은 순간의 노트는 실제 채보에 있다(`[12]`처럼 종류가 다른 동시 이벤트, 11개 채보에 286개). 예전에는 하나로 합쳐 버렸지만, 이제 Rust판과 같이 1/768마디 옆 빈 칸에 둔다(홀드 끝은 앞, 나머지는 뒤부터). 양옆까지 차 있을 때만 합치고 경고한다.
- 단노트는 `0, +1, -1, +2, -2, +3, -3`(1/768마디) 순으로 빈 칸을 찾는다. 한 순간에 같은 채널로 최대 5개까지 겹치기 때문이다.
- **채보 판별(2026-12-22):** 이름이 `Score_`/`_Score_`로 시작하면 표기 문자만 확인한다. **실패했던 방법:** "한 줄 4~80자에 `0`이 두 개 이상"이라는 줄 모양 규칙은 마디가 `0`, `506`, `[46]`처럼 짧거나 48칸으로 긴 본편 채보 24개(`Score_1-4`, `Score_4-2`, `Score_4-5`, `Score_Parade` 등)를 경고 없이 빠뜨렸다. `_`는 빈 칸이다.
- **전곡 비교(2026-12-22):** 75개 채보의 원본 노트가 하나도 빠지지 않는다(Rust판도 같음).
