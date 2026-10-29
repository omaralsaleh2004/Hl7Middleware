
namespace MiddlewareIntegration.Transformers
{
    public interface IJsonToHl7Transformer<TRequest>
    {
        string MessageType { get; }

        string Transform(TRequest request);
    }
}
