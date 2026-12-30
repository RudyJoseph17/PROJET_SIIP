using InvestissementsPublics.Starter.Web.Data;
using InvestissementsPublics.Starter.Web.Controllers;
using InvestissementsPublics.Starter.Web.Service;
using BanqueProjet.Infrastructure;
using Programmation.Infrastructure;
using SuiviEvaluation.Infrastructure;
using IdentificationProjet.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Domain.Interfaces;
using Shared.Infrastructure;
using Shared.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews()
.AddApplicationPart(typeof(TableauxDeBord.Web.Areas.TableauxDeBord.Controllers.HomeController).Assembly)
.AddApplicationPart(typeof(IdentificationProjet.Web.Areas.IdentificationProjet.Controllers.FichesController).Assembly)
.AddApplicationPart(typeof(BanqueProjet.Web.Areas.BanqueProjet.Controllers.ProjetsController).Assembly)
.AddApplicationPart(typeof(Programmation.Web.Areas.Programmation.Controllers.ProgrammationsController).Assembly)
.AddApplicationPart(typeof(SuiviEvaluation.Web.Areas.SuiviEvaluation.Controllers.ProjetsController).Assembly)
//.AddApplicationPart(typeof(InvestissementsPublics.Starter.Web.Controllers.RoleController).Assembly)
.AddRazorRuntimeCompilation();
builder.Services.AddTransient<IEmailSender, EmailSender>();
// La chaîne de connexion est propre à chaque machine (jamais dans appsettings.json versionné) :
// user-secrets, appsettings.Development.json ou ConnectionStrings__DefaultConnection.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Chaîne de connexion 'DefaultConnection' non configurée sur cette machine. Voir docs/CONFIGURATION_LOCALE.md.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseOracle(connectionString));

// Module "Identification projet" (tables objet Oracle : Modules/IdentificationProjet/Database)
builder.Services.AddIdentificationProjet(connectionString);
// Module "Banque de projets" (projets validés : vue V_BP_PROJET_VALIDE)
builder.Services.AddBanqueProjet(connectionString);
builder.Services.AddBanqueProjet(builder.Configuration.GetConnectionString("DefaultConnection")!);
// Module "Programmation" (projets inscrits : vue V_PR_PROJET ; scripts Modules/Programmation/Database)
builder.Services.AddProgrammation(builder.Configuration.GetConnectionString("DefaultConnection")!);
// Module "Suivi-évaluation" (projets aux programmations validées : vue V_SE_PROJET ; scripts Modules/SuiviEvaluation/Database)
builder.Services.AddSuiviEvaluation(connectionString);

builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.SignIn.RequireConfirmedEmail = false;
    options.Tokens.ProviderMap["Default"] = new TokenProviderDescriptor(
        typeof(IUserTwoFactorTokenProvider<ApplicationUser>)
    );
    options.Tokens.EmailConfirmationTokenProvider = "Default";
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Pages de connexion / accès refusé de l'application (les valeurs par défaut d'Identity,
// /Account/Login et /Account/AccessDenied, n'existent pas et renvoyaient une erreur 404)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Home/Index";
    options.AccessDeniedPath = "/Acces/Refuse";
});

builder.Services.AddRazorPages();

builder.Services.AddScoped<IUserRegistrationService, UserRegistrationService>();
builder.Services.AddScoped<IPasswordGenerator, PasswordGenerator>();
// Référentiel Ministères / entités (listes de l'enregistrement des utilisateurs)
builder.Services.AddScoped<IReferentielOrganismes, ReferentielOrganismes>();
builder.Services.AddScoped<IImportOrganismes, ImportOrganismes>();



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

app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();
