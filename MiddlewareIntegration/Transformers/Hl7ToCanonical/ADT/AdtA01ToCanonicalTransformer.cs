
using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.HL7ToCanonical.ADT;

public class AdtA01ToCanonicalTransformer
    : Hl7ToCanonicalTransformer<CanonicalAdtA01>
{
    public override string MessageType => "ADT^A01";

    public override CanonicalAdtA01 TransformToCanonical(
        string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ADT_A01 adt)
        {
            throw new ArgumentException(
                "Expected ADT_A01 message.");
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
            location?.Room?.Value;

        var bedNumber =
            location?.Bed?.Value;

        // PV1-7: Attending doctor
        var doctorExternalId =
            pv1.GetAttendingDoctor(0)?.IDNumber?.Value;

        // PV1-19: Visit number
        var visitNumber =
            pv1.VisitNumber?.IDNumber?.Value ?? "";
        var rawAdmissionDate = pv1.AdmitDateTime?.Time?.Value;

        Console.WriteLine($"PV1-44 Admission Date: [{rawAdmissionDate}]");

        var admissionDate = ParseAdmissionDate(rawAdmissionDate)
            ?? throw new ArgumentException(
                "Admission date is required or has an invalid format.");
        // PV1-44: Admission date/time
      
        // 4. Build canonical model
        return new CanonicalAdtA01
        {
            MessageId = adt.MSH.MessageControlID.Value ?? "",
            SourcePatientId = sourcePatientId,
            PatientClass = patientClass,
            DepartmentCode = departmentCode,
            RoomNumber = roomNumber,
            BedNumber = bedNumber,
            DoctorExternalId = doctorExternalId,
            VisitNumber = visitNumber,
            AdmissionDate = admissionDate
        };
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
}
