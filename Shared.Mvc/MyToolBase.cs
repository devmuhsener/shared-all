using Microsoft.AspNetCore.Http;

namespace Shared.Mvc;

public abstract class MyToolBase(IHttpContextAccessor httpContextAccessor)
{
    protected T GetUserIdAuthorized<T>() where T : notnull
        => UserIdClaimHelper.GetUserIdAuthorized<T>(httpContextAccessor.HttpContext?.User);

    protected T? GetUserId<T>()
        => UserIdClaimHelper.GetUserId<T>(httpContextAccessor.HttpContext?.User);
}
