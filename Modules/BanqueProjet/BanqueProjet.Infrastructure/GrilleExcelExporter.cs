using System.Globalization;
using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Domain;
using ClosedXML.Excel;

namespace BanqueProjet.Infrastructure;

/// <summary>
/// Remplit le modèle officiel « GRILLE D'ANALYSE DE PROJET DIP / DDP » (feuille GRILLE) avec une grille
/// enregistrée. Les cellules ciblées sont celles du modèle fourni par la DIP.
/// </summary>
public sealed class GrilleExcelExporter : IGrilleExcelExporter
{
    private const string Ressource = "GrilleDossierModele.xlsx";
    private const string Feuille = "GRILLE";
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Ligne du modèle de chaque critère (numéro de la question 1 à 25).</summary>
    private static readonly int[] LignesCriteres =
    {
        36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47,   // Partie 1 (1 à 12)
        50,                                               // Partie 2
        53, 54,                                           // Partie 3
        57, 58, 59, 60,                                   // Partie 4
        63, 64, 65,                                       // Partie 5
        70, 71,                                           // Partie 6
        74,                                               // Autres considérations
    };

    /// <summary>Valeurs de la liste ENVERGURE du modèle.</summary>
    private static string Envergure(string? echelon) => echelon switch
    {
        "NATIONAL" => "NATIONAL",
        "INTER_DEPARTEMENTAL" => "INTER-DEPARTEMENTAL",
        "DEPARTEMENTAL" => "DEPARTEMENTAL",
        "ARRONDISSEMENT" => "ARONDISSEMENT",
        "INTER_COMMUNAL" => "INTER-COMMUNAL",
        "COMMUNAL" => "COMMUNALE",
        "SECTION_COMMUNALE" => "SECTION COMMUNALE",
        _ => echelon ?? ""
    };

    public byte[] Exporter(GrilleDossier g)
    {
        using var modele = typeof(GrilleExcelExporter).Assembly.GetManifestResourceStream(Ressource)
            ?? throw new InvalidOperationException($"Modèle Excel introuvable ({Ressource}).");
        using var wb = new XLWorkbook(modele);
        var ws = wb.Worksheet(Feuille);

        // En-tête
        Ajouter(ws, "A3", "MINISTÈRE / INSTITUTION : ", g.Ministere ?? g.MinistereInstitution);
        Ajouter(ws, "A4", "TITRE DU PROJET : ", g.TitreCopie ?? g.TitreProjet);
        Ajouter(ws, "A5", "CODE DU PROJET : ", g.CodeProjet ?? $"{g.CodeDossier} (projet {g.CodeFiche})");
        Ajouter(ws, "A6", "SOUMIS PAR L’UEP LE : ", Date(g.DateSoumissionUep));
        Ajouter(ws, "A7", "RECU PAR LA DIP LE : ", Date(g.DateReceptionDip));

        // 1- Aspects géographiques
        Valeur(ws, "C11", g.Localisation is "NATIONALE" or "DEPARTEMENTALE" ? g.Localisation : g.Localisation == "INTANGIBLE" ? "Intangible" : "");
        Valeur(ws, "E11", g.Departements);
        Valeur(ws, "C13", g.Departement);
        Valeur(ws, "E13", g.Arrondissement);
        Valeur(ws, "C14", g.Commune);
        Valeur(ws, "E14", g.SectionCommunale);
        Valeur(ws, "C15", g.Localite);
        Valeur(ws, "E15", g.Milieu);
        Valeur(ws, "C22", Envergure(g.Echelon));

        // 3- à 15- : copie du dossier
        Ajouter(ws, "A24", "3- Objectif général : ", g.ObjectifGeneral, texteLong: true);
        Ajouter(ws, "A25", "4- Objectifs spécifiques :\n", g.ObjectifsSpecifiques, texteLong: true);
        Ajouter(ws, "A26", "5- Les principales activités :\n", g.Activites, texteLong: true);
        Ajouter(ws, "A27", "6- Durée : ", g.Duree);
        Ajouter(ws, "A28", "7- Coût Total : ", g.CoutTotal is { } c ? c.ToString("N0", Fr) + " HTG" : "");
        Ajouter(ws, "A29", "8- Sources de Financement :\n", g.SourcesFinancement, texteLong: true);
        Ajouter(ws, "A30", "14- Résultats prévus :\n", g.ResultatsPrevus, texteLong: true);
        Ajouter(ws, "A31", "15- Réalisations :\n", g.Realisations, texteLong: true);
        Ajouter(ws, "D32", "COMMENTAIRES : ", g.CommentairesDescription, texteLong: true);

        // Critères : appréciation (Oui / Non) et commentaire en colonne E
        var entete = ws.Cell("E35");
        entete.Value = "APPRÉCIATION / COMMENTAIRES";
        entete.Style.Font.Bold = true;
        foreach (var r in g.Reponses.Where(r => r.Numero >= 1 && r.Numero <= LignesCriteres.Length))
        {
            var texte = r.Reponse switch
            {
                "OUI" => "Oui",
                "NON" => string.IsNullOrWhiteSpace(r.Commentaire) ? "Non" : "Non — " + r.Commentaire,
                _ => ""
            };
            Valeur(ws, $"E{LignesCriteres[r.Numero - 1]}", texte, texteLong: true, caracteresParLigne: 60);
        }

        Valeur(ws, "A79", g.CommentairesGeneraux, texteLong: true);
        Valeur(ws, "A89", DecisionGrille.Libelle(g.Decision));
        Valeur(ws, "A92", g.Recommandations, texteLong: true);

        // Signatures
        Valeur(ws, "A102", $"Analyste de projet : {g.AnalysteNom}   le : {Date(g.DateAnalyste)}");
        Valeur(ws, "A105", $"Chef de Service : {g.ChefNom}   le : {Date(g.DateChef)}");
        Valeur(ws, "A107", $"Vu et approuvé par : {g.DirecteurNom}   le : {Date(g.DateDirecteur)}");

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static string Date(DateTime? d) => d?.ToString("dd/MM/yyyy", Fr) ?? "";

    private static void Ajouter(IXLWorksheet ws, string adresse, string libelle, string? valeur, bool texteLong = false) =>
        Valeur(ws, adresse, libelle + (valeur ?? ""), texteLong);

    private static void Valeur(IXLWorksheet ws, string adresse, string? valeur, bool texteLong = false, int caracteresParLigne = 110)
    {
        var c = ws.Cell(adresse);
        c.Value = valeur ?? "";
        if (!texteLong) return;

        c.Style.Alignment.WrapText = true;
        c.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        // Les cellules fusionnées ne s'ajustent pas seules : hauteur estimée
        var plage = c.MergedRange();
        var nbLignesFeuille = plage?.RowCount() ?? 1;
        var lignesTexte = (valeur ?? "").Split('\n').Sum(l => Math.Max(1, (int)Math.Ceiling(l.Length / (double)caracteresParLigne)));
        var hauteur = Math.Min(409, 15 * lignesTexte / (double)nbLignesFeuille);
        var ligne = ws.Row(c.Address.RowNumber);
        if (hauteur > ligne.Height) ligne.Height = hauteur;
    }
}
