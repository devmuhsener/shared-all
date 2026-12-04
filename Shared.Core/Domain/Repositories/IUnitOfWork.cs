using Shared.Core.Domain.Events;

namespace Shared.Core.Domain.Repositories;

public interface IUnitOfWork
{
    void PublishEvent(IDomainEvent domainEvent);

    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);

    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default);
}