using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain.Entities;

namespace BanqueProjet.Web.Areas.BanqueProjet.Controllers;

/// <summary>Banque de projets : projets dont le dossier a été validé par le MPCE (inscrits).</summary>
public class ProjetsController : ModuleControllerBase
{
    private readonly IDossierRepository _dossiers;

    public ProjetsController(IDossierRepository dossiers, UserManager<ApplicationUser> users) : base(users) => _dossiers = dossiers;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        await UtilisateurAsync();
        var inscrits = await _dossiers.ListerAsync(new[] { StatutDossier.ApprouveeDip }, ct);
        return View(inscrits.OrderByDescending(d => d.DateInscription).ToList());
    }

    /// <summary>Fiche d'un projet inscrit : consultation du dossier.</summary>
    public IActionResult Details(int id) => RedirectToAction("Details", "Dossiers", new { id });
}

/// <summary>Point d'entrée du module (lien du menu latéral).</summary>
public class HomeController : ModuleControllerBase
{
    public HomeController(UserManager<ApplicationUser> users) : base(users) { }

    public IActionResult Index() => RedirectToAction("Index", "Projets");
}
