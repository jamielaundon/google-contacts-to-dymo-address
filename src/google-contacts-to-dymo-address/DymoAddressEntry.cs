namespace GoogleContactsToDymoAddress;

public class DymoAddressEntry
{
    public string AddressData { get; set; } = "";
    public DymoName Name { get; set; } = new();

    // Required by XmlSerializer.
    public DymoAddressEntry()
    {
    }

    public DymoAddressEntry(GoogleContact contact)
    {
        // The label text is the name followed by the address.
        AddressData = contact.FullName + Environment.NewLine + contact.Address + Environment.NewLine;
        Name = new DymoName
        {
            FirstName = contact.FirstName,
            LastName = contact.LastName,
            FileAs = contact.FullName,
        };
    }
}
