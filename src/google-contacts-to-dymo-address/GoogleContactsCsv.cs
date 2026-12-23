using CsvHelper;

namespace GoogleContactsToDymoAddress;

public static class GoogleContactsCsv
{
    public static List<GoogleContact> Read(string filename)
    {
        // Google always exports commas, so don't let CsvHelper guess the separator.
        using var csv = CsvReader.FromFile(filename, new CsvReaderOptions { Separator = ',' });

        var contacts = new List<GoogleContact>();
        while (csv.Read())
        {
            contacts.Add(new GoogleContact(
                FirstName: csv.GetString("Given Name"),
                LastName: csv.GetString("Family Name"),
                FullName: csv.GetString("Name"),
                Address: csv.GetString("Address 1 - Formatted")));
        }
        return contacts;
    }
}
