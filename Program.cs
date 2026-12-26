using System.Text;
using CsvHelper;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using SplitPdfs;

if (args.Length is < 2 or > 3)
{
    Console.Error.WriteLine("Usage: SplitPdfs <pdf> <csv> [outputFolder]");
    return 2;
}

Console.OutputEncoding = Encoding.UTF8;

var pdfPath = Path.GetFullPath(args[0]);
var csvPath = Path.GetFullPath(args[1]);
var outputDirectory = args.Length == 3
    ? Path.GetFullPath(args[2])
    : Path.Combine(Path.GetDirectoryName(pdfPath)!, Path.GetFileNameWithoutExtension(pdfPath).TrimEnd('.', ' '));

try
{
    var errors = new List<string>();
    var entries = ReadEntries(csvPath, errors);

    using var source = OpenPdf(pdfPath);
    Validate(entries, source.PageCount, errors);

    if (errors.Count > 0)
    {
        Console.Error.WriteLine($"Nothing was written. {errors.Count} problem(s) found in {csvPath}:");
        foreach (var error in errors)
            Console.Error.WriteLine($"  {error}");
        return 1;
    }

    Directory.CreateDirectory(outputDirectory);
    foreach (var entry in entries)
    {
        WriteEntry(source, entry, outputDirectory);
        Console.WriteLine($"{entry.FileName}  (pages {entry.FirstPage}-{entry.LastPage})");
    }

    Console.WriteLine($"Wrote {entries.Count} files ({entries.Sum(e => e.PageCount)} pages) to {outputDirectory}");
    return 0;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CsvFormatException or PdfReaderException)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

static PdfDocument OpenPdf(string pdfPath)
{
    try
    {
        return PdfReader.Open(pdfPath, PdfDocumentOpenMode.Import);
    }
    catch (InvalidOperationException ex)
    {
        // PDFsharp reports a file that isn't a PDF this way.
        throw new IOException($"{pdfPath} could not be opened. {ex.Message}", ex);
    }
}

static List<SplitEntry> ReadEntries(string csvPath, List<string> errors)
{
    var entries = new List<SplitEntry>();

    string text;
    try
    {
        // Strict decoding: otherwise accented characters in a non-UTF-8 file would be silently garbled.
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        text = utf8.GetString(File.ReadAllBytes(csvPath)).TrimStart('\uFEFF');
    }
    catch (DecoderFallbackException)
    {
        errors.Add("The file is not UTF-8. In Excel, save it as \"CSV UTF-8 (Comma delimited)\".");
        return entries;
    }

    using var csv = CsvReader.Create(new StringReader(text), new CsvReaderOptions { Separator = ',', TrackLineNumbers = true });

    string[] columnNames = ["Pages", "Title", "Author", "Subject", "Composer"];
    var columns = new Dictionary<string, int>();
    foreach (var name in columnNames)
    {
        if (csv.TryGetFieldIndex(name, out var index))
            columns[name] = index;
        else
            errors.Add($"The header row has no \"{name}\" column.");
    }

    if (errors.Count > 0)
        return entries;

    while (csv.Read())
    {
        // Rows may be cut short when their last columns are blank.
        string Field(string name) => columns[name] < csv.FieldCount ? csv.GetString(columns[name]).Trim() : "";

        var line = csv.LineNumber;
        var errorCount = errors.Count;

        if (!SplitEntry.TryParsePages(Field("Pages"), out var firstPage, out var lastPage))
            errors.Add($"Line {line}: Pages \"{Field("Pages")}\" is not a page number or a range such as 11-12");
        foreach (var required in new[] { "Title", "Composer" })
        {
            if (Field(required) == "")
                errors.Add($"Line {line}: {required} is blank");
        }

        if (errors.Count == errorCount)
            entries.Add(new SplitEntry(line, firstPage, lastPage, Field("Title"), Field("Author"), Field("Subject"), Field("Composer")));
    }

    if (entries.Count == 0 && errors.Count == 0)
        errors.Add("The file has no rows.");

    return entries;
}

static void Validate(List<SplitEntry> entries, int pdfPageCount, List<string> errors)
{
    foreach (var entry in entries)
    {
        if (entry.FirstPage < 1 || entry.LastPage < entry.FirstPage || entry.LastPage > pdfPageCount)
            errors.Add($"Line {entry.Line}: pages {entry.FirstPage}-{entry.LastPage} are not a valid range in a {pdfPageCount}-page PDF");
    }

    foreach (var group in entries.GroupBy(e => e.FileName, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        errors.Add($"Lines {string.Join(", ", group.Select(e => e.Line))}: all produce the filename \"{group.Key}\"");
}

static void WriteEntry(PdfDocument source, SplitEntry entry, string outputDirectory)
{
    using var document = new PdfDocument();
    document.Info.Title = entry.Title;
    document.Info.Author = entry.Author;
    document.Info.Subject = entry.Subject;
    for (var page = entry.FirstPage; page <= entry.LastPage; page++)
        document.AddPage(source.Pages[page - 1]);
    document.Save(Path.Combine(outputDirectory, entry.FileName));
}
