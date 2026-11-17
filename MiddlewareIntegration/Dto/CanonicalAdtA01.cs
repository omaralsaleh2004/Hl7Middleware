
using MiddlewareIntegration.Dto;

namespace MiddlewareIntegration.CanonicalModels.ADT;

public class CanonicalAdtA01
{
    public string MessageId { get; set; } = "";

    public string SourcePatientId { get; set; } = "";

    public PatientClass PatientClass { get; set; }

    public string DepartmentCode { get; set; } = "";

    public string? RoomNumber { get; set; }

    public string? BedNumber { get; set; }

    public string? DoctorExternalId { get; set; }

    public string VisitNumber { get; set; } = "";

    public DateTime AdmissionDate { get; set; }
}
