using PastelParadeBmsViewer.Services;
using Xunit;

namespace PastelParadeBmsViewer.Tests;

public sealed class PastelParadeTitlesTests
{
    private static BehaviourBytes Texts(BehaviourBytes data, params string[] items)
    {
        data.Int(items.Length);
        foreach (string item in items) data.Text(item);
        return data;
    }

    [Fact]
    public void Parse_PrefersKoreanAndFallsBackToJapanese()
    {
        var data = new BehaviourBytes().Text("LocalizeSettings").Text("jp").Int(1).Pointer(0, 4352);
        Texts(data, "key", "jp", "ko").Int(3);
        foreach (string[] values in new string[][] { ["game.1-2.title", "music.name.1_2X"], ["バレー", "マーチ"], ["배구", ""] })
            Texts(Texts(data, "game.1-2.title", "music.name.1_2X"), values);

        var titles = new PastelParadeTitles(PastelParadeTitles.Parse(data.ToArray()));

        Assert.Equal("배구", titles.Stage("Score_1-2X"));
        Assert.Equal("マーチ", titles.Music("Score_1-2X"));
        Assert.Null(titles.Music("Score_1-2")); // X판과 노래가 다르다.
        Assert.Null(titles.Stage("Tutorial"));
    }

    [Fact]
    public void Parse_RejectsMismatchedTable()
    {
        var data = new BehaviourBytes().Text("LocalizeSettings").Text("jp").Int(1).Pointer(0, 1);
        Texts(data, "ko").Int(1);
        Texts(Texts(data, "a", "b"), "하나");

        Assert.Throws<InvalidDataException>(() => PastelParadeTitles.Parse(data.ToArray()));
    }
}
