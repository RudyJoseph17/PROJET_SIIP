using System.ComponentModel.DataAnnotations.Schema;

namespace Programmation.Application.Domain;

/// <summary>Élément de contrôle renvoyé par la méthode MANQUES : étape, libellé, bloquant (« ! »).</summary>
public sealed record Manque(int Etape, string Libelle, bool Bloquant);

public static class Manques
{
    /// <summary>« n:libellé|n:!libellé » -> liste.</summary>
    public static IReadOnlyList<Manque> Lire(string? texte) =>
        string.IsNullOrWhiteSpace(texte)
            ? Array.Empty<Manque>()
            : texte.Split('|', StringSplitOptions.RemoveEmptyEntries)
                   .Select(m =>
                   {
                       var i = m.IndexOf(':');
                       var etape = i > 0 && int.TryParse(m[..i], out var e) ? e : 0;
                       var lib = i > 0 ? m[(i + 1)..] : m;
                       var bloquant = lib.StartsWith('!');
                       return new Manque(etape, bloquant ? lib[1..] : lib, bloquant);
                   }).ToList();
}

/// <summary>
/// Programmation annuelle (Plan d'opération + FIOP 3e partie) d'un projet inscrit à la Banque de projets.
/// Lecture seule : vue V_PR_PROGRAMMATION sur la table objet TB_PR_PROGRAMMATION ; les parties
/// répétables sont lues par une vue chacune. Les colonnes calculées viennent des méthodes du type.
/// </summary>
public class ProgrammationAnnuelle
{
    public int IdProgrammation { get; set; }
    public string CodeProgrammation { get; set; } = "";
    public int IdDossier { get; set; }
    public string CodeDossier { get; set; } = "";
    public string? TitreProjet { get; set; }
    public string? MinistereInstitution { get; set; }
    public string? ObjectifGeneralProjet { get; set; }
    public string Exercice { get; set; } = "";
    public int NumVersion { get; set; }
    public string TypeVersion { get; set; } = Domain.TypeVersion.Initiale;
    public int? IdVersionPrecedente { get; set; }
    public string? MotifVersion { get; set; }
    public string Statut { get; set; } = StatutProgrammation.Brouillon;
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public string? Ministere { get; set; }
    public string? CodeExterne { get; set; }

    public string? RespNom { get; set; }
    public string? RespPrenom { get; set; }
    public string? RespTitre { get; set; }
    public string? RespTelBureau { get; set; }
    public string? RespCellulaire { get; set; }
    public string? RespCourriel { get; set; }

    public string? Contexte { get; set; }
    public string? Progres { get; set; }
    public string? Obstacles { get; set; }
    public string? ObjectifExercice { get; set; }
    public string? Comite { get; set; }
    public string? CadresReference { get; set; }
    public string? MethodesSuivi { get; set; }
    public string? JustificationEcart { get; set; }

    public DateTime DateCreation { get; set; }
    public DateTime? DateModification { get; set; }
    public DateTime? DateSoumission { get; set; }
    public DateTime? DateValidation { get; set; }
    public DateTime? DateArchivage { get; set; }

    // Projet (méthodes du type)
    public int DureeProjet { get; set; }
    public decimal CoutProjet { get; set; }
    public int NbExercices { get; set; }
    public string? PremierExercice { get; set; }
    public int AnneeProjet { get; set; }
    public int MoisDisponibles { get; set; }
    public decimal PrevuAnnee { get; set; }
    public decimal CumulValide { get; set; }

    // Montants
    public decimal Total { get; set; }
    public decimal TotalRn { get; set; }
    public decimal TotalRe { get; set; }
    public decimal TotalSalaires { get; set; }
    public decimal SourceTp { get; set; }
    public decimal SourceAfc { get; set; }
    public decimal SourceFp { get; set; }
    public decimal SourcePc { get; set; }
    public decimal SourceBi { get; set; }
    public decimal SourceMu { get; set; }
    public decimal SourcePr { get; set; }

