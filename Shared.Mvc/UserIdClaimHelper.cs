using System.Reflection;
using System.Security.Claims;
using Shared.Core.Domain.Exceptions;
using Shared.Core.Domain.VOs;

namespace Shared.Mvc;

internal static class UserIdClaimHelper
{
    private static readonly string[] UserIdClaimTypes =
    [
        ClaimTypes.NameIdentifier,
        "sub",
        "user_id"
    ];

    public static T GetUserIdAuthorized<T>(ClaimsPrincipal? principal) where T : notnull
    {
        var claimValue = GetUserIdClaimValue(principal);
        if (string.IsNullOrWhiteSpace(claimValue))
        {
            throw new UnauthorizedException("Current user id claim is missing.");
        }

        return ConvertUserId<T>(claimValue);
    }

    public static T? GetUserId<T>(ClaimsPrincipal? principal)
    {
        var claimValue = GetUserIdClaimValue(principal);
        if (string.IsNullOrWhiteSpace(claimValue))
        {
            return default;
        }

        return ConvertUserId<T>(claimValue);
    }

    private static string? GetUserIdClaimValue(ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            return null;
        }

        foreach (var claimType in UserIdClaimTypes)
        {
            var value = principal.FindFirstValue(claimType);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private static T ConvertUserId<T>(string claimValue)
    {
        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

        if (targetType == typeof(Guid))
        {
            if (Guid.TryParse(claimValue, out var guid))
            {
                return (T)(object)guid;
            }

            throw new InvalidOperationException($"User id claim '{claimValue}' is not a valid GUID.");
        }

        if (typeof(BaseId<Guid>).IsAssignableFrom(targetType))
        {
            if (!Guid.TryParse(claimValue, out var guid))
            {
                throw new InvalidOperationException($"User id claim '{claimValue}' is not a valid GUID.");
            }

            var ctor = targetType.GetConstructor(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                [typeof(Guid)],
                modifiers: null);

            if (ctor is null)
            {
                throw new InvalidOperationException(
                    $"Type '{targetType.FullName}' does not expose a constructor accepting Guid.");
            }

            return (T)ctor.Invoke([guid]);
        }

        throw new InvalidOperationException($"Unsupported user id type '{typeof(T).FullName}'.");
    }
}
