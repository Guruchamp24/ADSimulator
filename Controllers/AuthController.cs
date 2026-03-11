using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ADSimulator.Data;
using ADSimulator.Models;

namespace ADSimulator.Controllers
{
    public class AuthController : Controller
    {
        private readonly AppDbContext _db;
        private const int MaxFailedAttempts = 3;

        public AuthController(AppDbContext db)
        {
            _db = db;
        }

        public IActionResult LoginSimulator()
        {
            return View(new LoginSimulatorViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginSimulator(LoginSimulatorViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var user = await _db.Users
                .Include(u => u.OU)
                .FirstOrDefaultAsync(u => u.Username == vm.Username);

            // User not found
            if (user == null)
            {
                vm.ResultMessage = $"❌ Authentication Failed: User '{vm.Username}' does not exist in the directory.";
                vm.ResultType = "danger";
                return View(vm);
            }

            // Account disabled
            if (!user.IsEnabled)
            {
                vm.ResultMessage = $"🚫 Authentication Failed: Account '{vm.Username}' is disabled by the administrator.";
                vm.ResultType = "warning";
                return View(vm);
            }

            // Account locked
            if (user.IsLocked)
            {
                vm.ResultMessage = $"🔒 Authentication Failed: Account '{vm.Username}' is locked out after {MaxFailedAttempts} failed attempts. Contact your administrator.";
                vm.ResultType = "danger";
                return View(vm);
            }

            // Check password
            if (!PasswordHelper.Verify(vm.Password, user.PasswordHash))
            {
                user.FailedLoginAttempts++;

                if (user.FailedLoginAttempts >= MaxFailedAttempts)
                {
                    user.IsLocked = true;
                    await _db.SaveChangesAsync();
                    vm.ResultMessage = $"🔒 Account '{vm.Username}' has been LOCKED after {MaxFailedAttempts} failed login attempts. Contact your administrator to unlock.";
                    vm.ResultType = "danger";
                }
                else
                {
                    await _db.SaveChangesAsync();
                    int remaining = MaxFailedAttempts - user.FailedLoginAttempts;
                    vm.ResultMessage = $"❌ Authentication Failed: Invalid password for '{vm.Username}'. {remaining} attempt(s) remaining before lockout.";
                    vm.ResultType = "danger";
                }

                return View(vm);
            }

            // Success
            user.FailedLoginAttempts = 0;
            user.LastLogin = DateTime.Now;
            await _db.SaveChangesAsync();

            vm.ResultMessage = $"✅ Authentication Successful! Welcome, {user.FullName}";
            vm.ResultType = "success";
            vm.AuthenticatedUser = user;

            return View(vm);
        }
    }
}
