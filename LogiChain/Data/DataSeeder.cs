using LogiChain.Helpers;
using LogiChain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LogiChain.Data
{
    public static class DataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var config = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DataSeeder");

            if (config.GetValue("Database:MigrateOnStartup", true))
                await db.Database.MigrateAsync();

            await SeedRolesAndAdminAsync(services, config, logger);

            if (config.GetValue("Seed:DemoData", false))
                await SeedDemoCompanyAsync(db);
        }

        private static async Task SeedRolesAndAdminAsync(IServiceProvider services, IConfiguration config, ILogger logger)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var roleName in Roles.Names)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                    await roleManager.CreateAsync(new IdentityRole(roleName));
            }

            var adminEmail = config["Seed:AdminEmail"] ?? "admin@logichain.com";
            if (await userManager.FindByEmailAsync(adminEmail) != null) return;

            var password = config["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Seed:AdminPassword is not set; the initial admin account was not created.");
                return;
            }

            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "مدير النظام"
            };

            var result = await userManager.CreateAsync(admin, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, Roles.Admin);
                logger.LogInformation("Initial admin account {Email} created.", adminEmail);
            }
            else
            {
                logger.LogError("Could not create admin: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        private static async Task SeedDemoCompanyAsync(ApplicationDbContext db)
        {
            if (await db.Companies.AnyAsync()) return;

            var company = new Company { Name = "FastRoute Logistics" };
            company.Warehouses.Add(new Warehouse
            {
                Name = "مستودع حماة الرئيسي",
                Address = "حماة - طريق حلب الدولي",
                MaxCapacity = 50_000
            });
            db.Companies.Add(company);
            await db.SaveChangesAsync();
        }
    }
}
