namespace BanqueProjet.Application.Domain;

/// <summary>
/// Grille d'analyse du dossier de projet (MPCE). Générée à chaque arrivée du dossier au MPCE ;
/// circuit Analyste -> Chef de Service -> Directeur. Lecture seule : vue V_BP_GRILLE.
/// </summary>
public class GrilleDossier
{
    public int IdGrille { get; set; }
    public int IdDossier { get; set; }
    public int Numero { get; set; }
    public string CodeDossier { get; set; } = "";
    public string CodeFiche { get; set; } = "";
    public string? TitreProjet { get; set; }
    public string? MinistereInstitution { get; set; }
    public string StatutDossier { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public string Statut { get; set; } = Domain.StatutGrille.EnAnalyse;
    public DateTime? DateSoumissionUep { get; set; }
    public DateTime? DateReceptionDip { get; set; }
    public string? CommentairesGeneraux { get; set; }
    public string? Decision { get; set; }
    public string? Recommandations { get; set; }
    public string? AnalysteId { get; set; }
    public string? AnalysteNom { get; set; }
    public DateTime? DateAnalyste { get; set; }
    public string? ChefId { get; set; }
    public string? ChefNom { get; set; }
    public DateTime? DateChef { get; set; }
    public string? DirecteurId { get; set; }
    public string? DirecteurNom { get; set; }
    public DateTime? DateDirecteur { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime? DateModification { get; set; }
    /// <summary>Méthode ANOMALIE() : null si la grille peut être transmise.</summary>
    public string? Anomalie { get; set; }
    public int NbNon { get; set; }

    public List<ReponseGrille> Reponses { get; set; } = new();
}

public class ReponseGrille
{
    public int IdGrille { get; set; }
    public int Numero { get; set; }
    public string? Partie { get; set; }
    public string Question { get; set; } = "";
    public string? Reponse { get; set; }      // OUI | NON | null
    public string? Commentaire { get; set; }
}
