using System.ComponentModel.DataAnnotations.Schema;

namespace Programmation.Application.Domain;

/// <summary>
/// Grille d'analyse du MPCE (programmation ou demande de décaissement), générée à chaque arrivée au MPCE ;
/// circuit Analyste -> Chef de Service -> Directeur. Lecture seule : vue V_PR_GRILLE.
/// </summary>
public class GrilleAnalyse
{
    public int IdGrille { get; set; }
    public string Domaine { get; set; } = DomaineGrille.Programmation;
    public int? IdProgrammation { get; set; }
    public int? IdDecaissement { get; set; }
    public int Numero { get; set; }
    public string CodeObjet { get; set; } = "";
    public string StatutObjet { get; set; } = "";
    public string? PromoteurId { get; set; }
    public string? PromoteurNom { get; set; }
    public string Statut { get; set; } = StatutGrille.EnAnalyse;
    public DateTime? DateSoumissionUep { get; set; }
    public DateTime? DateReceptionDip { get; set; }
    public string? CommentairesDescription { get; set; }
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

    // En-tête et brève description copiés à l'arrivée au MPCE
    public string? Ministere { get; set; }
    public string? TitreProjet { get; set; }
    public string? CodeProjet { get; set; }
    public string? Exercice { get; set; }
    public string? AnneeProjet { get; set; }
    public string? ObjectifGeneral { get; set; }
    public string? ObjectifExercice { get; set; }
    public string? Activites { get; set; }
    public string? Duree { get; set; }
    public decimal? CoutTotal { get; set; }
    public string? SourcesFinancement { get; set; }
    public decimal? MontantExercice { get; set; }
    public decimal? MontantCumule { get; set; }
    public string? ResultatsPrevus { get; set; }
    public string? DocumentsAnnexes { get; set; }

    /// <summary>Méthode ANOMALIE() : null si la grille peut être transmise.</summary>
    public string? Anomalie { get; set; }
    public int NbNon { get; set; }

    public List<ReponseGrille> Reponses { get; set; } = new();

    public int IdObjet => IdProgrammation ?? IdDecaissement ?? 0;
    public bool EstDecaissement => Domaine == DomaineGrille.Decaissement;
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

/// <summary>Critère d'une grille (V_PR_QUESTION).</summary>
public class QuestionGrille
{
    public string Domaine { get; set; } = DomaineGrille.Programmation;
    public int Numero { get; set; }
    public string? Partie { get; set; }
    public string Libelle { get; set; } = "";
    public string? Origine { get; set; }
    public bool Actif { get; set; } = true;
}

/// <summary>Campagne de programmation ouverte par le Directeur de la DIP (V_PR_CAMPAGNE).</summary>
public class Campagne
{
    public int IdCampagne { get; set; }
    public string Exercice { get; set; } = "";
    public string TypeCampagne { get; set; } = Domain.TypeCampagne.Initiale;
    public int Numero { get; set; }
    public string? Libelle { get; set; }
    public DateTime DateOuverture { get; set; }
    public DateTime DateLimite { get; set; }
    public string Statut { get; set; } = "OUVERTE";
    public string? OuverteParId { get; set; }
    public string? OuvertePar { get; set; }
    public DateTime? DateCloture { get; set; }
    /// <summary>Ouverte et date limite non dépassée (méthode EST_OUVERTE).</summary>
    public bool EstOuverte { get; set; }
}

/// <summary>Montants votés d'un projet pour un exercice (V_PR_VOTE).</summary>
public class VoteBudget
{
    public int IdVote { get; set; }
    public int IdDossier { get; set; }
    public string CodeDossier { get; set; } = "";
    public string? TitreProjet { get; set; }
    public string? Ministere { get; set; }
    public string Exercice { get; set; } = "";
    public int Numero { get; set; }
    public string TypeLoi { get; set; } = "INITIALE";
    public string? ReferenceLoi { get; set; }
    public string? CodePip { get; set; }
    public decimal? Tp { get; set; }
    public decimal? Afc { get; set; }
    public decimal? Fp { get; set; }
    public decimal? Pc { get; set; }
    public decimal? Bi { get; set; }
    public decimal? Mu { get; set; }
    public decimal? Pr { get; set; }
    public decimal Total { get; set; }
    public string Statut { get; set; } = StatutVote.Brouillon;
    public string? Commentaire { get; set; }
    public string? SaisiParId { get; set; }
    public string? SaisiPar { get; set; }
    public DateTime? DateSaisie { get; set; }
    public string? ApprouveParId { get; set; }
    public string? ApprouvePar { get; set; }
    public DateTime? DateApprobation { get; set; }
    public DateTime? DateArchivage { get; set; }

    public decimal Source(string code) => (code switch
    {
        "TP" => Tp, "AFC" => Afc, "FP" => Fp, "PC" => Pc, "BI" => Bi, "MU" => Mu, "PR" => Pr, _ => null
    }) ?? 0;

    public string LibelleLoi => TypeLoi == "RECTIFICATIVE" ? "Loi de finances rectificative" : "Loi de finances initiale";
}

/// <summary>Demande de décaissement : une par projet et par exercice, sur le total programmé = voté (V_PR_DECAISSEMENT).</summary>
public class Decaissement
{
    public int IdDecaissement { get; set; }
    public string CodeDecaissement { get; set; } = "";
    public int IdProgrammation { get; set; }
    public string CodeProgrammation { get; set; } = "";
    public int IdVote { get; set; }
    public int IdDossier { get; set; }
    public string CodeDossier { get; set; } = "";
    public string? TitreProjet { get; set; }
    public string? MinistereInstitution { get; set; }
    public string Exercice { get; set; } = "";
    public decimal? Tp { get; set; }
    public decimal? Afc { get; set; }
    public decimal? Fp { get; set; }
    public decimal? Pc { get; set; }
    public decimal? Bi { get; set; }
    public decimal? Mu { get; set; }
    public decimal? Pr { get; set; }
    public decimal Montant { get; set; }
    public string Statut { get; set; } = StatutProgrammation.Brouillon;
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public string? Ministere { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime? DateModification { get; set; }
    public DateTime? DateSoumission { get; set; }
    public DateTime? DateValidation { get; set; }
    public string? Manques { get; set; }
    public bool EstModifiable { get; set; }
    public string? CodePip { get; set; }
    public int NbAnnexes { get; set; }
    public int NbGrilles { get; set; }

    public List<AnnexePr> Annexes { get; set; } = new();
    public List<HistoriquePr> Journal { get; set; } = new();

    [NotMapped]
    public IReadOnlyList<Manque> ListeManques => Domain.Manques.Lire(Manques);

    public decimal Source(string code) => (code switch
    {
        "TP" => Tp, "AFC" => Afc, "FP" => Fp, "PC" => Pc, "BI" => Bi, "MU" => Mu, "PR" => Pr, _ => null
    }) ?? 0;
}
