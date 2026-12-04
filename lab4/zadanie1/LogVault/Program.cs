using LogVault;
using Testably.Abstractions;

var fs = new RealFileSystem();
string[] ignore = ["*.tmp", "cache"];

if (args is ["backup", var src, var repo])
{
    var engine = new VaultEngine(fs, src, repo, ignore);
    using var logStream = fs.File.Create(fs.Path.Combine(repo, "audit.log"));
    using var logger = new AuditLogger(engine, logStream);
    var report = engine.Run();
    Console.WriteLine($"New: {report.New}, Mod: {report.Modified}, Del: {report.Deleted}, Bundle: {report.BundlePath ?? "none"}");
    return 0;
}

Console.WriteLine("Usage: LogVault backup <source> <repository>");
return 1;