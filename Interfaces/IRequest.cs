namespace FastMiddleware.Interfaces
{
    /// <summary>
    /// Marker interface for requests that return a response of type <typeparamref name="TResponse"/>.
    /// </summary>
    /// <typeparam name="TResponse">The type of response this request returns.</typeparam>
    public interface IRequest<TResponse> { }
}
