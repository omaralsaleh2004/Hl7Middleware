
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Globalization;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.Hl7ToJson.ADT;

public class AdtA12ToJsonTransformer : IHl7ToJsonTransformer
{
    public string MessageType => "ADT^A12";

    public JsonElement Transform(string hl7Message)
    {
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A12 adt)
            throw new ArgumentException(
                "Invalid message structure for ADT^A12.");

        // 1. Extract message ID.
        var messageId = adt.MSH.MessageControlID.Value;

        // 2. Extract patient ID.
        var sourcePatientId =
            adt.PID.GetPatientIdentifierList(0).IDNumber.Value;

        // 3. Extract visit number.
        var visitNumber = adt.PV1.VisitNumber.IDNumber.Value;

        // 4. Extract cancellation date.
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

        // 5. Create JSON request.
        var request = new CancelVisitMessageDto
        {
            MessageType = "ADT^A12",
            Payload = new CancelVisitPayloadDto
            {
                MessageId = messageId,
                SourcePatientId = sourcePatientId,
                VisitNumber = visitNumber,
                CancelDate = cancelDate
            }
        };

        // 6. Convert request into JsonElement.
        var json = JsonSerializer.SerializeToElement(
            request,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        return json;
    }
}
