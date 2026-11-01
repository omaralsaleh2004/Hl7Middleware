using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Factories;

public class Hl7AckFactory
{
    public string Create(
        string messageId,
        string messageType,
        string ackCode,
        string message)
    {
        var ack = new ACK();

        // MSH
        ack.MSH.FieldSeparator.Value = "|";
        ack.MSH.EncodingCharacters.Value = "^~\\&";

        ack.MSH.SendingApplication.NamespaceID.Value = "Middleware";
        ack.MSH.SendingFacility.NamespaceID.Value = "Integration";

        ack.MSH.ReceivingApplication.NamespaceID.Value = "System2";
        ack.MSH.ReceivingFacility.NamespaceID.Value = "HL7";

        ack.MSH.DateTimeOfMessage.Time.Value =
            DateTime.Now.ToString("yyyyMMddHHmmss");

        ack.MSH.MessageType.MessageCode.Value = "ACK";
        ack.MSH.MessageType.TriggerEvent.Value =
            messageType.Split('^')[1];

        ack.MSH.MessageControlID.Value =
            Guid.NewGuid().ToString();

        ack.MSH.ProcessingID.ProcessingID.Value = "P";
        ack.MSH.VersionID.VersionID.Value = "2.5.1";

        // MSA
        ack.MSA.AcknowledgmentCode.Value = ackCode;
        ack.MSA.MessageControlID.Value = messageId;
        ack.MSA.TextMessage.Value = message;

        var parser = new PipeParser();

        return parser.Encode(ack);
    }
}