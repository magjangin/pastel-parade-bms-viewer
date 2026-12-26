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

    [Theory]
    [InlineData("Score_4-2", "0\n0\n0\n506\n003\n040\n0\n506\n", true)]
    [InlineData("Score_1-4", "[46K][4][56]0[46][4][56]0\n[Y47][5][Y5][5]\n", true)]
    [InlineData("Score_Parade", "0\n[PC]\n0\nC\n0\nC\n0\nC\n0\n[PC]\n", true)]
    [InlineData("_Score_2-4Y", "100000 200000  300000 400000    000000 000000  100000 200000    100000 200000  300000 400000\n", true)]
    [InlineData("StageNames", "0\n0\n0\n506\n003\n040\n0\n506\n", false)]
    [InlineData("Score_Table", "title: 점수표\n합계 = 100점!\n(비고)\n", false)]
    public void LooksLikeMornBeatScore_AcceptsNamedScoresWithShortOrLongMeasures(string name, string text, bool expected)
    {
        Assert.Equal(expected, MornBeatScoreParser.LooksLikeMornBeatScore(name, text));
    }

    [Theory]
    [InlineData("bpm150", 150.0)]
    [InlineData("bpm 150", 150.0)]
    [InlineData("bpm:150", 150.0)]
    [InlineData("bpm : 150", 150.0)]
    [InlineData("BPM=128.5", 128.5)]
    [InlineData("bpm  =  99.25", 99.25)]
    public void Parse_RecognizesCommonBpmMetadataFormats(string header, double expectedBpm)
    {
        var chart = MornBeatScoreParser.Parse("s", "s", $"{header}\n00001000\n", defaultBpm: 120.0);
        Assert.Equal(expectedBpm, chart.InitialBpm);
    }

    [Fact]
    public void Parse_HandlesBpmKeywordFollowedByManySpacesWithoutBacktracking()
    {
        string raw = "bpm" + new string(' ', 50_000) + "x\n00001000\n";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var chart = MornBeatScoreParser.Parse("s", "s", raw, defaultBpm: 120.0);
        sw.Stop();
        Assert.Equal(120.0, chart.InitialBpm);
        Assert.True(sw.ElapsedMilliseconds < 2000, $"Elapsed too long: {sw.ElapsedMilliseconds}ms");
    }
}
