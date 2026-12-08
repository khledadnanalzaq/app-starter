using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppStarter.Web.Controllers
{
    // Outside any area: the public side of the site, open to everyone (no sign in).
    // "/" shows a simple "Coming soon" page (Views/Home/Index.cshtml). A project that needs a public website
    // builds its pages here, in Views/Home. The admin panel is at /Admin.
    [AllowAnonymous]
    public class HomeController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();

        // Shown for any unhandled error in production (see UseExceptionHandler in Program.cs).
        [HttpGet]
        public IActionResult Error() => View();
    }
}
