using Microsoft.EntityFrameworkCore;
using ADSimulator.Data;
using ADSimulator.Models;

var builder = WebApplication.CreateBuilder(args);

// Add MVC
builder.Services.AddControllersWithViews();

// SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=adsimulator.db"));

var app = builder.Build();

// Ensure DB is created and seed default data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    // Seed default OUs and admin user if empty
    if (!db.OrganizationalUnits.Any())
    {
        var itOU = new OrganizationalUnit { Name = "IT Department", Description = "Information Technology staff" };
        var hrOU = new OrganizationalUnit { Name = "HR Department", Description = "Human Resources staff" };
        var mgmtOU = new OrganizationalUnit { Name = "Management", Description = "Company management and executives" };

        db.OrganizationalUnits.AddRange(itOU, hrOU, mgmtOU);
        db.SaveChanges();

        // Seed sample users
        db.Users.AddRange(
            new ADUser
            {
                Username = "admin",
                FullName = "System Administrator",
                Email = "admin@company.local",
                PasswordHash = PasswordHelper.Hash("Admin@123"),
                OUId = itOU.Id,
                IsEnabled = true
            },
            new ADUser
            {
                Username = "jdoe",
                FullName = "John Doe",
                Email = "jdoe@company.local",
                PasswordHash = PasswordHelper.Hash("Pass123"),
                OUId = hrOU.Id,
                IsEnabled = true
            },
            new ADUser
            {
                Username = "locked.user",
                FullName = "Locked Test User",
                Email = "locked@company.local",
                PasswordHash = PasswordHelper.Hash("Test123"),
                OUId = itOU.Id,
                IsEnabled = true,
                IsLocked = true,
                FailedLoginAttempts = 3
            }
        );
        db.SaveChanges();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
