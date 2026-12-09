namespace Programmation.Application.Domain;

/// <summary>Projet inscrit à la Banque de projets (V_PR_PROJET), programmable par son promoteur.</summary>
public class ProjetInscrit
{
    public int IdDossier { get; set; }
    public string CodeDossier { get; set; } = "";
    public string? TitreProjet { get; set; }
    public string? MinistereInstitution { get; set; }
    public string? Ministere { get; set; }
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public int? DureeMois { get; set; }
    public int NbExercices { get; set; }
    public decimal CoutTotal { get; set; }
    public DateTime? DateInscription { get; set; }
    public string? ObjectifGeneral { get; set; }
    /// <summary>Exercice de la première programmation (année 1) ; null si aucune.</summary>
    public string? PremierExercice { get; set; }
    public decimal CumulValide { get; set; }
    public string? CodePip { get; set; }

    public List<ActiviteProjet> Activites { get; set; } = new();
    public List<PartieProjet> Parties { get; set; } = new();

    public decimal Solde => CoutTotal - CumulValide;
}

/// <summary>Activité du document définitif et coût prévu par année du projet (V_PR_PROJET_ACTIVITE).</summary>
public class ActiviteProjet
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Titre { get; set; }
    public string? Unite { get; set; }
    public decimal A1 { get; set; }
    public decimal A2 { get; set; }
    public decimal A3 { get; set; }
    public decimal A4 { get; set; }
    public decimal A5 { get; set; }
    public decimal A6 { get; set; }
    public decimal A7 { get; set; }
    public decimal A8 { get; set; }
    public decimal A9 { get; set; }
    public decimal A10 { get; set; }

    public decimal[] Annees => new[] { A1, A2, A3, A4, A5, A6, A7, A8, A9, A10 };
    public decimal Annee(int annee) => annee is >= 1 and <= 10 ? Annees[annee - 1] : 0;
    public decimal Total => Annees.Sum();
}

/// <summary>Partie prenante du document définitif (V_PR_PROJET_PARTIE).</summary>
public class PartieProjet
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? RolePartie { get; set; }
    public string? Nom { get; set; }

    public string LibelleRole => RolePartie switch
    {
        "TUTELLE" => "Ministère de tutelle", "SUPERVISION" => "Supervision", "EXECUTION" => "Exécution",
        "BAILLEUR" => "Bailleur de fonds", "AGENCE" => "Agence", _ => "Partenaire / autre"
    };
}

/// <summary>Nomenclature budgétaire du module Banque de projets (V_BP_RUBRIQUE) : un groupe a GROUPE = null.</summary>
public class Rubrique
{
    public string Code { get; set; } = "";
    public string Libelle { get; set; } = "";
    public string? Groupe { get; set; }
    public int Ordre { get; set; }
    public string SourceDoc { get; set; } = "FIOP";
    public bool Actif { get; set; } = true;

    public bool EstGroupe => Groupe is null;
    public string CodeAffiche => SourceDoc == "DIP" ? "DIP" : Code;
}
