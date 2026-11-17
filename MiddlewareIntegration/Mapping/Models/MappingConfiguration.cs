
namespace MiddlewareIntegration.Mapping.Models;

public class MappingConfiguration
{
    public string SourceSystem { get; set; } = "";

    public string MessageType { get; set; } = "";

    public string Direction { get; set; } = "";

    public List<FieldMapping> Fields { get; set; } = new();
}
