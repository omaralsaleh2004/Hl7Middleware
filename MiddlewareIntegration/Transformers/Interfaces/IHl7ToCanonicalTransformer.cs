namespace MiddlewareIntegration.Transformers.Interfaces;

public interface IHl7ToCanonicalTransformer
{
    string MessageType { get; }

    object TransformToCanonicalObject(string hl7Message);
}

public interface IHl7ToCanonicalTransformer<TCanonical>
    : IHl7ToCanonicalTransformer
{
    TCanonical TransformToCanonical(string hl7Message);
}