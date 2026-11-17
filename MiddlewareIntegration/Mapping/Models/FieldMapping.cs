
namespace MiddlewareIntegration.Mapping.Models;

public class FieldMapping
{
    // JSON property path
    // Example: patient.given_name
    public string SourceField { get; set; } = "";

    // Canonical model property
    // Example: FirstName
    public string DestinationField { get; set; } = "";
}
