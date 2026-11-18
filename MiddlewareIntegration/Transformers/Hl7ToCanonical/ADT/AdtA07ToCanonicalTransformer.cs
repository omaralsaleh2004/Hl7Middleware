
using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.HL7ToCanonical.ADT;

public class AdtA07ToCanonicalTransformer
    : Hl7ToCanonicalTransformer<CanonicalAdtA07>
{
    public override string MessageType => "ADT^A07";

    public override CanonicalAdtA07 TransformToCanonical(
        string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        Console.WriteLine(
    $"Parsed HL7 structure: {parsedMessage.GetType().FullName}");
        // NHapi uses ADT_A01 for A07 in this version.
        // NHapi uses ADT_A06 for A07 in this version.
        if (parsedMessage is not ADT_A06 adt)
        {
            throw new ArgumentException(
                "Invalid message structure for ADT^A07.");
        }

        // 2. Extract patient ID
        var sourcePatientId =
            adt.PID.GetPatientIdentifierList(0)?.IDNumber?.Value;

        if (string.IsNullOrWhiteSpace(sourcePatientId))
        {
            throw new ArgumentException("Patient ID is required.");
        }

        // 3. Extract visit number
        var visitNumber =
            adt.PV1.VisitNumber?.IDNumber?.Value;

        if (string.IsNullOrWhiteSpace(visitNumber))
        {
            throw new ArgumentException("Visit number is required.");
        }

        // 4. Extract change date (EVN-2)
        var changeDateText =
            adt.EVN.RecordedDateTime?.Time?.Value;

        var changeDate = ParseChangeDate(changeDateText)
            ?? throw new ArgumentException(
                "Change date is required or has an invalid format.");

        // 5. Extract new outpatient location (PV1-3)
        var location = adt.PV1.AssignedPatientLocation;

        var departmentCode =
            location?.PointOfCare?.Value ?? "";

        var roomNumber =
            location?.Room?.Value;

        var bedNumber =
            location?.Bed?.Value;

        // 6. Build canonical model
        return new CanonicalAdtA07
        {
            MessageId = adt.MSH.MessageControlID.Value ?? "",
            SourcePatientId = sourcePatientId,
            VisitNumber = visitNumber,
            ChangeDate = changeDate,
            DepartmentCode = departmentCode,
            RoomNumber = roomNumber,
            BedNumber = bedNumber
        };
    }

    private static DateTime? ParseChangeDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return DateTime.TryParseExact(
            value,
            "yyyyMMddHHmmss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date)
                ? date
                : null;
    }
}
