using System.Text; // zeby moc uzyc Encoding.UTF8

namespace LogVault;

public class VaultIndex
{
    private readonly SortedDictionary<string, IndexEntry> _entries = new(StringComparer.Ordinal);
    // utrzymuje elementy posortowane po kluczu

    public IReadOnlyCollection<IndexEntry> Entries => _entries.Values;
    public int Count => _entries.Count;

    public void Add(IndexEntry entry) => _entries[entry.Path] = entry;
    public bool Contains(string path) => _entries.ContainsKey(path);

    public ChangeKind Classify(IndexEntry current)
    {
        if (!Contains(current.Path))
            return ChangeKind.New;

        if (string.Equals(_entries[current.Path].Hash, current.Hash, StringComparison.OrdinalIgnoreCase))
            return ChangeKind.Unchanged;

        return ChangeKind.Modified;
    }

    public void WriteTo(Stream stream)
    {
        using var writer = new StreamWriter(stream, leaveOpen: true); // nie zamykamy strumienia
        foreach (var entry in _entries.Values)
            writer.WriteLine($"{entry.Hash} {entry.Size} {entry.Path}");
    } // tutaj umiera writer i daje wszystko z siebie przez Flush() do stream

    public static VaultIndex ReadFrom(Stream stream) // tworzy nowy obiekt VaultIndex
    {
        var index = new VaultIndex();
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);

        string? line;
        while((line = reader.ReadLine()) is not null)
        {
            // obcina biale znaki z poczatku napisu
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
                continue;

            string[] parts = line.Split(' ', 3);
            // obcina na 3 czesci: hash, rozmiar i sciezka wzgledna (cala reszta, czyli parts[2], ktora moze zawierac spacje
            if (parts.Length != 3
            || string.IsNullOrWhiteSpace(parts[0])
            || !long.TryParse(parts[1], out long size)
            || size < 0
            || string.IsNullOrWhiteSpace(parts[2]))
            {
                throw new InvalidDataException($"Nieprawidłowy format wpisu indeksu: '{line}'.");
            }

            index._entries[parts[2]] = new IndexEntry(parts[2], size, parts[0]);
        }

        return index;
    }
}