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

    // En-tête et « Brève description du projet » (modèle DIP / DDP), copiés du dossier à l'arrivée au MPCE
    public string? Ministere { get; set; }
    public string? TitreCopie { get; set; }
    public string? CodeProjet { get; set; }
    /// <summary>NATIONALE | DEPARTEMENTALE | INTANGIBLE</summary>
    public string? Localisation { get; set; }
    public string? Departements { get; set; }
    public string? Departement { get; set; }
    public string? Arrondissement { get; set; }
    public string? Commune { get; set; }
    public string? SectionCommunale { get; set; }
    public string? Localite { get; set; }
    public string? Milieu { get; set; }
    public string? Echelon { get; set; }
    public string? ObjectifGeneral { get; set; }
    public string? ObjectifsSpecifiques { get; set; }
    public string? Activites { get; set; }
    public string? Duree { get; set; }
    public decimal? CoutTotal { get; set; }
    public string? SourcesFinancement { get; set; }
    public string? ResultatsPrevus { get; set; }
    public string? Realisations { get; set; }
    public string? CommentairesDescription { get; set; }

    /// <summary>Grille générée avant la v2 : pas de brève description copiée.</summary>
    public bool SansDescription => TitreCopie is null && CodeProjet is null;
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
