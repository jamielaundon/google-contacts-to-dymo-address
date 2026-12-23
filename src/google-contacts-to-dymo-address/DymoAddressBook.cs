using System.Xml.Serialization;

namespace GoogleContactsToDymoAddress;

[XmlRoot("AddressBook")]
public class DymoAddressBook
{
    [XmlElement("AddressEntry")]
    public List<DymoAddressEntry> Entries { get; set; } = [];

    // Attributes Dymo Label requires on the root element.
    [XmlAttribute]
    public string Version { get; set; } = "8.0";

    [XmlAttribute]
    public string DefaultPermutation { get; set; } = "true";

    [XmlAttribute]
    public string Format { get; set; } = "Native";

    /// <exception cref="ConversionException">The file can't be written.</exception>
    public void Save(string filename)
    {
        // An empty namespace stops the serializer adding xmlns attributes.
        var namespaces = new XmlSerializerNamespaces();
        namespaces.Add("", "");

        // Build the whole file in memory first, so a failure can't leave a partial address book behind.
        using var buffer = new MemoryStream();
        using (var writer = new StreamWriter(buffer, leaveOpen: true))
        {
            new XmlSerializer(typeof(DymoAddressBook)).Serialize(writer, this, namespaces);
        }

        try
        {
            File.WriteAllBytes(filename, buffer.ToArray());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ConversionException("The address book could not be saved.",
                $"File:   {Path.GetFullPath(filename)}",
                $"Reason: {e.Message}",
                "Check that the folder exists and you can write to it, and that the file isn't open in another program.");
        }
    }
}
