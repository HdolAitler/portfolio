using portfolio.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Database: read the connection string from User Secrets and create one shared data source.
var connectionString = builder.Configuration.GetConnectionString("Portfolio");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'Portfolio' is missing. Add it with: dotnet user-secrets set \"ConnectionStrings:Portfolio\" \"...\"");
}
var dataSource = NpgsqlDataSource.Create(connectionString);
builder.Services.AddSingleton(dataSource);

// Repositories: one class per table, one new object per web request.
builder.Services.AddScoped<CourseRepository>();
builder.Services.AddScoped<ProjectRepository>();
builder.Services.AddScoped<ProjectImageRepository>();
builder.Services.AddScoped<ContactMessageRepository>();

// Editor sign-in (extra credit): a cookie remembers that the editor signed in.
// Pages marked [Authorize] send signed-out visitors to /Account/Login.
// The password itself is in User Secrets ("Editor:Password"), never in the repository.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
    });

var app = builder.Build();

// Error handling: a friendly page for anything unexpected, always.
// (While developing, that page also prints the technical message, to help fix bugs.)
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// 404 and other status codes show my own page (Views/Home/Status.cshtml) instead of a blank one.
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   // who is this? (reads the sign-in cookie)
app.UseAuthorization();    // may they open this page?

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
