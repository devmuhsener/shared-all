using Microsoft.Extensions.DependencyInjection;
using Shared.Core.Context;
using Shared.Core.Domain.Events;

namespace Shared.Events;

public interface IDomainEventPublisher
{
    Task PublishTransactionalAsync(IDomainEvent @event, CancellationToken cancellationToken = default);
    Task PublishPostCommitAsync(IDomainEvent @event, CancellationToken cancellationToken = default);
}

public class DomainEventPublisher(
    IServiceProvider serviceProvider,
    IExecutionContextAccessor accessor,
    DomainEventRegistry registry) : IDomainEventPublisher
{
    public async Task PublishTransactionalAsync(IDomainEvent @event, CancellationToken cancellationToken = default)
    {
        var handlers = registry.GetTransactionalHandlers(@event.GetType());

        foreach (var registration in handlers)
        {
            var handlerInstance = registration.HandlerType == typeof(object)
                ? new object()
                : serviceProvider.GetRequiredService(registration.HandlerType);

            await registration.Invoker(handlerInstance, @event, cancellationToken);
        }
    }

    public async Task PublishPostCommitAsync(IDomainEvent @event, CancellationToken cancellationToken = default)
    {
        var handlers = registry.GetPostCommitHandlers(@event.GetType());

        var context = accessor.Context;

        foreach (var registration in handlers)
        {
            var handlerInstance = registration.HandlerType == typeof(object)
                ? new object()
                : serviceProvider.GetRequiredService(registration.HandlerType);

            await registration.Invoker(handlerInstance, @event, cancellationToken);
        }
    }
}