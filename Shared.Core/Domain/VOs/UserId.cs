namespace Shared.Core.Domain.VOs;

public sealed record UserId : BaseId<Guid>
{
    private UserId() : base(Guid.Empty)
    {
    }

    private UserId(Guid value) : base(value)
    {
    }

    public static UserId New() => new(Guid.NewGuid());

    public static UserId From(Guid value) => new(value);
}
