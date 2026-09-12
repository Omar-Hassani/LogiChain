using LogiChain.Data;
using LogiChain.Hubs;
using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Repositories;
using LogiChain.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ✅ التعديل: إضافة .AddDefaultUI() لضمان ظهور صفحات الدخول والتسجيل الافتراضية
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => {
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;

    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddDefaultUI(); // 🔥 أضف هذا السطر هنا يا هندسة

builder.Services.AddControllersWithViews();

// 🔥 حل المشكلة: تفعيل خدمات الـ Razor Pages المطلوبة لواجهات الـ Identity
builder.Services.AddRazorPages();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddSignalR(); // تفعيل خدمات السيجنال آر

builder.Services.AddHostedService<ShipmentMonitorService>();

// تسجيل خدمة إرسال البريد الإلكتروني
builder.Services.AddTransient<IEmailSenderService, EmailSenderService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 🔥 خطوة أمنية حرجة جداً: يجب التحقق من الهوية أولاً ثم الصلاحيات بالترتيب الصحيح!
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.MapHub<TrackingHub>("/trackingHub"); // تحديد الرابط الخاص بالاتصال اللحظي


// 💡 كود مؤقت لحقن بيانات تجريبية للفحص (Data Seeding)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<LogiChain.Data.ApplicationDbContext>();

    // التأكد من أن قاعدة البيانات تحتوي على شركة واحدة على الأقل
    if (!context.Companies.Any())
    {
        var testCompany = new LogiChain.Models.Company { Name = "FastRoute Logistics" };
        context.Companies.Add(testCompany);
        context.SaveChanges();

        // إضافة مستودع تابع لهذه الشركة
        if (!context.Warehouses.Any())
        {
            context.Warehouses.Add(new LogiChain.Models.Warehouse
            {
                Name = "Main Hama Warehouse",
                Address = "Hama - Aleppo Highway",
                MaxCapacity = 1000,
                CurrentCapacity = 0,
                CompanyId = testCompany.Id
            });
            context.SaveChanges();
        }
    }
}

// تشغيل الـ Database Seeding للأدوار والمستخدمين
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await LogiChain.Data.DataSeeder.SeedRolesAndUsersAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database roles.");
    }
}

app.Run();