using PastelParadeBmsViewer.Parsers;
using PastelParadeBmsViewer.Services;
using Xunit;

namespace PastelParadeBmsViewer.Tests;

public sealed class MornBeatScoreParserTests
{
    private const string SampleScore = """
        00001000
        0000[1f]000
        00002000
        00001000
        """;

    [Fact]
    public void LooksLikeMornBeatScore_DetectsValidScore()
    {
        Assert.True(MornBeatScoreParser.LooksLikeMornBeatScore("Score_1-1", SampleScore));
        Assert.False(MornBeatScoreParser.LooksLikeMornBeatScore("readme", "hello world"));
    }

    [Fact]
    public void ParseAndExport_PreservesSimultaneousTickAndProfile()
    {
        var chart = MornBeatScoreParser.Parse("Score_1-1", "Score_1-1", SampleScore, defaultBpm: 130.0);

        Assert.Equal("Score_1-1", chart.Name);
        Assert.Equal(130.0, chart.InitialBpm);
        Assert.True(chart.Notes.Count >= 3);

        var bms = BmsExporter.ToBms(chart);
        Assert.Contains("#BMSEDITER_PROFILE pastel_parade", bms);
        Assert.Contains("#BPM 130", bms);
        Assert.Contains("#WAV", bms);
    }
}
