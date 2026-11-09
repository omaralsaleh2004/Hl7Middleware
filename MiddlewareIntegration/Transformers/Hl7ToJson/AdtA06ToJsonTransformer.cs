using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Globalization;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.Hl7ToJson.ADT;

public class AdtA06ToJsonTransformer : IHl7ToJsonTransformer
{
    public string MessageType => "ADT^A06";

    public JsonElement Transform(string hl7Message)
    {
        // 1. Parse HL7 message.
        var parser = new PipeParser();

        var parsedMessage = parser.Parse(hl7Message);

        // 2. Validate message structure.
        if (parsedMessage is not ADT_A06 adt)
            throw new ArgumentException(
                "Invalid message structure for ADT^A06.");

        // 3. Extract Message ID.
        var messageId = adt.MSH.MessageControlID.Value;

        // 4. Extract patient ID.
        var sourcePatientId =
            adt.PID.GetPatientIdentifierList(0).IDNumber.Value;

        // 5. Extract visit number.
        var visitNumber =
            adt.PV1.VisitNumber.IDNumber.Value;

        // 6. Extract change date.
        var changeDateText =
            adt.EVN.RecordedDateTime.Time.Value;

        if (!DateTime.TryParseExact(
            changeDateText,
            "yyyyMMddHHmmss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var changeDate))
        {
            throw new ArgumentException("Invalid change date.");
        }

        // 7. Extract new inpatient location.
        var location = adt.PV1.AssignedPatientLocation;

        var departmentCode = location.PointOfCare.Value;
        var roomNumber = location.Room.Value;
        var bedNumber = location.Bed.Value;

        // 8. Create JSON DTO.
        var request = new ChangePatientClassMessageDto
        {
            MessageType = "ADT^A06",

            Payload = new ChangePatientClassPayloadDto
            {
                MessageId = messageId,
                SourcePatientId = sourcePatientId,
                VisitNumber = visitNumber,
                ChangeDate = changeDate,

                NewLocation = new TransferLocationDto
                {
                    DepartmentCode = departmentCode,
                    RoomNumber = roomNumber,
                    BedNumber = bedNumber
                }
            }
        };

        // 9. Serialize DTO into JsonElement.
        var json = JsonSerializer.SerializeToElement(
            request,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        return json;
    }
}