using SV22T1020219.BusinessLayers;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký các dịch vụ MVC
builder.Services.AddControllersWithViews();

// 2. ĐĂNG KÝ HÀM NÀY ĐỂ FIX LỖI (Cho phép truy cập HttpContext trong View/Partial View)
builder.Services.AddHttpContextAccessor();

// 3. Cấu hình Session (Dùng để lưu giỏ hàng tạm thời)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60); // Giữ giỏ hàng trong 60 phút
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// 4. Cấu hình Authentication (Cookie riêng biệt cho Customer)
builder.Services.AddAuthentication("CustomerCookie")
    .AddCookie("CustomerCookie", options =>
    {
        options.Cookie.Name = "SV22T1020219.Customer.Auth"; //
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
    });

// 5. Lấy Connection String và Khởi tạo Business Layer
string connectionString = builder.Configuration.GetConnectionString("LiteCommerceDB")
    ?? throw new InvalidOperationException("ConnectionString 'LiteCommerceDB' not found.");
SV22T1020219.BusinessLayers.Configuration.Initialize(connectionString);

var app = builder.Build();

// 6. Cấu hình Middleware Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

// Thứ tự Kích hoạt Session và Auth rất quan trọng
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();