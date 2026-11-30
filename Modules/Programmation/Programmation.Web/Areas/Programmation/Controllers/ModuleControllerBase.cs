using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Programmation.Application.Contracts;
using Programmation.Application.Workflow;
using Shared.Domain.Entities;

namespace Programmation.Web.Areas.Programmation.Controllers;

/// <summary>Base commune aux contrôleurs du module : utilisateur courant et lecture des pièces jointes.</summary>
[Area("Programmation")]
[Authorize]
public abstract class ModuleControllerBase : Controller
{
    private ContexteUtilisateur? _utilisateur;

    protected UserManager<ApplicationUser> Users { get; }

    protected ModuleControllerBase(UserManager<ApplicationUser> users) => Users = users;

    protected async Task<ContexteUtilisateur> UtilisateurAsync()
    {
        if (_utilisateur is not null) return _utilisateur;
        var user = await Users.GetUserAsync(User);
        var nom = user is null ? null : $"{user.Prenom} {user.Nom}".Trim();
        _utilisateur = new ContexteUtilisateur(
            UserId: user?.Id ?? Users.GetUserId(User) ?? "",
            NomAffiche: string.IsNullOrWhiteSpace(nom) ? User.Identity?.Name ?? "" : nom,
            Nom: user?.Nom,
            Prenom: user?.Prenom,
            Ministere: user?.Ministere,
            Courriel: user?.Email,
            Telephone: user?.PhoneNumber,
            EstUep: User.IsInRole(RolesProgrammation.Uep),
            EstAnalyste: User.IsInRole(RolesProgrammation.DipAnalyste),
            EstChefService: User.IsInRole(RolesProgrammation.DipChefService),
            EstDirecteur: User.IsInRole(RolesProgrammation.DipDirecteur),
            EstConsultantDip: User.IsInRole(RolesProgrammation.Dip),
            EstAdmin: User.IsInRole(RolesProgrammation.Admin),
            EstAdministrateurReferentiels: User.IsInRole(RolesProgrammation.Admin) || User.IsInRole(RolesProgrammation.GestionnaireSysteme));
        ViewData["Utilisateur"] = _utilisateur;
        return _utilisateur;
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
}

/// <summary>Point d'entrée du module (lien du menu latéral).</summary>
public class HomeController : ModuleControllerBase
{
    public HomeController(UserManager<ApplicationUser> users) : base(users) { }

    public IActionResult Index() => RedirectToAction("Index", "Programmations");
}
