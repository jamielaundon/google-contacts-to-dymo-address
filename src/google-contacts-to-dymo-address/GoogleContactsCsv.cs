using System.Xml;
using CsvHelper;

namespace GoogleContactsToDymoAddress;

public static class GoogleContactsCsv
{
    private const string FirstName = "Given Name";
    private const string LastName = "Family Name";
    private const string FullName = "Name";
    private const string Address = "Address 1 - Formatted";

    private static readonly string[] RequiredColumns = [FullName, FirstName, LastName, Address];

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
            CheckHeaders(headers, path);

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
                    FirstName: Field(csv, FirstName, path),
                    LastName: Field(csv, LastName, path),
                    FullName: Field(csv, FullName, path),
                    Address: Field(csv, Address, path).TrimEnd());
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
                    $"Column:   {Address}");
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

    private static void CheckHeaders(string[] headers, string path)
    {
        var found = headers.Select(h => h.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = RequiredColumns.Where(c => !found.Contains(c)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        const int maxShown = 50;
        List<string> details =
        [
            $"File:     {path}",
            $"Missing:  {string.Join(", ", missing)}",
            $"Required: {string.Join(", ", RequiredColumns)}",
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
        else if (found.Contains("First Name") && found.Contains("Last Name"))
        {
            details.Add("This looks like a newer Google Contacts or an Outlook export, which uses column names "
                + "this program does not support.");
        }
        else if (headers.Length == 1 && headers[0].AsSpan().IndexOfAny(';', '\t') >= 0)
        {
            details.Add("The columns seem to be separated by semicolons or tabs. They must be separated by commas.");
        }
        throw new ConversionException("The input file does not have the columns this program needs.", details);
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
