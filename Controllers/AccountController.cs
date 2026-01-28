using LVCloneExam.Data;
using LVCloneExam.Models;
using LVCloneExam.Services;
using LVCloneExam.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    private static string ModelStateReasons(ModelStateDictionary modelState)
    {
        var errs = modelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? e.Exception?.Message : e.ErrorMessage)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!.Trim())
            .Distinct()
            .ToList();

        return errs.Count == 0 ? "Dữ liệu đăng ký không hợp lệ." : string.Join("\n", errs);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        if (!ModelState.IsValid) return View(vm);

        var user = await _userManager.FindByEmailAsync(vm.Email);
        if (user == null)
        {
            ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
            return View(vm);
        }

        var result = await _signInManager.PasswordSignInAsync(user.UserName!, vm.Password, vm.RememberMe, lockoutOnFailure: false);
        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
        return View(vm);
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        // Always log the registration attempt (success or failure).
        var attempt = new RegistrationAttempt
        {
            Email = vm.Email ?? "",
            FullName = vm.FullName,
            Phone = vm.Phone,
            CreatedAt = DateTime.UtcNow,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers["User-Agent"].ToString(),
            IsSuccess = false
        };

        if (!ModelState.IsValid)
        {
            attempt.FailureReasons = ModelStateReasons(ModelState);
            _db.RegistrationAttempts.Add(attempt);
            await _db.SaveChangesAsync();
            return View(vm);
        }

        var existing = await _userManager.FindByEmailAsync(vm.Email);
        if (existing != null)
        {
            ModelState.AddModelError("", "Email đã tồn tại.");

            attempt.FailureReasons = "Email đã tồn tại.";
            _db.RegistrationAttempts.Add(attempt);
            await _db.SaveChangesAsync();
            return View(vm);
        }

        var user = new ApplicationUser
        {
            UserName = vm.Email,
            Email = vm.Email,
            FullName = vm.FullName,
            PhoneNumber = vm.Phone,
            EmailConfirmed = true
        };

        var created = await _userManager.CreateAsync(user, vm.Password);
        if (!created.Succeeded)
        {
            foreach (var e in created.Errors)
                ModelState.AddModelError("", e.Description);

            attempt.FailureReasons = string.Join("\n", created.Errors.Select(e => e.Description).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
            _db.RegistrationAttempts.Add(attempt);
            await _db.SaveChangesAsync();

            return View(vm);
        }

        // Log successful registration
        attempt.IsSuccess = true;
        attempt.UserId = user.Id;
        attempt.FailureReasons = null;
        _db.RegistrationAttempts.Add(attempt);
        await _db.SaveChangesAsync();

        await _userManager.AddToRoleAsync(user, Roles.Customer);
        await _signInManager.SignInAsync(user, isPersistent: true);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
