using System.Collections.Concurrent;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AppStarter.Web.Extensions
{
    public static class HtmlExtensions
    {
        private static readonly ConcurrentDictionary<string, string> IconCache = new();

        // "active" when the current page belongs to this controller (and action): highlights the sidebar link.
        public static string IsActive(this IHtmlHelper html, string? controller = null, string? action = null)
        {
            var routeData = html.ViewContext.RouteData;

            var routeAction = routeData.Values["action"]?.ToString();
            var routeController = routeData.Values["controller"]?.ToString();

            var isActive = true;

            if (!string.IsNullOrEmpty(controller))
                isActive &= string.Equals(controller, routeController, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(action))
                isActive &= string.Equals(action, routeAction, StringComparison.OrdinalIgnoreCase);

            return isActive ? "active" : "";
        }

        // "show" when the current page belongs to one of these controllers: keeps a sidebar group open.
        public static string IsMenuOpen(this IHtmlHelper html, params string[] controllers)
        {
            var routeController = html.ViewContext.RouteData.Values["controller"]?.ToString();

            return controllers.Any(c => string.Equals(c, routeController, StringComparison.OrdinalIgnoreCase)) ? "show" : "";
        }

        /// <summary>
        /// A Metronic Duotune icon, inline (so it takes the text color):
        ///   @Html.DuotuneIcon("communication/com014")   ->  wwwroot/assets/media/icons/duotune/communication/com014.svg
        /// Browse all icons in wwwroot/assets/media/icons/duotune.
        /// </summary>
        public static IHtmlContent DuotuneIcon(this IHtmlHelper html, string name, string cssClass = "svg-icon-2")
        {
            var svg = IconCache.GetOrAdd(name, key =>
            {
                var env = html.ViewContext.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
                var safeName = key.Replace("..", string.Empty).Replace('\\', '/');
                var path = Path.Combine(env.WebRootPath, "assets", "media", "icons", "duotune", safeName + ".svg");
                return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            });

            return new HtmlString($"<span class=\"svg-icon {cssClass}\">{svg}</span>");
        }
    }
}
