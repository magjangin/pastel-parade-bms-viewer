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
    public void Export_ReportsSimultaneousEventsMappedToSameChannel()
    {
        // [12]: 1, 2 모두 11번 채널 → 하나는 합쳐짐(경고), [1f]: 11/18로 나뉘어 둘 다 출력
        const string score = """
            0000[12]000
            0000[1f]000
            00001000
            00001000
            """;
        var result = BmsExporter.Export(MornBeatScoreParser.Parse("s", "s", score));

        Assert.Equal(1, result.MergedNotes);
        Assert.Contains("1개 노트가 겹쳐 합쳐졌습니다", result.WarningText);
        Assert.Contains("#00118:", result.Text);
        Assert.DoesNotContain("#BMSEDITER_OFFSET", result.Text);
    }

    [Theory]
    [InlineData("Score_1-1", "Score_1-1")]
    [InlineData("Stage:1/2", "Stage_1_2")]
    [InlineData("aux", "_aux")]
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
}
