using System.Globalization;
using System.Text.Json;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.ADT;

public class AdtA02ToJsonTransformer : IHl7ToJsonTransformer
{
    public string MessageType => "ADT^A02";

    public JsonElement Transform(string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A02 adt)
        {
            throw new ArgumentException("Expected ADT_A02 message.");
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

        // Debug actual incoming PV1 fields
        DebugPv1Fields(hl7Message);

        // PV1-3: New assigned patient location
        var location = pv1.AssignedPatientLocation;

        var departmentCode =
            location?.PointOfCare?.Value ?? "";

        var roomNumber =
            location?.Room?.Value ?? "";

        var bedNumber =
            location?.Bed?.Value ?? "";

        // PV1-19: Visit number
        var visitNumber =
            pv1.VisitNumber?.IDNumber?.Value ?? "";

        if (string.IsNullOrWhiteSpace(visitNumber))
        {
            throw new ArgumentException("Visit number is required.");
        }

        // EVN-2: Transfer date/time
        var transferDate = ParseTransferDate(
            adt.EVN.RecordedDateTime?.Time?.Value)
            ?? throw new ArgumentException(
                "Transfer date is required or has an invalid format.");

        // 4. Debug extracted values
        Console.WriteLine("========== EXTRACTED A02 DATA ==========");
        Console.WriteLine($"Patient ID: [{sourcePatientId}]");
        Console.WriteLine($"Visit Number: [{visitNumber}]");
        Console.WriteLine($"Department: [{departmentCode}]");
        Console.WriteLine($"Room: [{roomNumber}]");
        Console.WriteLine($"Bed: [{bedNumber}]");
        Console.WriteLine($"Transfer Date: [{transferDate}]");
        Console.WriteLine("========================================");

        // 5. Create transfer DTO
        var result = new TransferPatientMessageDto
        {
            MessageType = MessageType,

            Payload = new TransferPatientPayloadDto
            {
                MessageId = adt.MSH.MessageControlID.Value ?? "",
                SourcePatientId = sourcePatientId,
                VisitNumber = visitNumber,
                TransferDate = transferDate,

                NewLocation = new TransferLocationDto
                {
                    DepartmentCode = departmentCode,
                    RoomNumber = roomNumber,
                    BedNumber = bedNumber
                }
            }
        };

        // 6. Convert DTO to JSON
        var json = JsonSerializer.SerializeToElement(
            result,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Console.WriteLine("========== TRANSFORMED JSON ==========");
        Console.WriteLine(json);
        Console.WriteLine("======================================");

        return json;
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

    private static void DebugPv1Fields(string hl7Message)
    {
        var pv1Segment = hl7Message
            .Split(
                new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(segment =>
                segment.StartsWith("PV1|", StringComparison.Ordinal));

        if (pv1Segment == null)
        {
            Console.WriteLine("PV1 segment not found.");
            return;
        }

        var fields = pv1Segment.Split('|');

        Console.WriteLine("========== RAW PV1 FIELDS ==========");

        for (int i = 1; i < fields.Length; i++)
        {
            Console.WriteLine($"PV1-{i}: [{fields[i]}]");
        }

        Console.WriteLine("====================================");
    }
}