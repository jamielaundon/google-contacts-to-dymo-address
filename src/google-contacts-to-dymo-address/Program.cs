using System.Text;
using GoogleContactsToDymoAddress;

const string defaultInput = "google.csv";
const string defaultOutput = "dymo.abx";

const int success = 0;
const int failed = 1;
const int badUsage = 2;

// Show names in any alphabet. Redirected output keeps the encoding the other program expects.
var originalEncoding = Console.OutputEncoding;
if (!Console.IsOutputRedirected && !Console.IsErrorRedirected)
{
    Console.OutputEncoding = Encoding.UTF8;
}

Console.WriteLine("Google Contacts to Dymo Address");
Console.WriteLine("-------------------------------");
Console.WriteLine();

var exitCode = Run();
ConsoleWindow.WaitIfClosing();
if (!Console.IsOutputRedirected && !Console.IsErrorRedirected)
{
    Console.OutputEncoding = originalEncoding;
}
return exitCode;

int Run()
{
    if (args is ["-h" or "--help" or "/?"])
    {
        ShowHelp(Console.Out);
        return success;
    }
    if (args.Length > 2)
    {
        Console.Error.WriteLine($"Expected at most 2 arguments but got {args.Length}. Put quotes around paths that contain spaces.");
        Console.Error.WriteLine();
        ShowHelp(Console.Error);
        return badUsage;
    }
    if (args.Length == 0 && !File.Exists(defaultInput))
    {
        Console.Error.WriteLine($"No input file was given, and there is no {defaultInput} in {Environment.CurrentDirectory}");
        Console.Error.WriteLine();
        ShowHelp(Console.Error);
        return badUsage;
    }
    if (args.Any(string.IsNullOrWhiteSpace))
    {
        Console.Error.WriteLine("A file name can't be blank.");
        Console.Error.WriteLine();
        ShowHelp(Console.Error);
        return badUsage;
    }

    try
    {
        var input = args.Length > 0 ? args[0] : defaultInput;
        var output = args.Length > 1 ? args[1] : Path.Combine(Path.GetDirectoryName(input) ?? "", defaultOutput);
        Convert(input, output);
        return success;
    }
    catch (ConversionException e)
    {
        Console.Error.WriteLine($"Error: {e.Message}");
        foreach (var detail in e.Details)
        {
            Console.Error.WriteLine($"  {detail}");
        }
    }
    catch (Exception e)
    {
        Console.Error.WriteLine("Error: Something unexpected went wrong. Please report it, including the details below, at");
        Console.Error.WriteLine("  https://github.com/jamielaundon/google-contacts-to-dymo-address/issues");
        Console.Error.WriteLine();
        Console.Error.WriteLine(e);
    }
    Console.Error.WriteLine();
    Console.Error.WriteLine("No address book was saved.");
    return failed;
}

static void Convert(string input, string output)
{
    if (string.Equals(Path.GetFullPath(input), Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase))
    {
        throw new ConversionException("The input and output are the same file, so your contacts would be overwritten.",
            $"File: {Path.GetFullPath(input)}");
    }

    var addressBook = new DymoAddressBook();
    foreach (var contact in GoogleContactsCsv.Read(input, warning => Console.Error.WriteLine($"Warning: {warning}")))
    {
        addressBook.Entries.Add(new DymoAddressEntry(contact));
    }
    addressBook.Save(output);

    Console.WriteLine($"Exported {addressBook.Entries.Count} contact(s) to {output}");
}

static void ShowHelp(TextWriter writer) => writer.WriteLine($"""
    Converts a Google Contacts CSV export to a Dymo Label address book.

    Usage:
      google-contacts-to-dymo-address [input.csv] [output.abx]

      input.csv   Contacts exported as Google CSV. Default: {defaultInput} in the current folder.
      output.abx  Address book to create, replacing any existing file.
                  Default: {defaultOutput} in the same folder as the input.

    Examples:
      google-contacts-to-dymo-address
      google-contacts-to-dymo-address contacts.csv
      google-contacts-to-dymo-address "C:\My Files\contacts.csv" "C:\My Files\labels.abx"
    """);
