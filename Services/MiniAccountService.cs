using Fundwise.Models;
using Fundwise.Models.Interfaces;

namespace Fundwise.Models.Services
{
    public class MiniAccountService : IMiniAccountService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IMiniAccountRepository _miniAccountRepository;

        public MiniAccountService(IAccountRepository accountRepository, IMiniAccountRepository miniAccountRepository)
        {
            _accountRepository = accountRepository;
            _miniAccountRepository = miniAccountRepository;
        }

        public async Task<IEnumerable<MiniAccount>> GetAllAsync(string userId)
        {
            var account = await _accountRepository.GetByUserIdAsync(userId);
            return account == null ? Enumerable.Empty<MiniAccount>() : await _miniAccountRepository.GetByAccountIdAsync(account.Id);
        }

        public async Task<MiniAccount?> GetAsync(string userId, int miniAccountId)
        {
            var account = await _accountRepository.GetByUserIdAsync(userId);
            return account == null ? null : await _miniAccountRepository.GetByIdAsync(miniAccountId, account.Id);
        }

        public async Task<OpResult> CreateAsync(string userId, MiniAccountForm form)
        {
            var account = await _accountRepository.GetByUserIdAsync(userId);
            if (account == null) return OpResult.Fail("Main account was not found.");
            var active = (await _miniAccountRepository.GetByAccountIdAsync(account.Id)).Where(m => !m.IsDeleted).ToList();
            var allocated = active.Where(m => m.Balance > 0).Sum(m => m.Balance);
            if (!ValidateForm(form, out var error)) return OpResult.Fail(error);
            if (form.Budget > account.Balance - allocated) return OpResult.Fail("The budget exceeds your unallocated balance.");

            var entity = new MiniAccount
            {
                AccountId = account.Id, Name = form.Name.Trim(), Tag = form.Tag.Trim(),
                Description = form.Description?.Trim(), Budget = form.Budget, Balance = form.Budget,
                IsDeleted = false, CreatedAt = DateTime.UtcNow
            };
            var newId = await _miniAccountRepository.CreateAsync(entity);
            return newId > 0 ? OpResult.Success("Mini-account created successfully.") : OpResult.Fail("Mini-account could not be created.");
        }

        public async Task<OpResult> UpdateAsync(string userId, MiniAccountForm form)
        {
            var account = await _accountRepository.GetByUserIdAsync(userId);
            if (account == null) return OpResult.Fail("Main account was not found.");
            if (!ValidateForm(form, out var error)) return OpResult.Fail(error);
            var mini = await _miniAccountRepository.GetByIdAsync(form.Id, account.Id);
            if (mini == null) return OpResult.Fail("Mini-account was not found.");

            var active = (await _miniAccountRepository.GetByAccountIdAsync(account.Id)).Where(m => !m.IsDeleted && m.Id != mini.Id).ToList();
            var availableForThis = account.Balance - active.Where(m => m.Balance > 0).Sum(m => m.Balance);
            var budgetDelta = form.Budget - mini.Budget;
            if (form.Budget > availableForThis) return OpResult.Fail("The requested budget exceeds the amount available for this mini-account.");

            // Preserve the amount already spent/overspent; only adjust remaining balance by the budget change.
            mini.Balance += budgetDelta;
            mini.Name = form.Name.Trim();
            mini.Tag = form.Tag.Trim();
            mini.Description = form.Description?.Trim();
            mini.Budget = form.Budget;
            bool updated = await _miniAccountRepository.UpdateAsync(mini);
            return updated ? OpResult.Success("Mini-account updated successfully.") : OpResult.Fail("No changes were saved.");
        }

        public async Task<OpResult> DeleteAsync(string userId, int miniAccountId)
        {
            var account = await _accountRepository.GetByUserIdAsync(userId);
            if (account == null) return OpResult.Fail("Main account was not found.");
            var mini = await _miniAccountRepository.GetByIdAsync(miniAccountId, account.Id);
            if (mini == null) return OpResult.Fail("Mini-account was not found.");
            if (mini.Balance < 0) return OpResult.Fail("An overspent mini-account cannot be deleted. Settle its negative balance first.");
            bool deleted = await _miniAccountRepository.SoftDeleteAsync(miniAccountId, account.Id);
            return deleted ? OpResult.Success("Mini-account deleted. Its remaining balance is now unallocated.") : OpResult.Fail("Mini-account could not be deleted.");
        }

        private static bool ValidateForm(MiniAccountForm form, out string error)
        {
            if (string.IsNullOrWhiteSpace(form.Name)) { error = "Name is required."; return false; }
            if (form.Name.Trim().Length > 60) { error = "Name must be 60 characters or fewer."; return false; }
            if (string.IsNullOrWhiteSpace(form.Tag)) { error = "Tag is required."; return false; }
            if (form.Tag.Trim().Length > 30) { error = "Tag must be 30 characters or fewer."; return false; }
            if (form.Description?.Length > 200) { error = "Description must be 200 characters or fewer."; return false; }
            if (form.Budget < 0) { error = "Budget cannot be negative."; return false; }
            error = string.Empty; return true;
        }
    }
}
