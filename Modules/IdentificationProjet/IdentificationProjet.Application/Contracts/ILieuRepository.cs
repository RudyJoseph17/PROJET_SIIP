using IdentificationProjet.Application.Domain;

namespace IdentificationProjet.Application.Contracts;

/// <summary>
/// Administration du référentiel géographique : lecture des vues V_IP_LIEU_ADMIN et
/// V_IP_LIEU_HISTORIQUE, écriture par le package PKG_IP_LIEU (pas de suppression : archivage).
/// </summary>
public interface ILieuRepository
{
    Task<List<LieuAdmin>> ListerAsync(CancellationToken ct = default);
    Task<LieuAdmin?> TrouverAsync(int idLieu, CancellationToken ct = default);
    Task<List<HistoriqueLieu>> HistoriqueAsync(int idLieu, CancellationToken ct = default);

    Task<int> CreerAsync(string niveau, string libelle, int? idParent, int? ordre, Acteur acteur, CancellationToken ct = default);
    Task ModifierAsync(int idLieu, string libelle, int? idParent, int? ordre, Acteur acteur, CancellationToken ct = default);
    /// <summary>actif = false : archiver ; true : réactiver.</summary>
    Task ChangerStatutAsync(int idLieu, bool actif, Acteur acteur, CancellationToken ct = default);
}

/// <summary>Auteur d'une modification (inscrit dans l'historique).</summary>
public sealed record Acteur(string Id, string Nom);
