namespace Shared.Core.Context;

public interface IExecutionContextAccessor
{
    ExecutionContextData Context { get; }

    void SetContext(ExecutionContextData context);
    
    void RefreshContext(string actorId, string actorType);
}


public class ExecutionContextAccessor : IExecutionContextAccessor
{
    // AsyncLocal referans olarak Holder nesnesini taşır
    private static readonly AsyncLocal<ContextHolder> _currentHolder = new();

    public ExecutionContextData Context =>
        _currentHolder.Value?.Data ?? ExecutionContextData.System();

    public void SetContext(ExecutionContextData context)
    {
        var holder = _currentHolder.Value;
        if (holder != null)
        {
            // Mevcut holder varsa İÇİNDEKİ veriyi güncelliyoruz (Böylece tüm async dallar aynı güncellemeyi görür)
            holder.Data = context ?? throw new ArgumentNullException(nameof(context));
        }
        else
        {
            _currentHolder.Value = new ContextHolder
            {
                Data = context ?? throw new ArgumentNullException(nameof(context))
            };
        }
    }

    public void RefreshContext(string actorId, string actorType)
    {
        var current = Context; // Holder boşsa System() döner
        SetContext(current with { ActorId = actorId, ActorType = actorType });
    }

    private sealed class ContextHolder
    {
        public ExecutionContextData Data { get; set; } = null!;
    }
}