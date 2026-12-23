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
        // The label text is the name, if there is one, followed by the address.
        var nameLine = string.IsNullOrWhiteSpace(contact.FullName) ? "" : contact.FullName + Environment.NewLine;
        AddressData = nameLine + contact.Address + Environment.NewLine;
        Name = new DymoName
        {
            FirstName = contact.FirstName,
            LastName = contact.LastName,
            FileAs = contact.FullName,
        };
    }
}
