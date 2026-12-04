using System.IO.Abstractions;
using System.IO.Compression;

namespace LogVault;

public class VaultArchiver(IFileSystem fs)
{
    public const string IndexEntryName = "index.txt";
    public const string FilesPrefix = "files/";

    public List<string> ListBundles(string repository)
    {
        var lista = new List<string>();

        var dirInfo = fs.DirectoryInfo.New(repository);

        if (!dirInfo.Exists)
            return lista;

        foreach (var file in dirInfo.EnumerateFiles("bundle-*.zip"))
            lista.Add(file.FullName);

        lista.Sort(StringComparer.Ordinal);

        return lista;
    }

    public string CreateBundle(string repository, VaultIndex index, IEnumerable<LogFileInfo> filesToStore)
    {
        fs.Directory.CreateDirectory(repository);

        string fileName = $"bundle-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.zip";
        string bundlePath = fs.Path.Combine(repository, fileName);

        using Stream zipStream = fs.File.Create(bundlePath); // tworzy plik, zwraca strumien
        using var archive = new ZipArchive(zipStream, ZipArchiveMode.Create);

        foreach (var file in filesToStore)
        {
            string normalizedRelPath = PathHelper.NormalizePath(fs, file.RelativePath);
            ZipArchiveEntry entry = archive.CreateEntry($"files/{normalizedRelPath}");
            // rezerwuje miejsce na nowy plik wewnatrz otwartego archiwum i zapisuje referencje do zmiennej entry
            // napis to sciezka i nazwa pod jaka plik bedzie widoczny
            entry.LastWriteTime = file.LastWriteTime; // ustawia metadane wpisu

            using Stream entryStream = entry.Open(); // otwiera strumien i wlewa do srodka bajty
            using Stream sourceStream = fs.File.OpenRead(file.FullPath); // otwiera strumien wejscia
            sourceStream.CopyTo(entryStream); // przepisuje
        }

        ZipArchiveEntry indexEntry = archive.CreateEntry("index.txt");
        using (Stream indexStream = indexEntry.Open())
        {
            index.WriteTo(indexStream);
        }

        return bundlePath;
    }

    public VaultIndex ReadIndex(string bundlePath)
    {
        using var zipStream = fs.File.OpenRead(bundlePath); // otwiera plik zip tylko do odczytu
        using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);

        ZipArchiveEntry? indexEntry = archive.GetEntry("index.txt"); // szuka w archiwum pliku u tej nazwie
        if(indexEntry is null)
            throw new InvalidDataException("Missing index.txt entry in bundle.");

        using var entryStream = indexEntry.Open(); // rozpakowuje ten jeden pojedynczy wpis
        return VaultIndex.ReadFrom(entryStream); // przekazuje strumien do metody, ktora odczytuje tekst i go zwraca
    }

    public int ExtractBundle(string bundlePath, string targetDirectory)
    {
        fs.Directory.CreateDirectory(targetDirectory);

        using var zipStream = fs.File.OpenRead(bundlePath);
        using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);

        int extractedCount = 0;

        foreach(ZipArchiveEntry entry in archive.Entries) // kazde archiwum ma swoj spis tresci i nazwy w nim pakuje do kolekcji entries
        // ARCHIVE TO CALY PLIK ZIP, A ARCHIVE.ENTRIES TO JEGO SPIS TRESCI, W KTORYM KAZDA POZYCJA ODPOWIADA JEDNEMU PLIKOWI
        {
            // bierzemy tylko pliki z files/
            if (!entry.FullName.StartsWith("files/", StringComparison.Ordinal))
                continue;

            // uciecie pierwszych 6 znakow
            string relativePath = entry.FullName["files/".Length..];

            // pomijamy ewentualne wpisy bedace samymi katalogami (konczace sie na '/')
            if (string.IsNullOrEmpty(relativePath) || relativePath.EndsWith('/'))
                continue;

            string destinationPath = fs.Path.Combine(targetDirectory, relativePath);

            // jesli plik docelowy nie znajduje sie w target folderze, to blad
            if (!PathHelper.IsInside(fs, destinationPath, targetDirectory))
                throw new InvalidDataException($"Entry '{entry.FullName}' escapes target directory.");

            // jesli pliki z archiwum leza w podkatalogach
            string? parentDir = fs.Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parentDir))
                fs.Directory.CreateDirectory(parentDir); // tworzymy podkatalog, jesli juz istnieje to luz

            using (Stream entryStream = entry.Open())
            using (Stream fileStream = fs.File.Create(destinationPath))
            {
                entryStream.CopyTo(fileStream);
            } // tutaj sie zamkna oba

            // musi byc po using, bo Dispose nadpisze czas
            fs.File.SetLastWriteTimeUtc(destinationPath, entry.LastWriteTime.UtcDateTime);
            extractedCount++;
        }

        return extractedCount;
    }
}