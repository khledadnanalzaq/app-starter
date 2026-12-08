using AppStarter.Application.Services.PermissionService;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Infrastructure.Identity.AuthHelpers
{
    public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
    {
        private readonly IPermissionService _permissionService;

        public PermissionHandler(IPermissionService permissionService)
        {
            _permissionService = permissionService;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context, PermissionRequirement requirement)
        {
            if (await _permissionService.HasPermissionAsync(context.User, requirement.Permission))
            {
                context.Succeed(requirement);
            }
        }
    }
}
