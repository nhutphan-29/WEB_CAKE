using CakeShop.Data;
using CakeShop.Helpers;
using CakeShop.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Owl.reCAPTCHA;
using Web.Helpers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

// Database
builder.Services.AddDbContext<CakeshopContext>(options => {
    options.UseSqlServer(builder.Configuration.GetConnectionString("CakeShop"));
});

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => {
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Tăng timeout
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".CakeShop.Session";
});

// AutoMapper
builder.Services.AddAutoMapper(typeof(AutoMapperProfile));

// Authentication
builder.Services.AddAuthentication(options => {
    options.DefaultScheme = "CustomerCookie";
    options.DefaultChallengeScheme = "CustomerCookie";
})
.AddCookie("CustomerCookie", options => {
    options.LoginPath = "/KhachHang/DangNhap";
    options.AccessDeniedPath = "/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(10);
    options.SlidingExpiration = true;
})
.AddCookie("AdminCookie", options => {
    options.LoginPath = "/Admin/Login";
    options.AccessDeniedPath = "/Admin/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
});

// Services
builder.Services.AddScoped<IVnPayService, VnPayService>();

// reCAPTCHA
builder.Services.AddreCAPTCHAV2(x => {
    x.SiteKey = "6LeyNwsqAAAAAOUd8nzWwDKPaBJgXbE-myPpNrzX";
    x.SiteSecret = "6LeyNwsqAAAAALA8QbnO10FrD4iQ9Q_bCWwVb5Wg";
});

// Paypal
builder.Services.AddSingleton(x => new PaypalClient(
    builder.Configuration["Paypal:ClientId"],
    builder.Configuration["Paypal:ClientSecret"],
    builder.Configuration["Paypal:Mode"]
));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseSession();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// ========== SỬA PHẦN ROUTING ==========
app.MapControllerRoute(
    name: "product-detail",
    pattern: "san-pham/{slug}",
    defaults: new { controller = "HangHoa", action = "Detail" });

app.MapControllerRoute(
    name: "product-detail-old",
    pattern: "HangHoa/Detail/{id:int}",
    defaults: new { controller = "HangHoa", action = "DetailById" });

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Admin}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();