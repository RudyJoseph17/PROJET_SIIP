using System.ComponentModel.DataAnnotations.Schema;

namespace SuiviEvaluation.Application.Domain;

/// <summary>Autorisation de paiement (vue V_SE_AUTORISATION). Validée par l'UEP, elle vaut décaissement.</summary>
public class Autorisation
{
    public int IdAutorisation { get; set; }
    public int IdDossier { get; set; }
    public string Exercice { get; set; } = "";
    public DateTime DateAutorisation { get; set; }
    public string? Reference { get; set; }
    public string Source { get; set; } = "";
    public string? Categorie { get; set; }
    public decimal Montant { get; set; }
    public string? Objet { get; set; }
    public string Statut { get; set; } = StatutSuivi.Brouillon;
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public string? Ministere { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime? DateModification { get; set; }
    public DateTime? DateSoumission { get; set; }
    public DateTime? DateValidation { get; set; }
    public int Trimestre { get; set; }
    public int Mois { get; set; }
    public string? Manques { get; set; }
    public bool EstModifiable { get; set; }

    [NotMapped] public IReadOnlyList<Manque> ListeManques => Domain.Manques.Lire(Manques);
    [NotMapped] public bool EstValidee => Statut == StatutSuivi.Valide;
}

/// <summary>Dépense (vue V_SE_DEPENSE) : colonnes du relevé de dépenses, ligne des voies et moyens, source.</summary>
public class Depense
{
    public int IdDepense { get; set; }
    public int IdDossier { get; set; }
    public string Exercice { get; set; } = "";
    public DateTime DateDepense { get; set; }
    public string? Reference { get; set; }
    public string? Description { get; set; }
    public string? Beneficiaire { get; set; }
    public int? NoActivite { get; set; }
    public string? Rubrique { get; set; }
    public string? Groupe { get; set; }
    public string Source { get; set; } = "";
    public string? Categorie { get; set; }
    public decimal Montant { get; set; }
    public string Statut { get; set; } = StatutSuivi.Brouillon;
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public string? Ministere { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime? DateModification { get; set; }
    public DateTime? DateSoumission { get; set; }
    public DateTime? DateValidation { get; set; }
    public int Trimestre { get; set; }
    public int Mois { get; set; }
    public string? Manques { get; set; }
    public bool EstModifiable { get; set; }

    [NotMapped] public IReadOnlyList<Manque> ListeManques => Domain.Manques.Lire(Manques);
    [NotMapped] public bool EstValidee => Statut == StatutSuivi.Valide;
}

/// <summary>Chèques non retrouvés (vue V_SE_CHEQUE), saisis par l'Analyste DSEIP.</summary>
public class Cheque
{
    public int IdDossier { get; set; }
    public string Exercice { get; set; } = "";
    public string Source { get; set; } = "";
    public decimal Montant { get; set; }
    public string? SaisiPar { get; set; }
    public DateTime? DateSaisie { get; set; }
}

/// <summary>Historique des actions (vue V_SE_HISTORIQUE).</summary>
public class HistoriqueSuivi
{
    public int IdHistorique { get; set; }
    public string Objet { get; set; } = "";
    public int IdObjet { get; set; }
    public int? IdDossier { get; set; }
    public string Action { get; set; } = "";
    public string? AncienStatut { get; set; }
    public string? NouveauStatut { get; set; }
    public string? Commentaire { get; set; }
    public string? ActeurId { get; set; }
    public string? ActeurNom { get; set; }
    public DateTime DateAction { get; set; }
}

public static class ObjetHistorique
{
    public const string Demarrage = "DEMARRAGE";
    public const string Autorisation = "AUTORISATION";
    public const string Depense = "DEPENSE";
    public const string Cheque = "CHEQUE";
    public const string Rapport = "RAPPORT";
}
