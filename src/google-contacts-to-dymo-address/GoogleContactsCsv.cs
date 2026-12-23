using System.Xml;
using CsvHelper;

namespace GoogleContactsToDymoAddress;

public static class GoogleContactsCsv
{
    private const string FirstAddress = "Address 1 - Formatted";

    /// <summary>The columns of one version of Google's export. The full name is its parts joined with spaces.</summary>
    private sealed record Layout(string FirstName, string LastName, string[] FullNameParts, string[] Required);

    private static readonly Layout OldLayout = new("Given Name", "Family Name", ["Name"],
        ["Name", "Given Name", "Family Name", FirstAddress]);

    // Current exports have no column for the whole name.
    private static readonly Layout NewLayout = new("First Name", "Last Name",
        ["Name Prefix", "First Name", "Middle Name", "Last Name", "Name Suffix"],
        ["First Name", "Last Name", FirstAddress]);

    /// <summary>Reads the contacts. Problems that don't stop the conversion are passed to <paramref name="warn"/>.</summary>
    /// <exception cref="ConversionException">The file can't be opened or isn't a usable contacts export.</exception>
    public static List<GoogleContact> Read(string filename, Action<string> warn)
    {
        var path = Path.GetFullPath(filename);
        if (Directory.Exists(path))
        {
            throw new ConversionException("The input is a folder, not a CSV file.", $"Folder: {path}");
        }

        try
        {
            using var file = File.OpenRead(path);
            if (file.Length == 0)
            {
                throw new ConversionException("The input file is empty.", $"File: {path}");
            }
            return Parse(file, path, warn);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new ConversionException("The input file could not be found.",
                $"Looked for: {path}",
                "Check the name and folder, and put quotes around a path that contains spaces.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ConversionException("The input file could not be read.",
                $"File:   {path}",
                $"Reason: {e.Message}",
                "If it is open in another program such as Excel, close it and try again.");
        }
    }

    private static List<GoogleContact> Parse(Stream file, string path, Action<string> warn)
    {
        CsvMalformedRecord? unclosedQuote = null;
        var options = new CsvReaderOptions
        {
            Separator = ',', // Google always exports commas, so don't let CsvHelper guess.
            TrackLineNumbers = true,
            OnMalformedRecord = record =>
            {
                if (record.Reason == CsvMalformedReason.UnterminatedQuote)
                {
                    unclosedQuote = record;
                }
                else
                {
                    warn($"Line {record.LineNumber}: misplaced quote mark, so check this contact in the output. "
                        + $"Text: {Preview(record.RawRecord)}");
                }
            },
        };

        try
        {
            using var csv = CsvReader.Create(file, options);
            csv.ReadHeader();
            ThrowIfUnclosedQuote();
            string[] headers = [.. csv.Headers];
            if (headers.Length == 0)
            {
                throw new ConversionException("The input file contains only blank lines.", $"File: {path}");
            }
            var layout = FindLayout(headers, path);
            string[] fullNameColumns = [.. layout.FullNameParts.Where(c => HasColumn(headers, c))];
            string[] addressColumns = [.. Enumerable.Range(1, headers.Length)
                .Select(n => $"Address {n} - Formatted")
                .TakeWhile(c => HasColumn(headers, c))];

            var contacts = new List<GoogleContact>();
            var skipped = 0;
            while (csv.Read())
            {
                ThrowIfUnclosedQuote();
                if (csv.FieldCount < headers.Length)
                {
                    warn($"Line {csv.LineNumber}: only {csv.FieldCount} of {headers.Length} columns are present; "
                        + "the missing ones are treated as blank.");
                }

                var contact = new GoogleContact(
                    FirstName: Field(csv, layout.FirstName, path),
                    LastName: Field(csv, layout.LastName, path),
                    FullName: string.Join(' ', fullNameColumns.Select(c => Field(csv, c, path)).Where(p => p.Length > 0)),
                    // Use the first address that is filled in.
                    Address: addressColumns.Select(c => Field(csv, c, path).TrimEnd()).FirstOrDefault(a => a.Length > 0, ""));
                if (contact.Address.Length == 0)
                {
                    var name = string.IsNullOrWhiteSpace(contact.FullName) ? "a contact with no name" : Preview(contact.FullName);
                    warn($"Line {csv.LineNumber}: skipped {name}, because there is no address.");
                    skipped++;
                    continue;
                }
                contacts.Add(contact);
            }

            if (contacts.Count == 0 && skipped > 0)
            {
                throw new ConversionException("None of the contacts in the input file have an address.",
                    $"File:     {path}",
                    $"Contacts: {skipped}",
                    $"Checked:  {string.Join(", ", addressColumns)}");
            }

            if (contacts.Count == 0)
            {
                throw new ConversionException("The input file has column headings but no contacts.",
                    $"File: {path}",
                    "Check that the group you exported from Google Contacts has contacts in it.");
            }
            return contacts;
        }
        catch (CsvFormatException e)
        {
            throw new ConversionException("The input file is not valid CSV.",
                $"File:   {path}",
                $"Record: {e.RecordNumber} (the headings are record 1)",
                $"Line:   {e.LineNumber}",
                $"Byte:   {e.ByteOffset}",
                $"Reason: {e.Message}");
        }

        // An unclosed quote swallows the rest of the file, so contacts would silently go missing.
        void ThrowIfUnclosedQuote()
        {
            if (unclosedQuote is { } record)
            {
                throw new ConversionException("The input file has an opening quote mark (\") that is never closed.",
                    $"File:   {path}",
                    $"Record: {record.RecordNumber} (the headings are record 1), starting on line {record.LineNumber}",
                    $"Byte:   {record.ByteOffset}",
                    $"Text:   {Preview(record.RawRecord)}",
                    "Everything after that quote would be read as one field. The file may be cut short: try exporting it again.");
            }
        }
    }

