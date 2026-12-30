using System.Globalization;

namespace SuiviEvaluation.Application.Domain;

/// <summary>
/// Statuts du module (mêmes codes que PKG_SE_SUIVI).
/// Date de démarrage, autorisations et dépenses : BROUILLON -> SOUMIS_UEP -> VALIDE (ou COMPLEMENT_UEP).
/// Rapports : BROUILLON -> SOUMIS_UEP -> TRANSMIS_DSEIP -> VALIDE (ou COMPLEMENT_UEP, A_CORRIGER). Pas de rejet.
/// </summary>
public static class StatutSuivi
{
    public const string Brouillon = "BROUILLON";
    public const string SoumisUep = "SOUMIS_UEP";
    public const string ComplementUep = "COMPLEMENT_UEP";
    public const string TransmisDseip = "TRANSMIS_DSEIP";
    public const string ACorriger = "A_CORRIGER";
    public const string Valide = "VALIDE";

    public static string Libelle(string? statut) => statut switch
    {
        null or "" => "Non saisi",
        Brouillon => "Brouillon",
        SoumisUep => "Soumis à l'UEP",
        ComplementUep => "Complément demandé (UEP)",
        TransmisDseip => "En analyse à la DSEIP",
        ACorriger => "À corriger (DSEIP)",
        Valide => "Validé",
        _ => statut
    };

    public static string Couleur(string? statut) => statut switch
    {
        Brouillon => "secondary",
        SoumisUep or TransmisDseip => "primary",
        ComplementUep or ACorriger => "warning",
        Valide => "success",
        _ => "light"
    };

    /// <summary>0 Rédaction, 1 Examen UEP, 2 Analyse DSEIP, 3 Validé.</summary>
    public static int Jalon(string? statut) => statut switch
    {
        SoumisUep => 1,
        TransmisDseip or ACorriger => 2,
        Valide => 3,
        _ => 0
    };
}

/// <summary>Actions du circuit (paramètre P_ACTION des procédures ACTION_* de PKG_SE_SUIVI).</summary>
public static class ActionSuivi
{
    public const string Soumettre = "SOUMETTRE";
    public const string UepValider = "UEP_VALIDER";
    public const string UepApprouver = "UEP_APPROUVER";
    public const string UepComplement = "UEP_COMPLEMENT";

    public static string Libelle(string action) => action switch
    {
        "CREATION" => "Création",
        Soumettre => "Soumission",
        UepValider => "Validé par l'UEP",
        UepApprouver => "Approuvé par l'UEP et transmis à la DSEIP",
        UepComplement => "Complément demandé par l'UEP",
        "DSEIP_VALIDER" => "Validé par la DSEIP",
        "DSEIP_CORRIGER" => "À corriger : renvoyé au promoteur par la DSEIP",
        "MODIFICATION_ADMIN" => "Modifié par l'Admin",
        "CHEQUES_NON_RETROUVES" => "Chèques non retrouvés saisis",
        "GRILLE_GENEREE" => "Grille d'analyse générée",
        "GRILLE_" + ActionGrille.AnalysteTransmettre => "Grille transmise au Chef de Service SESPIP",
        "GRILLE_" + ActionGrille.ChefValider => "Analyse vue par le Chef de Service SESPIP",
        "GRILLE_" + ActionGrille.ChefRenvoyer => "Grille renvoyée à l'analyste (Chef de Service)",
        "GRILLE_" + ActionGrille.DirecteurApprouver => "Grille approuvée par la Direction",
        "GRILLE_" + ActionGrille.DirecteurRenvoyer => "Grille renvoyée à l'analyste (Direction)",
        _ => action
    };

    /// <summary>Étapes internes de la DSEIP, masquées au promoteur et à l'UEP.</summary>
    public static bool EstInterneDseip(string action) => action.StartsWith("GRILLE_", StringComparison.Ordinal);
}

public static class StatutGrille
{
    public const string EnAnalyse = "EN_ANALYSE";
    public const string AuChefService = "AU_CHEF_SERVICE";
    public const string AuDirecteur = "AU_DIRECTEUR";
    public const string Approuvee = "APPROUVEE";

    public static string Libelle(string statut) => statut switch
    {
        EnAnalyse => "En rédaction (Analyste DSEIP)",
        AuChefService => "À voir (Chef de Service SESPIP)",
        AuDirecteur => "À approuver (Direction DSEIP)",
        Approuvee => "Approuvée",
        _ => statut
    };

