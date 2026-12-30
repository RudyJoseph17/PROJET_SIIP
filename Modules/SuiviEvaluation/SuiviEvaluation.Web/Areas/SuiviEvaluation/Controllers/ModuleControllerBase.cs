using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SuiviEvaluation.Application.Calculs;
using SuiviEvaluation.Application.Contracts;
using SuiviEvaluation.Application.Workflow;
using Shared.Domain.Entities;

namespace SuiviEvaluation.Web.Areas.SuiviEvaluation.Controllers;

/// <summary>Base commune aux contrôleurs du module : utilisateur courant, chargement d'un projet, pièces jointes.</summary>
[Area("SuiviEvaluation")]
[Authorize]
public abstract class ModuleControllerBase : Controller
{
    private ContexteUtilisateur? _utilisateur;

    protected UserManager<ApplicationUser> Users { get; }
    protected ISuiviRepository Suivi { get; }

    protected ModuleControllerBase(ISuiviRepository suivi, UserManager<ApplicationUser> users)
    {
        Suivi = suivi;
        Users = users;
    }

    protected async Task<ContexteUtilisateur> UtilisateurAsync()
    {
        if (_utilisateur is not null) return _utilisateur;
        var user = await Users.GetUserAsync(User);
        var nom = user is null ? null : $"{user.Prenom} {user.Nom}".Trim();
        _utilisateur = new ContexteUtilisateur(
            UserId: user?.Id ?? Users.GetUserId(User) ?? "",
            NomAffiche: string.IsNullOrWhiteSpace(nom) ? User.Identity?.Name ?? "" : nom,
            Ministere: user?.Ministere,
            EstUep: User.IsInRole(RolesSuivi.Uep),
            EstAnalyste: User.IsInRole(RolesSuivi.DseipAnalyste),
            EstChefService: User.IsInRole(RolesSuivi.SespipChefService),
            EstDirecteur: User.IsInRole(RolesSuivi.DseipDirecteur),
            EstConsultantDip: User.IsInRole(RolesSuivi.Dip),
            EstAdmin: User.IsInRole(RolesSuivi.Admin));
        ViewData["Utilisateur"] = _utilisateur;
        return _utilisateur;
    }

    protected static Acteur Acteur(ContexteUtilisateur u) => new(u.UserId, u.NomAffiche, u.Ministere);

    /// <summary>Projet suivi et droit de consultation ; null si introuvable ou non autorisé.</summary>
    protected async Task<(DonneesProjet? Donnees, ContexteUtilisateur U, IActionResult? Refus)> ProjetAsync(int idDossier, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var d = await Suivi.ChargerProjetAsync(idDossier, ct);
        if (d is null) return (null, u, NotFound());
        if (!ReglesSuivi.PeutConsulter(d.Projet, u)) return (null, u, Forbid());
        return (d, u, null);
    }

    /// <summary>Exercice demandé s'il est voté pour le projet, sinon l'exercice en cours (ou le dernier voté).</summary>
    protected static string ExerciceRetenu(DonneesProjet d, string? demande)
    {
        if (demande is not null && d.Exercice(demande) is not null) return demande;
        var courant = d.ExerciceCourant;
        return d.Exercice(courant) is not null ? courant : d.Exercices.LastOrDefault()?.Exercice ?? courant;
    }

    /// <summary>Contrôle et lecture d'un fichier téléversé ; ajoute l'erreur au ModelState si refusé.</summary>
    protected async Task<NouvelleAnnexe?> LireFichierAsync(IFormFile fichier, string categorie, string? description, ContexteUtilisateur u, CancellationToken ct)
    {
        var nom = Path.GetFileName(fichier.FileName);
        var ext = Path.GetExtension(nom);
        if (!LimitesAnnexes.Extensions.TryGetValue(ext, out var mime))
        {
            ModelState.AddModelError(string.Empty, $"« {nom} » : type de fichier non accepté. Formats acceptés : {LimitesAnnexes.Accept}.");
            return null;
        }
        if (fichier.Length > LimitesAnnexes.TailleMaxOctets)
        {
            ModelState.AddModelError(string.Empty, $"« {nom} » dépasse la taille maximale de 20 Mo.");
            return null;
        }
        if (nom.Length > 255)
        {
            ModelState.AddModelError(string.Empty, $"Le nom du fichier « {nom[..40]}… » est trop long.");
            return null;
        }
        using var ms = new MemoryStream((int)fichier.Length);
        await fichier.CopyToAsync(ms, ct);
        var desc = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (desc?.Length > 300) desc = desc[..300];
        return new NouvelleAnnexe(categorie, nom, mime, ms.ToArray(), desc, u.NomAffiche);
    }

    protected string Erreurs() => string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

    /// <summary>Exécute une écriture ; un refus métier de la base est affiché à l'utilisateur.</summary>
    protected async Task<bool> TenterAsync(Func<Task> action, string? succes = null)
    {
        try
        {
            await action();
            if (succes is not null) TempData["Success"] = succes;
            return true;
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
            return false;
        }
    }
}

/// <summary>Point d'entrée du module (lien du menu latéral).</summary>
public class HomeController : ModuleControllerBase
{
    public HomeController(ISuiviRepository suivi, UserManager<ApplicationUser> users) : base(suivi, users) { }

    public IActionResult Index() => RedirectToAction("Index", "Projets");
}
