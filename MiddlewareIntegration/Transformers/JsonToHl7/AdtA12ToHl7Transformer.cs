
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Model;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Globalization;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA12ToHl7Transformer : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A12";

    public string Transform(JsonElement payload)
    {
        var request = payload.Deserialize<CancelVisitPayloadDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        if (request == null)
            throw new InvalidOperationException(
                "Invalid ADT A12 payload.");

        ValidateCancellation(request);

        // 1. Create ADT_A09 message.
        var adt = new ADT_A12();

        // 2. Populate MSH.
        adt.MSH.SendingApplication.NamespaceID.Value = "Middleware";
        adt.MSH.SendingFacility.NamespaceID.Value = "Integration";

        adt.MSH.ReceivingApplication.NamespaceID.Value = "System2";
        adt.MSH.ReceivingFacility.NamespaceID.Value = "HL7";

        adt.MSH.MessageType.MessageCode.Value = "ADT";
        adt.MSH.MessageType.TriggerEvent.Value = "A12";
        adt.MSH.MessageType.MessageStructure.Value = "ADT_A12";

        adt.MSH.MessageControlID.Value = request.MessageId;
        adt.MSH.ProcessingID.ProcessingID.Value = "P";
        adt.MSH.VersionID.VersionID.Value = "2.5.1";

        // 3. Populate EVN.
        adt.EVN.EventTypeCode.Value = "A12";
        adt.EVN.RecordedDateTime.Time.Value =
            request.CancelDate.ToString(
                "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture);

        // 4. Populate PID.
        adt.PID.GetPatientIdentifierList(0).IDNumber.Value =
            request.SourcePatientId;

        // 5. Populate PV1.
        adt.PV1.PatientClass.Value = "I";

        adt.PV1.VisitNumber.IDNumber.Value =
            request.VisitNumber;

        // 6. Encode HL7 message.
        var parser = new PipeParser();

        return parser.Encode(adt);
    }

    private static void ValidateCancellation(
        CancelVisitPayloadDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MessageId))
            throw new InvalidOperationException(
                "Message ID is required.");

        if (string.IsNullOrWhiteSpace(request.SourcePatientId))
            throw new InvalidOperationException(
                "Patient ID is required.");

        if (string.IsNullOrWhiteSpace(request.VisitNumber))
            throw new InvalidOperationException(
                "Visit number is required.");

        if (request.CancelDate == default)
            throw new InvalidOperationException(
                "Cancellation date is required.");
    }
}