    private static bool HasColumn(string[] headers, string column) =>
        headers.Any(h => h.Trim().Equals(column, StringComparison.OrdinalIgnoreCase));

    private static Layout FindLayout(string[] headers, string path)
    {
        foreach (var layout in (Layout[])[NewLayout, OldLayout])
        {
            if (layout.Required.All(c => HasColumn(headers, c)))
            {
                return layout;
            }
        }

        const int maxShown = 50;
        List<string> details =
        [
            $"File:     {path}",
            $"Current Google exports need: {Describe(NewLayout)}",
            $"Older Google exports need:   {Describe(OldLayout)}",
            $"Found {headers.Length} column(s) on the first line:",
            .. headers.Take(maxShown).Select((h, i) => $"  {i + 1}. {Preview(h)}"),
        ];
        if (headers.Length > maxShown)
        {
            details.Add($"  ... and {headers.Length - maxShown} more");
        }

        if (headers[0].StartsWith("PK\u0003\u0004", StringComparison.Ordinal))
        {
            details.Add("This looks like an Excel or zip file. Export from Google Contacts as Google CSV instead.");
        }
        else if (HasColumn(headers, "Home Street") || HasColumn(headers, "Business Street"))
        {
            details.Add("This looks like an Outlook CSV file. Export from Google Contacts as Google CSV instead.");
        }
        else if (headers.Length == 1 && headers[0].AsSpan().IndexOfAny(';', '\t') >= 0)
        {
            details.Add("The columns seem to be separated by semicolons or tabs. They must be separated by commas.");
        }
        throw new ConversionException("The input file does not have the columns this program needs.", details);

        string Describe(Layout layout) => string.Join(", ",
            layout.Required.Select(c => HasColumn(headers, c) ? c : $"{c} (missing)"));
    }

    private static string Field(CsvReader csv, string column, string path)
    {
        var value = csv.GetString(column);
        for (var i = 0; i < value.Length; i++)
        {
            if (XmlConvert.IsXmlChar(value[i]))
            {
                continue;
            }
            if (i + 1 < value.Length && XmlConvert.IsXmlSurrogatePair(value[i + 1], value[i]))
            {
                i++;
                continue;
            }
            throw new ConversionException("A contact contains a character that can't be stored in a Dymo address book.",
                $"File:      {path}",
                $"Contact:   starts on line {csv.LineNumber}",
                $"Column:    {column}",
                $"Character: U+{(int)value[i]:X4}, at position {i + 1}",
                $"Text:      {Preview(value)}",
                "Remove the character from the contact and try again.");
        }
        return value;
    }

    /// <summary>Makes text safe to show on one console line.</summary>
    private static string Preview(string text)
    {
        const int maxLength = 100;
        var shown = text.Length > maxLength ? text[..maxLength] + "..." : text;
        shown = shown.Replace("\r\n", " | ").Replace("\n", " | ").Replace("\r", " | ");
        return string.Concat(shown.Select(c => char.IsControl(c) ? '?' : c));
    }
}
