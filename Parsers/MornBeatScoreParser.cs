using System.Globalization;
using System.Text.RegularExpressions;
using PastelParadeBmsViewer.Models;

namespace PastelParadeBmsViewer.Parsers;

/// <summary>
/// Pastel☆Parade MornBeatScore 마디 텍스트 파서.
/// 한 줄 = 1마디 (주석 // 제외, [ab]는 동일 틱 동시 이벤트, '-' / '.' / '_' / ' ' 는 빈 틱).
/// </summary>
public static partial class MornBeatScoreParser
{
    [GeneratedRegex(@"bpm\s*(?:[:=]\s*)?(\d+(?:\.\d+)?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BpmRegex();

    // 메타데이터 줄: "bpm 150" / "bpm=150" 또는 "title: ..." 처럼 두 글자 이상 영문 키 뒤에 : 또는 = 가 오는 줄
    [GeneratedRegex(@"^(?:bpm\b|[A-Za-z_]{2,}\s*[:=])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MetadataLineRegex();

    /// <summary>마디 데이터가 아닌 메타데이터 줄인지 (마디로 세지 않는다).</summary>
    public static bool IsMetadataLine(string line) => MetadataLineRegex().IsMatch(line.Trim());

    public static bool LooksLikeMornBeatScore(string name, string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length < 16) return false;
        // JSON/XML/shader/CSV 등 명백한 비채보 제외
        string trimmed = text.TrimStart();
        if (trimmed.StartsWith('{') || trimmed.StartsWith('<') || trimmed.StartsWith("Shader ", StringComparison.OrdinalIgnoreCase))
            return false;

        // 게임 채보의 이름은 모두 Score_/_Score_로 시작한다. 마디 한 줄이 "0"이나 "[46]"처럼 짧거나
        // 48칸처럼 길 수도 있으므로, 이름이 맞으면 줄 모양은 표기 문자만 확인한다.
        if (name.TrimStart('_').StartsWith("Score_", StringComparison.OrdinalIgnoreCase))
        {
            var lines = text.Split('\n').Select(l => StripComment(l).Trim())
                .Where(l => l.Length > 0 && !IsMetadataLine(l)).ToList();
            return lines.Count > 0 && lines.All(l => l.All(c => char.IsControl(c) || IsScoreChar(c)));
        }

        int scoreLines = 0;
        int totalLines = 0;
        int zeroCount = 0;
        foreach (var rawLine in text.Split('\n'))
        {
            string line = StripComment(rawLine).Trim();
            if (line.Length == 0) continue;
            totalLines++;
            if (line.Length >= 4 && line.Length <= 80 &&
                line.All(IsScoreChar))
            {
                int z = line.Count(c => c is '0' or '-');
                if (z >= 2)
                {
                    scoreLines++;
                    zeroCount += z;
                }
            }
        }
        return scoreLines >= 4 && scoreLines * 2 >= totalLines && zeroCount >= 16;
    }

    private static bool IsScoreChar(char c) =>
        char.IsLetterOrDigit(c) || c is '-' or '[' or ']' or '_' or '.' or ' ' or '\t' or '|' or ',' or '/' or '\uFEFF';

    public static ParsedChart Parse(string id, string name, string rawText, double defaultBpm = 120.0)
    {
        double bpm = double.IsFinite(defaultBpm) && defaultBpm > 0 ? defaultBpm : 120.0;
        var bpmMatch = BpmRegex().Match(rawText);
        if (bpmMatch.Success &&
            double.TryParse(bpmMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedBpm) &&
            parsedBpm >= 30 && parsedBpm <= 400)
        {
            bpm = parsedBpm;
        }

        var notes = new List<ParsedNote>();
        int measure = 0;

        foreach (var rawLine in rawText.Split('\n'))
        {
            string line = StripComment(rawLine).Trim();
            if (line.Length == 0) continue;
            if (IsMetadataLine(line)) continue; // bpm 등 메타데이터 줄을 0마디로 파싱하지 않음

            // 콤마/파이프가 마디 구분자로 쓰인 경우 분리
            var tokens = TokenizeMeasure(line);
            if (tokens.Count == 0) continue;

            for (int i = 0; i < tokens.Count; i++)
            {
                string tok = tokens[i];
                double frac = (double)i / tokens.Count;
                foreach (char ch in tok)
                {
                    if (char.IsControl(ch) || ch is '0' or '-' or '.' or '_' or ' ' or ',' or '/' or '\uFEFF')
                        continue;
                    string chCode = MapCharToChannel(ch);
                    notes.Add(new ParsedNote(measure, frac, measure + frac, ch, chCode));
                }
            }
            measure++;
        }

        return new ParsedChart(id, name, bpm, measure, notes, rawText);
    }

    private static string StripComment(string line)
    {
        int idx = line.IndexOf("//", StringComparison.Ordinal);
        return idx >= 0 ? line[..idx] : line;
    }

    private static List<string> TokenizeMeasure(string line)
    {
        var result = new List<string>();
        int i = 0;
        while (i < line.Length)
        {
            char c = line[i];
            if (c == ' ' || c == '\t' || c == '|' || c == ',')
            {
                i++;
                continue;
            }
            if (c == '[')
            {
                int end = line.IndexOf(']', i + 1);
                if (end > i)
                {
                    result.Add(line[(i + 1)..end]);
                    i = end + 1;
                    continue;
                }
            }
            result.Add(c.ToString());
            i++;
        }
        return result;
    }

    private static string MapCharToChannel(char ch) => ch switch
    {
        '1' or '2' or '3' or '4' or 'v' => "11", // 기본/좌측 액션
        '5' or '6' or '7' or '8' or '9' => "14", // 보조/우측 액션
        'i' or 'e' or 'b' or 'f' => "18",        // 연출/종료 이벤트
        _ => "12"
    };
}
