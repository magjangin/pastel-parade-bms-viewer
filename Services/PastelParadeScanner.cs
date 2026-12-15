using System.Text;
using AssetsTools.NET;
using AssetsTools.NET.Extra;
using PastelParadeBmsViewer.Models;
using PastelParadeBmsViewer.Parsers;

namespace PastelParadeBmsViewer.Services;

public static class PastelParadeScanner
{
    public const string DefaultGamePath = @"H:\steam\steamapps\common\PastelParade";

    public static IReadOnlyList<StageChartEntry> ScanCharts(string gameRoot)
    {
        if (string.IsNullOrWhiteSpace(gameRoot) || !Directory.Exists(gameRoot))
            return [];

        string dataDir = Path.Combine(gameRoot, "PastelParade_Data");
        if (!Directory.Exists(dataDir)) return [];

        var results = new List<StageChartEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. resources.assets + sharedassets*.assets
        var assetFiles = Directory.GetFiles(dataDir, "*.assets")
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var af in assetFiles)
            ScanFile(af, isBundle: false, results, seen);

        // 2. StreamingAssets/aa/StandaloneWindows64/*.bundle
        string aaDir = Path.Combine(dataDir, "StreamingAssets", "aa", "StandaloneWindows64");
        if (Directory.Exists(aaDir))
        {
            foreach (var bun in Directory.GetFiles(aaDir, "*.bundle"))
                ScanFile(bun, isBundle: true, results, seen);
        }

        results.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return results;
    }

    private static void ScanFile(
        string filePath,
        bool isBundle,
        List<StageChartEntry> output,
        HashSet<string> seen)
    {
        var am = new AssetsManager();
        try
        {
            AssetsFileInstance afile;
            if (isBundle)
            {
                var bun = am.LoadBundleFile(filePath, unpackIfPacked: false);
                afile = am.LoadAssetsFileFromBundle(bun, 0, loadDeps: false);
            }
            else
            {
                afile = am.LoadAssetsFile(filePath, loadDeps: false);
            }

            foreach (var info in afile.file.GetAssetsOfType(AssetClassID.TextAsset))
            {
                string? name = null;
                byte[]? bytes = null;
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
                    // TypeTree 미포함 Unity 6 assets 폴백
                }

                if (bytes == null && !TryReadTextAssetDirect(afile.file, info, out name, out bytes))
                    continue;
                if (bytes == null || bytes.Length < 16 || bytes.Length > 512 * 1024)
                    continue;

                string text = Encoding.UTF8.GetString(bytes);
                string assetName = string.IsNullOrWhiteSpace(name) ? $"score_{info.PathId}" : name;
                if (!MornBeatScoreParser.LooksLikeMornBeatScore(assetName, text))
                    continue;

                string key = $"{assetName}@{Path.GetFileName(filePath)}";
                if (!seen.Add(key)) continue;

                output.Add(new StageChartEntry(assetName, assetName, Path.GetFileName(filePath), 120.0, text));
            }
        }
        catch
        {
            // 비호환 파일 무시
        }
        finally
        {
            am.UnloadAll(true);
        }
    }

    private static bool TryReadTextAssetDirect(AssetsFile file, AssetFileInfo info, out string? name, out byte[]? bytes)
    {
        name = null;
        bytes = null;
        try
        {
            var reader = file.Reader;
            reader.Position = info.GetAbsoluteByteOffset(file);
            int nameLen = reader.ReadInt32();
            if (nameLen < 0 || nameLen > 4096) return false;
            name = Encoding.UTF8.GetString(reader.ReadBytes(nameLen));
            reader.Align();
            int scriptLen = reader.ReadInt32();
            if (scriptLen < 0 || scriptLen > 4 * 1024 * 1024) return false;
            bytes = reader.ReadBytes(scriptLen);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void RunVerifyCli(string gameRoot)
    {
        var charts = ScanCharts(gameRoot);
        Console.WriteLine($"Total PastelParade score charts: {charts.Count}");
        foreach (var entry in charts.Take(8))
        {
            var parsed = MornBeatScoreParser.Parse(entry.Id, entry.Name, entry.RawScoreText, entry.Bpm);
            string bms = BmsExporter.ToBms(parsed);
            Console.WriteLine($"  [{entry.SourceFile}] {entry.Name}: Measures={parsed.MeasureCount}, Notes={parsed.Notes.Count}, BPM={parsed.InitialBpm:0.##}, BMS={bms.Split('\n').Length} lines");
        }
    }
}
