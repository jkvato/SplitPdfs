# SplitPdfs

A .NET console app that splits any PDF into smaller PDFs, using a CSV file that says which pages go into each one. It also fills in each new PDF's title, author and subject.

SplitHymnsPdf and SplitNewHymnsPdf are separate projects, each written for one particular hymnal. This one works with any PDF.

## Running it

You need the .NET 11 SDK. From this folder:

```
dotnet run -- <pdf> <csv> [outputFolder]
```

Put quotes around paths that contain spaces.

If you leave out the output folder, the new PDFs go into a folder next to the original PDF, with the same name. For example, `C:\Music\Preludes.pdf` is split into `C:\Music\Preludes\`.

Existing files with the same name are overwritten. Nothing is ever deleted, so if you change a title, remove the old PDF yourself.

### Trying the example

`Data` contains a scan of Chopin's Preludes, Op. 28, and a CSV that splits it into 22 files. Either press F5 in Visual Studio, or run this from the project folder:

```
dotnet run
```

The results go into a subfolder of `Data`, which Git ignores.

## The CSV file

The first row must contain these column names. They can be in any order, and other columns are ignored.

| Column | Required | Used for |
|---|---|---|
| `Pages` | Yes | Pages to include: a range such as `11-12`, or a single page such as `9` |
| `Title` | Yes | Title field, and the filename |
| `Author` | May be blank | Author field |
| `Subject` | May be blank | Subject field |
| `Composer` | Yes | The filename |

For example:

```
Pages,Title,Author,Subject,Composer
9-9,"Prelude Op. 28, No. 1","Chopin, Frédéric","Piano Solo, Prelude",Chopin
```

- Values that contain commas need double quotes around them. Excel adds these automatically.
- Page numbers count from the start of the PDF. They are often different from the numbers printed on the pages. In the example, PDF page 9 is printed as page 3.
- Pages can be skipped, and the same page can be used in more than one row.

### Saving from Excel

- Save as **CSV UTF-8 (Comma delimited)**. The plain CSV format damages accented letters such as those in "Frédéric", so the app rejects it if it contains any.
- Excel may turn a range such as `11-12` into a date. To prevent this, format the `Pages` column as Text before typing in it.

## Filenames

Files are named `Composer - Title.pdf`, for example `Chopin - Prelude Op. 28, No. 1.pdf`. Characters that Windows does not allow in filenames, such as `?` and `/`, are removed from the filename but kept in the Title field.

## Error handling

The app checks the whole CSV before writing anything. It lists all the problems it finds, writes nothing and returns a non-zero exit code if:

- a column is missing, or the file has no rows
- a page range is badly formatted, backward or outside the PDF
- a title or composer is blank
- two rows would produce the same filename
- the file is not UTF-8

It can't tell whether the page numbers are the right ones for each piece, so check the results.

| Exit code | Meaning |
|---|---|
| 0 | Success |
| 1 | A problem with the files |
| 2 | Wrong number of parameters |

## Code

| File | Purpose |
|---|---|
| `Program.cs` | Reads and checks the CSV, and writes the PDFs |
| `SplitEntry.cs` | Holds one CSV row, parses its pages and builds its filename |
| `Properties\launchSettings.json` | Runs the example when no parameters are given |

## Dependencies

| Package | Notes |
|---|---|
| PDFsharp | **Keep at 6.2.4.** This is the last stable version under the MIT license. Versions 6.5 and later are AGPL-3.0, and 6.5.1 failed at runtime without a license. |
| CsvHelper | Version 34 has a different API from older versions, so many online examples won't compile. |
| System.Security.Cryptography.Pkcs | Not used directly. It replaces an older version, required by PDFsharp, that has known vulnerabilities. |
