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

    public void Save(string filename)
    {
        // An empty namespace stops the serializer adding xmlns attributes.
        var namespaces = new XmlSerializerNamespaces();
        namespaces.Add("", "");

        using var writer = new StreamWriter(filename);
        new XmlSerializer(typeof(DymoAddressBook)).Serialize(writer, this, namespaces);
    }
}
