[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

# pastel-parade-bms-viewer

**Pastel☆Parade** 전용 독립 BMS 뷰어 & 추출기입니다.

## 주요 기능
- 곡 목록: 게임 화면처럼 맨 왼쪽에 자켓이 보이고 스테이지·노래 제목(한국어)으로 보여 주며, 제목·파일로 검색됩니다.
- `PastelParade_Data\sharedassets*.assets` 등에서 **75개** 공식 `MornBeatScore` 스테이지 채보 스캔
- `sharedassets1.assets`의 `Thumbnail_*` (`1600×900`) 공식 스테이지 커버 이미지 디코딩·미리보기 지원
- 마디 텍스트(`0` 빈 틱, `[1f]` 동시 이벤트) 파싱 및 `#BMSEDITER_PROFILE pastel_parade` 규격 `.bms` 변환
- 변환된 `.bms`, 원본 `score.txt`, 커버 `cover.png` 개별 저장 및 폴더째 추출 지원

## 사용 팁
- 게임 폴더는 **폴더 찾기…**로 고르거나 창에 끌어다 놓으면 됩니다.
- 단축키: `Ctrl+F` 검색, `Ctrl+E` 폴더째 추출, `Ctrl+S` `.bms` 내보내기, `F5` 다시 스캔

## BMS 출력 규칙
- 채널: `11`(기본/좌측 액션), `14`(보조/우측 액션), `18`(연출/종료 마커), 그 밖의 문자는 `12`. 키음은 사용된 문자별로 `#WAVxx action_<문자>.wav`에 할당합니다.
- 오디오 오프셋: `MornBeatScore`에는 음원 기준점이 없어 `#BMSEDITER_OFFSET`을 쓰지 않습니다.
- 메타데이터 줄(`bpm 150`, `title: ...` 등)은 마디로 세지 않습니다.
- 충돌 처리: 같은 채널·같은 칸(한 마디 768분할)에 이벤트가 겹치면 덮어쓰지 않습니다. 홀드 끝이 우선이며 바로 이어지는 홀드 시작/노트는 1/768마디 뒤로 밀고, 서로 다른 시각이 반올림으로 겹친 경우 시각 순서대로 옆 칸에 놓습니다. 같은 순간의 동시 노트는 버리지 않고 1/768마디 간격의 옆 빈 칸(최대 3칸)에 놓습니다. 그 칸들까지 차 있을 때만 하나로 합쳐지고 상태 표시줄에 `N개 노트가 겹쳐 합쳐졌습니다` 경고가 표시됩니다.
- 파일 이름: 번들/에셋 이름의 Windows 금지 문자(`<>:"/\|?*`, 제어 문자)는 `_`로 바꾸고 끝의 점·공백을 지우며, 예약어(`CON`, `PRN`, `AUX`, `NUL`, `CONIN$`, `CONOUT$`, `COM1~9`, `LPT1~9`)는 앞에 `_`를 붙입니다. 한 번의 폴더째 추출 안에서 같은 이름은 `이름 (2).bms`처럼 번호를 붙입니다.

## 알려진 한계
- 오디오 오프셋과 BPM 변경을 표현하지 않으므로 에디터에서 싱크를 직접 맞춰야 합니다.
- `[12]`처럼 같은 채널로 가는 동시 이벤트는 1/768마디 간격의 두 노트가 됩니다 (예비 채널 없음).

## 빌드 및 실행
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet test PastelParadeBmsViewer.Tests\PastelParadeBmsViewer.Tests.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
