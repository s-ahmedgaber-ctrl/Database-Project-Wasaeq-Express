using Microsoft.AspNetCore.Authentication.Cookies;
using Wasaeq_Express_GUI.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/Client", "ClientOnly");
    o.Conventions.AuthorizeFolder("/Courier", "CourierOnly");
    o.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    o.Conventions.AllowAnonymousToFolder("/Guest");
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Guest/Login";
        o.AccessDeniedPath = "/Guest/Login";
        o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("ClientOnly", p => p.RequireRole("Client"))
    .AddPolicy("CourierOnly", p => p.RequireRole("Courier"))
    .AddPolicy("AdminOnly", p => p.RequireRole("Admin"));

// Swap this line for the SQL Server implementation when the database is connected.
builder.Services.AddSingleton<IUserStore, InMemoryUserStore>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
