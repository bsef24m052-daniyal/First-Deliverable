
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Fundwise.Data;
using Fundwise.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Fundwise.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required]
            [Display(Name = "Full Name")]
            public string FullName { get; set; } = string.Empty;

            [Required]
            [Display(Name = "CNIC")]
            [RegularExpression(@"^\d{5}-\d{7}-\d$",
                ErrorMessage = "Enter CNIC in 00000-0000000-0 format.")]
            public string CNIC { get; set; } = string.Empty;

            [Required]
            [StringLength(20, MinimumLength = 10)]
            [RegularExpression("^[0-9]{10,20}$", ErrorMessage = "Account number must contain 10 to 20 digits.")]
            [Display(Name = "Account Number")]
            public string AccountNumber { get; set; } = string.Empty;

            [Required]
            [Phone]
            [Display(Name = "Mobile Number")]
            public string MobileNumber { get; set; } = string.Empty;

            [Required]
            [DataType(DataType.Date)]
            [Display(Name = "Date of Birth")]
            public DateTime DateOfBirth { get; set; }

            [Required]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;

            [Required]
            [StringLength(100, MinimumLength = 8)]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Required]
            [DataType(DataType.Password)]
            [Compare("Password")]
            [Display(Name = "Confirm Password")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (await _context.Accounts.AnyAsync(a => a.AccountNumber == Input.AccountNumber.Trim()))
            {
                ModelState.AddModelError("Input.AccountNumber", "This account number is already registered.");
                return Page();
            }

            var user = new ApplicationUser
            {
                UserName = Input.Email.Trim(),
                Email = Input.Email.Trim(),
                FullName = Input.FullName.Trim(),
                CNIC = Input.CNIC.Trim(),
                AccountNumber = Input.AccountNumber.Trim(),
                MobileNumber = Input.MobileNumber.Trim(),
                PhoneNumber = Input.MobileNumber.Trim(),
                DateOfBirth = Input.DateOfBirth
            };

            var result = await _userManager.CreateAsync(user, Input.Password);

            if (result.Succeeded)
            {
                var account = new Fundwise.Models.Account
                {
                    UserId = user.Id,
                    AccountNumber = user.AccountNumber!,
                    HolderName = user.FullName,
                    Balance = 100000m,
                    CreatedAt = DateTime.UtcNow
                };

                try
                {
                    _context.Accounts.Add(account);
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    // Avoid leaving an Identity user without a provisioned banking account.
                    _context.Entry(account).State = EntityState.Detached;
                    await _userManager.DeleteAsync(user);
                    ModelState.AddModelError(string.Empty, "Account setup failed. Please try registration again.");
                    return Page();
                }

                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }
    }
}
