using System.Text.Json;
using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Shared.Domain.Entities;

namespace BanqueProjet.Web.Areas.BanqueProjet.Controllers;

/// <summary>Base commune aux contrôleurs du module : utilisateur courant et référentiel géographique.</summary>
[Area("BanqueProjet")]
[Authorize]
public abstract class ModuleControllerBase : Controller
{
    /// <summary>Clé de cache du référentiel géographique (vidée par Administration > Localisation).</summary>
    public const string CleCacheLieux = "BanqueProjet.Lieux";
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
            Ministere: user?.Ministere,
            Courriel: user?.Email,
            Telephone: user?.PhoneNumber,
            EstUep: User.IsInRole(RolesBanque.Uep),
            EstAnalyste: User.IsInRole(RolesBanque.DipAnalyste),
            EstChefService: User.IsInRole(RolesBanque.DipChefService),
            EstDirecteur: User.IsInRole(RolesBanque.DipDirecteur),
            EstConsultantDip: User.IsInRole(RolesBanque.Dip),
            EstAdmin: User.IsInRole(RolesBanque.Admin),
            EstAdministrateurReferentiels: User.IsInRole(RolesBanque.Admin) || User.IsInRole(RolesBanque.GestionnaireSysteme));
        ViewData["Utilisateur"] = _utilisateur;
        return _utilisateur;
    }

    /// <summary>
    /// Référentiel géographique (module Identification projet) au format compact pour les listes en cascade :
    /// { "&lt;idParent ou 0&gt;": [[id, "libellé"(, 0 si archivé)], ...] } — mis en cache 6 heures
    /// (vidé par l'écran Administration > Localisation à chaque modification).
    /// </summary>
    protected async Task<string> LieuxJsonAsync(IReferentielRepository repo, IMemoryCache cache, CancellationToken ct)
    {
        if (cache.TryGetValue(CleCacheLieux, out string? json) && json is not null) return json;
        var lieux = await repo.ListerLieuxAsync(ct);
        var arbre = lieux.GroupBy(l => (l.IdParent ?? 0).ToString())
                         // Lieu archivé : 3e élément 0 (proposé seulement s'il est la valeur déjà enregistrée)
                         .ToDictionary(g => g.Key, g => g.OrderBy(l => l.Ordre)
                             .Select(l => l.Actif ? new object[] { l.IdLieu, l.Libelle } : new object[] { l.IdLieu, l.Libelle, 0 }).ToList());
        json = JsonSerializer.Serialize(arbre);
        cache.Set(CleCacheLieux, json, TimeSpan.FromHours(6));
        return json;
    }
}
