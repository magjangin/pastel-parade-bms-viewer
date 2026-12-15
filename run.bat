@echo off
cd /d "%~dp0"
if exist "publish\PastelParadeBmsViewer.exe" (
    start "" "publish\PastelParadeBmsViewer.exe"
) else if exist "bin\Release\net10.0\PastelParadeBmsViewer.exe" (
    start "" "bin\Release\net10.0\PastelParadeBmsViewer.exe"
) else (
    dotnet run --project "PastelParadeBmsViewer.csproj" -c Release
)
