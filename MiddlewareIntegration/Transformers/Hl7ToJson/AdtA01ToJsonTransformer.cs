
using System.Globalization;
using System.Text.Json;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers.Interfaces;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.ADT;

public class AdtA01ToJsonTransformer : IHl7ToJsonTransformer
{
    public string MessageType => "ADT^A01";

    public JsonElement Transform(string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A01 adt)
        {
            throw new ArgumentException("Expected ADT_A01 message.");
        }

        // 2. Extract patient ID
        var pid = adt.PID;

        var sourcePatientId =
            pid.GetPatientIdentifierList(0)?.IDNumber?.Value ?? "";

        if (string.IsNullOrWhiteSpace(sourcePatientId))
        {
            throw new ArgumentException("Patient ID is required.");
        }

        // 3. Extract admission information
        var pv1 = adt.PV1;

        // Debug actual incoming PV1 fields
        DebugPv1Fields(hl7Message);

        // PV1-2: Patient class
        var patientClass = pv1.PatientClass?.Value switch
        {
            "I" => PatientClass.InPatient,
            "O" => PatientClass.OutPatient,
            "E" => PatientClass.Emergency,
            "P" => PatientClass.Preadmit,

            null or "" => throw new ArgumentException(
                "Patient class is required."),

            var code => throw new ArgumentException(
                $"Unsupported patient class: {code}")
        };

        // PV1-3: Assigned patient location
        var location = pv1.AssignedPatientLocation;

        var departmentCode =
            location?.PointOfCare?.Value ?? "";

        var roomNumber =
            location?.Room?.Value ?? "";

        var bedNumber =
            location?.Bed?.Value ?? "";

        // PV1-7: Attending doctor
        var doctorExternalId =
            pv1.GetAttendingDoctor(0)?.IDNumber?.Value ?? "";

        // PV1-19: Visit number
        var visitNumber =
            pv1.VisitNumber?.IDNumber?.Value ?? "";

        // PV1-44: Admission date/time
        var admissionDate = ParseAdmissionDate(
            pv1.AdmitDateTime?.Time?.Value)
            ?? throw new ArgumentException(
                "Admission date is required or has an invalid format.");

        // 4. Debug extracted values
        Console.WriteLine("========== EXTRACTED A01 DATA ==========");
        Console.WriteLine($"Patient ID: [{sourcePatientId}]");
        Console.WriteLine($"Patient Class: [{patientClass}]");
        Console.WriteLine($"Department: [{departmentCode}]");
        Console.WriteLine($"Room: [{roomNumber}]");
        Console.WriteLine($"Bed: [{bedNumber}]");
        Console.WriteLine($"Doctor ID: [{doctorExternalId}]");
        Console.WriteLine($"Visit Number: [{visitNumber}]");
        Console.WriteLine($"Admission Date: [{admissionDate}]");
        Console.WriteLine("========================================");

        // 5. Create admission DTO
        var result = new AdmitPatientMessageDto
        {
            MessageType = MessageType,

            Payload = new AdmitPatientPayloadDto
            {
                MessageId = adt.MSH.MessageControlID.Value ?? "",

                Admission = new AdmissionDto
                {
                    SourcePatientId = sourcePatientId,
                    AdmissionDate = admissionDate,
                    PatientClass = patientClass,
                    DepartmentCode = departmentCode,
                    RoomNumber = roomNumber,
                    BedNumber = bedNumber,
                    DoctorExternalId = doctorExternalId,
                    AdmissionReason = "",
                    VisitNumber = visitNumber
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

    private static DateTime? ParseAdmissionDate(string? value)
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
