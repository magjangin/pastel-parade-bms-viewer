using System.Diagnostics;
using System.Text.RegularExpressions;
using Hwa.Jackets;

namespace PastelParadeBmsViewer.Services;

/// <summary>
/// 게임의 언어 표(<c>globalgamemanagers.assets</c>의 <c>LocalizeSettings</c>)에서 스테이지·노래 제목을 읽는다.
/// 채보 <c>Score_2-1X</c>의 스테이지 제목은 <c>game.2-1.title</c>, 노래 제목은 <c>music.name.2_1X</c>에 있다.
/// </summary>
public sealed partial class PastelParadeTitles(IReadOnlyDictionary<string, string> texts)
{
    /// <summary>앞에 있는 언어부터 쓴다.</summary>
    private static readonly string[] Languages = ["ko", "jp", "en"];

    public static PastelParadeTitles Load(string dataDir)
    {
        try
        {
            string path = Path.Combine(dataDir, "globalgamemanagers.assets");
            if (File.Exists(path))
            {
                using var file = new UnityAssetFile(path);
                foreach (var (_, data) in file.ReadBehaviours())
                    if (IsNamed(data, "LocalizeSettings"u8)) return new PastelParadeTitles(Parse(data));
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[PastelParadeTitles] 언어 표를 읽지 못했습니다: {ex.Message}"); // 채보 이름으로 보여 준다.
        }
        return new PastelParadeTitles(new Dictionary<string, string>());
    }

    private static bool IsNamed(ReadOnlySpan<byte> data, ReadOnlySpan<byte> name) =>
        data.Length > name.Length + 4 && data[0] == name.Length && data[4..].StartsWith(name);

    /// <summary>이름, 기본 언어, 값 하나, 오브젝트 하나, 언어 목록 뒤로 언어마다 (키 목록, 글 목록)이 이어진다.</summary>
    public static IReadOnlyDictionary<string, string> Parse(ReadOnlySpan<byte> data)
    {
        var r = new BehaviourReader(data);
        r.Text(); // m_Name
        r.Text(); // 기본 언어
        r.Skip(4 + 12);
        var languages = Texts(ref r);
        int tables = r.Count();
        var byLanguage = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < tables; i++)
        {
            var keys = Texts(ref r);
            var values = Texts(ref r);
            if (keys.Length != values.Length || i >= languages.Length) throw new InvalidDataException("언어 표의 줄 수가 맞지 않습니다.");
            var table = byLanguage[languages[i]] = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int k = 0; k < keys.Length; k++) table.TryAdd(keys[k], values[k]);
        }

        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string language in Languages)
            foreach (var (key, value) in byLanguage.GetValueOrDefault(language) ?? [])
                if (!string.IsNullOrWhiteSpace(value)) result.TryAdd(key, value.Trim());
        return result;
    }

    private static string[] Texts(ref BehaviourReader r)
    {
        var items = new string[r.Count()];
        for (int i = 0; i < items.Length; i++) items[i] = r.Text();
        return items;
    }

    public string? Stage(string chartName) =>
        ChartNumber().Match(chartName) is { Success: true } m ? texts.GetValueOrDefault($"game.{m.Groups[1].Value}-{m.Groups[2].Value}.title") : null;

    public string? Music(string chartName) =>
        ChartNumber().Match(chartName) is { Success: true } m ? texts.GetValueOrDefault($"music.name.{m.Groups[1].Value}_{m.Groups[2].Value}{m.Groups[3].Value}") : null;

    [GeneratedRegex(@"^Score_(\d+)-(\d+)([XYZ]?)", RegexOptions.CultureInvariant)]
    private static partial Regex ChartNumber();
}
