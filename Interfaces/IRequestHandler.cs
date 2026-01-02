using System.Threading;
using System.Threading.Tasks;

namespace FastMiddleware.Interfaces
{
    /// <summary>
    /// Defines a handler for a request of type <typeparamref name="TRequest"/>
    /// that returns a response of type <typeparamref name="TResponse"/>.
    /// </summary>
    /// <typeparam name="TRequest">The type of request to handle.</typeparam>
    /// <typeparam name="TResponse">The type of response to return.</typeparam>
    public interface IRequestHandler<TRequest, TResponse> where TRequest : IRequest<TResponse>
    {
        /// <summary>
        /// Handles the request and returns a response.
        /// </summary>
        /// <param name="request">The request to handle.</param>
        /// <param name="cancellationToken">Cancellation token for the operation.</param>
        /// <returns>A task representing the asynchronous operation with the response.</returns>
        Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
    }
}
