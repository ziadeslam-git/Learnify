using Learnify.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Learnify.Controllers
{
    public class AuthController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public AuthController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet("auth/login")]
        public IActionResult Login()
        {
            if (User.Identity is { IsAuthenticated: true })
            {
                return RedirectToAction("Index", "Dashboard");
            }

            return View();
        }

        [HttpGet("auth/google-login")]
        [RequireHttps]
        public IActionResult GoogleLogin()
        {
            var redirectUrl = Url.Action("GoogleCallback", "Auth");
            var properties = _signInManager.ConfigureExternalAuthenticationProperties(
                GoogleDefaults.AuthenticationScheme,
                redirectUrl);
            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        [HttpGet("auth/google-callback")]
        public async Task<IActionResult> GoogleCallback()
        {
            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                TempData["Error"] = "حدث خطأ أثناء محاولة تسجيل الدخول باستخدام Google.";
                return RedirectToAction(nameof(Login));
            }

            var googleId = info.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var displayName = info.Principal.FindFirstValue(ClaimTypes.Name) ?? "مستخدم جديد";
            var profilePicture = info.Principal.FindFirstValue("picture");

            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "لم نتمكن من الحصول على البريد الإلكتروني الخاص بك من Google.";
                return RedirectToAction(nameof(Login));
            }

            // Check if user already exists
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                // New user
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    DisplayName = displayName,
                    ProfilePicture = profilePicture,
                    GoogleId = googleId,
                    CreatedAt = DateTime.UtcNow,
                    LastLoginAt = DateTime.UtcNow,
                    IsActive = true
                };

                var createResult = await _userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    TempData["Error"] = "حدث خطأ أثناء إنشاء حسابك الجديد.";
                    return RedirectToAction(nameof(Login));
                }
                
                await _userManager.AddLoginAsync(user, info);
            }
            else
            {
                // Existing user
                user.LastLoginAt = DateTime.UtcNow;
                if (!string.IsNullOrEmpty(profilePicture) && user.ProfilePicture != profilePicture)
                {
                    user.ProfilePicture = profilePicture;
                }
                if (string.IsNullOrEmpty(user.GoogleId) && !string.IsNullOrEmpty(googleId))
                {
                    user.GoogleId = googleId;
                }
                
                await _userManager.UpdateAsync(user);
                
                // Ensure external login exists for this user just in case
                var logins = await _userManager.GetLoginsAsync(user);
                if (!logins.Any(l => l.LoginProvider == info.LoginProvider && l.ProviderKey == info.ProviderKey))
                {
                    await _userManager.AddLoginAsync(user, info);
                }
            }

            await _signInManager.SignInAsync(user, isPersistent: true);
            return RedirectToAction("Index", "Dashboard");
        }

        [HttpPost("auth/logout")]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}
