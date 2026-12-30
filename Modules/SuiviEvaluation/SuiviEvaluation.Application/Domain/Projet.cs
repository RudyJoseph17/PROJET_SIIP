using System.ComponentModel.DataAnnotations.Schema;

namespace SuiviEvaluation.Application.Domain;

/// <summary>Projet ayant une programmation validée (vue V_SE_PROJET), avec sa date de démarrage effective.</summary>
public class ProjetSuivi
{
    public int IdDossier { get; set; }
    public string CodeDossier { get; set; } = "";
    public string? TitreProjet { get; set; }
    public string? MinistereInstitution { get; set; }
    public string? Ministere { get; set; }
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public int DureeMois { get; set; }
    public decimal CoutTotal { get; set; }
    public decimal CoutRn { get; set; }
    public decimal CoutRe { get; set; }
    public DateTime? DateInscription { get; set; }
    public string? Historique { get; set; }
    public string? Justification { get; set; }
    public string? ObjectifGeneral { get; set; }
    public string? PopulationDescription { get; set; }
    public string? CodePip { get; set; }

    public DateTime? DateDemarrage { get; set; }
    public string? TypeInvestissement { get; set; }
    public string? StatutDemarrage { get; set; }
    public string? DemarrageSaisiPar { get; set; }
    public DateTime? DemarrageDateSaisie { get; set; }
    public string? DemarrageValidePar { get; set; }
    public DateTime? DemarrageDateValidation { get; set; }
    public DateTime? DateFinPrevue { get; set; }

    public decimal DecaisseTotal { get; set; }
    public decimal DepenseTotal { get; set; }
    public string? PremierExercice { get; set; }

    [NotMapped] public bool DemarrageValide => StatutDemarrage == StatutSuivi.Valide && DateDemarrage is not null;
    [NotMapped] public string Libelle => $"{CodeDossier} · {TitreProjet}";
}

/// <summary>Prévision du dossier par source (Banque de projets 4.4).</summary>
public class SourceProjet
{
    public int IdDossier { get; set; }
    public string Source { get; set; } = "";
    public string? Categorie { get; set; }
    public string? TypeFinancement { get; set; }
    public string? Bailleurs { get; set; }
    public decimal Prevision { get; set; }
}

/// <summary>Activité du dossier (quantité et coût sur la durée totale).</summary>
public class ActiviteProjet
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Titre { get; set; }
    public string? Description { get; set; }
    public string? Resultats { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal Cout { get; set; }
}

/// <summary>Coût prévu par article budgétaire (Banque de projets 4.1).</summary>
public class RubriqueProjet
{
    public int IdDossier { get; set; }
    public string Rubrique { get; set; } = "";
    public decimal Montant { get; set; }
}

/// <summary>Coût prévu par année du projet.</summary>
public class AnneeProjet
{
    public int IdDossier { get; set; }
    public int Annee { get; set; }
    public decimal Montant { get; set; }
}

public class ObjectifProjet
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Texte { get; set; }
}

public class ExtrantProjet
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Extrant { get; set; }
    public string? Indicateur { get; set; }
}

/// <summary>Exercice aux montants votés approuvés (référence de la loi de finances, Le Moniteur).</summary>
public class ExerciceVote
{
    public int IdVote { get; set; }
    public int IdDossier { get; set; }
    public string Exercice { get; set; } = "";
    public string? TypeLoi { get; set; }
    public string? ReferenceLoi { get; set; }
    public string? CodePip { get; set; }
    public DateTime? DateApprobation { get; set; }
    public decimal? Tp { get; set; }
    public decimal? Afc { get; set; }
    public decimal? Fp { get; set; }
    public decimal? Pc { get; set; }
    public decimal? Bi { get; set; }
    public decimal? Mu { get; set; }
    public decimal? Pr { get; set; }
    public decimal Total { get; set; }
    public int? IdProgrammation { get; set; }

    public decimal Montant(string source) => (source switch
    {
        "TP" => Tp, "AFC" => Afc, "FP" => Fp, "PC" => Pc, "BI" => Bi, "MU" => Mu, "PR" => Pr, _ => null
    }) ?? 0;
}

/// <summary>Activité de la programmation validée (vue V_PR_ACTIVITE du module Programmation).</summary>
public class ActiviteProgrammee
{
    public int IdProgrammation { get; set; }
    public int NoActivite { get; set; }
    public string? Titre { get; set; }
    public string? Description { get; set; }
    public string? Resultats { get; set; }
    public string? Indicateur { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal? CoutUnitaire { get; set; }
    public string? Mois { get; set; }
    public decimal? T1 { get; set; }
    public decimal? T2 { get; set; }
    public decimal? T3 { get; set; }
    public decimal? T4 { get; set; }

    [NotMapped] public decimal Cout => Math.Round((Quantite ?? 0) * (CoutUnitaire ?? 0), 2);
    public bool MoisActif(int m) => Mois is { Length: 12 } && Mois[m - 1] == '1';
    public decimal Trimestre(int t) => (t switch { 1 => T1, 2 => T2, 3 => T3, _ => T4 }) ?? 0;
}

/// <summary>Ligne des voies et moyens (vue V_PR_MOYEN) : article budgétaire × activité, répartie par source.</summary>
public class MoyenProgramme
{
    public int IdProgrammation { get; set; }
    public int Ordre { get; set; }
    public string? Rubrique { get; set; }
    public string? Detail { get; set; }
    public int? NoActivite { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal? CoutUnitaire { get; set; }
    public decimal? Tp { get; set; }
    public decimal? Afc { get; set; }
    public decimal? Fp { get; set; }
    public decimal? Pc { get; set; }
    public decimal? Bi { get; set; }
    public decimal? Mu { get; set; }
    public decimal? Pr { get; set; }

    [NotMapped] public decimal Total => Math.Round((Quantite ?? 0) * (CoutUnitaire ?? 0), 2);

    public decimal Montant(string source) => (source switch
    {
        "TP" => Tp, "AFC" => Afc, "FP" => Fp, "PC" => Pc, "BI" => Bi, "MU" => Mu, "PR" => Pr, _ => null
    }) ?? 0;
}

/// <summary>Calendrier RN / RE par grande rubrique et par trimestre (vue V_PR_CALENDRIER).</summary>
public class CalendrierProgramme
{
    public int IdProgrammation { get; set; }
    public string Categorie { get; set; } = "";
    public string Groupe { get; set; } = "";
    public decimal? T1 { get; set; }
    public decimal? T2 { get; set; }
    public decimal? T3 { get; set; }
    public decimal? T4 { get; set; }

    public decimal Trimestre(int t) => (t switch { 1 => T1, 2 => T2, 3 => T3, _ => T4 }) ?? 0;
}

/// <summary>Nomenclature budgétaire (vue V_BP_RUBRIQUE) : grandes rubriques (Groupe null) et articles.</summary>
public class Rubrique
{
    public string Code { get; set; } = "";
    public string Libelle { get; set; } = "";
    public string? Groupe { get; set; }
    public int Ordre { get; set; }
    public string? SourceDoc { get; set; }
    public bool Actif { get; set; }
}
