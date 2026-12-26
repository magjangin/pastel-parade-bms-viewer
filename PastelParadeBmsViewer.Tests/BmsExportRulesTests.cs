using PastelParadeBmsViewer.Parsers;
using PastelParadeBmsViewer.Services;
using Xunit;

namespace PastelParadeBmsViewer.Tests;

public sealed class BmsExportRulesTests
{
    [Fact]
    public void Parse_SkipsBpmMetadataLineInsteadOfTreatingItAsMeasureZero()
    {
        const string score = """
            bpm 150
            00001000
            00005000
            00001000
            00001000
            """;
        var chart = MornBeatScoreParser.Parse("s", "s", score);

        Assert.Equal(150.0, chart.InitialBpm);
        Assert.Equal(4, chart.MeasureCount);
        Assert.Equal(4, chart.Notes.Count);
        Assert.DoesNotContain(chart.Notes, n => n.ActionChar is 'b' or 'p' or 'm');
        Assert.Equal(0, chart.Notes[0].Measure);
        Assert.Equal('1', chart.Notes[0].ActionChar);
    }

    [Theory]
    [InlineData("bpm 150", true)]
    [InlineData("BPM=128.5", true)]
    [InlineData("title: Stage 1", true)]
    [InlineData("00001000", false)]
    [InlineData("0000[1f]000", false)]
    [InlineData("bfe00000", false)]
    public void IsMetadataLine_DistinguishesMetadataFromScoreLines(string line, bool expected)
    {
        Assert.Equal(expected, MornBeatScoreParser.IsMetadataLine(line));
    }

    [Fact]
    public void Export_KeepsSimultaneousEventsMappedToSameChannel()
    {
        // [12]: 1, 2 모두 11번 채널 → 두 번째를 1/768마디 옆 칸에 출력, [1f]: 11/18로 나뉘어 둘 다 제자리
        const string score = """
            0000[12]000
            0000[1f]000
            00001000
            00001000
            """;
        var result = BmsExporter.Export(MornBeatScoreParser.Parse("s", "s", score));

        Assert.Equal(0, result.MergedNotes);
        string line = Assert.Single(result.Text.Split('\n'), l => l.StartsWith("#00011:", StringComparison.Ordinal)).Trim();
        Assert.Contains("0102", line);
        Assert.Contains("#00118:", result.Text);
        Assert.DoesNotContain("#BMSEDITER_OFFSET", result.Text);
    }

    [Theory]
    [InlineData("Score_1-1", "Score_1-1")]
    [InlineData("Stage:1/2", "Stage_1_2")]
    [InlineData("aux", "_aux")]
    [InlineData("CONIN$", "_CONIN$")]
    [InlineData("conout$.bms", "_conout$.bms")]
    [InlineData("bad\u007fname", "bad_name")]
    [InlineData("...", "fallback")]
    public void Sanitize_ProducesWindowsSafeNames(string input, string expected)
    {
        Assert.Equal(expected, FileNameSanitizer.Sanitize(input, "fallback"));
    }

    [Fact]
    public void MakeUniqueFileName_SkipsReservedPackageNames()
    {
        var used = FileNameSanitizer.CreateNameSet();
        used.Add("score.txt");
        Assert.Equal("Score (2).txt", FileNameSanitizer.MakeUniqueFileName("Score", ".txt", used));
    }

    [Fact]
    public void Sanitize_DoesNotSplitSurrogatePairAtMaxLength()
    {
        // 119개의 'a' + 이모지(UTF-16 2코드 유닛) = 121 -> 120에서 자르면 상위 서로게이트가 깨지므로 119로 유지
        string input = new string('a', 119) + "\U0001F3B5";
        string sanitized = FileNameSanitizer.Sanitize(input);
        Assert.Equal(119, sanitized.Length);
        Assert.False(char.IsHighSurrogate(sanitized[^1]));
    }

    [Fact]
    public void Export_StripsLineBreaksFromTitleHeader()
    {
        var chart = MornBeatScoreParser.Parse("id", "Stage\r\n#BPM 999", "00001000\n00001000\n00001000\n00001000", 120.0);
        string bms = BmsExporter.ToBms(chart);
        Assert.Contains("#TITLE Stage  #BPM 999", bms);
        Assert.DoesNotContain("\n#BPM 999", bms);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void EventGrid_HandlesNonFiniteBeatsWithoutOverflow(double beat)
    {
        var grid = new BmsEventGrid();
        Assert.True(grid.PlaceTap(beat, "11", "01"));
        var sb = new System.Text.StringBuilder();
        grid.AppendLines(sb);
        Assert.Contains("#00011:01", sb.ToString());
    }

    [Fact]
    public void EventGrid_ReportsNotesThatDoNotFitEvenInNeighborSlots()
    {
        var grid = new BmsEventGrid();
        foreach (var code in new[] { "01", "02", "03", "04", "05", "06", "07" })
            Assert.True(grid.PlaceTap(0.25, "11", code));
        Assert.False(grid.PlaceTap(0.25, "11", "08"));
        Assert.Equal(1, grid.MergedCount);
    }

    [Fact]
    public void EventGrid_RejectsOverflowingBeatWithoutException()
    {
        var grid = new BmsEventGrid();
        Assert.False(grid.PlaceTap(1e18, "11", "01"));
        Assert.Equal(1, grid.MergedCount);
    }
}