    public static string Couleur(string statut) => statut == Approuvee ? "success" : "primary";
}

public static class ActionGrille
{
    public const string AnalysteTransmettre = "ANALYSTE_TRANSMETTRE";
    public const string ChefValider = "CHEF_VALIDER";
    public const string ChefRenvoyer = "CHEF_RENVOYER";
    public const string DirecteurApprouver = "DIRECTEUR_APPROUVER";
    public const string DirecteurRenvoyer = "DIRECTEUR_RENVOYER";

    public static string Bouton(string action) => action switch
    {
        AnalysteTransmettre => "Transmettre au Chef de Service",
        ChefValider => "Analyse vue : transmettre à la Direction",
        ChefRenvoyer or DirecteurRenvoyer => "Renvoyer à l'analyste",
        DirecteurApprouver => "Approuver",
        _ => action
    };

    public static bool CommentaireObligatoire(string action) => action is ChefRenvoyer or DirecteurRenvoyer;
}

public static class DecisionGrille
{
    public const string Valide = "VALIDE";
    public const string ACorriger = "A_CORRIGER";

    public static string Libelle(string? d) => d switch { Valide => "Validé", ACorriger => "À corriger", _ => "—" };
}

public static class TypeRapport
{
    public const string Trimestriel = "TRIMESTRIEL";
    public const string Annuel = "ANNUEL";

    public static string Libelle(string type, int? trimestre) =>
        type == Annuel ? "Bilan annuel" : $"Rapport du {Calendrier.NomTrimestre(trimestre ?? 1)}";
}

public static class TypeInvestissement
{
    public static readonly IReadOnlyList<(string Code, string Libelle)> Valeurs = new[]
    {
        ("ETUDE", "Étude"), ("EXECUTION", "Exécution"), ("EVALUATION", "Évaluation"),
    };

    public static string Libelle(string? code) => Valeurs.FirstOrDefault(v => v.Code == code).Libelle ?? code ?? "—";
}

/// <summary>Sources de financement (mêmes codes et même répartition RN / RE que le module Programmation).</summary>
public sealed record Source(string Code, string Libelle, string Categorie, string Type)
{
    public bool EstRn => Categorie == "RN";
}

public static class Sources
{
    public static readonly IReadOnlyList<Source> Toutes = new[]
    {
        new Source("TP", "Trésor public", "RN", "Public"),
        new Source("AFC", "AFC", "RN", "Public"),
        new Source("FP", "Fonds propres", "RN", "Public"),
        new Source("PC", "PetroCaribe", "RE", "Prêt"),
        new Source("BI", "Bilatéral", "RE", "Don"),
        new Source("MU", "Multilatéral", "RE", "Prêt"),
        new Source("PR", "Privé / ONG", "RE", "ONG"),
    };

    public static Source? Par(string? code) => Toutes.FirstOrDefault(s => s.Code == code);
    public static string Libelle(string? code) => Par(code)?.Libelle ?? code ?? "—";
    public static string Categorie(string? code) => Par(code)?.Categorie ?? "";
    public static bool EstRn(string? code) => Categorie(code) == "RN";
    public static bool EstRe(string? code) => Categorie(code) == "RE";
}

/// <summary>Documents reçus, cochés dans la grille de la DSEIP (section C du canevas).</summary>
public static class DocumentsGrille
{
    public static readonly IReadOnlyList<(string Code, string Libelle)> Administratifs = new[]
    {
        ("CORR", "Correspondance"), ("FACT", "Facture"), ("CONTRAT", "Contrat de service"),
        ("RELEVE", "Relevé de dépenses approuvé par le comptable public"),
    };

    public static readonly IReadOnlyList<(string Code, string Libelle)> Reporting = new[]
    {
        ("DECOMPTE", "Décompte de travaux"), ("TRIM", "Rapport trimestriel d'exécution (physique et financier)"),
        ("BILAN", "Bilan annuel d'exécution de projet"), ("RELEVE", "Relevé de dépenses approuvé par le comptable public"),
        ("EVAL", "Rapports d'évaluation, de clôture de projet"),
    };

    public static IReadOnlyList<string> Lire(string? liste) =>
        string.IsNullOrWhiteSpace(liste) ? Array.Empty<string>() : liste.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public const string Formule1 =
        "Les documents techniques (FIOP, PO, DDP) ont été analysés et validés par la Direction de l'Investissement Public (DIP). "
        + "Suivant les conclusions de cette analyse, après certaines corrections effectuées par {0}, ces documents sont validés pour les phases suivantes.";

