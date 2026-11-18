
using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.HL7ToCanonical.ADT;

public class AdtA02ToCanonicalTransformer
    : Hl7ToCanonicalTransformer<CanonicalAdtA02>
{
    public override string MessageType => "ADT^A02";

    public override CanonicalAdtA02 TransformToCanonical(
        string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A02 adt)
        {
            throw new ArgumentException(
                "Expected ADT_A02 message.");
        }

        // 2. Extract patient ID
        var pid = adt.PID;

        var sourcePatientId =
            pid.GetPatientIdentifierList(0)?.IDNumber?.Value ?? "";

        if (string.IsNullOrWhiteSpace(sourcePatientId))
        {
            throw new ArgumentException("Patient ID is required.");
        }

        // 3. Extract transfer information
        var pv1 = adt.PV1;

        // PV1-3: New assigned patient location
        var location = pv1.AssignedPatientLocation;

        var departmentCode =
            location?.PointOfCare?.Value ?? "";

        var roomNumber =
            location?.Room?.Value;

        var bedNumber =
            location?.Bed?.Value;

        // PV1-19: Visit number
        var visitNumber =
            pv1.VisitNumber?.IDNumber?.Value ?? "";

        if (string.IsNullOrWhiteSpace(visitNumber))
        {
            throw new ArgumentException(
                "Visit number is required.");
        }

        // EVN-2: Transfer date/time
        var transferDate = ParseTransferDate(
            adt.EVN.RecordedDateTime?.Time?.Value)
            ?? throw new ArgumentException(
                "Transfer date is required or has an invalid format.");

        // 4. Build canonical model
        return new CanonicalAdtA02
        {
            MessageId = adt.MSH.MessageControlID.Value ?? "",
            SourcePatientId = sourcePatientId,
            VisitNumber = visitNumber,
            TransferDate = transferDate,
            DepartmentCode = departmentCode,
            RoomNumber = roomNumber,
            BedNumber = bedNumber
        };
    }

    private static DateTime? ParseTransferDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var formats = new[]
        {
            "yyyyMMddHHmmss",
            "yyyyMMddHHmm",
            "yyyyMMdd"
        };

        return DateTime.TryParseExact(
            value,
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date)
                ? date
                : null;
    }
}
