
using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.HL7ToCanonical.ADT;

public class AdtA03ToCanonicalTransformer
    : Hl7ToCanonicalTransformer<CanonicalAdtA03>
{
    public override string MessageType => "ADT^A03";

    public override CanonicalAdtA03 TransformToCanonical(
        string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A03 adt)
        {
            throw new ArgumentException(
                "Invalid ADT^A03 message.");
        }

        // 2. Extract patient ID
        var sourcePatientId =
            adt.PID.GetPatientIdentifierList(0)?.IDNumber?.Value;

        if (string.IsNullOrWhiteSpace(sourcePatientId))
        {
            throw new ArgumentException(
                "Patient ID is required.");
        }

        // 3. Extract visit number
        var visitNumber =
            adt.PV1.VisitNumber?.IDNumber?.Value;

        if (string.IsNullOrWhiteSpace(visitNumber))
        {
            throw new ArgumentException(
                "Visit number is required.");
        }

        // 4. Extract discharge date (EVN-2)
        var dischargeDateValue =
            adt.EVN.RecordedDateTime?.Time?.Value;

        var dischargeDate = ParseDischargeDate(
            dischargeDateValue)
            ?? throw new ArgumentException(
                "Discharge date is required or has an invalid format.");

        // 5. Build canonical model
        return new CanonicalAdtA03
        {
            MessageId =
                adt.MSH.MessageControlID.Value ?? "",

            SourcePatientId = sourcePatientId,

            VisitNumber = visitNumber,

            DischargeDate = dischargeDate
        };
    }

    private static DateTime? ParseDischargeDate(string? value)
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
