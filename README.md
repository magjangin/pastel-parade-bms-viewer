[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

# pastel-parade-bms-viewer

**Pastel☆Parade** 전용 독립 BMS 뷰어 & 추출기입니다.

## 주요 기능
- `PastelParade_Data\sharedassets*.assets` 등에서 **51개** 공식 `MornBeatScore` 스테이지 채보 스캔
- `sharedassets1.assets`의 `Thumbnail_*` (`1600×900`) 공식 스테이지 커버 이미지 디코딩·미리보기 지원
- 마디 텍스트(`0` 빈 틱, `[1f]` 동시 이벤트) 파싱 및 `#BMSEDITER_PROFILE pastel_parade` 규격 `.bms` 변환
- 변환된 `.bms`, 원본 `score.txt`, 커버 `cover.png` 개별 저장 및 폴더째 추출 지원

## 빌드 및 실행
```powershell
dotnet build PastelParadeBmsViewer.csproj -c Release
dotnet run --project PastelParadeBmsViewer.csproj -c Release
```
