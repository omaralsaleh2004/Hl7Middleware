
using System.Globalization;
using System.Text.Json;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.ADT;

public class AdtA03ToJsonTransformer : IHl7ToJsonTransformer
{
    public string MessageType => "ADT^A03";

    public JsonElement Transform(string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A03 adt)
            throw new ArgumentException("Invalid ADT^A03 message.");

        // 2. Extract Message ID
        var messageId = adt.MSH.MessageControlID.Value;

        // 3. Extract Patient ID
        var sourcePatientId =
            adt.PID.GetPatientIdentifierList(0)?.IDNumber?.Value;

        if (string.IsNullOrWhiteSpace(sourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        // 4. Extract Visit Number
        var visitNumber = adt.PV1.VisitNumber?.IDNumber?.Value;

        if (string.IsNullOrWhiteSpace(visitNumber))
            throw new ArgumentException("Visit number is required.");

        // 5. Extract Discharge Date (EVN-2)
        var dischargeDateValue =
            adt.EVN.RecordedDateTime?.Time?.Value;

        if (string.IsNullOrWhiteSpace(dischargeDateValue))
            throw new ArgumentException("Discharge date is required.");

        var formats = new[]
        {
            "yyyyMMddHHmmss",
            "yyyyMMddHHmm",
            "yyyyMMdd"
        };

        if (!DateTime.TryParseExact(
            dischargeDateValue,
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var dischargeDate))
        {
            throw new ArgumentException("Invalid discharge date format.");
        }

        // 6. Create JSON DTO
        var response = new DischargePatientMessageDto
        {
            MessageType = "ADT^A03",
            Payload = new DischargePatientPayloadDto
            {
                MessageId = messageId ?? string.Empty,
                SourcePatientId = sourcePatientId,
                VisitNumber = visitNumber,
                DischargeDate = dischargeDate
            }
        };

        // 7. Convert DTO to JsonElement
        var json = JsonSerializer.SerializeToElement(
            response,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Console.WriteLine("Discharge JSON: " + json);

        return json;
    }
}
