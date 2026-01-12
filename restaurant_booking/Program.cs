using Microsoft.EntityFrameworkCore;
using restaurant_booking;
using restaurant_booking.data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<RestaurantBookingContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".RestaurantBooking.Session";
});

builder.Services.AddControllersWithViews();

var app = builder.Build();
app.UseSession();
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/Admin"))
    {
        var role = context.Session.GetString("Role");
        if (role != "admin")
        {
            context.Response.Redirect("/User/Login?returnUrl=" + Uri.EscapeDataString(context.Request.Path));
            return;
        }
    }
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

/*app.MapAreaControllerRoute(
    name: "Admin",
    areaName: "Admin",
*//*    pattern: "Admin/{controller=UserAdmin}/{action=Index}/{id?}"
*//*                
pattern: "{area:exists}/{controller=UserAdmin}/{action=Index}/{id?}"

    );*/

/*app.MapGet("/go-admin", context =>
{
    var role = context.Session.GetString("Role");
    if (role == "admin")
    {
        context.Response.Redirect("/Admin/HomeAdmin/Index");
    }
    else
    {
        context.Response.Redirect("/User/Login?returnUrl=/Admin/HomeAdmin/Index");
    }
    return Task.CompletedTask;
});*/

app.Run();