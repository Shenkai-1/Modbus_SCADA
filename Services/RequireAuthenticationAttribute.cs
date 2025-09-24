using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PM5320Manager.Services;

namespace PM5320Manager.Services
{
    public class RequireAuthenticationAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var sessionService = context.HttpContext.RequestServices.GetService<ISessionService>();
            
            if (sessionService == null || !sessionService.IsAuthenticated())
            {
                var returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
                context.Result = new RedirectToPageResult("/Login", new { returnUrl = returnUrl });
                return;
            }

            base.OnActionExecuting(context);
        }
    }

    public class RequireAdminAttribute : ActionFilterAttribute
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var sessionService = context.HttpContext.RequestServices.GetService<ISessionService>();
            
            if (sessionService == null || !sessionService.IsAuthenticated())
            {
                var returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
                context.Result = new RedirectToPageResult("/Login", new { returnUrl = returnUrl });
                return;
            }

            var isAdmin = await sessionService.IsAdminAsync();
            if (!isAdmin)
            {
                context.Result = new RedirectToPageResult("/Index", new { error = "Bạn không có quyền truy cập trang này." });
                return;
            }

            await next();
        }
    }
} 