    // Contrôles
    public string? Manques { get; set; }
    public int Progression { get; set; }
    public bool EstModifiable { get; set; }
    public int NbAnnexes { get; set; }
    public int NbGrilles { get; set; }
    public int NbVersionsEnCours { get; set; }
    /// <summary>Bilan annuel de l'exercice précédent validé dans le module Suivi-évaluation (tient lieu de pièce jointe « bilan »).</summary>
    public bool BilanSuiviValide { get; set; }

    // Vote en vigueur
    public int? IdVote { get; set; }
    public int? VoteNumero { get; set; }
    public string? VoteTypeLoi { get; set; }
    public string? VoteReference { get; set; }
    public DateTime? VoteDate { get; set; }
    public string? CodePip { get; set; }
    public decimal? VoteTp { get; set; }
    public decimal? VoteAfc { get; set; }
    public decimal? VoteFp { get; set; }
    public decimal? VotePc { get; set; }
    public decimal? VoteBi { get; set; }
    public decimal? VoteMu { get; set; }
    public decimal? VotePr { get; set; }
    /// <summary>Programmation validée et montants votés en vigueur égaux, source par source.</summary>
    public bool Conforme { get; set; }

    // Décaissement du projet pour l'exercice
    public int? IdDecaissement { get; set; }
    public string? StatutDecaissement { get; set; }

    // Parties répétables (chargées par le dépôt)
    public List<ActivitePr> Activites { get; set; } = new();
    public List<MoyenPr> Moyens { get; set; } = new();
    public List<CalendrierPr> Calendrier { get; set; } = new();
    public List<RolePr> Roles { get; set; } = new();
    public List<AgentPr> Agents { get; set; } = new();
    public List<RisquePr> Risques { get; set; } = new();
    public List<AnnexePr> Annexes { get; set; } = new();
    public List<HistoriquePr> Journal { get; set; } = new();

    // ---------------------------------------------------------------- Calculs .NET
    [NotMapped]
    public IReadOnlyList<Manque> ListeManques => Domain.Manques.Lire(Manques);
    [NotMapped]
    public IEnumerable<Manque> Bloquants => ListeManques.Where(m => m.Bloquant);
    public bool EtapeComplete(int etape) => ListeManques.All(m => m.Etape != etape);
    public bool APourcentPlein => string.IsNullOrEmpty(Manques);

    public string Libelle => $"{CodeProgrammation} · {Exercice}" + (NumVersion > 1 ? $" · version {NumVersion}" : "");

    public decimal Source(string code) => code switch
    {
        "TP" => SourceTp, "AFC" => SourceAfc, "FP" => SourceFp, "PC" => SourcePc,
        "BI" => SourceBi, "MU" => SourceMu, "PR" => SourcePr, _ => 0
    };

    public bool AVoteEnVigueur => IdVote is not null;

    public decimal Vote(string code) => (code switch
    {
        "TP" => VoteTp, "AFC" => VoteAfc, "FP" => VoteFp, "PC" => VotePc,
        "BI" => VoteBi, "MU" => VoteMu, "PR" => VotePr, _ => null
    }) ?? 0;

    public decimal TotalVote => Listes.Sources.Sum(s => Vote(s.Code));

    /// <summary>Validée, vote en vigueur, montants différents : alerte « Ajuster ».</summary>
    public bool DoitEtreAjustee => Statut == StatutProgrammation.ApprouveeDip && AVoteEnVigueur && !Conforme;

    public bool DecaissementEnCircuit => StatutDecaissement is not null && StatutProgrammation.EstEnCircuit(StatutDecaissement);
}

