using Fundwise.Models;
using Fundwise.Models.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Fundwise.Controllers
{
    [Authorize]
    public class AccountsController : Controller
    {
        private readonly IAccountRepository _accounts;
        private readonly IMiniAccountRepository _minis;
        private readonly IMiniAccountService _service;
        private readonly UserManager<ApplicationUser> _users;

        public AccountsController(IAccountRepository accounts, IMiniAccountRepository minis, IMiniAccountService service, UserManager<ApplicationUser> users)
        { _accounts = accounts; _minis = minis; _service = service; _users = users; }

        private async Task<string?> CurrentUserId() => (await _users.GetUserAsync(User))?.Id;

        private async Task<AccountsVm?> BuildVmAsync(string userId)
        {
            var account = await _accounts.GetByUserIdAsync(userId);
            if (account == null) return null;
            var minis = (await _minis.GetByAccountIdAsync(account.Id)).Where(m => !m.IsDeleted).ToList();
            var summary = new AccountSummary { Total = account.Balance, Allocated = minis.Where(m => m.Balance > 0).Sum(m => m.Balance), Overspent = minis.Sum(m => m.Overspent) };
            return new AccountsVm { Main = new WalletContext { Account = account, Summary = summary }, Minis = minis };
        }

        public async Task<IActionResult> Index()
        {
            var userId = await CurrentUserId(); if (userId == null) return Challenge();
            var vm = await BuildVmAsync(userId); if (vm == null) return NotFound("Main account not found.");
            return View(vm);
        }

        [HttpGet] public async Task<IActionResult> Content()
        {
            var userId = await CurrentUserId(); if (userId == null) return Unauthorized();
            var vm = await BuildVmAsync(userId); if (vm == null) return NotFound();
            return PartialView("_AccountsContent", vm);
        }

        [HttpGet] public IActionResult Create() => View(new MiniAccountForm());

        [HttpPost] [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MiniAccountForm form)
        {
            if (!ModelState.IsValid) return View(form);
            var userId = await CurrentUserId(); if (userId == null) return Challenge();
            var result = await _service.CreateAsync(userId, form);
            if (!result.Ok) { ModelState.AddModelError(string.Empty, result.Message); return View(form); }
            TempData["Success"] = result.Message; return RedirectToAction(nameof(Index));
        }

        [HttpGet] public async Task<IActionResult> Edit(int id)
        {
            var userId = await CurrentUserId(); if (userId == null) return Challenge();
            var mini = await _service.GetAsync(userId, id); if (mini == null) return NotFound();
            return View(new MiniAccountForm { Id = mini.Id, Name = mini.Name, Tag = mini.Tag, Description = mini.Description, Budget = mini.Budget });
        }

        [HttpPost] [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(MiniAccountForm form)
        {
            if (!ModelState.IsValid) return View(form);
            var userId = await CurrentUserId(); if (userId == null) return Challenge();
            var result = await _service.UpdateAsync(userId, form);
            if (!result.Ok) { ModelState.AddModelError(string.Empty, result.Message); return View(form); }
            TempData["Success"] = result.Message; return RedirectToAction(nameof(Index));
        }

        [HttpPost] [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = await CurrentUserId(); if (userId == null) return Unauthorized();
            var result = await _service.DeleteAsync(userId, id);
            return Json(new { success = result.Ok, message = result.Message });
        }
    }
}
