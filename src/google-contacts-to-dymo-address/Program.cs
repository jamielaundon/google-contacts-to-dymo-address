using GoogleContactsToDymoAddress;

const string inputFilename = "google.csv";
const string outputFilename = "dymo.abx";

Console.WriteLine("Google Contacts to Dymo Address");
Console.WriteLine("-------------------------------");
Console.WriteLine();

var addressBook = new DymoAddressBook();
foreach (var contact in GoogleContactsCsv.Read(inputFilename))
{
    addressBook.Entries.Add(new DymoAddressEntry(contact));
}
addressBook.Save(outputFilename);

Console.WriteLine($"Exported {outputFilename}");

// Keep the window open long enough to read when launched by double-click.
Thread.Sleep(3000);
