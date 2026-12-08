using AppStarter.Domain.Constants;
﻿using AppStarter.Application.Dtos.ApplicationUsers;
using AppStarter.Application.Services.ApplicationUsers;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AppStarter.Web.ViewComponents
{
    public class UserHeaderViewComponent : ViewComponent
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IApplicationUsersService _applicationUsersService;

        public UserHeaderViewComponent(
            IHttpContextAccessor httpContextAccessor,
            IApplicationUsersService applicationUsersService)
        {
            _httpContextAccessor = httpContextAccessor;
            _applicationUsersService = applicationUsersService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userIdString = _httpContextAccessor.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var userId))
            {
                return View(new UserHeaderDto
                {
                    FullName = string.Empty,
                    Gender = null,
                    ProfilePhotoPath = DefaultImages.UserAvatar
                });
            }

            var user = await _applicationUsersService.GetUserBasicInfoAsync(userId);
            return View(user);
        }
    }
}
