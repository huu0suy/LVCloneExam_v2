using LVCloneExam.Data;
using LVCloneExam.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LVCloneExam.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class PaymentsController : Controller
{
    private readonly ApplicationDbContext _db;

    public PaymentsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var txs = await _db.PaymentTransactions
            .Include(t => t.Order)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return View(txs);
    }
}
