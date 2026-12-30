using System.Globalization;
using SuiviEvaluation.Application.Calculs;

namespace SuiviEvaluation.Web.Areas.SuiviEvaluation.Models;

/// <summary>Formats d'affichage (gourdes, pourcentages, dates, échéances).</summary>
public static class Format
{
    public static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static string M(decimal v) => v.ToString("N0", Fr);
    public static string M(decimal? v) => v is null ? "" : v.Value.ToString("N0", Fr);
    public static string Q(decimal? v) => v is null ? "" : v.Value.ToString("0.##", Fr);
    public static string P(decimal? v) => v is null ? "—" : (100 * v.Value).ToString("0.0", Fr) + " %";
    public static string D(DateTime? d) => d?.ToString("dd/MM/yyyy", Fr) ?? "—";
    /// <summary>Valeur d'un champ de saisie numérique (point décimal).</summary>
    public static string Saisie(decimal? v) => v?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";

    /// <summary>Compte à rebours jusqu'à une échéance : (texte, classe CSS).</summary>
    public static (string Texte, string Classe) Rebours(DateTime echeance, DateTime aujourdhui)
    {
        var n = (echeance.Date - aujourdhui.Date).Days;
        return n < 0 ? ($"en retard de {-n} j", "text-danger")
             : n == 0 ? ("aujourd'hui", "text-warning")
             : ($"dans {n} j", n <= 15 ? "text-warning" : "text-success");
    }
}
