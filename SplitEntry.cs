using System.Globalization;
using System.Text.RegularExpressions;

namespace SplitPdfs;

/// <summary>One row of the CSV: a piece to extract. Page numbers are 1-based and inclusive.</summary>
internal sealed partial record SplitEntry(
    long Line, int FirstPage, int LastPage, string Title, string Author, string Subject, string Composer)
{
    // Listed explicitly so that names are valid on Windows whatever platform the app runs on.
    private const string InvalidFileNameChars = "<>:\"/\\|?*";

    public int PageCount => LastPage - FirstPage + 1;

    public string FileName => $"{RemoveInvalidChars(Composer)} - {RemoveInvalidChars(Title)}.pdf";

    /// <summary>Parses a page range such as "11-12", or a single page such as "9".</summary>
    public static bool TryParsePages(string text, out int firstPage, out int lastPage)
    {
        lastPage = 0;
        var match = PagesPattern().Match(text);
        if (!TryParseInt(match.Groups["first"].Value, out firstPage))
            return false;

        if (match.Groups["last"].Success)
            return TryParseInt(match.Groups["last"].Value, out lastPage);

        lastPage = firstPage;
        return true;
    }

    private static string RemoveInvalidChars(string text) =>
        string.Concat(text.Where(c => !char.IsControl(c) && !InvalidFileNameChars.Contains(c))).Trim();

    private static bool TryParseInt(string text, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);

    [GeneratedRegex(@"^\s*(?<first>[0-9]+)\s*(-\s*(?<last>[0-9]+)\s*)?$")]
    private static partial Regex PagesPattern();
}
