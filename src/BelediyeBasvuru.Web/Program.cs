
using BelediyeBasvuru.Core.Entities;
using BelediyeBasvuru.Infrastructure;
using BelediyeBasvuru.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// Veritabanı ve Infrastructure servisleri
builder.Services.AddInfrastructure(builder.Configuration);

// Identity ayarları
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Cookie ayarları
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/Login";

    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
});

var app = builder.Build();

// Roller ve Admin hesabı
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager =
        services.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager =
        services.GetRequiredService<UserManager<Kullanici>>();

    string[] roller =
    {
        "Vatandas",
        "Admin",
        "Personel"
    };

    foreach (var rol in roller)
    {
        if (!await roleManager.RoleExistsAsync(rol))
        {
            var sonuc = await roleManager.CreateAsync(
                new IdentityRole(rol));

            if (!sonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    $"'{rol}' rolü oluşturulamadı.");
            }
        }
    }

    // Yalnızca Development ortamında mevcut hesabı Admin yap.
    if (app.Environment.IsDevelopment())
    {
        var adminEmail =
            builder.Configuration["AdminBootstrap:Email"];

        if (!string.IsNullOrWhiteSpace(adminEmail))
        {
            var adminUser =
                await userManager.FindByEmailAsync(adminEmail);

            if (adminUser != null)
            {
                if (!await userManager.IsInRoleAsync(
                    adminUser, "Admin"))
                {
                    var sonuc = await userManager.AddToRoleAsync(
                        adminUser, "Admin");

                    if (!sonuc.Succeeded)
                    {
                        var hatalar = string.Join(
                            ", ",
                            sonuc.Errors.Select(x => x.Description));

                        throw new InvalidOperationException(
                            "Admin rolü atanamadı: " + hatalar);
                    }
                }
            }
        }
    }
}

// HTTP pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Varsayılan route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
