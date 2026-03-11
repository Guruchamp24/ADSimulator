using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ADSimulator.Data;
using ADSimulator.Models;

namespace ADSimulator.Controllers
{
    public class UsersController : Controller
    {
        private readonly AppDbContext _db;

        public UsersController(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index(string? search, int? ouId)
        {
            var query = _db.Users.Include(u => u.OU).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(u => u.Username.Contains(search) || u.FullName.Contains(search) || u.Email.Contains(search));

            if (ouId.HasValue)
                query = query.Where(u => u.OUId == ouId.Value);

            var vm = new UserListViewModel
            {
                Users = await query.OrderBy(u => u.Username).ToListAsync(),
                SearchQuery = search,
                FilterOUId = ouId,
                OUs = await _db.OrganizationalUnits.OrderBy(o => o.Name).ToListAsync()
            };

            return View(vm);
        }

        public async Task<IActionResult> Create()
        {
            var ous = await _db.OrganizationalUnits.OrderBy(o => o.Name).ToListAsync();
            if (!ous.Any())
            {
                TempData["Warning"] = "Please create an Organizational Unit first before adding users.";
                return RedirectToAction("Create", "OU");
            }

            return View(new CreateUserViewModel { OUs = ous });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel vm)
        {
            vm.OUs = await _db.OrganizationalUnits.OrderBy(o => o.Name).ToListAsync();

            if (!ModelState.IsValid) return View(vm);

            if (await _db.Users.AnyAsync(u => u.Username == vm.Username))
            {
                ModelState.AddModelError("Username", "Username already exists.");
                return View(vm);
            }

            var user = new ADUser
            {
                Username = vm.Username,
                FullName = vm.FullName,
                Email = vm.Email,
                PasswordHash = PasswordHelper.Hash(vm.Password),
                IsEnabled = vm.IsEnabled,
                OUId = vm.OUId
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var user = await _db.Users.Include(u => u.OU).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();
            return View(user);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            var vm = new CreateUserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                Password = "placeholder",
                ConfirmPassword = "placeholder",
                OUId = user.OUId,
                IsEnabled = user.IsEnabled,
                OUs = await _db.OrganizationalUnits.OrderBy(o => o.Name).ToListAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CreateUserViewModel vm)
        {
            vm.OUs = await _db.OrganizationalUnits.OrderBy(o => o.Name).ToListAsync();

            // Remove password validation for edit
            ModelState.Remove("Password");
            ModelState.Remove("ConfirmPassword");

            if (!ModelState.IsValid) return View(vm);

            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            user.FullName = vm.FullName;
            user.Email = vm.Email;
            user.OUId = vm.OUId;
            user.IsEnabled = vm.IsEnabled;

            // Only update password if a new one is provided
            if (!string.IsNullOrWhiteSpace(vm.Password) && vm.Password != "placeholder")
            {
                if (vm.Password.Length < 6)
                {
                    ModelState.AddModelError("Password", "Password must be at least 6 characters.");
                    return View(vm);
                }
                user.PasswordHash = PasswordHelper.Hash(vm.Password);
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = $"User '{user.Username}' updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            _db.Users.Remove(user);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' deleted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unlock(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            user.IsLocked = false;
            user.FailedLoginAttempts = 0;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' has been unlocked.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEnabled(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            user.IsEnabled = !user.IsEnabled;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' is now {(user.IsEnabled ? "enabled" : "disabled")}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, string newPassword, string confirmPassword)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (newPassword.Length < 6)
            {
                TempData["Error"] = "Password must be at least 6 characters.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Passwords do not match.";
                return RedirectToAction(nameof(Details), new { id });
            }

            user.PasswordHash = PasswordHelper.Hash(newPassword);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Password for '{user.Username}' has been reset.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