    public const string Formule2 =
        "Les documents techniques (FIOP, PO, DDP) ont été analysés par la Direction de l'Investissement Public (DIP) mais ne sont pas validés. "
        + "En conséquence, ils n'ont pas été retournés à la DSEIP pour les phases suivantes (requête de fonds ou autorisation de paiement).";
}

/// <summary>Élément de contrôle renvoyé par les méthodes MANQUES : partie, libellé, bloquant (« ! »).</summary>
public sealed record Manque(int Partie, string Libelle, bool Bloquant);

public static class Manques
{
    /// <summary>« n:libellé|n:!libellé » ou « libellé|!libellé » -> liste.</summary>
    public static IReadOnlyList<Manque> Lire(string? texte) =>
        string.IsNullOrWhiteSpace(texte)
            ? Array.Empty<Manque>()
            : texte.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(m =>
            {
                var i = m.IndexOf(':');
                var partie = i > 0 && i < 3 && int.TryParse(m[..i], out var p) ? p : 0;
                var lib = partie > 0 ? m[(i + 1)..] : m;
                var bloquant = lib.StartsWith('!');
                return new Manque(partie, bloquant ? lib[1..] : lib, bloquant);
            }).ToList();

    public static IReadOnlyList<string> LireAvertissements(string? texte) =>
        string.IsNullOrWhiteSpace(texte) ? Array.Empty<string>() : texte.Split('|', StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>Calendrier de l'exercice fiscal (1er octobre - 30 septembre) et échéances de transmission.</summary>
public static class Calendrier
{
    public static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    public static readonly string[] Mois = { "Oct.", "Nov.", "Déc.", "Janv.", "Févr.", "Mars", "Avr.", "Mai", "Juin", "Juil.", "Août", "Sept." };

    /// <summary>Octobre 2026 -> « 2026-2027 ».</summary>
    public static string Exercice(DateTime d) => d.Month >= 10 ? $"{d.Year}-{d.Year + 1}" : $"{d.Year - 1}-{d.Year}";

    public static int Debut(string exercice) => int.Parse(exercice[..4], CultureInfo.InvariantCulture);
    public static string Suivant(string exercice) => $"{Debut(exercice) + 1}-{Debut(exercice) + 2}";
    public static string Precedent(string exercice) => $"{Debut(exercice) - 1}-{Debut(exercice)}";
    public static DateTime DebutExercice(string exercice) => new(Debut(exercice), 10, 1);
    public static DateTime FinExercice(string exercice) => new(Debut(exercice) + 1, 9, 30);

    /// <summary>1 = octobre … 12 = septembre.</summary>
    public static int MoisExercice(DateTime d) => (d.Month + 2) % 12 + 1;
    public static int Trimestre(DateTime d) => (MoisExercice(d) - 1) / 3 + 1;

    public static DateTime DebutTrimestre(string exercice, int t) => DebutExercice(exercice).AddMonths(3 * (t - 1));
    public static DateTime FinTrimestre(string exercice, int t) => DebutTrimestre(exercice, t).AddMonths(3).AddDays(-1);

    /// <summary>15 janvier, 15 avril, 15 juillet, 15 octobre.</summary>
    public static DateTime EcheanceTrimestre(string exercice, int t) => FinTrimestre(exercice, t).AddDays(15);

    /// <summary>30 octobre suivant la fin de l'exercice.</summary>
    public static DateTime EcheanceAnnuelle(string exercice) => FinExercice(exercice).AddDays(30);

    public static string NomTrimestre(int t) => t switch
    {
        1 => "1er trimestre (oct.-déc.)", 2 => "2e trimestre (janv.-mars)", 3 => "3e trimestre (avr.-juin)", _ => "4e trimestre (juil.-sept.)"
    };

    /// <summary>Mois révolus entre deux dates (au jour près).</summary>
    public static int MoisEntre(DateTime debut, DateTime fin)
    {
        var n = (fin.Year - debut.Year) * 12 + fin.Month - debut.Month;
        if (fin.Day < debut.Day) n--;
        return Math.Max(0, n);
    }

    public static string Duree(int mois) =>
        $"{mois} mois ({(mois / 12m).ToString("0.#", Fr)} an{(mois >= 24 ? "s" : "")})";
}
