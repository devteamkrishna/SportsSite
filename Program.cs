using Microsoft.EntityFrameworkCore;
using SportsSite.config;
using SportsSite.Data;
using SportsSite.IServices;
using SportsSite.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.DependencyInjection;
using Umbraco.Cms.Infrastructure.Examine;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddSession();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("UmbracoDbDSN")));

// ✅ Register your custom service here
builder.Services.AddScoped<IWishlistService, WishlistService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<SportsSite.IServices.IEmailService, SportsSite.Services.EmailService>();
builder.Services.AddHttpClient<IShiprocketService, ShiprocketService>();


builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddDeliveryApi()
    .AddComposers()
    .AddExamine()
    .Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();
app.UseSession(); // ✅ Enables session middleware

//app.Use(async (context, next) =>
//{
//    context.Response.Headers.Add("X-Frame-Options", "SAMEORIGIN");
//    await next();
//});

app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value?.ToLower();

    // Skip X-Frame-Options for PayPal-related pages
    if (path != null && path.Contains("/checkout/ordersummary"))
    {
        // Do NOT add X-Frame-Options
    }
    else
    {
        context.Response.Headers.Add("X-Frame-Options", "SAMEORIGIN");
    }

    await next();
});

app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        //u.EndpointRouteBuilder.MapControllerRoute(
        //    name: "custom_controllers",
        //    pattern: "custom/{controller}/{action=Index}/{id?}"
        //);
        u.UseInstallerEndpoints();
        u.UseBackOfficeEndpoints();
        // ? Custom route with safe prefix to avoid conflicts
        u.EndpointRouteBuilder.MapControllerRoute(
            name: "custom_controllers",
            pattern: "custom/{controller}/{action=Index}/{id?}"
        );
        u.UseWebsiteEndpoints();
    });


await app.RunAsync();
