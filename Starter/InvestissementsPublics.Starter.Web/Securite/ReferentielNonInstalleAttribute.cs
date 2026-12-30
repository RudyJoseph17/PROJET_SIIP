using InvestissementsPublics.Starter.Web.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvestissementsPublics.Starter.Web.Securite
{
    /// <summary>
    /// Si les tables du référentiel des ministères n'existent pas encore (ORA-00942 : migration
    /// « ReferentielOrganismes » non appliquée), affiche la marche à suivre au lieu d'une erreur.
    /// Les autres erreurs ne sont pas interceptées.
    /// </summary>
    public sealed class ReferentielNonInstalleAttribute : ExceptionFilterAttribute
    {
        /// <summary>Écran Localisation : tables / vues du module Identification projet (scripts v4).</summary>
        public bool Localisation { get; set; }

        public override void OnException(ExceptionContext context)
        {
            if (!ReferentielOrganismes.TableAbsente(context.Exception) && !(Localisation && ColonneOuPackageAbsent(context.Exception))) return;
            context.Result = new ViewResult { ViewName = Localisation ? "~/Views/Shared/Referentiels/NonInstalleLocalisation.cshtml" : "~/Views/Shared/Referentiels/NonInstalle.cshtml" };
            context.ExceptionHandled = true;
        }

        // ORA-00904 : colonne ACTIF absente (vues v3) ; ORA-06550 / PLS-00201 : package PKG_IP_LIEU absent
        private static bool ColonneOuPackageAbsent(Exception ex)
        {
            for (var e = ex; e is not null; e = e.InnerException)
                if (e.Message.Contains("ORA-00904") || e.Message.Contains("PLS-00201")) return true;
            return false;
        }
    }
}
