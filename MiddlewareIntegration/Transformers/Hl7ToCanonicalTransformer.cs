using MiddlewareIntegration.Transformers.Interfaces;

namespace MiddlewareIntegration.Transformers;

public abstract class Hl7ToCanonicalTransformer<TCanonical>
    : IHl7ToCanonicalTransformer<TCanonical>
{
    public abstract string MessageType { get; }

    public abstract TCanonical TransformToCanonical(
        string hl7Message);

    public object TransformToCanonicalObject(string hl7Message)
    {
        return TransformToCanonical(hl7Message)!;
    }
}