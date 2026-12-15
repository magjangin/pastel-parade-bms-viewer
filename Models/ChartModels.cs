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
);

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
