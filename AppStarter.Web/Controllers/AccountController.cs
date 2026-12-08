using System.ComponentModel.DataAnnotations;
using System.Net;
using AppStarter.Application.Services.Notifications;
using AppStarter.Web.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
﻿using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.Identity;
using AppStarter.Web.ViewModel.Account;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppStarter.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;

        public AccountController(SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            IEmailSender emailSender)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _emailSender = emailSender;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (_signInManager.IsSignedIn(User))
                return RedirectToDashboard();

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.Auth)]
        public async Task<IActionResult> Login(LoginViewModel input)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                return Json(new { success = false, errors });
            }

            // Same message for every failure, so nobody can find out which user names exist.
            var user = await _userManager.FindByNameAsync(input.UserName);
            if (user == null || !user.IsActive || user.IsDeleted)
                return Json(new { success = false, errors = new[] { Global.InvalidLogin } });

            // End users (role "User") sign in through the API, not the admin panel.
            if (await _userManager.IsInRoleAsync(user, RoleNames.User))
                return Json(new { success = false, errors = new[] { Global.InvalidLogin } });

            // lockoutOnFailure: after too many wrong passwords the account is locked for a few minutes.
            var result = await _signInManager.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true);
            if (result.IsLockedOut)
                return Json(new { success = false, errors = new[] { Global.AccountLockedOut } });

            if (!result.Succeeded)
                return Json(new { success = false, errors = new[] { Global.InvalidLogin } });

            await _signInManager.SignInAsync(user, isPersistent: false);

            // Only go back to a page of THIS site. An outside returnUrl would be an "open redirect"
            // (a link that logs you in and then sends you to a fake copy of the site).
            var redirectUrl = Url.IsLocalUrl(input.ReturnUrl)
                ? input.ReturnUrl
                : Url.Action("Index", "Home", new { area = "Admin" });

            return Json(new { success = true, returnUrl = redirectUrl });
        }

        // ================= Forgot password (Web): a reset LINK by email =================
        // 1. GET  ForgotPassword  -> the user types their email
        // 2. POST ForgotPassword  -> we email a one-time link (valid 1 hour, see Program.cs)
        // 3. GET  ResetPassword?email=..&token=..  (the link)  -> the user types a new password
        // 4. POST ResetPassword   -> Identity checks the token and saves the new password

        [HttpGet]
        public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.Auth)]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel input)
        {
            if (!ModelState.IsValid)
                return View(input);

            // Staff accounts usually use their email as the user name, so we look in both.
            var user = await _userManager.FindByEmailAsync(input.Email) ?? await _userManager.FindByNameAsync(input.Email);
            var recipient = user?.Email ?? (IsEmail(user?.UserName) ? user!.UserName : null);

            if (user != null && user.IsActive && !user.IsDeleted && recipient != null
                && !await _userManager.IsInRoleAsync(user, RoleNames.User))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var link = Url.Action(nameof(ResetPassword), "Account", new { email = recipient, token }, Request.Scheme)!;

                var body = $"""
                    <p>{Global.Hello} {WebUtility.HtmlEncode(user.FullName)},</p>
                    <p>{Global.ResetEmailText}</p>
                    <p><a href="{link}">{Global.ResetPassword}</a></p>
                    <p>{Global.ResetEmailIgnore}</p>
                    """;

                await _emailSender.SendAsync(recipient, Global.ResetPassword, body);
            }

            // Always the same answer (whether the account exists or not).
            ViewData["Sent"] = true;
            return View(new ForgotPasswordViewModel());
        }

        [HttpGet]
        public IActionResult ResetPassword(string? email, string? token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
                return RedirectToAction(nameof(Login));

            return View(new ResetPasswordViewModel { Email = email, Token = token });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(RateLimitPolicies.Auth)]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel input)
        {
            if (!ModelState.IsValid)
                return View(input);

            var user = await _userManager.FindByEmailAsync(input.Email) ?? await _userManager.FindByNameAsync(input.Email);
            if (user == null || !user.IsActive || user.IsDeleted)
            {
                ModelState.AddModelError(string.Empty, Global.InvalidResetLink);
                return View(input);
            }

            // Checks the token (one-time, expires) and saves the password. It also changes the user's
            // security stamp, so every other signed-in session of this user is signed out.
            var result = await _userManager.ResetPasswordAsync(user, input.Token, input.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty,
                        error.Code == "InvalidToken" ? Global.InvalidResetLink : error.Description);
                return View(input);
            }

            TempData["SuccessMessage"] = Global.PasswordChanged;
            return RedirectToAction(nameof(Login));
        }

        private static bool IsEmail(string? value) => value != null && new EmailAddressAttribute().IsValid(value);

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied() => View();

        [HttpGet]
        public IActionResult NotFoundPage() => View();

        private IActionResult RedirectToDashboard() => RedirectToAction("Index", "Home", new { area = "Admin" });
    }
}
