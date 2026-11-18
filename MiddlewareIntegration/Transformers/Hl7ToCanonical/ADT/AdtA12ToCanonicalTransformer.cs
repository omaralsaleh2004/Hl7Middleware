using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.HL7ToCanonical.ADT;

public class AdtA12ToCanonicalTransformer
    : Hl7ToCanonicalTransformer<CanonicalAdtA12>
{
    public override string MessageType => "ADT^A12";

    public override CanonicalAdtA12 TransformToCanonical(
        string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A12 adt)
        {
            throw new ArgumentException(
                "Invalid message structure for ADT^A12.");
        }

        // 2. Extract message ID
        var messageId = adt.MSH.MessageControlID.Value;

        // 3. Extract patient ID
        var sourcePatientId =
            adt.PID.GetPatientIdentifierList(0).IDNumber.Value;

        if (string.IsNullOrWhiteSpace(sourcePatientId))
        {
            throw new ArgumentException("Patient ID is required.");
        }

        // 4. Extract visit number
        var visitNumber = adt.PV1.VisitNumber.IDNumber.Value;

        if (string.IsNullOrWhiteSpace(visitNumber))
        {
            throw new ArgumentException("Visit number is required.");
        }

        // 5. Extract cancellation date
        var cancelDateText =
            adt.EVN.RecordedDateTime.Time.Value;

        if (!DateTime.TryParseExact(
                cancelDateText,
                "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var cancelDate))
        {
            throw new ArgumentException("Invalid cancellation date.");
        }

        // 6. Build canonical model
        return new CanonicalAdtA12
        {
            MessageId = messageId ?? "",
            SourcePatientId = sourcePatientId,
            VisitNumber = visitNumber,
            CancelDate = cancelDate
        };
    }
}