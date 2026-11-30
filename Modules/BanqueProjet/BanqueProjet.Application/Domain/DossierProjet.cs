namespace BanqueProjet.Application.Domain;

/// <summary>
/// Dossier de projet (FIOP + Document définitif DIP). Lecture seule : vue V_BP_DOSSIER
/// sur la table objet TB_BP_DOSSIER ; les parties répétables sont lues par une vue chacune.
/// </summary>
public class DossierProjet
{
    public int IdDossier { get; set; }
    public string CodeDossier { get; set; } = "";
    public int IdFiche { get; set; }
    public string CodeFiche { get; set; } = "";
    public string? TitreProjet { get; set; }
    public string? MinistereInstitution { get; set; }
    public string Statut { get; set; } = StatutDossier.Brouillon;
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public string? Ministere { get; set; }

    // 1.2 PSDH / 1.3 budgétisation programmatique
    public int? IdGrandChantier { get; set; }
    public string? GrandChantier { get; set; }
    public int? IdProgrammePsdh { get; set; }
    public string? ProgrammePsdh { get; set; }
    public int? IdSousProgrammePsdh { get; set; }
    public string? SousProgrammePsdh { get; set; }
    public string? CiblePrioritaire { get; set; }
    public int? IdProgrammeBudg { get; set; }
    public string? ProgrammeBudg { get; set; }
    public int? IdSousProgrammeBudg { get; set; }
    public string? SousProgrammeBudg { get; set; }

    public string? Historique { get; set; }
    public string? Justification { get; set; }
    public string? ObjectifGeneral { get; set; }

    // 1.10 Population visée
    public int? GarconsDirects { get; set; }
    public int? GarconsIndirects { get; set; }
    public int? FillesDirects { get; set; }
    public int? FillesIndirects { get; set; }
    public int? HommesDirects { get; set; }
    public int? HommesIndirects { get; set; }
    public int? FemmesDirects { get; set; }
    public int? FemmesIndirects { get; set; }
    public string? PopulationDescription { get; set; }
    public string? GroupesVulnerables { get; set; }

    public string? Echelon { get; set; }
    public string? TypeLocalisation { get; set; }
    public string? Gps { get; set; }
    public int? DureeMois { get; set; }
    public string? BiensServicesLocaux { get; set; }
    public string? BeneficesIndirects { get; set; }
    public string? Genre { get; set; }
    public bool AucunRecurrent { get; set; }
    public string? StructureExecution { get; set; }
    public string? StructurePostProjet { get; set; }
    public string? AccordsPrealables { get; set; }
    public string? LoisDecrets { get; set; }
    public string? AspectsJuridiques { get; set; }
    public bool AucunMarche { get; set; }
    public string? ConclusionRappel { get; set; }
    public string? ConclusionMotifs { get; set; }

    public DateTime DateCreation { get; set; }
    public DateTime? DateModification { get; set; }
    public DateTime? DateSoumission { get; set; }
    public DateTime? DateInscription { get; set; }

    // Partie 2 : études validées (module Identification projet)
    public string? DescriptionPrefaisabilite { get; set; }
    public DateTime? DateValidationPrefaisabilite { get; set; }
    public string? DescriptionFaisabilite { get; set; }
    public DateTime? DateValidationFaisabilite { get; set; }
    public DateTime? DateValidationProjet { get; set; }

    // Méthodes du type objet
    public decimal CoutTotal { get; set; }
    public decimal FinancementTotal { get; set; }
    public decimal RecurrentTotal { get; set; }
    /// <summary>Éléments manquants « n:libellé|n:libellé » (n = étape 1 à 6) ; null si complet.</summary>
    public string? Manques { get; set; }
    public int Progression { get; set; }
    public bool EstModifiable { get; set; }
    public int NbAnnexes { get; set; }
    public int NbGrilles { get; set; }