public class ActivitePr
{
    public int IdProgrammation { get; set; }
    public int NoActivite { get; set; }
    public string? Titre { get; set; }
    public string? Description { get; set; }
    public string? Resultats { get; set; }
    public string? Indicateur { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal? CoutUnitaire { get; set; }
    /// <summary>12 caractères 0/1 d'octobre à septembre.</summary>
    public string? Mois { get; set; }
    public decimal? T1 { get; set; }
    public decimal? T2 { get; set; }
    public decimal? T3 { get; set; }
    public decimal? T4 { get; set; }

    public decimal Cout => Math.Round((Quantite ?? 0) * (CoutUnitaire ?? 0), 2);
    public bool MoisActif(int i) => Mois is { Length: 12 } && Mois[i] == '1';
    public decimal Trimestre(int t) => (t switch { 0 => T1, 1 => T2, 2 => T3, 3 => T4, _ => null }) ?? 0;
}

public class MoyenPr
{
    public int IdProgrammation { get; set; }
    public int Ordre { get; set; }
    public string? Rubrique { get; set; }
    public string? Detail { get; set; }
    public int? NoActivite { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal? CoutUnitaire { get; set; }
    public decimal? Tp { get; set; }
    public decimal? Afc { get; set; }
    public decimal? Fp { get; set; }
    public decimal? Pc { get; set; }
    public decimal? Bi { get; set; }
    public decimal? Mu { get; set; }
    public decimal? Pr { get; set; }

    public decimal Total => Math.Round((Quantite ?? 0) * (CoutUnitaire ?? 0), 2);
    public decimal Source(string code) => (code switch
    {
        "TP" => Tp, "AFC" => Afc, "FP" => Fp, "PC" => Pc, "BI" => Bi, "MU" => Mu, "PR" => Pr, _ => null
    }) ?? 0;
}

public class CalendrierPr
{
    public int IdProgrammation { get; set; }
    public string Categorie { get; set; } = "RN";
    public string Groupe { get; set; } = "";
    public decimal? T1 { get; set; }
    public decimal? T2 { get; set; }
    public decimal? T3 { get; set; }
    public decimal? T4 { get; set; }

    public decimal Trimestre(int t) => (t switch { 0 => T1, 1 => T2, 2 => T3, 3 => T4, _ => null }) ?? 0;
    public decimal Total => (T1 ?? 0) + (T2 ?? 0) + (T3 ?? 0) + (T4 ?? 0);
}

public class RolePr
{
    public int IdProgrammation { get; set; }
    public int Ordre { get; set; }
    public string? Responsabilites { get; set; }
}

public class AgentPr
{
    public int IdProgrammation { get; set; }
    public int Ordre { get; set; }
    public string? Nom { get; set; }
    public string? Fonction { get; set; }
    public string? TypeAgent { get; set; }
}

public class RisquePr
{
    public int IdProgrammation { get; set; }
    public int Ordre { get; set; }
    public string? Description { get; set; }
    public string? Nature { get; set; }
    public string? Strategie { get; set; }
}

/// <summary>Pièce jointe d'une programmation ou d'une demande de décaissement (V_PR_ANNEXE).</summary>
public class AnnexePr
{
    public int IdAnnexe { get; set; }
    public int? IdProgrammation { get; set; }
    public int? IdDecaissement { get; set; }
    public string Categorie { get; set; } = "AUTRE";
    public string NomFichier { get; set; } = "";
    public string? TypeMime { get; set; }
    public long Taille { get; set; }
    public string? Description { get; set; }
    public DateTime DateAjout { get; set; }
    public string? AjoutePar { get; set; }
}

public class HistoriquePr
{
    public int IdHistorique { get; set; }
    public int? IdProgrammation { get; set; }
    public int? IdDecaissement { get; set; }
    public string Action { get; set; } = "";
    public string? AncienStatut { get; set; }
    public string? NouveauStatut { get; set; }
    public string? Commentaire { get; set; }
    public string? ActeurId { get; set; }
    public string? ActeurNom { get; set; }
    public DateTime DateAction { get; set; }
}
