using System.ComponentModel.DataAnnotations.Schema;

namespace SuiviEvaluation.Application.Domain;

/// <summary>Rapport trimestriel (Guide 7) ou bilan annuel (Guide 8) — vue V_SE_RAPPORT.</summary>
public class Rapport
{
    public int IdRapport { get; set; }
    public string CodeRapport { get; set; } = "";
    public string TypeRapport { get; set; } = Domain.TypeRapport.Trimestriel;
    public int IdDossier { get; set; }
    public string? CodeDossier { get; set; }
    public string? TitreProjet { get; set; }
    public string? MinistereInstitution { get; set; }
    public string Exercice { get; set; } = "";
    public int? Trimestre { get; set; }
    public string Statut { get; set; } = StatutSuivi.Brouillon;
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public string? Ministere { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime? DateModification { get; set; }
    public DateTime? DateSoumission { get; set; }
    public DateTime? DateValidation { get; set; }
    public DateTime DebutPeriode { get; set; }
    public DateTime FinPeriode { get; set; }
    public DateTime Echeance { get; set; }
    public string? Manques { get; set; }
    public string? Avertissements { get; set; }
    public int Progression { get; set; }
    public bool EstModifiable { get; set; }
    public int NbAnnexes { get; set; }
    public int NbGrilles { get; set; }
    public string? StatutGrille { get; set; }

    // Parties répétables (chargées par le dépôt)
    public List<TexteRapport> Textes { get; set; } = new();
    public List<PhysiqueRapport> Physique { get; set; } = new();
    public List<BalanceRapport> Balance { get; set; } = new();
    public List<AnnexeSuivi> Annexes { get; set; } = new();
    public List<HistoriqueSuivi> Journal { get; set; } = new();

    [NotMapped] public bool EstAnnuel => TypeRapport == Domain.TypeRapport.Annuel;
    [NotMapped] public IReadOnlyList<Manque> ListeManques => Domain.Manques.Lire(Manques);
    [NotMapped] public IReadOnlyList<string> ListeAvertissements => Domain.Manques.LireAvertissements(Avertissements);
    [NotMapped] public bool APourcentPlein => string.IsNullOrEmpty(Manques);
    [NotMapped] public bool ReleveJoint => Annexes.Any(a => a.Categorie == CategorieAnnexe.Releve);
    [NotMapped] public string Libelle => Domain.TypeRapport.Libelle(TypeRapport, Trimestre) + " · " + Exercice;

    public string? Texte(string cle) => Textes.FirstOrDefault(t => t.Cle == cle)?.Texte;
    public PhysiqueRapport? PhysiqueDe(int noActivite) => Physique.FirstOrDefault(p => p.NoActivite == noActivite);
}

public class TexteRapport
{
    public int IdRapport { get; set; }
    public string Cle { get; set; } = "";
    public string? Texte { get; set; }
}

public class PhysiqueRapport
{
    public int IdRapport { get; set; }
    public int NoActivite { get; set; }
    public decimal? Quantite { get; set; }
    public string? Resultats { get; set; }
    public string? Ecarts { get; set; }
    public string? Remarques { get; set; }
}

public class BalanceRapport
{
    public int IdRapport { get; set; }
    public string Source { get; set; } = "";
    public string Exercice { get; set; } = "";
    public decimal? Montant { get; set; }
}

public class AnnexeSuivi
{
    public int IdAnnexe { get; set; }
    public int IdRapport { get; set; }
    public string Categorie { get; set; } = CategorieAnnexe.Autre;
    public string NomFichier { get; set; } = "";
    public string? TypeMime { get; set; }
    public long Taille { get; set; }
    public string? Description { get; set; }
    public DateTime DateAjout { get; set; }
    public string? AjoutePar { get; set; }
}

public static class CategorieAnnexe
{
    public const string Releve = "RELEVE";
    public const string Autre = "AUTRE";

