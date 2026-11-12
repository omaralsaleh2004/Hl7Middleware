using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Globalization;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.Hl7ToJson.ADT;

public class AdtA13ToJsonTransformer : IHl7ToJsonTransformer
{
    public string MessageType => "ADT^A13";

    public JsonElement Transform(string hl7Message)
    {
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A01 adt)
            throw new InvalidOperationException(
                "Invalid ADT A13 message structure.");

        var messageId = adt.MSH.MessageControlID.Value;

        var sourcePatientId =
            adt.PID.GetPatientIdentifierList(0).IDNumber.Value;

        var visitNumber =
            adt.PV1.VisitNumber.IDNumber.Value;

        var cancelDateValue =
            adt.EVN.RecordedDateTime.Time.Value;

        if (!DateTime.TryParseExact(
            cancelDateValue,
            "yyyyMMddHHmmss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var cancelDate))
        {
            throw new InvalidOperationException(
                "Invalid A13 cancellation date.");
        }

        var request = new CancelVisitMessageDto
        {
            MessageType = "ADT^A13",
            Payload = new CancelVisitPayloadDto
            {
                MessageId = messageId,
                SourcePatientId = sourcePatientId,
                VisitNumber = visitNumber,
                CancelDate = cancelDate
            }
        };

        return JsonSerializer.SerializeToElement(
            request,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }
}