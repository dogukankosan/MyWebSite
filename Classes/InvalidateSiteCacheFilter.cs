using Microsoft.AspNetCore.Mvc.Filters;

namespace MyWebSite.Classes
{
    // After any successful state-changing request by an admin, drop cached public-site data.
    public class InvalidateSiteCacheFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ActionExecutedContext executed = await next();
            HttpRequest request = context.HttpContext.Request;
            bool isWrite = !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method);
            if (isWrite && executed.Exception == null && context.HttpContext.User.IsInRole("Admin"))
                SiteCache.Invalidate();
        }
    }
}
