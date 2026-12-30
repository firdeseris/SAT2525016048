using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using System.Globalization;
using BlazorApp48.Components;
using BlazorApp48.Components.Account;
using BlazorApp48.Data;
using DbContexts;
using DbModels;
using DbProviders;
using UnitOfWorks;
using Modals;
using Logging;
using IdentityManagement;
using Navigation;
using Localization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddScoped<IUnitOfWork>(_ => UnitOfWork.Create(connectionString));
builder.Services.AddScoped(typeof(IDbProvider<>), typeof(DbProvider<>));
builder.Services.AddScoped<RequestImagePathReader>();
builder.Services.AddTransient(typeof(IDbModel<>), typeof(DbModel<>));
builder.Services.AddScoped<ModalService>();
builder.Services.AddSingleton<FileStorage.ExternalFileStorageService>();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDbContextFactory<XDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequiredLength = 1;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();
builder.Services.AddSingleton<FileLogger>();
builder.Services.AddScoped<DbLogger>();
builder.Services.AddScoped<LogService>();
builder.Services.AddScoped<LogReader>();

builder.Services.AddScoped<UserAdministrationService>();
builder.Services.AddSingleton<NavMenuService>();
builder.Services.AddSingleton<UserAccessService>();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, NavMenuAuthorizationPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, NavMenuAuthorizationHandler>();
builder.Services.AddAuthorization();

builder.Services.AddLocalization();
builder.Services.AddSingleton<ResxLanguageCatalog>();
builder.Services.AddSingleton<LanguageFiles>();
builder.Services.AddScoped<CultureState>();
builder.Services.AddScoped<JsonLocalizer>();
builder.Services.AddScoped<IStringLocalizer<Resources.ResourceX>, RuntimeResxLocalizer>();
builder.Services.AddScoped<LanguageAdministrationService>();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = CultureInfo.GetCultures(CultureTypes.AllCultures).Where(culture => culture.Name.Length > 0).ToArray();
    options.DefaultRequestCulture = new("tr");
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
    options.RequestCultureProviders = [new CookieRequestCultureProvider(), new AcceptLanguageHeaderRequestCultureProvider()];
});

builder.Services.AddHttpClient("MunicipalityApi", client => client.Timeout = TimeSpan.FromSeconds(60))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
builder.Services.AddScoped<Authorization.OperationAuthorization>();
builder.Services.AddScoped<ApiServices.ApiSessionState>();
builder.Services.AddScoped<ApiServices.ApiService>();
builder.Services.AddSingleton<ApiServices.RequestApiDefinition>();
builder.Services.AddScoped<ApiServices.RequestApiService>();
builder.Services.AddScoped<Charts.RequestChartDataService>();
builder.Services.AddControllers();
 
builder.Services.AddSingleton<FileStorage.FileUploadStore>();
builder.Services.AddScoped<FileStorage.UploadFileService>();
builder.Services.AddScoped<FileStorage.RequestImageService>();

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
builder.Services.AddSingleton<Reports.ReportImageReader>();
builder.Services.AddSingleton<Reports.ReportRenderer>();
builder.Services.AddSingleton<Reports.RequestReport>();
builder.Services.AddSingleton<Reports.ServiceUnitReport>();

builder.Services.AddSingleton<Charts.ScottPlotChartService>();

// Aynı tarayıcıda iki sitenin oturum çerezleri birbirinin üzerine yazılmaz.
var siteSuffix = builder.Configuration["Site:Suffix"] ?? "";
var applicationName = $"{builder.Environment.ApplicationName}{siteSuffix}";
foreach (var scheme in new[]
{
    IdentityConstants.ApplicationScheme,
    IdentityConstants.ExternalScheme,
    IdentityConstants.TwoFactorRememberMeScheme,
    IdentityConstants.TwoFactorUserIdScheme
})
{
    builder.Services.Configure<CookieAuthenticationOptions>(scheme, options =>
    {
        options.Cookie.Name = $"{applicationName}.{scheme}";
    });
}

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = $"{applicationName}.Antiforgery";
});
builder.Services.AddDataProtection().SetApplicationName(applicationName);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

if (app.Configuration.GetValue("HttpsRedirection:Enabled", true))
    app.UseHttpsRedirection();

app.UseStaticFiles();
var storage = app.Services.GetRequiredService<FileStorage.ExternalFileStorageService>();
app.UseStaticFiles(new StaticFileOptions { FileProvider = storage.Provider, RequestPath = FileStorage.ExternalFileStorageService.RequestPath });

app.UseRequestLocalization();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();
app.MapResxLanguageEndpoint();
app.MapJsonLanguageEndpoint();
app.MapControllers();

app.Run();
