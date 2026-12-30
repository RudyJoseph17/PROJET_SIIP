using SuiviEvaluation.Application.Calculs;
using SuiviEvaluation.Application.Contracts;
using SuiviEvaluation.Application.Domain;
using SuiviEvaluation.Application.Workflow;

namespace SuiviEvaluation.Web.Areas.SuiviEvaluation.Models;

public sealed class LigneProjetViewModel
{
    public required ProjetSuivi Projet { get; init; }
    public IReadOnlyList<string> Exercices { get; init; } = Array.Empty<string>();
    public Echeance? Echeance { get; init; }
    public bool PeutSaisirDemarrage { get; init; }
    public bool PeutExaminerDemarrage { get; init; }
}

public sealed class ProjetsIndexViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<LigneProjetViewModel> Lignes { get; init; } = new();
    public string? Recherche { get; init; }
    public int NbAExaminer { get; init; }
}

/// <summary>Vue détaillée et menu déroulant de l'index : un projet et ses tableaux de synthèse.</summary>
public sealed class ProjetViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public required DonneesProjet Donnees { get; init; }
    public required Synthese Synthese { get; init; }
    public required string Exercice { get; init; }
    public ProjetSuivi Projet => Donnees.Projet;
    public bool PeutSaisirCheques => ReglesSuivi.PeutSaisirCheques(Utilisateur);
    public bool PeutSaisirDemarrage => ReglesSuivi.PeutSaisirDemarrage(Projet, Utilisateur);
    public bool PeutExaminerDemarrage => ReglesSuivi.PeutExaminerDemarrage(Projet, Utilisateur);
}

public sealed class DemarrageViewModel
{
    public required ProjetSuivi Projet { get; init; }
    public DateTime? Date { get; init; }
    public string? Type { get; init; }
    public bool ParAdmin { get; init; }
}

/// <summary>Page « Autorisations » ou « Dépenses » d'un projet, pour un exercice.</summary>
public sealed class OperationsViewModel
{
    public required ProjetViewModel Projet { get; init; }
    public bool Depenses { get; init; }
    public List<Autorisation> Autorisations { get; init; } = new();
    public List<Depense> ListeDepenses { get; init; } = new();
    public SaisieAutorisation? FormAutorisation { get; init; }
    public SaisieDepense? FormDepense { get; init; }
    public IReadOnlyList<string> Avertissements { get; init; } = Array.Empty<string>();
    public bool InclureSoumises { get; init; }
    public string Vue { get; init; } = "act";
    public bool PeutSaisir { get; init; }
}

public sealed class RapportViewModel
{
    public required ProjetViewModel Projet { get; init; }
    public required Rapport Rapport { get; init; }
    public List<GrilleSuivi> Grilles { get; init; } = new();
    public List<HistoriqueSuivi> Historique { get; init; } = new();
    public IReadOnlyList<string> ActionsExamen { get; init; } = Array.Empty<string>();
    public bool PeutModifier { get; init; }
    public bool PeutSoumettre { get; init; }
    public bool PeutSupprimer { get; init; }
    public bool RessourcesExternes => Projet.Projet.CoutRe > 0;
}

public sealed class RapportsIndexViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public DonneesProjet? Donnees { get; init; }
    public List<Rapport> Rapports { get; init; } = new();
    public bool PeutCreer { get; init; }
    public string? Type { get; init; }
}

public sealed class AExaminerViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<ProjetSuivi> Demarrages { get; init; } = new();
    public List<(Autorisation A, ProjetSuivi P)> Autorisations { get; init; } = new();
    public List<(Depense D, ProjetSuivi P)> Depenses { get; init; } = new();
    public List<Rapport> Rapports { get; init; } = new();
}

public sealed class GrilleViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public required GrilleSuivi Grille { get; init; }
    public required Rapport Rapport { get; init; }
    public List<GrilleSuivi> Precedentes { get; init; } = new();
    public IReadOnlyList<string> Actions { get; init; } = Array.Empty<string>();
    public bool PeutSaisir { get; init; }
    public List<HistoriqueSuivi> Historique { get; init; } = new();
}

public sealed class GrillesIndexViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<GrilleSuivi> AFaire { get; init; } = new();
    public List<GrilleSuivi> Autres { get; init; } = new();
}

public sealed class JournalViewModel
{
    public IReadOnlyList<HistoriqueSuivi> Entrees { get; init; } = Array.Empty<HistoriqueSuivi>();
}

public sealed class CircuitViewModel
{
    public required IReadOnlyList<string> Etapes { get; init; }
    public int Jalon { get; init; }
}