    // Parties répétables (chargées par le dépôt)
    public List<ObjectifSpecifique> Objectifs { get; set; } = new();
    public List<EffetAttendu> Effets { get; set; } = new();
    public List<Extrant> Extrants { get; set; } = new();
    public List<SiteProjet> Sites { get; set; } = new();
    public List<EmploiCree> Emplois { get; set; } = new();
    public List<Activite> Activites { get; set; } = new();
    public List<CoutActivite> Couts { get; set; } = new();
    public List<CoutRecurrent> Recurrents { get; set; } = new();
    public List<BudgetPhase> Phases { get; set; } = new();
    public List<SourceFinancement> Sources { get; set; } = new();
    public List<PartiePrenante> Parties { get; set; } = new();
    public List<LigneCadreLogique> Cadre { get; set; } = new();
    public List<Marche> Marches { get; set; } = new();
    public List<AnnexeDossier> Annexes { get; set; } = new();
    public List<HistoriqueDossier> Journal { get; set; } = new();

    // ------------------------------------------------------------- Calculs

    public int NbAnnees => DureeMois is > 0 ? (int)Math.Ceiling(DureeMois.Value / 12m) : 0;
    public int TotalDirects => (GarconsDirects ?? 0) + (FillesDirects ?? 0) + (HommesDirects ?? 0) + (FemmesDirects ?? 0);
    public int TotalIndirects => (GarconsIndirects ?? 0) + (FillesIndirects ?? 0) + (HommesIndirects ?? 0) + (FemmesIndirects ?? 0);

    /// <summary>Éléments manquants pour la soumission, par étape (1 à 6).</summary>
    public IReadOnlyList<(int Etape, string Libelle)> ListeManques =>
        string.IsNullOrEmpty(Manques)
            ? Array.Empty<(int, string)>()
            : Manques.Split('|', StringSplitOptions.RemoveEmptyEntries)
                     .Select(m => (int.TryParse(m.Split(':')[0], out var e) ? e : 0, m.Contains(':') ? m[(m.IndexOf(':') + 1)..] : m))
                     .ToList();

    public bool EtapeComplete(int etape) => ListeManques.All(m => m.Etape != etape);

    /// <summary>Coût d'une activité par année (indice 0 = année 1).</summary>
    public decimal[] CoutActiviteParAnnee(int noActivite) => Montants.Somme(Couts.Where(c => c.NoActivite == noActivite));
    public decimal[] CoutParAnnee => Montants.Somme(Couts);
    public decimal[] FinancementParAnnee => Montants.Somme(Sources);
    public decimal[] RecurrentParAnnee => Montants.Somme(Recurrents);

    /// <summary>Total de la synthèse par rubrique (détail) et par année.</summary>
    public decimal[] CoutRubriqueParAnnee(string rubrique) => Montants.Somme(Couts.Where(c => c.Rubrique == rubrique));

    public string Duree => Montants.DureeTexte(DureeMois);
}

/// <summary>Une ligne portant des montants pour les années 1 à 10.</summary>
public abstract class LigneMontants
{
    public decimal? A1 { get; set; }
    public decimal? A2 { get; set; }
    public decimal? A3 { get; set; }
    public decimal? A4 { get; set; }
    public decimal? A5 { get; set; }
    public decimal? A6 { get; set; }
    public decimal? A7 { get; set; }
    public decimal? A8 { get; set; }
    public decimal? A9 { get; set; }
    public decimal? A10 { get; set; }

    public decimal?[] Annees => new[] { A1, A2, A3, A4, A5, A6, A7, A8, A9, A10 };
    public decimal Total => Annees.Sum(a => a ?? 0);
    public decimal Annee(int i) => Annees[i - 1] ?? 0;
}

public static class Montants
{
    public const int NbAnnees = 10;

    public static decimal[] Somme(IEnumerable<LigneMontants> lignes)
    {
        var t = new decimal[NbAnnees];
        foreach (var l in lignes)
        {
            var a = l.Annees;
            for (var i = 0; i < NbAnnees; i++) t[i] += a[i] ?? 0;
        }
        return t;
    }

    /// <summary>24 -> « 2 ans » ; 30 -> « 2 ans et 6 mois ».</summary>
    public static string DureeTexte(int? mois)
    {
        if (mois is not > 0) return "";
        var a = mois.Value / 12;
        var r = mois.Value % 12;
        var parts = new List<string>();
        if (a > 0) parts.Add(a == 1 ? "1 an" : $"{a} ans");
        if (r > 0) parts.Add($"{r} mois");
        return string.Join(" et ", parts);
    }
}

public class ObjectifSpecifique
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Texte { get; set; }
}

public class EffetAttendu
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Effet { get; set; }
    public string? Indicateur { get; set; }
}

