# pastel-parade-bms-viewer

**Pastel☆Parade** 전용 독립 BMS 뷰어 & 추출기입니다.

## 주요 기능
- `PastelParade_Data\sharedassets*.assets` 등에서 **51개** 공식 `MornBeatScore` 스테이지 채보 스캔
- 마디 텍스트(`0` 빈 틱, `[1f]` 동시 이벤트) 파싱 및 `#BMSEDITER_PROFILE pastel_parade` 규격 `.bms` 변환
- 변환된 `.bms` 및 원본 `score.txt` 미리보기·복사·저장 지원

## 빌드 및 실행
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
