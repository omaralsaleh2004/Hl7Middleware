
using System.Globalization;
using MiddlewareIntegration.CanonicalModels.ORM;
using MiddlewareIntegration.Dto;
using MiddlewareIntegration.Transformers;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.HL7ToCanonical.ORM;

public class OrmO01ToCanonicalTransformer
    : Hl7ToCanonicalTransformer<CanonicalOrmO01>
{
    public override string MessageType => "ORM^O01";

    public override CanonicalOrmO01 TransformToCanonical(
        string hl7Message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hl7Message);

        // 1. Parse HL7 message.
        var parser = new PipeParser();
        var parsedMessage = parser.Parse(hl7Message);

        if (parsedMessage is not ORM_O01 orm)
        {
            throw new ArgumentException(
                "Expected ORM_O01 message.");
        }

        // 2. Extract MSH information.
        var messageId =
            orm.MSH.MessageControlID.Value ?? "";

        // 3. Ensure at least one ORDER group exists.
        Console.WriteLine(
            $"ORM ORDER repetitions: {orm.ORDERRepetitionsUsed}");

        if (orm.ORDERRepetitionsUsed == 0)
        {
            throw new ArgumentException(
                "At least one ORDER group is required.");
        }

        var firstOrder = orm.GetORDER(0);
        var firstOrc = firstOrder.ORC;

        // 4. Extract order control.
        var orderControl =
            firstOrc.OrderControl.Value ?? "";

        if (string.IsNullOrWhiteSpace(orderControl))
        {
            throw new ArgumentException(
                "Order control is required.");
        }

        if (orderControl is not ("NW" or "CA" or "DC" or "XO"))
        {
            throw new ArgumentException(
                $"Unsupported order control: {orderControl}");
        }

        // 5. Extract source order ID.
        var sourceOrderId =
            firstOrc.PlacerOrderNumber.EntityIdentifier.Value ?? "";

        if (string.IsNullOrWhiteSpace(sourceOrderId))
        {
            throw new ArgumentException(
                "Source order ID is required.");
        }

        // 6. Build the canonical model.
        var canonical = new CanonicalOrmO01
        {
            MessageId = messageId,
            SourceOrderId = sourceOrderId,
            OrderControl = orderControl
        };

        // 7. CA and DC only require the existing order ID.
        if (orderControl is "CA" or "DC")
        {
            return canonical;
        }

        // 8. Extract patient ID.
        var pid = orm.PATIENT.PID;

        var sourcePatientId =
            pid.GetPatientIdentifierList(0)?.IDNumber?.Value ?? "";

        if (string.IsNullOrWhiteSpace(sourcePatientId))
        {
            throw new ArgumentException(
                "Patient ID is required.");
        }

        canonical.SourcePatientId = sourcePatientId;

        // 9. Extract visit number.
        var pv1 = orm.PATIENT.PATIENT_VISIT.PV1;

        var visitNumber =
            pv1.VisitNumber?.IDNumber?.Value ?? "";

        if (string.IsNullOrWhiteSpace(visitNumber))
        {
            throw new ArgumentException(
                "Visit number is required.");
        }

        canonical.VisitNumber = visitNumber;

        // 10. Extract ordering doctor.
        canonical.OrderingDoctorExternalId =
            firstOrc.GetOrderingProvider(0)?.IDNumber?.Value;

        // 11. Extract order date from ORC-9.
        var rawOrderDate =
            firstOrc.DateTimeOfTransaction?.Time?.Value;

        canonical.OrderDate =
            ParseOrderDate(rawOrderDate)
            ?? throw new ArgumentException(
                "Order date is required or has an invalid format.");

        // 12. Extract priority from ORC-7.
        var priorityCode =
            firstOrc.GetQuantityTiming(0)?.Priority?.Value;

        canonical.Priority = priorityCode switch
        {
            "R" => OrderPriority.Routine,
            "U" => OrderPriority.Urgent,
            "S" => OrderPriority.Stat,

            null or "" => throw new ArgumentException(
                "Order priority is required."),

            var code => throw new ArgumentException(
                $"Unsupported order priority: {code}")
        };

        // 13. Extract order details from every ORDER group.
        for (var i = 0; i < orm.ORDERRepetitionsUsed; i++)
        {
            var currentOrder = orm.GetORDER(i);
            var currentOrc = currentOrder.ORC;

            // Ensure every ORDER group belongs to the same order.
            var currentSourceOrderId =
                currentOrc.PlacerOrderNumber.EntityIdentifier.Value;

            if (currentSourceOrderId != sourceOrderId)
            {
                throw new ArgumentException(
                    $"Inconsistent source order ID in ORDER group {i + 1}.");
            }

            // Ensure every group has the same order control.
            var currentOrderControl =
                currentOrc.OrderControl.Value;

            if (currentOrderControl != orderControl)
            {
                throw new ArgumentException(
                    $"Inconsistent order control in ORDER group {i + 1}.");
            }

            var obr = currentOrder.ORDER_DETAIL.OBR;

            var testCode =
                obr.UniversalServiceIdentifier.Identifier.Value;

            var testName =
                obr.UniversalServiceIdentifier.Text.Value;

            var instructions =
                obr.RelevantClinicalInformation.Value;

            // Diagnostic logging for each ORDER group.
            Console.WriteLine(
                $"ORDER group {i + 1}: " +
                $"Code = {testCode}, Name = {testName}");

            if (string.IsNullOrWhiteSpace(testCode))
            {
                throw new ArgumentException(
                    $"Test code is required in ORDER group {i + 1}.");
            }

            if (string.IsNullOrWhiteSpace(testName))
            {
                throw new ArgumentException(
                    $"Test name is required in ORDER group {i + 1}.");
            }

            canonical.OrderDetails.Add(
                new CanonicalOrmOrderDetail
                {
                    TestCode = testCode,
                    TestName = testName,
                    Instructions = string.IsNullOrWhiteSpace(instructions)
                        ? null
                        : instructions
                });
        }

        // 14. Validate and log canonical details.
        Console.WriteLine(
            $"Canonical order details count: {canonical.OrderDetails.Count}");

        if (canonical.OrderDetails.Count == 0)
        {
            throw new ArgumentException(
                "At least one order detail is required.");
        }

        return canonical;
    }

    private static DateTime? ParseOrderDate(string? value)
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
