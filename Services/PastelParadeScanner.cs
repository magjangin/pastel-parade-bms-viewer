using System.Buffers;
using System.Text;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AssetsTools.NET.Texture;
using PastelParadeBmsViewer.Models;
using PastelParadeBmsViewer.Parsers;

namespace PastelParadeBmsViewer.Services;

public static class PastelParadeScanner
{
    public const string DefaultGamePath = @"H:\steam\steamapps\common\PastelParade";

    /// <summary>
    /// 오디오 클립·텍스처 같은 리소스 한 개의 최대 크기. 뷰어 7종이 같은 값을 쓴다.
    /// 8K RGBA 텍스처(256MB)도 들어가도록 512MB로 둔다.
    /// </summary>
    public const long MaxResourceBytes = 512L * 1024 * 1024;

    /// <summary>텍스처 안에 바로 들어 있는 이미지 바이트 길이가 음수가 아니고, 상한과 남은 스트림 안인지 확인한다.</summary>
    public static bool IsValidInlineImageLength(int length, long remaining)
        => length >= 0 && length <= MaxResourceBytes && length <= remaining;

    /// <summary>.resS 스트림 조각(offset/size)이 상한 이하이고 파일 범위 안인지 확인한다.</summary>
    public static bool IsValidStreamSlice(ulong offset, uint size, long fileLength)
        => size > 0 && size <= MaxResourceBytes && fileLength >= 0
           && offset <= (ulong)fileLength && size <= (ulong)fileLength - offset;

    /// <summary>디코딩된 BGRA 텍스처의 가로·세로와 버퍼 길이가 안전 범위(1~16384, 상한 512MB 이하)인지 확인한다.</summary>
    public static bool IsValidDecodedTexture(int width, int height, int byteLength)
    {
        if (width <= 0 || width > 16384 || height <= 0 || height > 16384)
            return false;
        long expected = (long)width * height * 4;
        return expected <= MaxResourceBytes && byteLength >= expected;
    }

