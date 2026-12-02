using Microsoft.AspNetCore.Authentication.Cookies;
using SLib23T1020520.BusinessLayer;
using SLib23T1020520.DataLayer.Interfaces;
using SLib23T1020520.DataLayer.SQLServer;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

var cultureInfo = new CultureInfo("vi-VN");

CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// Đăng ký DbHelper
builder.Services.AddSingleton<DbHelper>();

// ĐĂNG KÝ REPOSITORIES
builder.Services.AddScoped<IAuthorRepository, AuthorRepository>();
builder.Services.AddScoped<IPublisherRepository, PublisherRepository>();
builder.Services.AddScoped<ILanguageRepository, LanguageRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ILocationRepository, LocationRepository>();
builder.Services.AddScoped<IMemberTypeRepository, MemberTypeRepository>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();

// ĐĂNG KÝ SERVICES
builder.Services.AddScoped<AuthorService>();
builder.Services.AddScoped<PublisherService>();
builder.Services.AddScoped<LanguageService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<LocationService>();
builder.Services.AddScoped<MemberTypeService>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<BookService>();
builder.Services.AddScoped<EmployeeService>();

// 4. CẤU HÌNH AUTHENTICATION (Sử dụng Cookie cho ASP.NET Core MVC)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "SLib23T1020520.Auth"; // Tên cookie lưu trên trình duyệt
        options.LoginPath = "/Account/Login";             // Đường dẫn trang đăng nhập khi chưa xác thực
        options.AccessDeniedPath = "/Account/AccessDenied"; // Đường dẫn khi không đủ quyền truy cập
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60); // Thời gian sống của phiên đăng nhập
        options.SlidingExpiration = true;                 // Tự động gia hạn thời gian nếu người dùng còn thao tác
    });

// 5. CẤU HÌNH AUTHORIZATION (Phân quyền theo Policy/Role nếu cần)
builder.Services.AddAuthorization(options =>
{
    // Ví dụ: Định nghĩa policy chỉ dành cho Quản trị viên (nếu có phân vai trò)
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Authentication phải trước Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();