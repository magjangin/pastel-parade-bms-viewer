using System.Globalization;
using System.Text;
using PastelParadeBmsViewer.Models;

namespace PastelParadeBmsViewer.Services;

/// <summary>
/// Pastel☆Parade MornBeatScore 파싱 결과를 BMS(.bms)로 변환한다.
/// - 채널 11(기본/좌측 액션), 14(보조/우측 액션), 18(연출/종료 마커)
/// - 원본 컨버터 문자를 #WAVxx 테이블에 그대로 보존
/// </summary>
public static class BmsExporter
{
    private const int TicksPerMeasure = 192;

    public static string ToBms(ParsedChart chart)
    {
        var sb = new StringBuilder();
        sb.AppendLine("*---------------------- HEADER FIELD");
        sb.AppendLine("#PLAYER 1");
        sb.AppendLine($"#TITLE {chart.Name}");
        sb.AppendLine("#SUBTITLE PastelParade");
        sb.AppendLine($"#BPM {chart.InitialBpm.ToString("0.###", CultureInfo.InvariantCulture)}");
        sb.AppendLine("#BMSEDITER_PROFILE pastel_parade");

        // 사용된 문자별 #WAV01.. 할당
        var charToWav = new Dictionary<char, string>();
        int nextWav = 1;
        foreach (char ch in chart.Notes.Select(n => n.ActionChar).Distinct().OrderBy(c => c))
        {
            string code = nextWav.ToString("X2");
            charToWav[ch] = code;
            sb.AppendLine($"#WAV{code} action_{ch}.wav");
            nextWav++;
            if (nextWav > 255) break;
        }

        sb.AppendLine();
        sb.AppendLine("*---------------------- MAIN DATA FIELD");

        var eventsByMeasure = new SortedDictionary<(int Measure, string Channel), string[]>();

        foreach (var note in chart.Notes)
        {
            if (!charToWav.TryGetValue(note.ActionChar, out var code)) continue;
            int measure = note.Measure;
            int tick = (int)Math.Round(note.Fraction * TicksPerMeasure);
            if (tick >= TicksPerMeasure)
            {
                measure++;
                tick -= TicksPerMeasure;
            }
            var key = (measure, note.Channel);
            if (!eventsByMeasure.TryGetValue(key, out var arr))
            {
                arr = new string[TicksPerMeasure];
                Array.Fill(arr, "00");
                eventsByMeasure[key] = arr;
            }
            arr[tick] = code;
        }

        foreach (var ((measure, channel), arr) in eventsByMeasure)
        {
            int step = GcdAll(arr);
            sb.Append($"#{measure:D3}{channel}:");
            for (int i = 0; i < TicksPerMeasure; i += step)
                sb.Append(arr[i]);
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static int GcdAll(string[] arr)
    {
        int g = TicksPerMeasure;
        for (int i = 0; i < arr.Length; i++)
            if (arr[i] != "00") g = Gcd(g, i);
        return Math.Max(1, g);
    }

    private static int Gcd(int a, int b)
    {
        while (b != 0) (a, b) = (b, a % b);
        return a;
    }
}
