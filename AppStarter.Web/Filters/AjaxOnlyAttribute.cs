using AppStarter.Application.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AppStarter.Web.Filters
{
    public class AjaxOnlyAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var isAjax = context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest";

            if (!isAjax)
            {
                var referer = context.HttpContext.Request.Headers["Referer"].ToString();

                // If the referer is empty, redirect to the main page
                if (string.IsNullOrEmpty(referer))
                {
                    referer = "/";
                }

                var controller = context.Controller as Controller;
                if (controller != null)
                {
                    controller.TempData["ErrorMessage"] = Global.RequestFailedCheckConnection;
                }

                context.Result = new RedirectResult(referer);
            }
        }
    }
}
