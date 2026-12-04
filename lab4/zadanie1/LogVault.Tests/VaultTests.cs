#define ETAP1
#define ETAP2
// #define ETAP3
// #define ETAP4
// #define ETAP5

using System.IO.Compression;
using System.Text;
using LogVault;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Testably.Abstractions.Testing;

namespace LogVault.Tests;

[TestClass]
public class VaultTests
{
#if ETAP1
    // --- ETAP 1 ---

    [TestMethod]
    public void Stage1_PathHelper_IsInside_DetectsTraversalAndValidPaths()
    {
        var fs = new MockFileSystem();
        string baseDir = fs.Path.GetFullPath("vault");
        string subFile = fs.Path.Combine(baseDir, "2026", "app.log");
        string outsideFile = fs.Path.GetFullPath(fs.Path.Combine("vault", "..", "secret.txt"));

        Assert.IsTrue(PathHelper.IsInside(fs, baseDir, baseDir));
        Assert.IsTrue(PathHelper.IsInside(fs, subFile, baseDir));
        Assert.IsFalse(PathHelper.IsInside(fs, outsideFile, baseDir));
    }

    [TestMethod]
    public void Stage1_LogScanner_IgnoresSegmentsAndCountsSuffix()
    {
        var fs = new MockFileSystem();
        fs.Directory.CreateDirectory("logs/sub");
        fs.Directory.CreateDirectory("logs/cache");
        fs.File.WriteAllText("logs/a.log", "line1");
        fs.File.WriteAllText("logs/sub/b.log", "line2");
        fs.File.WriteAllText("logs/sub/notes.txt", "txt");
        fs.File.WriteAllText("logs/sub/temp.tmp", "tmp");
        fs.File.WriteAllText("logs/cache/c.log", "ignored");

        var scanner = new LogScanner(fs, "logs", ["*.tmp", "cache"]);
        var files = scanner.Scan().Select(f => f.RelativePath).OrderBy(p => p).ToList();

        CollectionAssert.AreEqual(new[] { "a.log", "sub/b.log", "sub/notes.txt" }, files);
        Assert.AreEqual(2, scanner.CountMatching(".log"));
    }

    [TestMethod]
    public void Stage1_StreamHelper_HashesAndCompressesProperly()
    {
        byte[] raw = Encoding.UTF8.GetBytes("hello world");
        using var ms = new MemoryStream(raw);
        string hash = StreamHelper.ComputeSha256(ms);
        Assert.AreEqual("b94d27b9934d3e08a52e52d7da7dabfac484efe37a5380ee9088f7ace2efcde9", hash);

        byte[] gz = StreamHelper.CompressLinesGzip(["first", "second"]);
        using var reader = new StreamReader(new GZipStream(new MemoryStream(gz), CompressionMode.Decompress));
        Assert.AreEqual("first", reader.ReadLine());
        Assert.AreEqual("second", reader.ReadLine());
    }
#endif

#if ETAP2
    // --- ETAP 2 ---

    [TestMethod]
    public void Stage2_VaultIndex_RoundTrip_LeavesStreamOpen()
    {
        var index = new VaultIndex();
        index.Add(new IndexEntry("dir/file with spaces.log", 42, "abc123"));

        using var ms = new MemoryStream();
        index.WriteTo(ms);
        Assert.IsTrue(ms.CanWrite, "WriteTo nie może zamykać przekazanego strumienia (leaveOpen: true)!");

        ms.Position = 0;
        var loaded = VaultIndex.ReadFrom(ms);
        Assert.IsTrue(ms.CanRead, "ReadFrom nie może zamykać przekazanego strumienia (leaveOpen: true)!");
        Assert.AreEqual(1, loaded.Count);
        Assert.AreEqual(ChangeKind.Unchanged, loaded.Classify(new IndexEntry("dir/file with spaces.log", 42, "abc123")));
        Assert.AreEqual(ChangeKind.Modified, loaded.Classify(new IndexEntry("dir/file with spaces.log", 42, "def456")));
        Assert.AreEqual(ChangeKind.New, loaded.Classify(new IndexEntry("other.log", 10, "999")));
    }

