using AppStarter.Application.Services.Dashboards;
using AppStarter.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppStarter.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AreaPolicies.AdminArea)]
    public class HomeController : Controller
    {
        private readonly IDashboardService _dashboardService;

        public HomeController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        // The dashboard: /Admin
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View(await _dashboardService.GetData());
        }
    }
}
