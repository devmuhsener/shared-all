using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Shared.Mvc;

public abstract class MyControllerBase(IHttpContextAccessor httpContextAccessor) : ControllerBase
{
    protected T GetUserIdAuthorized<T>() where T : notnull
        => UserIdClaimHelper.GetUserIdAuthorized<T>(httpContextAccessor.HttpContext?.User);

    protected T? GetUserId<T>()
        => UserIdClaimHelper.GetUserId<T>(httpContextAccessor.HttpContext?.User);
}