public class Extrant
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Libelle { get; set; }   // colonne EXTRANT (voir le DbContext)
    public string? Indicateur { get; set; }
    public string? Unite { get; set; }
    public string? Cible { get; set; }
}

public class SiteProjet
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public int? IdDepartement { get; set; }
    public int? IdArrondissement { get; set; }
    public int? IdCommune { get; set; }
    public int? IdSection { get; set; }
    public string? Departement { get; set; }
    public string? Arrondissement { get; set; }
    public string? Commune { get; set; }
    public string? SectionCommunale { get; set; }
    public string? Localite { get; set; }

    public string Libelle => string.Join(" > ", new[] { Departement, Arrondissement, Commune, SectionCommunale, Localite }
        .Where(s => !string.IsNullOrWhiteSpace(s)));
}

public class EmploiCree
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? TypeEmploi { get; set; }
    public string? Description { get; set; }
    public string? Periode { get; set; }
    public int? Hommes { get; set; }
    public int? Femmes { get; set; }
    public string? Localisation { get; set; }
}

public class Activite
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Titre { get; set; }
    public string? Description { get; set; }
    public string? Resultats { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal? CoutUnitaire { get; set; }
    /// <summary>Années du chronogramme au format JSON, ex. « [1,2] ».</summary>
    public string? Annees { get; set; }

    public IReadOnlyList<int> ListeAnnees =>
        string.IsNullOrWhiteSpace(Annees)
            ? Array.Empty<int>()
            : Annees.Trim('[', ']', ' ').Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => int.TryParse(s, out var n) ? n : 0).Where(n => n is >= 1 and <= Montants.NbAnnees).ToList();
}

public class CoutActivite : LigneMontants
{
    public int IdDossier { get; set; }
    public int NoActivite { get; set; }
    public int Ordre { get; set; }
    public string? Rubrique { get; set; }
}

public class CoutRecurrent : LigneMontants
{
    public int IdDossier { get; set; }
    public string Groupe { get; set; } = "";
}

public class BudgetPhase
{
    public int IdDossier { get; set; }
    public string Groupe { get; set; } = "";
    public decimal? Elaboration { get; set; }
    public decimal? Planification { get; set; }
    public decimal? Evaluation { get; set; }
}

public class SourceFinancement : LigneMontants
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Categorie { get; set; }
    public string? SourceFin { get; set; }
    public string? Bailleur { get; set; }
    public string? TypeFinancement { get; set; }
}

public class PartiePrenante
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? RolePartie { get; set; }
    public string? Nom { get; set; }
    public string? DescriptionRole { get; set; }
    public string? TypeOrganisation { get; set; }
    public string? Portee { get; set; }
    public string? ContactNom { get; set; }
    public string? ContactTitre { get; set; }
    public string? Adresse { get; set; }
    public string? Telephone { get; set; }
    public string? SiteWeb { get; set; }
    public string? Courriel { get; set; }
}

public class LigneCadreLogique
{
    public int IdDossier { get; set; }
    public string Niveau { get; set; } = "";
    public string? Indicateurs { get; set; }
    public string? MoyensVerification { get; set; }
    public string? Hypotheses { get; set; }
}

public class Marche
{
    public int IdDossier { get; set; }
    public int Ordre { get; set; }
    public string? Objet { get; set; }
    public string? Nature { get; set; }
    public string? ModePassation { get; set; }
    public decimal? Montant { get; set; }
    public int? NoActivite { get; set; }
    public DateTime? DateLancement { get; set; }
    public DateTime? DateAttribution { get; set; }
}

public class AnnexeDossier
{
    public int IdAnnexe { get; set; }
    public int IdDossier { get; set; }
    public string Categorie { get; set; } = "AUTRE";
    public string NomFichier { get; set; } = "";
    public string? TypeMime { get; set; }
    public long Taille { get; set; }
    public string? Description { get; set; }
    public DateTime DateAjout { get; set; }
    public string? AjoutePar { get; set; }
}

public class HistoriqueDossier
{
    public int IdHistorique { get; set; }
    public int IdDossier { get; set; }
    public string Action { get; set; } = "";
    public string? AncienStatut { get; set; }
    public string? NouveauStatut { get; set; }
    public string? Commentaire { get; set; }
    public string? ActeurId { get; set; }
    public string? ActeurNom { get; set; }
    public DateTime DateAction { get; set; }
}
