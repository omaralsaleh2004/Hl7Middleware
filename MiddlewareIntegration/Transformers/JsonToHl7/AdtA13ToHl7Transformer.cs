
using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ADT;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class AdtA13ToHl7Transformer
    : JsonToHl7Transformer<CanonicalAdtA13>
{
    public override string MessageType => "ADT^A13";

    protected override string TransformCanonical(
        CanonicalAdtA13 request)
    {
        ValidateCancellation(request);

        // A13 uses ADT_A01 in HL7 v2.5.1.
        var adt = new ADT_A01();

        // MSH
        adt.MSH.SendingApplication.NamespaceID.Value = "Middleware";
        adt.MSH.SendingFacility.NamespaceID.Value = "Integration";

        adt.MSH.ReceivingApplication.NamespaceID.Value = "System2";
        adt.MSH.ReceivingFacility.NamespaceID.Value = "HL7";

        adt.MSH.MessageType.MessageCode.Value = "ADT";
        adt.MSH.MessageType.TriggerEvent.Value = "A13";
        adt.MSH.MessageType.MessageStructure.Value = "ADT_A01";

        adt.MSH.MessageControlID.Value = request.MessageId;
        adt.MSH.ProcessingID.ProcessingID.Value = "P";
        adt.MSH.VersionID.VersionID.Value = "2.5.1";

        // EVN
        adt.EVN.EventTypeCode.Value = "A13";

        adt.EVN.RecordedDateTime.Time.Value =
            request.CancelDate.ToString(
                "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture);

        // PID
        adt.PID.GetPatientIdentifierList(0).IDNumber.Value =
            request.SourcePatientId;

        // PV1
        adt.PV1.PatientClass.Value = "I";

        adt.PV1.VisitNumber.IDNumber.Value =
            request.VisitNumber;

        return new PipeParser().Encode(adt);
    }

    private static void ValidateCancellation(
        CanonicalAdtA13 request)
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
