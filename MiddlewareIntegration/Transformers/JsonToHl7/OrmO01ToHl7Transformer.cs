
using MiddlewareIntegration.CanonicalModels.ORM;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;
using System.Text.Json;

namespace MiddlewareIntegration.Transformers.JsonToHl7;

public class OrmO01ToHl7Transformer
    : JsonToHl7Transformer<CanonicalOrmO01>
{
    public override string MessageType => "ORM^O01";

    protected override string TransformCanonical(
        CanonicalOrmO01 canonical)
    {
        ValidateOrder(canonical);

        var message = new ORM_O01();

        SetMessageHeader(message, canonical.MessageId);

        if (canonical.OrderControl == "NW" ||
            canonical.OrderControl == "XO")
        {
            SetPatientIdentification(message, canonical.SourcePatientId);
            SetPatientVisit(message, canonical.VisitNumber);
            SetOrderGroups(message, canonical);
        }
        else if (canonical.OrderControl == "CA" ||
                 canonical.OrderControl == "DC")
        {
            SetCancellationOrderGroup(message, canonical);
        }
        else
        {
            throw new ArgumentException(
                $"Unsupported order control: {canonical.OrderControl}");
        }

        return new PipeParser().Encode(message);
    }

    // ==========================================
    // MSH - Message Header
    // ==========================================
    private static void SetMessageHeader(
        ORM_O01 message,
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

        msh.MessageType.MessageCode.Value = "ORM";
        msh.MessageType.TriggerEvent.Value = "O01";
        msh.MessageType.MessageStructure.Value = "ORM_O01";

        msh.MessageControlID.Value = messageId;

        msh.ProcessingID.ProcessingID.Value = "P";
        msh.VersionID.VersionID.Value = "2.5.1";
    }

    // ==========================================
    // PID - Patient Identification
    // ==========================================
    private static void SetPatientIdentification(
        ORM_O01 message,
        string sourcePatientId)
    {
        var pid = message.PATIENT.PID;

        pid.SetIDPID.Value = "1";

        pid.GetPatientIdentifierList(0).IDNumber.Value =
            sourcePatientId;
    }

    // ==========================================
    // PV1 - Patient Visit Information
    // ==========================================
    private static void SetPatientVisit(
        ORM_O01 message,
        string visitNumber)
    {
        var pv1 = message.PATIENT.PATIENT_VISIT.PV1;

        pv1.SetIDPV1.Value = "1";
        pv1.VisitNumber.IDNumber.Value = visitNumber;
    }

    // ==========================================
    // ORC + OBR - New / Changed Order Groups
    // ==========================================
    private static void SetOrderGroups(
        ORM_O01 message,
        CanonicalOrmO01 canonical)
    {
        for (var i = 0; i < canonical.OrderDetails.Count; i++)
        {
            var detail = canonical.OrderDetails[i];

            var orderGroup = message.GetORDER(i);

            // ORC - Common Order Information
            var orc = orderGroup.ORC;

            // ORC-1: NW = New, XO = Change
            orc.OrderControl.Value = canonical.OrderControl;

            // ORC-2: Placer Order Number
            orc.PlacerOrderNumber.EntityIdentifier.Value =
                canonical.SourceOrderId;

            // ORC-9: Date/Time of Transaction
            orc.DateTimeOfTransaction.Time.Value =
                canonical.OrderDate.ToString("yyyyMMddHHmmss");

            // ORC-12: Ordering Provider
            if (!string.IsNullOrWhiteSpace(
                    canonical.OrderingDoctorExternalId))
            {
                orc.GetOrderingProvider(0).IDNumber.Value =
                    canonical.OrderingDoctorExternalId;
            }

            // ORC-7: Quantity/Timing - Priority
            orc.GetQuantityTiming(0).Priority.Value =
                canonical.Priority switch
                {
                    OrderPriority.Routine => "R",
                    OrderPriority.Urgent => "U",
                    OrderPriority.Stat => "S",
                    _ => throw new ArgumentException(
                        $"Unsupported order priority: {canonical.Priority}")
                };

            // OBR - Order Detail
            var obr = orderGroup.ORDER_DETAIL.OBR;

            // OBR-1: Set ID
            obr.SetIDOBR.Value = (i + 1).ToString();

            // OBR-2: Placer Order Number
            obr.PlacerOrderNumber.EntityIdentifier.Value =
                canonical.SourceOrderId;

            // OBR-4: Universal Service Identifier
            obr.UniversalServiceIdentifier.Identifier.Value =
                detail.TestCode;

            obr.UniversalServiceIdentifier.Text.Value =
                detail.TestName;

            // OBR-13: Relevant Clinical Information
            if (!string.IsNullOrWhiteSpace(detail.Instructions))
            {
                obr.RelevantClinicalInformation.Value =
                    detail.Instructions;
            }
        }
    }

    // ==========================================
    // ORC - Cancel / Discontinue Order
    // ==========================================
    private static void SetCancellationOrderGroup(
        ORM_O01 message,
        CanonicalOrmO01 canonical)
    {
        var orderGroup = message.GetORDER(0);

        var orc = orderGroup.ORC;

        // ORC-1: CA = Cancel, DC = Discontinue
        orc.OrderControl.Value = canonical.OrderControl;

        // ORC-2: Identify the existing order
        orc.PlacerOrderNumber.EntityIdentifier.Value =
            canonical.SourceOrderId;
    }

    // ==========================================
    // Validation
    // ==========================================
    private static void ValidateOrder(CanonicalOrmO01 canonical)
    {
        ArgumentNullException.ThrowIfNull(canonical);

        if (string.IsNullOrWhiteSpace(canonical.MessageId))
            throw new ArgumentException("Message ID is required.");

        if (string.IsNullOrWhiteSpace(canonical.SourceOrderId))
            throw new ArgumentException("Source order ID is required.");

        // CA and DC only need the existing order ID.
        if (canonical.OrderControl == "CA" ||
            canonical.OrderControl == "DC")
        {
            return;
        }

        if (canonical.OrderControl != "NW" &&
            canonical.OrderControl != "XO")
        {
            throw new ArgumentException(
                $"Unsupported order control: {canonical.OrderControl}");
        }

        if (string.IsNullOrWhiteSpace(canonical.SourcePatientId))
            throw new ArgumentException("Patient ID is required.");

        if (string.IsNullOrWhiteSpace(canonical.VisitNumber))
            throw new ArgumentException("Visit number is required.");

        if (canonical.OrderDate == default)
            throw new ArgumentException("Order date is required.");

        if (!Enum.IsDefined(typeof(OrderPriority), canonical.Priority))
            throw new ArgumentException(
                $"Unsupported order priority: {canonical.Priority}");

        if (canonical.OrderDetails == null ||
            canonical.OrderDetails.Count == 0)
        {
            throw new ArgumentException(
                "At least one order detail is required.");
        }

        foreach (var detail in canonical.OrderDetails)
        {
            if (string.IsNullOrWhiteSpace(detail.TestCode))
                throw new ArgumentException("Test code is required.");

            if (string.IsNullOrWhiteSpace(detail.TestName))
                throw new ArgumentException("Test name is required.");
        }
    }

    // ==========================================
    // JSON - Collection Mapping
    // ==========================================
    protected override void AfterMapping(
        JsonElement json,
        CanonicalOrmO01 canonical)
    {
        if (!json.TryGetProperty("order", out var order))
            throw new ArgumentException("Order object is required.");

        // CA and DC do not require order details.
        if (canonical.OrderControl == "CA" ||
            canonical.OrderControl == "DC")
        {
            canonical.OrderDetails =
                new List<CanonicalOrmOrderDetail>();

            return;
        }

        if (!order.TryGetProperty("orderDetails", out var details))
            throw new ArgumentException("Order details are required.");

        canonical.OrderDetails =
            JsonSerializer.Deserialize<List<CanonicalOrmOrderDetail>>(
                details.GetRawText(),
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                })
            ?? throw new ArgumentException(
                "Unable to deserialize order details.");
    }
}
