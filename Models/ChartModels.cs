using Hwa.Jackets;

namespace PastelParadeBmsViewer.Models;

public sealed record StageChartEntry(
    string Id,
    string Name,
    string SourceFile,
    double Bpm,
    string RawScoreText,
    string? CoverAssetFile = null,
    long? CoverPathId = null,
    string? CoverName = null
)
{
    /// <summary>게임의 언어 표에 있는 스테이지 제목과 노래 제목. 표에 없는 채보면 null이다.</summary>
    public string? GameTitle { get; init; }
    public string? MusicTitle { get; init; }

    /// <summary>곡 목록에 보일 자켓. 상세 화면의 커버와 같은 그림이다.</summary>
    public JacketRef? Jacket => CoverAssetFile != null && CoverPathId is { } id ? new JacketRef(CoverAssetFile, $"#{id}") : null;
}

public sealed record ParsedNote(
    int Measure,
    double Fraction,
    double MeasureBeat,
    char ActionChar,
    string Channel
);

public sealed record ParsedChart(
    string Id,
    string Name,
    double InitialBpm,
    int MeasureCount,
    IReadOnlyList<ParsedNote> Notes,
    string RawScoreText
);
