using System.Globalization;
using ClosedXML.Excel;
using SuiviEvaluation.Application.Calculs;
using SuiviEvaluation.Application.Contracts;
using SuiviEvaluation.Application.Domain;

namespace SuiviEvaluation.Infrastructure;

/// <summary>
/// Remplit le modèle officiel « VF-Canevas Relevé de Dépenses avec Note » (feuille « Situation financière ») avec les
/// autorisations et les dépenses validées de la période du rapport. Le promoteur fait signer le relevé
/// (responsable administratif et financier, directeur de projet, comptable public), puis le téléverse.
/// </summary>
public sealed class ReleveExcelExporter : IReleveExcelExporter
{
    private const string Ressource = "ReleveDepensesModele.xlsx";
    private const int PremiereLigne = 25;     // lignes de données du modèle : 25 à 32
    private const int LignesModele = 8;
    private const string FormatMontant = "#,##0.00";
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public byte[] Exporter(DonneesProjet projet, Rapport rapport, ReleveDepenses releve)
    {
        using var modele = typeof(ReleveExcelExporter).Assembly.GetManifestResourceStream(Ressource)
            ?? throw new InvalidOperationException($"Modèle Excel introuvable ({Ressource}).");
        using var wb = new XLWorkbook(modele);
        var ws = wb.Worksheet(1);
        var p = projet.Projet;

        ws.Cell("A13").Value = "INSTITUTION : " + (p.MinistereInstitution ?? p.Ministere ?? "");
        ws.Cell("A14").Value = "UNITE D'ETUDES ET DE PROGRAMMATION (UEP) : " + (p.Ministere ?? "");
        ws.Cell("C16").Value = projet.Exercice(rapport.Exercice)?.CodePip ?? p.CodePip ?? "";
        ws.Cell("C17").Value = p.TitreProjet ?? "";
        ws.Cell("A18").Value = $"PERIODE D'UTILISATION DES FONDS : du {releve.Debut:dd/MM/yyyy} au {releve.Fin:dd/MM/yyyy}"
                               + (rapport.EstAnnuel ? "" : $" ({Calendrier.NomTrimestre(rapport.Trimestre ?? 1)})");
        ws.Cell("A19").Value = "ENVELOPPE BUDGETAIRE ALLOUEE (PIP EN COURS D'EXECUTION) : "
                               + releve.Enveloppe.ToString("N2", Fr) + " HTG";
        ws.Cell("D20").Value = releve.Exercice;

        // Report de la balance (colonne H de la ligne 24)
        ws.Cell("H24").Value = releve.Report;
        ws.Cell("H24").Style.NumberFormat.Format = FormatMontant;

        // Lignes : le modèle en prévoit 8 ; au-delà, des lignes sont insérées avant la dernière (formats et total conservés)
        var n = Math.Max(LignesModele, releve.Lignes.Count);
        if (n > LignesModele) ws.Row(PremiereLigne + LignesModele - 1).InsertRowsAbove(n - LignesModele);
        var derniere = PremiereLigne + n - 1;
        var hauteur = ws.Row(PremiereLigne).Height;
        ws.Range(PremiereLigne, 1, derniere, 7).Style.Font.Bold = false;
        for (var i = 0; i < n; i++)
        {
            var r = PremiereLigne + i;
            if (i < releve.Lignes.Count)
            {
                var l = releve.Lignes[i];
                ws.Cell(r, 1).Value = l.Date;
                ws.Cell(r, 1).Style.DateFormat.Format = "dd/MM/yyyy";
                ws.Cell(r, 2).Value = l.Reference ?? "";
                ws.Cell(r, 3).Value = l.Description ?? "";
                ws.Cell(r, 4).Value = l.Beneficiaire ?? "";
                if (l.Autorisation != 0) ws.Cell(r, 5).Value = l.Autorisation;
                if (l.MiseADisposition != 0) ws.Cell(r, 6).Value = l.MiseADisposition;
                if (l.Paiement != 0) ws.Cell(r, 7).Value = l.Paiement;
            }
            ws.Row(r).Height = hauteur;
            ws.Cell(r, 8).FormulaA1 = $"H{r - 1}+F{r}-G{r}";
            for (var c = 5; c <= 8; c++) ws.Cell(r, c).Style.NumberFormat.Format = FormatMontant;
        }

        // Total
        var total = derniere + 1;
        ws.Cell(total, 5).FormulaA1 = $"SUM(E{PremiereLigne}:E{derniere})";
        ws.Cell(total, 6).FormulaA1 = $"SUM(F{PremiereLigne}:F{derniere})";
        ws.Cell(total, 7).FormulaA1 = $"SUM(G24:G{derniere})";
        ws.Cell(total, 8).FormulaA1 = $"H24+F{total}-G{total}";
        for (var c = 5; c <= 8; c++) ws.Cell(total, c).Style.NumberFormat.Format = FormatMontant;

        // Date d'élaboration (ligne suivant le total)
        ws.Cell(total + 1, 3).Value = DateTime.Today.ToString("dd/MM/yyyy", Fr);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
