using System.Globalization;
using System.Text;
using PastelParadeBmsViewer.Models;

namespace PastelParadeBmsViewer.Services;

/// <summary>
/// Pastel☆Parade MornBeatScore 파싱 결과를 BMS(.bms)로 변환한다.
/// - 채널 11(기본/좌측 액션), 14(보조/우측 액션), 18(연출/종료 마커)
/// - 원본 컨버터 문자를 #WAVxx 테이블에 그대로 보존
/// - 같은 채널·같은 칸 충돌(예: [12] → 둘 다 11번)은 덮어쓰지 않고 <see cref="BmsEventGrid"/>로 해소하거나 병합 수를 보고한다
/// - MornBeatScore에는 오디오 시작 기준점이 없어 #BMSEDITER_OFFSET은 쓰지 않는다
/// </summary>
public static class BmsExporter
{
    public static string ToBms(ParsedChart chart) => Export(chart).Text;

    public static BmsExportResult Export(ParsedChart chart)
    {
        double initialBpm = double.IsFinite(chart.InitialBpm) && Math.Round(chart.InitialBpm, 3) > 0
            ? chart.InitialBpm
            : 120.0;
        var sb = new StringBuilder();
        sb.AppendLine("*---------------------- HEADER FIELD");
        sb.AppendLine("#PLAYER 1");
        string safeTitle = chart.Name.Replace("\r", " ").Replace("\n", " ");
        sb.AppendLine($"#TITLE {safeTitle}");
        sb.AppendLine("#SUBTITLE PastelParade");
        sb.AppendLine($"#BPM {initialBpm.ToString("0.###", CultureInfo.InvariantCulture)}");
        sb.AppendLine("#BMSEDITER_PROFILE pastel_parade");

        // 사용된 문자별 #WAV01.. 할당
        var charToWav = new Dictionary<char, string>();
        int nextWav = 1;
        foreach (char ch in chart.Notes.Select(n => n.ActionChar).Distinct().OrderBy(c => c))
        {
            string code = nextWav.ToString("X2", CultureInfo.InvariantCulture);
            charToWav[ch] = code;
            sb.AppendLine($"#WAV{code} action_{ch}.wav");
            nextWav++;
            if (nextWav > 255) break;
        }

        sb.AppendLine();
        sb.AppendLine("*---------------------- MAIN DATA FIELD");

        var grid = new BmsEventGrid();
        int unmappedChars = 0;
        foreach (var note in chart.Notes)
        {
            if (!charToWav.TryGetValue(note.ActionChar, out var code))
            {
                unmappedChars++;
                continue;
            }
            grid.PlaceTap(note.Measure + note.Fraction, note.Channel, code);
        }

        grid.AppendLines(sb);

        var warnings = new List<string>();
        if (unmappedChars > 0)
            warnings.Add($"#WAV 테이블(255개) 초과로 이벤트 {unmappedChars}개를 출력하지 못했습니다");
        return new BmsExportResult(sb.ToString(), grid.MergedCount, 0.0, warnings);
    }
}

/// <summary>
/// BMS 출력 결과. <see cref="MergedNotes"/>는 같은 칸에 겹쳐 합쳐진 노트 수,
/// <see cref="Warnings"/>는 그 밖의 경고.
/// </summary>
public sealed record BmsExportResult(
    string Text,
    int MergedNotes,
    double OffsetMs,
    IReadOnlyList<string> Warnings
)
{
    public string WarningText => FormatWarnings(MergedNotes, Warnings);

    public static string FormatWarnings(int mergedNotes, IEnumerable<string> warnings)
    {
        var parts = new List<string>();
        if (mergedNotes > 0)
            parts.Add($"{mergedNotes}개 노트가 겹쳐 합쳐졌습니다");
        parts.AddRange(warnings.Distinct());
        return string.Join(" / ", parts);
    }
}
