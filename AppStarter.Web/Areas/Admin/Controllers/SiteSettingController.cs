using AppStarter.Application.Services;
using AppStarter.Application.Services.SiteSettings;
using AppStarter.Domain.Constants;
using AppStarter.Web.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static AppStarter.Domain.Constants.PermissionNames;

namespace AppStarter.Web.Areas.Admin.Controllers
{
    // The Settings screen: one form built from SiteSettingKeys.All.
    [Area("Admin")]
    [Authorize(Policy = AreaPolicies.AdminArea)]
    public class SiteSettingController : Controller
    {
        private readonly ISiteSettingsService _siteSettingsService;

        public SiteSettingController(ISiteSettingsService siteSettingsService)
        {
            _siteSettingsService = siteSettingsService;
        }

        [Authorize(Policy = SiteSettings.View)]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View(await _siteSettingsService.GetAllAsync());
        }

        // The form posts every input as Settings[Site.Name]=..., Settings[Site.SupportEmail]=...
        [Authorize(Policy = SiteSettings.Edit)]
        [AjaxOnly]
        [HttpPost]
        public async Task<OperationResult> Save(Dictionary<string, string?> settings)
        {
            return await _siteSettingsService.UpdateAsync(settings);
        }
    }
}
