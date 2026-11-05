using MiddlewareIntegration.Dto;
using NHapi.Base.Parser;
using NHapi.Model.V251.Message;

namespace MiddlewareIntegration.Transformers.Hl7ToJson
{
    public class AdtAckTransformer
    {
        public IntegrationResponseDto Transform(string ack)
        {
            if (string.IsNullOrWhiteSpace(ack))
                throw new ArgumentException("ACK message is empty.");

            // Parse HL7 ACK
            var parser = new PipeParser();
            var parsedMessage = parser.Parse(ack);

            if (parsedMessage is not ACK ackMessage)
                throw new ArgumentException("Invalid HL7 ACK message.");

            // Read MSA segment
            var msa = ackMessage.MSA;

            var ackCode = msa.AcknowledgmentCode.Value;
            var message = msa.TextMessage.Value;

            var messageId = msa.MessageControlID.Value;

            return new IntegrationResponseDto
            {
                Message = message ?? "No response message provided.",
                MessageId = messageId ?? "",
                AckCode = ackCode == "AA" ? "AA" : "AE",
                Status = ackCode == "AA" ? IntegrationStatus.Completed : IntegrationStatus.Failed
            };
        }
    }
}