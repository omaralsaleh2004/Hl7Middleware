using System.Text.Json;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA11ToHl7Transformer : IJsonToHl7Transformer
{
    public string MessageType => "ADT^A11";

    public string Transform(JsonElement json)
    {
        var request = json.Deserialize<CancelVisitPayloadDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new ArgumentException("Invalid admission cancellation request.");

        ValidateCancellation(request);

        // A11 uses the ADT_A09 message structure in HL7 v2.5.1.
        var message = new ADT_A09();

        SetMessageHeader(message, request.MessageId);
        SetEventInformation(message, request);
        SetPatientIdentification(message, request);
        SetVisitInformation(message, request);

        var hl7 = new PipeParser().Encode(message);

        Console.WriteLine("ADT^A11 Message:");
        Console.WriteLine(hl7);

        return hl7;
    }

    private static void SetMessageHeader(
        ADT_A09 message,
        string messageId)
    {
        var msh = message.MSH;

        msh.FieldSeparator.Value = "|";
        msh.EncodingCharacters.Value = "^~\\&";

        msh.SendingApplication.NamespaceID.Value = "Middleware";
        msh.SendingFacility.NamespaceID.Value = "HospitalA";

        msh.ReceivingApplication.NamespaceID.Value = "System2";
        msh.ReceivingFacility.NamespaceID.Value = "HospitalB";

        msh.DateTimeOfMessage.Time.Value =
            DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        msh.MessageType.MessageCode.Value = "ADT";
        msh.MessageType.TriggerEvent.Value = "A11";
        msh.MessageType.MessageStructure.Value = "ADT_A09";

        msh.MessageControlID.Value = messageId;
        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    private static void SetEventInformation(
        ADT_A09 message,
        CancelVisitPayloadDto request)
    {
        message.EVN.EventTypeCode.Value = "A11";

        message.EVN.RecordedDateTime.Time.Value =
            request.CancelDate.ToString("yyyyMMddHHmmss");
    }

    private static void SetPatientIdentification(
        ADT_A09 message,
        CancelVisitPayloadDto request)
    {
        var pid = message.PID;

        pid.SetIDPID.Value = "1";

        // PID-3: Patient Identifier
        pid.GetPatientIdentifierList(0).IDNumber.Value =
            request.SourcePatientId;
    }

    private static void SetVisitInformation(
        ADT_A09 message,
        CancelVisitPayloadDto request)
    {
        // PV1-19: Visit Number
        message.PV1.VisitNumber.IDNumber.Value =
            request.VisitNumber;
    }

    private static void ValidateCancellation(
        CancelVisitPayloadDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(request.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(request.VisitNumber))
            throw new ArgumentException("Visit number is required.");

        if (request.CancelDate == default)
            throw new ArgumentException("Cancellation date is required.");
    }
}