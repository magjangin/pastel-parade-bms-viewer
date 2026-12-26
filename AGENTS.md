# pastel-parade-bms-viewer (`AGENTS.md`)

**Pastel☆Parade (Steam App ID `2685840`)** 전용 독립 BMS 뷰어 & 추출기(`.NET 10.0` + `Avalonia 12.2.2` + `AssetsTools.NET 3.0.2`).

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

## 노트를 놓는 격자 (2026-12-23)

- 노트와 BPM 변경은 한 마디 **768분할**에 반올림해 놓고, 줄 길이는 최대공약수로 줄인다(`Services/BmsEventGrid.cs`의 `BasePos`). Rust판 `fine_tick`와 같은 규칙이며, 두 판을 함께 고친다.
- 예전에는 192분할에 먼저 반올림하고 칸이 겹칠 때만 768분할을 썼다. 그래서 5·7연음처럼 격자 밖에 놓인 노트가 최대 1/384마디(BPM 120에서 5.2ms) 어긋났다. **192분할로 되돌리지 말 것.**
- 게임 채보 75개는 원래 격자에 맞아 출력 시각이 달라지지 않는다. 다시 뽑지 않아도 된다.
- 테스트: `BmsEventGridPlacementTests` 포함 xUnit 76개 통과.

## 화면 모양 (2026-12-23)

- 시작 화면에 목록 안내(찾는 중·검색 결과 없음·곡 없음)와 미리보기 안내가 나온다. 안내·끌어다 놓기·단축키는 모두 `MainWindow.Guide.cs`에 있고, 곡을 읽고 내보내는 흐름(`MainWindow.axaml.cs`)은 건드리지 않는다. 뷰어 7곳이 같은 파일을 쓴다(이름공간과 목록 이름만 다름).
- 단축키: Ctrl+F 검색, Ctrl+E 폴더째 추출, Ctrl+S `.bms` 내보내기, F5 다시 스캔, 경로 칸에서 Enter.
- 스캔 중인지는 상태 문구가 `중...`으로 끝나는지로 판단한다. 문구를 바꿀 때 이 끝말을 지킨다.
- `Styles/Hwa.axaml`은 도구 31곳이 함께 쓰는 공통 모양이다(버튼·탭 크기, 카드, 순서 번호, 빈 목록 안내). **이 저장소에서만 고치지 말 것.** 이 도구에만 필요한 모양은 `App.axaml`이나 화면 파일에 둔다. 강조색과 바탕색은 `App.axaml`의 `FluentTheme.Palettes`에 있다.
- 빈 목록에는 다음에 할 일을 적는다(`StackPanel Classes="empty"`). 목록 항목 수 바인딩은 `IsVisible="{Binding !#목록이름.ItemCount}"`.
- 화면 확인은 Avalonia.Headless로 실제 앱을 창 없이 띄워 그림으로 뽑아서 했다(어두운 테마). 마우스로 직접 눌러 보는 실기는 하지 않았다.

## 곡 목록과 자켓 (2026-12-23)

- 왼쪽 목록은 리듬게임 곡 목록처럼 **맨 왼쪽에 자켓**이 온다. 자켓을 빼거나 글자만 있는 목록으로 되돌리지 말 것(사용자 요청).
- 자켓 출처: `Thumbnail_<스테이지>`(상세 화면의 커버와 같음). 튜토리얼 채보 37개는 그림이 없다.
- 제목 출처: `globalgamemanagers.assets`의 `LocalizeSettings`(형식 정보 없음). 이름, 기본 언어, 4+12바이트, 언어 목록 뒤로 언어마다 (키 목록, 글 목록)이 이어진다. `Score_2-1X` → 스테이지 `game.2-1.title`, 노래 `music.name.2_1X`. 한국어 → 일본어 → 영어 순.
- 화면에 보이는 제목·아티스트는 목록과 상세 제목에만 쓴다. BMS의 `#TITLE`과 추출 폴더 이름은 전과 같다.
- `Jackets/`와 `Styles/SongList.axaml`은 BMS 뷰어 8곳이 함께 쓰는 같은 파일이다. **한 곳만 고치지 말 것.** 게임마다 다른 것은 자켓 위치(`JacketRef`)와 제목을 정하는 부분뿐이다.
- 읽는 방식: 화면에 보이는 줄만 요청하고, 방금 보인 것부터 작업자 2개가 읽는다. 한 파일은 한 작업자만 연다. 번들은 풀지 않고 필요한 조각만 읽는다(`unpackIfPacked: false`).
- 줄인 그림(짧은 변 112px)은 `%LOCALAPPDATA%\hwa-bms-viewer\jackets\pastel-parade`에 남아 다음 실행 때 바로 나온다. 게임 파일의 크기나 수정 시각이 바뀌면 새로 읽고, 4000장을 넘으면 오래된 것부터 지운다. 폴더를 통째로 지워도 된다.
- 자켓을 읽지 못하면 ♪ 칸으로 두고 목록·변환·추출은 그대로 돌아간다.
- 확인: 실제 게임 자료로 모든 곡의 자켓을 읽어 보고, 창 없이 띄운 앱에서 목록·선택·중간으로 바로 내리기를 그림으로 확인했다.
