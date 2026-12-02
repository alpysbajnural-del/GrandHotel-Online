using GrandHotel.Data;
using GrandHotel.Services;
using Microsoft.Data.Sqlite;
using Npgsql;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Diagnostics;
using System.Threading.RateLimiting;
using GrandHotel.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder=WebApplication.CreateBuilder(args);
var dataDirectory=Path.Combine(builder.Environment.ContentRootPath,"App_Data");
Directory.CreateDirectory(dataDirectory);
var dbConnection=builder.Configuration.GetConnectionString("Hotel");
var cloud=!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PORT"));
if(cloud && string.IsNullOrWhiteSpace(dbConnection))
    throw new InvalidOperationException("Cloud hosting requires ConnectionStrings__Hotel (a managed PostgreSQL connection string). SQLite on an ephemeral cloud disk would lose reservations.");
if(!string.IsNullOrWhiteSpace(dbConnection)) {
    if(dbConnection.StartsWith("postgres://",StringComparison.OrdinalIgnoreCase) || dbConnection.StartsWith("postgresql://",StringComparison.OrdinalIgnoreCase)) {
        // Render supplies a Postgres URL; Npgsql accepts a key/value connection string.
        var uri=new Uri(dbConnection);
        var info=uri.UserInfo.Split(':',2);
        if(info.Length!=2 || string.IsNullOrWhiteSpace(uri.Host))
            throw new InvalidOperationException("Invalid PostgreSQL connection URL.");
        dbConnection=new NpgsqlConnectionStringBuilder {
            Host=uri.Host,Port=uri.Port>0?uri.Port:5432,
            Database=Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username=Uri.UnescapeDataString(info[0]),
            Password=Uri.UnescapeDataString(info[1]),
            SslMode=SslMode.Require,
            Pooling=true
        }.ConnectionString;
    }
    builder.Services.AddDbContext<HotelDb>(o=>o.UseNpgsql(dbConnection));
} else {
    var sqlite=new SqliteConnectionStringBuilder {DataSource=Path.Combine(dataDirectory,"grandhotel.db"),ForeignKeys=true,DefaultTimeout=30}.ToString();
    builder.Services.AddDbContext<HotelDb>(o=>o.UseSqlite(sqlite));
}
var portText=Environment.GetEnvironmentVariable("PORT")??Environment.GetEnvironmentVariable("GRANDHOTEL_PORT");
var port=int.TryParse(portText,out var parsed) && parsed>=0 && parsed<=65535?parsed:5080;
builder.WebHost.ConfigureKestrel(k=>{
    if(cloud)k.ListenAnyIP(port);else k.Listen(System.Net.IPAddress.Loopback,port);
});
builder.Services.AddIdentity<IdentityUser,IdentityRole>(o=>{
    o.User.RequireUniqueEmail=true;
    o.Password.RequiredLength=10;
    o.Lockout.MaxFailedAccessAttempts=5;
    o.Lockout.DefaultLockoutTimeSpan=TimeSpan.FromMinutes(10);
}).AddEntityFrameworkStores<HotelDb>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o=>{
    o.LoginPath="/Account/Login";o.AccessDeniedPath="/Account/Denied";
    o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Lax;
    o.Cookie.SecurePolicy=cloud?CookieSecurePolicy.Always:CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddControllersWithViews(o=>o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<AuditLog>();
builder.Services.AddRateLimiter(o=>{
    o.RejectionStatusCode=429;
    o.AddPolicy("auth",ctx=>RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString()??"unknown",
        _=>new FixedWindowRateLimiterOptions {PermitLimit=25,Window=TimeSpan.FromMinutes(5),QueueLimit=0,AutoReplenishment=true}));
});
QuestPDF.Settings.License=QuestPDF.Infrastructure.LicenseType.Community;
var app=builder.Build();
RoomGallery.WebRoot=app.Environment.WebRootPath;
if(!app.Environment.IsDevelopment())app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();app.UseRouting();app.UseRateLimiter();app.UseAuthentication();
app.Use(async(ctx,next)=>{
    var audit=ctx.RequestServices.GetRequiredService<AuditLog>();
    var actor=ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value??"anonymous";
    var action=$"{ctx.Request.Method} {ctx.GetRouteValue("area")}/{ctx.GetRouteValue("controller")}/{ctx.GetRouteValue("action")}";
    try {
        await next();
        if(ctx.Request.Method=="POST" || ctx.User.Identity?.IsAuthenticated==true)
            await audit.Write(new(DateTime.UtcNow,actor,action,ctx.Response.StatusCode,null));
        if(ctx.Response.StatusCode>=400)
            await audit.Write(new(DateTime.UtcNow,actor,action,ctx.Response.StatusCode,"HTTP error"));
    } catch(Exception ex) {
        await audit.Write(new(DateTime.UtcNow,actor,action,500,ex.GetType().Name));throw;
    }
});
app.UseAuthorization();
app.MapGet("/health",async (HotelDb db)=>
    await db.Database.CanConnectAsync()
        ? Results.Ok(new {status="ok",service="GrandHotel"})
        : Results.StatusCode(503)).AllowAnonymous();
app.MapControllerRoute("areas","{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute("default","{controller=Home}/{action=Index}/{id?}");
await Seed.Run(app.Services,dataDirectory);
app.Lifetime.ApplicationStarted.Register(()=>{
    var address=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault();
    if(address is null)return;
    Console.WriteLine($"GRAND HOTEL listening: {address}");
    if(!cloud)Console.WriteLine($"Admin initial login file (local only): {Path.Combine(dataDirectory,"admin-login.txt")}");
    if(!cloud && Environment.GetEnvironmentVariable("GRANDHOTEL_OPEN_BROWSER")=="1"){
        try{Process.Start(new ProcessStartInfo(address){UseShellExecute=true});}catch(Exception){Console.WriteLine("Open the address in your browser.");}
    }
});
app.Run();
