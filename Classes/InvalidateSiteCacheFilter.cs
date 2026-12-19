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
            bool skip = context.ActionDescriptor.EndpointMetadata.OfType<SkipSiteCacheInvalidationAttribute>().Any();
            if (isWrite && !skip && executed.Exception == null && context.HttpContext.User.IsInRole("Admin"))
                SiteCache.Invalidate();
        }
    }

    // Admin POSTs that do not change public content (e.g. Markdown preview, uploading media before the post is saved).
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class SkipSiteCacheInvalidationAttribute : Attribute { }
}