    public static IReadOnlyList<StageChartEntry> ScanCharts(string gameRoot)
    {
        if (string.IsNullOrWhiteSpace(gameRoot) || !Directory.Exists(gameRoot))
            return [];

        string dataDir = Path.Combine(gameRoot, "PastelParade_Data");
        if (!Directory.Exists(dataDir)) return [];

        // 1. .assets 파일은 한 번씩만 열어 Thumbnail_* 인덱스와 MornBeatScore TextAsset을 동시에 수집
        var coverIndex = new Dictionary<string, (string FilePath, long PathId, string Name)>(StringComparer.OrdinalIgnoreCase);
        var rawCharts = new List<(string AssetName, string SourceFile, string Text)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var assetFiles = Directory.GetFiles(dataDir, "*.assets")
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

        foreach (var af in assetFiles)
            ScanFile(af, isBundle: false, scanThumbnails: true, coverIndex, rawCharts, seen);

        string aaDir = Path.Combine(dataDir, "StreamingAssets", "aa", "StandaloneWindows64");
        if (Directory.Exists(aaDir))
        {
            foreach (var bun in Directory.GetFiles(aaDir, "*.bundle").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                ScanFile(bun, isBundle: true, scanThumbnails: false, coverIndex, rawCharts, seen);
        }

        // 2. 전체 커버 인덱스가 모인 뒤 일괄 매칭 (파일 순서와 무관하게 동일 결과 보장)
        var titles = PastelParadeTitles.Load(dataDir);
        var results = new List<StageChartEntry>(rawCharts.Count);
        foreach (var (assetName, sourceFile, text) in rawCharts)
        {
            var cover = MatchCover(assetName, coverIndex);
            results.Add(new StageChartEntry(
                assetName,
                assetName,
                sourceFile,
                120.0,
                text,
                cover?.FilePath,
                cover?.PathId,
                cover?.Name)
            {
                GameTitle = titles.Stage(assetName),
                MusicTitle = titles.Music(assetName),
            });
        }

        results.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return results;
    }

    private static void ScanThumbnailTextures(
        AssetsFile afile,
        string assetFilePath,
        Dictionary<string, (string FilePath, long PathId, string Name)> coverIndex)
    {
        var reader = afile.Reader;
        long streamLength = reader.BaseStream.Length;
        foreach (var info in afile.GetAssetsOfType(AssetClassID.Texture2D))
        {
            long start = info.GetAbsoluteByteOffset(afile);
            if (start < 0 || start > streamLength - 4) continue;
            reader.Position = start;
            int len = reader.ReadInt32();
            if (len <= 0 || len > 512 || len > streamLength - reader.Position) continue;
            byte[] nameBytes = reader.ReadBytes(len);
            if (nameBytes.Length != len) continue;
            string name = Encoding.UTF8.GetString(nameBytes);
            if (!name.StartsWith("Thumbnail_", StringComparison.OrdinalIgnoreCase)) continue;

            string key = name["Thumbnail_".Length..];
            coverIndex.TryAdd(key, (assetFilePath, info.PathId, name));
        }
    }

    private static (string FilePath, long PathId, string Name)? MatchCover(
        string chartName,
        Dictionary<string, (string FilePath, long PathId, string Name)> coverIndex)
    {
        string key = chartName;
        if (key.StartsWith("Score_", StringComparison.OrdinalIgnoreCase))
            key = key["Score_".Length..];

        // 1. 정확 일치 (예: 1-1, 2-3Y)
        if (coverIndex.TryGetValue(key, out var exact))
            return exact;

        // 2. 끝의 X/Y/Z 변형 접미사 제거 폴백 (예: 1-1X -> 1-1)
        string trimmed = key.TrimEnd('X', 'Y', 'Z', 'x', 'y', 'z');
        if (!string.IsNullOrEmpty(trimmed) && coverIndex.TryGetValue(trimmed, out var baseMatch))
            return baseMatch;

        // 3. 언더스코어/하이픈 정규화 폴백
        string hyphen = trimmed.Replace('_', '-');
        if (coverIndex.TryGetValue(hyphen, out var hypMatch))
            return hypMatch;

        // 4. Title 썸네일 최종 폴백은 하지 않고, 부분 일치만 시도
        foreach (var (k, v) in coverIndex)
        {
            if (k.Length >= 3 && key.Contains(k, StringComparison.OrdinalIgnoreCase))
                return v;
        }
        return null;
    }

    private static void ScanFile(
        string filePath,
        bool isBundle,
        bool scanThumbnails,
        Dictionary<string, (string FilePath, long PathId, string Name)> coverIndex,
        List<(string AssetName, string SourceFile, string Text)> output,
        HashSet<string> seen)
    {
        var am = new AssetsManager();
        try
        {
            string sourceFile = Path.GetFileName(filePath);
            using var fs = File.OpenRead(filePath);
            if (isBundle)
            {
                var bun = am.LoadBundleFile(fs, filePath, unpackIfPacked: false);
                var dirs = bun?.file?.BlockAndDirInfo?.DirectoryInfos;
                if (dirs == null || dirs.Count == 0) return;
                for (int i = 0; i < dirs.Count; i++)
                {
                    string entryName = dirs[i].Name ?? string.Empty;
                    if (entryName.EndsWith(".resS", StringComparison.OrdinalIgnoreCase) ||
                        entryName.EndsWith(".resource", StringComparison.OrdinalIgnoreCase) ||
                        entryName.EndsWith(".info", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var afile = am.LoadAssetsFileFromBundle(bun, i, loadDeps: false);
                    if (afile?.file == null) continue;
                    ScanTextAssets(am, afile, sourceFile, output, seen);
                }
            }
            else
            {
                var afile = am.LoadAssetsFile(fs, filePath, loadDeps: false);
                if (afile?.file == null) return;
                if (scanThumbnails)
                    ScanThumbnailTextures(afile.file, filePath, coverIndex);
                ScanTextAssets(am, afile, sourceFile, output, seen);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"[PastelParadeScanner] Failed to scan '{filePath}': {ex.Message}");
        }
        finally
        {
            am.UnloadAll(true);
        }
    }

    private static void ScanTextAssets(
        AssetsManager am,
        AssetsFileInstance afile,
        string sourceFile,
        List<(string AssetName, string SourceFile, string Text)> output,
        HashSet<string> seen)
    {
        bool hasTypeTree = afile.file.Metadata?.TypeTreeEnabled == true;
        foreach (var info in afile.file.GetAssetsOfType(AssetClassID.TextAsset))
        {
            string? name = null;
            byte[]? bytes = null;
            if (hasTypeTree)
            {
                try
                {
                    var bf = am.GetBaseField(afile, info);
                    if (bf != null)
                    {
                        name = bf["m_Name"].AsString;
                        bytes = bf["m_Script"].AsByteArray;
                    }
                }
                catch
                {
                    // TypeTree 파싱 실패 시 직접 바이너리 리더로 폴백
                }
            }

            if (bytes == null && !TryReadTextAssetDirect(afile.file, info, out name, out bytes))
                continue;
            if (bytes == null || bytes.Length < 16 || bytes.Length > 512 * 1024)
                continue;

            string text = Encoding.UTF8.GetString(bytes);
            string assetName = string.IsNullOrWhiteSpace(name) ? $"score_{info.PathId}" : name;
            if (!MornBeatScoreParser.LooksLikeMornBeatScore(assetName, text))
                continue;

            string key = $"{assetName}@{sourceFile}";
            if (!seen.Add(key)) continue;

            output.Add((assetName, sourceFile, text));
        }
    }

    public static (int Width, int Height, byte[] Bgra)? LoadCoverBgra(StageChartEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.CoverAssetFile) || entry.CoverPathId == null || !File.Exists(entry.CoverAssetFile))
            return null;

        var am = new AssetsManager();
        try
        {
            using var fs = File.OpenRead(entry.CoverAssetFile);
            var afile = am.LoadAssetsFile(fs, entry.CoverAssetFile, loadDeps: false);
            if (afile?.file == null) return null;
            var info = afile.file.GetAssetInfo(entry.CoverPathId.Value);
            if (info == null) return null;

            // 1. TypeTree가 있는 경우에만 AssetsTools 표준 경로 시도 (Unity 6 무TypeTree 시 불필요한 예외 회피)
            if (afile.file.Metadata?.TypeTreeEnabled == true)
            {
                try
                {
                    var bf = am.GetBaseField(afile, info);
                    if (bf != null)
                    {
                        var tex = TextureFile.ReadTextureFile(bf);
                        if (tex.m_Width > 0 && tex.m_Width <= 16384 &&
                            tex.m_Height > 0 && tex.m_Height <= 16384 &&
                            (long)tex.m_Width * tex.m_Height * 4 <= MaxResourceBytes &&
                            tex.m_StreamData.offset <= long.MaxValue &&
                            tex.m_StreamData.size <= MaxResourceBytes)
                        {
                            byte[] raw = tex.FillPictureData(afile);
                            if (raw != null && raw.Length > 0)
                            {
                                byte[] bgra = tex.DecodeTextureRaw(raw, useBgra: true);
                                if (bgra != null && IsValidDecodedTexture(tex.m_Width, tex.m_Height, bgra.Length))
                                    return FlipVerticalInPlace(tex.m_Width, tex.m_Height, bgra);
                            }
                        }
                    }
                }
                catch
                {
                    // TypeTree 파싱 실패 시 직접 바이너리 리더로 폴백
                }
            }

            // 2. Unity 6 TypeTree 미포함 .assets 직접 Texture2D 바이너리 디코딩
            if (TryReadUnity6Texture2D(afile.file, info, entry.CoverAssetFile, out int width, out int height, out int format, out byte[]? rawBytes) &&
                rawBytes != null && rawBytes.Length > 0)
            {
                var tex = new TextureFile
                {
                    m_Width = width,
                    m_Height = height,
                    m_TextureFormat = format
                };
                byte[]? bgra = tex.DecodeTextureRaw(rawBytes, useBgra: true);
                if (bgra != null && IsValidDecodedTexture(width, height, bgra.Length))
                    return FlipVerticalInPlace(width, height, bgra);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"[PastelParadeScanner] Failed to load cover '{entry.CoverName}' from '{entry.CoverAssetFile}': {ex.Message}");
        }
        finally
        {
            am.UnloadAll(true);
        }
        return null;
    }

    private static (int Width, int Height, byte[] Bgra) FlipVerticalInPlace(int w, int h, byte[] bgra)
    {
        int stride = w * 4;
        byte[] temp = ArrayPool<byte>.Shared.Rent(stride);
        try
        {
            for (int top = 0, bottom = h - 1; top < bottom; top++, bottom--)
            {
                int topOffset = top * stride;
                int bottomOffset = bottom * stride;
                Buffer.BlockCopy(bgra, topOffset, temp, 0, stride);
                Buffer.BlockCopy(bgra, bottomOffset, bgra, topOffset, stride);
                Buffer.BlockCopy(temp, 0, bgra, bottomOffset, stride);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(temp);
        }
        return (w, h, bgra);
    }

    private static bool TryReadUnity6Texture2D(
        AssetsFile file,
        AssetFileInfo info,
        string assetFilePath,
        out int width,
        out int height,
        out int format,
        out byte[]? rawBytes)
    {
        width = height = format = 0;
        rawBytes = null;
        try
        {
            var r = file.Reader;
            long streamLength = r.BaseStream.Length;
            long start = info.GetAbsoluteByteOffset(file);
            if (start < 0 || start > streamLength - 4) return false;
            r.Position = start;

            // m_Name
            int nameLen = r.ReadInt32();
            if (nameLen < 0 || nameLen > 4096 || nameLen > streamLength - r.Position) return false;
            r.Position += nameLen;
            r.Align();

            // Unity 6: m_DownscaleFallback(1), m_IsAlphaChannelOptional(1), align4 (총 4B, m_ForcedFallbackFormat 제거됨)
            r.ReadByte();
            r.ReadByte();
            r.Align();

            width = r.ReadInt32();
            height = r.ReadInt32();
            int completeImageSize = r.ReadInt32();
            int mipsStripped = r.ReadInt32();
            format = r.ReadInt32();
            int mipCount = r.ReadInt32();

            if (width <= 0 || width > 16384 || height <= 0 || height > 16384 || (long)width * height * 4 > MaxResourceBytes)
                return false;

            // m_IsReadable(1), m_IsPreProcessed(1), m_IgnoreMipmapLimit(1), align4
            r.ReadByte();
            r.ReadByte();
            r.ReadByte();
            r.Align();

            // m_MipmapLimitGroupName (string)
            int grpLen = r.ReadInt32();
            if (grpLen < 0 || grpLen > 1024 || grpLen > streamLength - r.Position) return false;
            r.Position += grpLen;
            r.Align();

            // m_StreamingMipmaps(1), align4, m_StreamingMipmapsPriority(4)
            r.ReadByte();
            r.Align();
            r.ReadInt32();

            // m_ImageCount(4), m_TextureDimension(4)
            r.ReadInt32();
            r.ReadInt32();

            // GLTextureSettings (24 bytes: 6 * 4B)
            if (streamLength - r.Position < 24) return false;
            r.Position += 24;

            // m_LightmapFormat(4), m_ColorSpace(4)
            if (streamLength - r.Position < 12) return false;
            r.ReadInt32();
            r.ReadInt32();

            // m_PlatformBlob (byte[])
            int blobLen = r.ReadInt32();
            if (blobLen < 0 || blobLen > 64 * 1024 * 1024 || blobLen > streamLength - r.Position) return false;
            r.Position += blobLen;
            r.Align();

            // image data (byte[])
            int imgLen = r.ReadInt32();
            if (!IsValidInlineImageLength(imgLen, streamLength - r.Position)) return false;
            if (imgLen > 0)
            {
                rawBytes = r.ReadBytes(imgLen);
                return rawBytes.Length == imgLen;
            }
            r.Align();

            // StreamingInfo m_StreamData: offset(ulong), size(uint), path(string)
            if (streamLength - r.Position < 16) return false;
            ulong streamOffset = r.ReadUInt64();
            uint streamSize = r.ReadUInt32();
            int pathLen = r.ReadInt32();
            if (pathLen <= 0 || pathLen > 1024 || pathLen > streamLength - r.Position) return false;
            if (streamSize == 0 || streamSize > MaxResourceBytes) return false;
            byte[] pathBytes = r.ReadBytes(pathLen);
            if (pathBytes.Length != pathLen) return false;
            string streamPath = Encoding.UTF8.GetString(pathBytes);
            string streamFileName = Path.GetFileName(streamPath);
            if (string.IsNullOrEmpty(streamFileName) || streamFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;

            string resSPath = Path.Combine(Path.GetDirectoryName(assetFilePath) ?? string.Empty, streamFileName);
            if (!File.Exists(resSPath)) return false;

            using var fs = File.OpenRead(resSPath);
            if (!IsValidStreamSlice(streamOffset, streamSize, fs.Length)) return false;
            fs.Position = (long)streamOffset;
            rawBytes = new byte[streamSize];
            // Read 한 번은 요청보다 적게 돌려줄 수 있으므로 끝까지 채워 읽는다.
            fs.ReadExactly(rawBytes);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"[PastelParadeScanner] Unity 6 Texture2D read failed (Unity={file.Metadata?.UnityVersion}): {ex.Message}");
            return false;
        }
    }

    private static bool TryReadTextAssetDirect(AssetsFile file, AssetFileInfo info, out string? name, out byte[]? bytes)
    {
        name = null;
        bytes = null;
        try
        {
            var reader = file.Reader;
            long streamLength = reader.BaseStream.Length;
            long start = info.GetAbsoluteByteOffset(file);
            if (start < 0 || start > streamLength - 4) return false;
            reader.Position = start;
            int nameLen = reader.ReadInt32();
            if (nameLen < 0 || nameLen > 4096 || nameLen > streamLength - reader.Position) return false;
            byte[] nameBytes = reader.ReadBytes(nameLen);
            if (nameBytes.Length != nameLen) return false;
            name = Encoding.UTF8.GetString(nameBytes);
            reader.Align();
            if (streamLength - reader.Position < 4) return false;
            int scriptLen = reader.ReadInt32();
            if (scriptLen < 0 || scriptLen > 4 * 1024 * 1024 || scriptLen > streamLength - reader.Position) return false;
            bytes = reader.ReadBytes(scriptLen);
            return bytes.Length == scriptLen;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine($"[PastelParadeScanner] Direct TextAsset read failed (Unity={file.Metadata?.UnityVersion}): {ex.Message}");
            return false;
        }
    }

    public static void RunVerifyCli(string gameRoot)
    {
        var charts = ScanCharts(gameRoot);
        int withCover = charts.Count(c => c.CoverPathId != null);
        Console.WriteLine($"Total PastelParade score charts: {charts.Count} (with cover: {withCover})");
        foreach (var entry in charts.Take(6))
        {
            var parsed = MornBeatScoreParser.Parse(entry.Id, entry.Name, entry.RawScoreText, entry.Bpm);
            var cover = LoadCoverBgra(entry);
            string coverStr = cover is { } c ? $"{c.Width}x{c.Height} ({entry.CoverName})" : "NONE";
            Console.WriteLine($"  [{entry.SourceFile}] {entry.Name}: Measures={parsed.MeasureCount}, Notes={parsed.Notes.Count}, Cover={coverStr}");
        }
    }
}
