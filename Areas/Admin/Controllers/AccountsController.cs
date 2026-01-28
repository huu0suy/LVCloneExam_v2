using LVCloneExam.Data;
using LVCloneExam.Models;
using LVCloneExam.Services;
using LVCloneExam.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class AccountsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync();

        // Map RegisteredAt from successful attempts (if available)
        var registeredAtMap = await _db.RegistrationAttempts
            .AsNoTracking()
            .Where(a => a.IsSuccess && a.UserId != null)
            .GroupBy(a => a.UserId!)
            .Select(g => new { UserId = g.Key, RegisteredAt = g.Max(x => x.CreatedAt) })
            .ToDictionaryAsync(x => x.UserId, x => (DateTime?)x.RegisteredAt);

        // Orders count per user
        var orderCountMap = await _db.Orders
            .AsNoTracking()
            .Where(o => o.UserId != null)
            .GroupBy(o => o.UserId!)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);

        var successRows = new List<AdminUserRow>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var isSeedAdmin = string.Equals(u.Email, "admin@demo.com", StringComparison.OrdinalIgnoreCase);

            successRows.Add(new AdminUserRow
            {
                Id = u.Id,
                Email = u.Email ?? "",
                FullName = u.FullName,
                Phone = u.PhoneNumber,
                Roles = roles.Count == 0 ? "—" : string.Join(", ", roles),
                RegisteredAt = registeredAtMap.TryGetValue(u.Id, out var ra) ? ra : null,
                OrderCount = orderCountMap.TryGetValue(u.Id, out var c) ? c : 0,
                IsSeedAdmin = isSeedAdmin
            });
        }

        var failedRows = await _db.RegistrationAttempts
            .AsNoTracking()
            .Where(a => !a.IsSuccess)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AdminFailedRegistrationRow
            {
                Id = a.Id,
                CreatedAt = a.CreatedAt,
                Email = a.Email,
                FullName = a.FullName,
                Phone = a.Phone,
                FailureReasons = a.FailureReasons,
                IpAddress = a.IpAddress
            })
            .Take(250)
            .ToListAsync();

        var vm = new AdminAccountsViewModel
        {
            SuccessfulUsers = successRows,
            FailedRegistrations = failedRows
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAttempt(int id)
    {
        var attempt = await _db.RegistrationAttempts.FirstOrDefaultAsync(a => a.Id == id);
        if (attempt == null)
        {
            TempData["Toast"] = "Không tìm thấy bản ghi đăng ký.";
            return RedirectToAction(nameof(Index));
        }

        _db.RegistrationAttempts.Remove(attempt);
        await _db.SaveChangesAsync();
        TempData["Toast"] = "Đã xóa bản ghi đăng ký thất bại.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            TempData["Toast"] = "Không tìm thấy tài khoản.";
            return RedirectToAction(nameof(Index));
        }

        // Prevent deleting the seeded demo admin to avoid locking yourself out.
        if (string.Equals(user.Email, "admin@demo.com", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Toast"] = "Không thể xóa admin demo (admin@demo.com).";
            return RedirectToAction(nameof(Index));
        }

        var res = await _userManager.DeleteAsync(user);
        if (!res.Succeeded)
        {
            TempData["Toast"] = string.Join("; ", res.Errors.Select(e => e.Description));
        }
        else
        {
            TempData["Toast"] = "Đã xóa tài khoản.";
        }

        return RedirectToAction(nameof(Index));
    }
}
