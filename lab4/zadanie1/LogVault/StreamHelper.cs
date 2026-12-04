using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace LogVault;

public static class StreamHelper
{
    public static string ComputeSha256(Stream stream) // standardowa funkcja hashowania
    {
        byte[] buffer = new byte[64 * 1024];
        int bytes_read;
        using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        while ((bytes_read = stream.Read(buffer, 0, buffer.Length)) > 0)
            hasher.AppendData(buffer, 0, bytes_read);

        byte[] hash = hasher.GetHashAndReset();
        return Convert.ToHexStringLower(hash);
        // lub w jednej linijce return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    public static byte[] CompressLinesGzip(IEnumerable<string> lines)
    {
        // string (linia) -StreamWriter-> bajty UTF-8 -GZipStream-> skompresowane bajty -MemoryStream-> tablica byte[]
        using var memoryStream = new MemoryStream(); // zamyka sie dopiero na SAMYM KONCU metody

        // tworzymy dekorator strumienia, ktory nie przechowuje danych, tylko wypycha je do memoryStream
        // leaveOpen: true sprawia, ze memoryStream nie zostanie zamkniety przy zamykaniu gzipStream
        using (var gzipStream = new GZipStream(memoryStream, CompressionMode.Compress, leaveOpen: true))
        // tlumaczy tekst na bajty, bedzie wrzucal je do gzipStream
        // leaveOpen: true sprawia, ze gzipStream nie zostanie zamkniety przy zamykaniu writer
        using (var writer = new StreamWriter(gzipStream, Encoding.UTF8, leaveOpen: true))
        {
            foreach (var line in lines)
                writer.WriteLine(line); // bierze linie, dokleja \n, koduje na UTF-8 i wrzuca do writer
        } // do tego momentu zyje gzipStream i writer
        // przy zamykaniu writer oproznia Flush() bufor i daje wszystkie bajty do gzipStream
        // gzipStream kompresuje je do memoryStream, memoryStream pozostaje otwarty

        // writer musi sie zamknac, zeby przekazac dane do gzipStream
        // gzipStream musi sie zamknac, zeby dodac stopke i przekazac wszystko do memoryStream

        return memoryStream.ToArray(); // kopiuje wszystkie bajty do nowej tablicy byte[]
    } // tu umiera memoryStream, robiac sobie Dispose
}