    [TestMethod]
    public void Stage2_VaultArchiver_CreatesAndExtractsBundle_AndBlocksZipSlip()
    {
        var fs = new MockFileSystem();
        fs.Directory.CreateDirectory("src");
        fs.File.WriteAllText("src/app.log", "content");

        var archiver = new VaultArchiver(fs);
        var scanner = new LogScanner(fs, "src", []);
        var files = scanner.Scan().ToList();

        var index = new VaultIndex();
        index.Add(new IndexEntry("app.log", 7, "hash1"));

        string bundle = archiver.CreateBundle("repo", index, files);
        Assert.AreEqual(1, archiver.ListBundles("repo").Count);

        var readBack = archiver.ReadIndex(bundle);
        Assert.IsTrue(readBack.Contains("app.log"));

        int extracted = archiver.ExtractBundle(bundle, "restored");
        Assert.AreEqual(1, extracted);
        Assert.AreEqual("content", fs.File.ReadAllText("restored/app.log"));

        // Test Zip Slip
        string evilZip = "repo/evil.zip";
        using (var zip = new ZipArchive(fs.File.Create(evilZip), ZipArchiveMode.Create))
        {
            var entry = zip.CreateEntry("files/../../pwned.txt");
            using var sw = new StreamWriter(entry.Open());
            sw.Write("evil");
        }

        Assert.Throws<InvalidDataException>(() => archiver.ExtractBundle(evilZip, "restored2"));
    }
#endif

#if ETAP3
    // --- ETAP 3 ---

    [TestMethod]
    public void Stage3_VaultEngine_IncrementalBackup_CancellationAndEmptyRun()
    {
        var fs = new MockFileSystem();
        fs.Directory.CreateDirectory("src");
        fs.File.WriteAllText("src/keep.log", "v1");
        fs.File.WriteAllText("src/huge.log", "too big");

        var engine = new VaultEngine(fs, "src", "repo", []);
        engine.FileDiscovered += (_, e) =>
        {
            if (e.File.RelativePath == "huge.log")
                e.Cancel = true;
        };

        var r1 = engine.Run();
        Assert.AreEqual(1, r1.New);
        Assert.IsNotNull(r1.BundlePath);

        // Drugie uruchomienie bez zmian -> EmptyRun
        bool emptyFired = false;
        engine.EmptyRun += (_, e) =>
        {
            Assert.AreSame(EventArgs.Empty, e);
            emptyFired = true;
        };

        var r2 = engine.Run();
        Assert.IsTrue(emptyFired);
        Assert.IsNull(r2.BundlePath);
        Assert.AreEqual(1, r2.Unchanged);
    }
#endif

#if ETAP4
    // --- ETAP 4 ---

    [TestMethod]
    public void Stage4_AuditLogger_WritesEventsAndUnsubscribesOnDispose()
    {
        var fs = new MockFileSystem();
        fs.Directory.CreateDirectory("src");
        fs.File.WriteAllText("src/a.log", "hello");

        var engine = new VaultEngine(fs, "src", "repo", []);
        using var logStream = new MemoryStream();

        using (var logger = new AuditLogger(engine, logStream))
        {
            engine.Run();
        } // tutaj Dispose() musi odpiąć zdarzenia!

        // Kolejny Run() po Dispose() nie może dopisać nic do logStream
        engine.Run();

        string logText = Encoding.UTF8.GetString(logStream.ToArray());
        StringAssert.Contains(logText, "[New] a.log");
        StringAssert.Contains(logText, "[Summary]");
        Assert.IsFalse(logText.Contains("[Empty]"), "Logger nie odpiął zdarzeń w Dispose()!");
    }
#endif

#if ETAP5
    // --- ETAP 5 ---

    [TestMethod]
    public void Stage5_LiveVaultMonitor_DebouncesChangesAndTriggersBackup()
    {
        var fs = new MockFileSystem();
        fs.Directory.CreateDirectory("src");
        fs.Directory.CreateDirectory("repo");

        var engine = new VaultEngine(fs, "src", "repo", ["*.tmp"]);
        using var settledEvent = new ManualResetEventSlim(false);
        BatchReport? lastReport = null;

        using var monitor = new LiveVaultMonitor(
            fs,
            engine,
            TimeSpan.FromMilliseconds(150),
            rel => rel.EndsWith(".tmp"));

        monitor.AutoBackupCompleted += (_, e) =>
        {
            lastReport = e.Report;
            settledEvent.Set();
        };

        monitor.Start();

        // Seria szybkich zmian + plik ignorowany
        fs.File.WriteAllText("src/ignore.tmp", "tmp");
        fs.File.WriteAllText("src/live.log", "part1");
        fs.File.AppendAllText("src/live.log", "part2");

        Assert.IsTrue(settledEvent.Wait(TimeSpan.FromSeconds(3)), "Debounce timer nie uruchomił kopii!");
        Assert.IsNotNull(lastReport);
        Assert.AreEqual(1, lastReport.New);
    }
#endif
}