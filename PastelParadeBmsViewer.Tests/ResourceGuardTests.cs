using PastelParadeBmsViewer.Services;
using Xunit;

namespace PastelParadeBmsViewer.Tests;

public sealed class ResourceGuardTests
{
    private const long Mb = 1024 * 1024;

    [Fact]
    public void SharedCapAllowsAn8kRgbaCover()
    {
        Assert.Equal(512 * Mb, PastelParadeScanner.MaxResourceBytes);
        int rgba8k = 8192 * 8192 * 4; // 256MB, 예전 64MB 상한에서는 커버가 조용히 빠졌다.
        Assert.True(PastelParadeScanner.IsValidInlineImageLength(rgba8k, remaining: rgba8k));
        Assert.True(PastelParadeScanner.IsValidStreamSlice(0, (uint)rgba8k, fileLength: rgba8k));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(100, 100, true)]
    [InlineData(-1, 100, false)]     // 음수 길이
    [InlineData(101, 100, false)]    // 남은 스트림보다 김
    [InlineData(int.MaxValue, long.MaxValue, false)] // 상한 초과
    public void InlineImageLength(int length, long remaining, bool expected)
    {
        Assert.Equal(expected, PastelParadeScanner.IsValidInlineImageLength(length, remaining));
    }

    [Theory]
    [InlineData(0UL, 100U, 100L, true)]
    [InlineData(50UL, 50U, 100L, true)]
    [InlineData(0UL, 0U, 100L, false)]                  // 크기 0
    [InlineData(51UL, 50U, 100L, false)]                // 파일 끝을 넘음
    [InlineData(200UL, 1U, 100L, false)]                // 시작이 파일 밖
    [InlineData(ulong.MaxValue, 10U, 100L, false)]      // 오프셋 오버플로
    [InlineData(0UL, 100U, -1L, false)]                 // 길이를 모르는 파일
    [InlineData(0UL, uint.MaxValue, long.MaxValue, false)] // 상한 초과
    public void StreamSlice(ulong offset, uint size, long fileLength, bool expected)
    {
        Assert.Equal(expected, PastelParadeScanner.IsValidStreamSlice(offset, size, fileLength));
    }
}