    public static string Libelle(string c) => c == Releve ? "Relevé de dépenses signé" : "Pièce justificative";
}

/// <summary>Grille de la DSEIP (canevas « Rapport de suivi et d'analyse de dossiers de projet ») — vue V_SE_GRILLE.</summary>
public class GrilleSuivi
{
    public int IdGrille { get; set; }
    public int IdRapport { get; set; }
    public int Numero { get; set; }
    public string Statut { get; set; } = StatutGrille.EnAnalyse;
    public string? Reference { get; set; }
    public string? Historique { get; set; }
    public int? Formule { get; set; }
    public string? DocsAdmin { get; set; }
    public string? AnalyseAdmin { get; set; }
    public string? DocsReporting { get; set; }
    public string? AnalyseReporting { get; set; }
    public string? Conclusion { get; set; }
    public string? Recommandations { get; set; }
    public string? Decision { get; set; }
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
    public string? Ministere { get; set; }
    public string? TitreProjet { get; set; }
    public string? CodeProjet { get; set; }
    public string? Exercice { get; set; }
    public string? Document { get; set; }
    public string? Anomalie { get; set; }
    public string TypeRapport { get; set; } = "";
    public int? Trimestre { get; set; }
    public string StatutRapport { get; set; } = "";
    public string? CodeRapport { get; set; }
    public int IdDossier { get; set; }
    public string PromoteurId { get; set; } = "";

    [NotMapped] public IReadOnlyList<string> ListeDocsAdmin => DocumentsGrille.Lire(DocsAdmin);
    [NotMapped] public IReadOnlyList<string> ListeDocsReporting => DocumentsGrille.Lire(DocsReporting);
}

/// <summary>Sections de texte des rapports (clés TB_SE_RAPPORT.TEXTES), dans l'ordre des guides.</summary>
public static class SectionsRapport
{
    public sealed record Section(string Cle, string Libelle, bool Obligatoire = true, bool SiRessourcesExternes = false);

    public static readonly IReadOnlyList<Section> Trimestriel = new[]
    {
        new Section("N151", "1.5.3 Rappel des conditionnalités des ressources externes ; qui finance quoi", SiRessourcesExternes: true),
        new Section("N213", "2.1.3 Narratif : explicatif, analyses, commentaires, causes des écarts"),
        new Section("N223", "2.2.3 Narratif : explicatif, analyse, commentaires, causes des écarts"),
        new Section("N323", "3.2.3 Narratif : explicatif, analyse, commentaires, causes des écarts"),
        new Section("N333", "3.3.3 Narratif : explicatif, analyse, commentaires, causes des écarts"),
        new Section("N342", "3.4.2 Narratif : explicatif, analyse, commentaires, causes des écarts"),
        new Section("N362", "3.6.2 Narratif : explicatif, analyse, commentaires, causes des écarts"),
        new Section("R411", "4.1.1 Aspect administratif"),
        new Section("R412", "4.1.2 Aspect financier"),
        new Section("R413", "4.1.3 Aspect technique"),
        new Section("R42", "4.2 Recommandations et suggestions"),
    };

    public static readonly IReadOnlyList<Section> Annuel = new[]
    {
        new Section("N143", "1.4.3 Rappel des conditionnalités des ressources externes ; qui finance quoi", SiRessourcesExternes: true),
        new Section("N214", "2.1.4 Narratif : explicatif, analyses, commentaires, causes des écarts"),
        new Section("N224", "2.2.4 Narratif : explicatif, analyse, commentaires, causes des écarts"),
        new Section("N234", "2.3.4 Narratif : explicatif, analyse, commentaires, causes des écarts"),
        new Section("N314", "3.1.4 Narratif : explicatif, analyse, commentaires, causes des écarts"),
        new Section("P41A", "a) Pérennisation des acquis"),
        new Section("P41B", "b) Performance positive vers l'atteinte de l'objectif général du projet"),
        new Section("P41C", "c) Emplois créés pendant et après l'exécution du projet"),
        new Section("P41D", "d) Appropriation positive du projet par la population cible"),
        new Section("C511", "5.1.1 Aspect administratif"),
        new Section("C512", "5.1.2 Aspect financier"),
        new Section("C513", "5.1.3 Aspect technique"),
        new Section("C52", "Suggestions, recommandations et leçons à tirer pour d'autres projets", Obligatoire: false),
    };

    public static IReadOnlyList<Section> Pour(string type) => type == TypeRapport.Annuel ? Annuel : Trimestriel;
    public static Section? Par(string type, string cle) => Pour(type).FirstOrDefault(s => s.Cle == cle);
}
