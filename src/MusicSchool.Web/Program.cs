using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Data.Seed;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Службові команди (--run-sql, --export-seed) виконуються без запуску сайту
if (await DevTools.TryRunAsync(args, builder.Configuration)) return;

// ---------- База даних (EF Core + SQL Server) ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default"),
        sql => sql.EnableRetryOnFailure(3)));

// ---------- Автентифікація (ASP.NET Core Identity) ----------
builder.Services.AddIdentity<AppUser, IdentityRole>(o =>
    {
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.MaxFailedAccessAttempts = 5;                 // після 5 невдалих спроб…
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5); // …блокування на 5 хвилин
        o.Lockout.AllowedForNewUsers = true;
        o.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddClaimsPrincipalFactory<AppClaimsFactory>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.LogoutPath = "/Account/Logout";
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.Cookie.Name = "ms.auth";
    o.Cookie.HttpOnly = true;                           // cookie недоступне для JavaScript
    o.Cookie.SameSite = SameSiteMode.Strict;            // не надсилається з чужих сайтів
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
});

// ---------- Авторизація: усе закрито за замовчуванням ----------
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy("AdminOnly", p => p.RequireRole(Domain.Roles.Admin));

builder.Services.AddRazorPages(o =>
{
    // Довідники й фінанси доступні лише адміністратору
    foreach (var folder in new[] { "/Departments", "/Teachers", "/Instruments", "/Courses", "/Classrooms",
                                   "/Enrollments", "/Payments", "/Audit" })
        o.Conventions.AuthorizeFolder(folder, "AdminOnly");
    // Викладач лише переглядає своїх учнів, розклад і події; змінювати й бачити фінанси може адміністратор
    foreach (var page in new[] { "/Students/Edit", "/Lessons/Edit", "/Events/Edit", "/Reports/Finance", "/Reports/TeacherLoad", "/Reports/Debtors" })
        o.Conventions.AuthorizePage(page, "AdminOnly");
    o.Conventions.AllowAnonymousToPage("/Account/Login");
    o.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
    o.Conventions.AllowAnonymousToPage("/Error");
    o.Conventions.AllowAnonymousToPage("/Status");
    o.Conventions.AllowAnonymousToPage("/Offline");
}).AddMvcOptions(o =>
{
    // Українські повідомлення про помилки введення (замість стандартних англійських)
    o.ModelMetadataDetailsProviders.Add(new UkrainianValidationMetadataProvider());
    var m = o.ModelBindingMessageProvider;
    m.SetValueMustBeANumberAccessor(f => $"Поле «{f}» має бути числом.");
    m.SetValueMustNotBeNullAccessor(v => "Поле обов'язкове.");
    m.SetAttemptedValueIsInvalidAccessor((v, f) => $"Значення «{v}» недопустиме для поля «{f}».");
    m.SetValueIsInvalidAccessor(v => $"Значення «{v}» недопустиме.");
    m.SetMissingBindRequiredValueAccessor(f => $"Не вказано значення поля «{f}».");
    m.SetUnknownValueIsInvalidAccessor(f => $"Недопустиме значення поля «{f}».");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(v => $"Значення «{v}» недопустиме.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Недопустиме значення.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Значення має бути числом.");
    m.SetMissingKeyOrValueAccessor(() => "Значення обов'язкове.");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "Порожній запит.");
});

// CSRF: htmx передає токен у заголовку з цим ім'ям
builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = "RequestVerificationToken";
    o.Cookie.Name = "ms.csrf";
    o.Cookie.SameSite = SameSiteMode.Strict;
});

// ---------- Обмеження частоти запитів на вхід (захист від підбору пароля) ----------
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.Providers.Add<BrotliCompressionProvider>();
    o.Providers.Add<GzipCompressionProvider>();
});

// Кирилиця у HTML виводиться як є, а не як &#x...; (менший розмір сторінок). XSS-екранування <, >, &, " залишається.
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

// ---------- Сервіси бізнес-логіки ----------
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<DeleteImpactService>();

var app = builder.Build();

// Українська культура для дат і текстів; десятковий роздільник — крапка (так надсилають поля type=number)
var culture = (CultureInfo)CultureInfo.GetCultureInfo("uk-UA").Clone();
culture.NumberFormat.NumberDecimalSeparator = ".";
culture.NumberFormat.CurrencyDecimalSeparator = ".";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = [culture],
    SupportedUICultures = [culture]
});

if (app.Environment.IsDevelopment())
    app.UseDeveloperExceptionPage();
else
{
    app.UseExceptionHandler("/Error");   // користувач бачить дружню сторінку, а не stack trace
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Status", "?code={0}");

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (!ctx.File.Name.Equals("sw.js", StringComparison.OrdinalIgnoreCase))
            ctx.Context.Response.Headers.CacheControl = "public, max-age=604800";
    }
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

// Міграції та тестові дані застосовуються автоматично під час старту
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration, logger);
}

app.Run();

public partial class Program;
