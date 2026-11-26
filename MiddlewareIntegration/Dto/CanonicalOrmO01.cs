
using MiddlewareIntegration.Dto;

namespace MiddlewareIntegration.CanonicalModels.ORM;

public class CanonicalOrmO01
{
    public string MessageId { get; set; } = "";

    public string SourceOrderId { get; set; } = "";

    public string SourcePatientId { get; set; } = "";

    public string VisitNumber { get; set; } = "";

    public string OrderControl { get; set; } = "NW";
    public string? OrderingDoctorExternalId { get; set; }

    public DateTime OrderDate { get; set; }

    public OrderPriority Priority { get; set; }

    public List<CanonicalOrmOrderDetail> OrderDetails { get; set; }
        = new();
}
