namespace Programmation.Application.Domain;

/// <summary>Source de financement de la FIOP (code stocké, libellé, catégorie RN / RE).</summary>
public sealed record SourceFin(string Code, string Libelle, string Categorie);

/// <summary>
/// Listes fermées : code stocké en base -> libellé affiché.
/// Les codes sont contrôlés par PKG_PR_PROGRAMMATION (VERIFIER_VALEUR) : ne pas en ajouter ici sans le package.
/// </summary>
public static class Listes
{
    public static readonly IReadOnlyList<SourceFin> Sources = new[]
    {
        new SourceFin("TP", "Trésor public", "RN"), new SourceFin("AFC", "AFC", "RN"), new SourceFin("FP", "Fonds propres", "RN"),
        new SourceFin("PC", "PetroCaribe", "RE"), new SourceFin("BI", "Bilatéral", "RE"), new SourceFin("MU", "Multilatéral", "RE"),
        new SourceFin("PR", "Privé / ONG", "RE"),
    };

    public static readonly IReadOnlyList<KeyValuePair<string, string>> TypesAgent = L(
        ("AGENT_SUIVI", "Agent de suivi"), ("VERIFICATEUR", "Vérificateur"), ("MEMBRE_EQUIPE", "Membre de l'équipe"),
        ("COMITE", "Comité"), ("AUTRE", "Autre"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> NaturesRisque = L(
        ("LEGAL", "Légal"), ("INSTITUTIONNEL", "Institutionnel"), ("POLITIQUE", "Politique"), ("SOCIAL", "Social"),
        ("ECONOMIQUE", "Économique"), ("TECHNOLOGIQUE", "Technologique"), ("ENVIRONNEMENTAL", "Environnemental"));

    /// <summary>Pièces jointes de la programmation.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> CategoriesAnnexe = L(
        ("BILAN", "Bilan d'exécution de l'exercice précédent (FIOP 2e partie)"),
        ("ORGANIGRAMME", "Organigramme des rapports hiérarchiques"),
        ("PPM", "Plan de passation de marchés de l'exercice"),
        ("TDR", "Cadres de référence des contrats (agence d'exécution, agent de suivi)"),
        ("AUTRE", "Autre document"));

    /// <summary>Pièces jointes de la demande de décaissement.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> CategoriesAnnexeDecaissement = L(
        ("LETTRE", "Lettre de demande signée"), ("AUTRE", "Autre pièce justificative"));

    public static readonly IReadOnlyList<string> Mois = new[]
        { "Oct.", "Nov.", "Déc.", "Janv.", "Févr.", "Mars", "Avr.", "Mai", "Juin", "Juil.", "Août", "Sept." };

    public static readonly IReadOnlyList<string> Trimestres = new[]
        { "T1 (oct.-déc.)", "T2 (janv.-mars)", "T3 (avr.-juin)", "T4 (juil.-sept.)" };

    public static string Libelle(IReadOnlyList<KeyValuePair<string, string>> liste, string? code) =>
        code is null ? "" : liste.FirstOrDefault(kv => kv.Key == code).Value ?? code;

    public static string Source(string code) => Sources.FirstOrDefault(s => s.Code == code)?.Libelle ?? code;

    private static IReadOnlyList<KeyValuePair<string, string>> L(params (string Code, string Libelle)[] items) =>
        items.Select(i => new KeyValuePair<string, string>(i.Code, i.Libelle)).ToList();
}

/// <summary>Exercice fiscal haïtien : du 1er octobre au 30 septembre, noté « 2026-2027 ».</summary>
public static class Exercice
{
    public static string Libelle(int debut) => $"{debut}-{debut + 1}";

    public static int? Debut(string? exercice) =>
        exercice is { Length: 9 } && int.TryParse(exercice[..4], out var d) && exercice[4] == '-'
        && int.TryParse(exercice[5..], out var f) && f == d + 1 ? d : null;

    public static bool EstValide(string? exercice) => Debut(exercice) is not null;

    /// <summary>Exercice en cours à une date (octobre ouvre l'exercice suivant).</summary>
    public static string EnCours(DateTime date) => Libelle(date.Month >= 10 ? date.Year : date.Year - 1);

    public static DateTime DateDebut(string exercice) => new(Debut(exercice) ?? 2000, 10, 1);
    public static DateTime DateFin(string exercice) => new((Debut(exercice) ?? 2000) + 1, 9, 30);
}
