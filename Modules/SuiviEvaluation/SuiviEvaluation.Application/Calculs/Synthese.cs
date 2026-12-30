using SuiviEvaluation.Application.Domain;

namespace SuiviEvaluation.Application.Calculs;

// ============================================================================ Lignes des tableaux

/// <summary>Mouvement financier : décaissement (autorisation validée) ou dépense validée.</summary>
public sealed record Mouvement(string Exercice, DateTime Date, string Source, int? Activite, string? Rubrique, decimal Montant)
{
    public int Trimestre => Calendrier.Trimestre(Date);
    public int Mois => Calendrier.MoisExercice(Date);
}

/// <summary>Tableau « 6 colonnes » des guides : 1, 2, 3, 4 = 2 + 3, 5 = 1 - 4, 6 = 4 / 1.</summary>
public sealed record Tableau6(decimal C1, decimal C2, decimal C3)
{
    public decimal C4 => C2 + C3;
    public decimal C5 => C1 - C4;
    public decimal? C6 => C1 == 0 ? null : C4 / C1;
}

/// <summary>Situation financière du projet sur un exercice (11 colonnes du modèle).</summary>
public sealed record LigneSituation(string Exercice, decimal SoldeAnterieur, decimal Prevision, decimal Requete, decimal Decaissement,
                                    decimal Depenses, decimal Cheques)
{
    public decimal? Mobilise => Ratio(Requete, Prevision);              // 4 = 3 / 2
    public decimal? Finance => Ratio(Decaissement, Prevision);          // 6 = 5 / 2
    public decimal Disponibilite => SoldeAnterieur + Decaissement;      // 7 = 1 + 5
    public decimal? Absorbe => Ratio(Depenses, Disponibilite);          // 9 = 8 / 7
    public decimal SoldeFin => Disponibilite - Depenses + Cheques;      // 11 = (7 - 8) + 10
    private static decimal? Ratio(decimal a, decimal b) => b == 0 ? null : a / b;
}

/// <summary>Ligne « prévu / précédent / actuel » (activité ou rubrique) : 4 = 2 + 3, 5 = 1 - 4, 6 = 4 / 1.</summary>
public sealed record LigneFinanciere(string Cle, string Libelle, decimal Prevu, decimal Precedent, decimal Actuel,
                                     bool EstGroupe = false, bool EstTotal = false)
{
    public decimal Cumul => Precedent + Actuel;
    public decimal Balance => Prevu - Cumul;
    public decimal? Pourcentage => Prevu == 0 ? null : Cumul / Prevu;
}

/// <summary>Avancement physique : 5 = 3 + 4, 6 = 2 - 5, 7 = 5 / 2.</summary>
public sealed record LignePhysique(int No, string Activite, string? Unite, decimal Prevu, decimal Precedent, decimal Actuel,
                                   string? Indicateur = null)
{
    public decimal Cumul => Precedent + Actuel;
    public decimal Ecart => Prevu - Cumul;
    public decimal? Pourcentage => Prevu == 0 ? null : Cumul / Prevu;
}

/// <summary>FIOP 38 : prévisionnel (dossier), alloué (voté), réel (dépenses).</summary>
public sealed record LignePip(int Annee, string Exercice, decimal Previsionnel, decimal Alloue, decimal Reel)
{
    public decimal EcartPrevisionnel => Previsionnel - Alloue;
    public decimal EcartExecution => Alloue - Reel;
}

/// <summary>FIOP 39-40 : évolution financière par source.</summary>
public sealed record LigneSource(Source Source, decimal Prevision, decimal Decaissement, decimal Depenses)
{
    public decimal Balance => Prevision - Decaissement;
    public decimal ValeurLivres => Decaissement - Depenses;
    public decimal? TauxFinancement => Prevision == 0 ? null : Decaissement / Prevision;
    public decimal? TauxAbsorption => Decaissement == 0 ? null : Depenses / Decaissement;
}

/// <summary>Index mensuel : 12 mois d'octobre à septembre, 4 trimestres, total annuel, programmé.</summary>
public sealed record LigneMensuelle(string Cle, string Libelle, decimal[] Mois, decimal Programme, bool EstTotal = false)
{
    public decimal Trimestre(int t) => Mois.Skip(3 * (t - 1)).Take(3).Sum();
    public decimal Total => Mois.Sum();
    public decimal Solde => Programme - Total;
    public decimal? Pourcentage => Programme == 0 ? null : Total / Programme;
}

/// <summary>Relevé de dépenses : E autorisation, F mise à disposition, G paiement, H balance.</summary>
public sealed record LigneReleve(DateTime Date, string? Reference, string? Description, string? Beneficiaire,
                                 decimal Autorisation, decimal MiseADisposition, decimal Paiement, decimal Balance);

public sealed record ReleveDepenses(DateTime Debut, DateTime Fin, string Exercice, decimal Enveloppe, decimal Report,
                                    IReadOnlyList<LigneReleve> Lignes)
{
    public decimal TotalAutorisation => Lignes.Sum(l => l.Autorisation);
    public decimal TotalMiseADisposition => Lignes.Sum(l => l.MiseADisposition);
    public decimal TotalPaiement => Lignes.Sum(l => l.Paiement);
    public decimal BalanceFinale => Report + TotalMiseADisposition - TotalPaiement;
}

/// <summary>Répartition de la balance prévisionnelle (bilan annuel) : une ligne par source.</summary>
public sealed record LigneBalance(Source Source, decimal Balance, IReadOnlyList<(string Exercice, decimal? Montant)> Repartition)
{
    public decimal TotalReparti => Repartition.Sum(r => r.Montant ?? 0);
    public bool Equilibree => Math.Round(TotalReparti, 2) == Math.Round(Balance, 2);
}

public sealed record TempsProjet(int Duree, DateTime Demarrage, DateTime Fin, int Ecoule, int Restant, DateTime? DernierRapport, int? EcouleAuDernierRapport);

public sealed record Echeance(string Libelle, DateTime Date, int? IdRapport);

// ============================================================================ Calculs

/// <summary>
/// Calculs du module (situation financière, tableaux de la FIOP, tableaux des guides 7 et 8, index mensuels,
/// relevé de dépenses). Décaissements = autorisations validées ; dépenses = dépenses validées.
/// </summary>
public sealed class Synthese
{
    private readonly DonneesProjet _d;

    public Synthese(DonneesProjet d)
    {
        _d = d;
        Decaissements = d.Autorisations.Where(a => a.Statut == StatutSuivi.Valide)
            .Select(a => new Mouvement(a.Exercice, a.DateAutorisation, a.Source, null, null, a.Montant)).ToList();
        Requetes = d.Autorisations.Where(a => a.Statut is StatutSuivi.Valide or StatutSuivi.SoumisUep)
            .Select(a => new Mouvement(a.Exercice, a.DateAutorisation, a.Source, null, null, a.Montant)).ToList();
        Depenses = d.Depenses.Where(x => x.Statut == StatutSuivi.Valide)
            .Select(x => new Mouvement(x.Exercice, x.DateDepense, x.Source, x.NoActivite, x.Rubrique, x.Montant)).ToList();
    }

    public DonneesProjet Donnees => _d;
    public IReadOnlyList<Mouvement> Decaissements { get; }
    public IReadOnlyList<Mouvement> Requetes { get; }
    public IReadOnlyList<Mouvement> Depenses { get; }

    public static bool Tout(string _) => true;
    public static Func<string, bool> Categorie(string? cat) => cat switch
    {
        "RN" => Sources.EstRn, "RE" => Sources.EstRe, _ => Tout
    };

    // ------------------------------------------------------------------ Bases

    public decimal Prevision(Func<string, bool> f) => _d.Sources.Where(s => f(s.Source)).Sum(s => s.Prevision);
    public decimal Vote(string exercice, Func<string, bool> f) =>
        _d.Exercice(exercice) is { } v ? Sources.Toutes.Where(s => f(s.Code)).Sum(s => v.Montant(s.Code)) : 0;

    /// <summary>Part des ressources d'une catégorie dans le financement du dossier (prorata RN / RE).</summary>
    public decimal Part(string? cat)
    {
        var total = Prevision(Tout);
        return cat is null ? 1 : total == 0 ? 0 : Prevision(Categorie(cat)) / total;
    }

    private static decimal Somme(IEnumerable<Mouvement> m, Func<Mouvement, bool> f) => m.Where(f).Sum(x => x.Montant);

    public decimal TauxFinancement => _d.Projet.CoutTotal == 0 ? 0 : Somme(Decaissements, _ => true) / _d.Projet.CoutTotal;
    public decimal? TauxAbsorption
    {
        get { var dec = Somme(Decaissements, _ => true); return dec == 0 ? null : Somme(Depenses, _ => true) / dec; }
    }

    // ------------------------------------------------------------------ Temps et échéances

    public TempsProjet? Temps()
    {
        var p = _d.Projet;
        if (p.DateDemarrage is not { } debut) return null;
        var fin = debut.AddMonths(p.DureeMois);
        var ecoule = Math.Min(p.DureeMois, Calendrier.MoisEntre(debut, _d.Aujourdhui));
        var dernier = _d.Rapports.Where(r => r.Statut == StatutSuivi.Valide).Select(r => (DateTime?)r.FinPeriode).Max();
        int? ecouleRap = dernier is { } dr ? Math.Min(p.DureeMois, Calendrier.MoisEntre(debut, dr)) : null;
        return new TempsProjet(p.DureeMois, debut, fin, ecoule, Math.Max(0, p.DureeMois - ecoule), dernier, ecouleRap);
    }

    /// <summary>Prochaine échéance de transmission non satisfaite (rapports de l'exercice en cours, T4 et bilan de l'exercice écoulé).</summary>
    public Echeance? ProchaineEcheance()
    {
        if (!_d.Projet.DemarrageValide) return null;
        var ex = _d.ExerciceCourant;
        var prec = Calendrier.Precedent(ex);
        var liste = new List<Echeance>();
        bool Transmis(Rapport? r) => r is not null && r.Statut is not (StatutSuivi.Brouillon or StatutSuivi.ComplementUep);
        Rapport? Trim(string e, int t) => _d.Rapports.FirstOrDefault(r => !r.EstAnnuel && r.Exercice == e && r.Trimestre == t);
        if (_d.Exercice(ex) is not null)
            for (var t = 1; t <= 4; t++)
                if (!Transmis(Trim(ex, t))) liste.Add(new Echeance($"Rapport T{t} {ex}", Calendrier.EcheanceTrimestre(ex, t), Trim(ex, t)?.IdRapport));
        if (_d.Exercice(prec) is not null)
        {
            if (!Transmis(Trim(prec, 4))) liste.Add(new Echeance($"Rapport T4 {prec}", Calendrier.EcheanceTrimestre(prec, 4), Trim(prec, 4)?.IdRapport));
            var b = _d.Rapports.FirstOrDefault(r => r.EstAnnuel && r.Exercice == prec);
            if (!Transmis(b)) liste.Add(new Echeance($"Bilan annuel {prec}", Calendrier.EcheanceAnnuelle(prec), b?.IdRapport));
        }
        return liste.OrderBy(e => e.Date).FirstOrDefault();
    }

    // ------------------------------------------------------------------ Situation financière sur plusieurs exercices

    /// <summary>
    /// Une ligne par exercice voté jusqu'à l'exercice en cours. 1re ligne : solde antérieur = coût du projet
    /// (prévision de la source) ; lignes suivantes : solde de fin de l'exercice précédent.
    /// </summary>
    public IReadOnlyList<LigneSituation> SituationFinanciere(Func<string, bool> f)
    {
        var lignes = new List<LigneSituation>();
        var solde = Prevision(f);
        foreach (var ex in _d.ExercicesEchus)
        {
            var l = new LigneSituation(ex, solde, Vote(ex, f),
                Somme(Requetes, m => m.Exercice == ex && f(m.Source)),
                Somme(Decaissements, m => m.Exercice == ex && f(m.Source)),
                Somme(Depenses, m => m.Exercice == ex && f(m.Source)),
                _d.Cheques.Where(c => c.Exercice == ex && f(c.Source)).Sum(c => c.Montant));
            lignes.Add(l);
            solde = l.SoldeFin;
        }
        return lignes;
    }

    // ------------------------------------------------------------------ Feuille « liste » de la FIOP (index)

    public IReadOnlyList<LignePip> Pip()
    {
        var premier = _d.Projet.PremierExercice ?? _d.Exercices.FirstOrDefault()?.Exercice;
        return _d.Exercices.Select(v =>
        {
            var n = premier is null ? 1 : Calendrier.Debut(v.Exercice) - Calendrier.Debut(premier) + 1;
            return new LignePip(n, v.Exercice, _d.Annees.FirstOrDefault(a => a.Annee == n)?.Montant ?? 0, v.Total,
                                Somme(Depenses, m => m.Exercice == v.Exercice));
        }).ToList();
    }

    public IReadOnlyList<LigneSource> ParSource() =>
        Sources.Toutes.Select(s => new LigneSource(s, Prevision(c => c == s.Code),
            Somme(Decaissements, m => m.Source == s.Code), Somme(Depenses, m => m.Source == s.Code))).ToList();

    /// <summary>
    /// Avancement par rubrique budgétaire (FIOP 41 et 44 à 46). Montant prévu : coût par article du dossier
    /// (Banque de projets 4.1) ; pour une catégorie RN / RE, au prorata des sources du dossier.
    /// Colonnes : prévu, dépenses des exercices antérieurs à <paramref name="exercice"/>, dépenses de l'exercice.
    /// </summary>
    public IReadOnlyList<LigneFinanciere> ParRubrique(string exercice, string? categorie = null)
    {
        var f = Categorie(categorie);
        var part = Part(categorie);
        var lignes = new List<LigneFinanciere>();
        decimal tp = 0, ta = 0, te = 0;
        foreach (var g in _d.Nomenclature.Where(r => r.Groupe is null).OrderBy(r => r.Ordre))
        {
            var articles = _d.Nomenclature.Where(r => r.Groupe == g.Code).OrderBy(r => r.Ordre)
                .Where(a => _d.Rubriques.Any(x => x.Rubrique == a.Code) || Depenses.Any(m => m.Rubrique == a.Code)).ToList();
            if (articles.Count == 0) continue;
            var details = articles.Select(a => new LigneFinanciere(a.Code, $"{a.Code} - {a.Libelle}",
                Math.Round(_d.Rubriques.Where(x => x.Rubrique == a.Code).Sum(x => x.Montant) * part, 2),
                Somme(Depenses, m => m.Rubrique == a.Code && f(m.Source) && string.CompareOrdinal(m.Exercice, exercice) < 0),
                Somme(Depenses, m => m.Rubrique == a.Code && f(m.Source) && m.Exercice == exercice))).ToList();
            var grp = new LigneFinanciere(g.Code, g.Libelle, details.Sum(x => x.Prevu), details.Sum(x => x.Precedent),
                                          details.Sum(x => x.Actuel), EstGroupe: true);
            lignes.Add(grp);
            lignes.AddRange(details);
            tp += grp.Prevu; ta += grp.Precedent; te += grp.Actuel;
        }
        lignes.Add(new LigneFinanciere("TOTAL", "Total général", tp, ta, te, EstTotal: true));
        return lignes;
    }

    // ------------------------------------------------------------------ Avancement des activités (FIOP 42-43)

    /// <summary>Quantités réalisées des rapports trimestriels VALIDÉS, par activité, pour un filtre d'exercice / trimestre.</summary>
    public decimal Realise(int noActivite, Func<Rapport, bool> filtre) =>
        _d.Rapports.Where(r => !r.EstAnnuel && r.Statut == StatutSuivi.Valide && filtre(r))
                   .Sum(r => r.PhysiqueDe(noActivite)?.Quantite ?? 0);

    public IReadOnlyList<LignePhysique> PhysiqueProjet(string exercice) =>
        _d.Activites.OrderBy(a => a.Ordre).Select(a => new LignePhysique(a.Ordre, a.Titre ?? "", a.Unite, a.Quantite ?? 0,
            Realise(a.Ordre, r => string.CompareOrdinal(r.Exercice, exercice) < 0),
            Realise(a.Ordre, r => r.Exercice == exercice))).ToList();

    /// <summary>Avancement financier des activités sur la durée totale ; pour une catégorie, prévu au prorata des sources.</summary>
    public IReadOnlyList<LigneFinanciere> FinancierProjet(string exercice, string? categorie = null)
    {
        var f = Categorie(categorie);
        var part = Part(categorie);
        var lignes = _d.Activites.OrderBy(a => a.Ordre).Select(a => new LigneFinanciere(a.Ordre.ToString("00"), a.Titre ?? "",
            Math.Round(a.Cout * part, 2),
            Somme(Depenses, m => m.Activite == a.Ordre && f(m.Source) && string.CompareOrdinal(m.Exercice, exercice) < 0),
            Somme(Depenses, m => m.Activite == a.Ordre && f(m.Source) && m.Exercice == exercice))).ToList();
        lignes.Add(new LigneFinanciere("TOTAL", "Total général", lignes.Sum(l => l.Prevu), lignes.Sum(l => l.Precedent),
                                       lignes.Sum(l => l.Actuel), EstTotal: true));
        return lignes;
    }

    // ------------------------------------------------------------------ Rapport trimestriel (Guide 7)

    private static bool Avant(Mouvement m, string ex, int t) =>
        string.CompareOrdinal(m.Exercice, ex) < 0 || (m.Exercice == ex && m.Trimestre < t);
    private static bool Pendant(Mouvement m, string ex, int t) => m.Exercice == ex && m.Trimestre == t;

    /// <summary>2.1 Taux de financement, du démarrage à la fin du trimestre.</summary>
    public Tableau6 FinancementCumule(string ex, int t, string cat) =>
        new(Prevision(Categorie(cat)), Somme(Decaissements, m => Categorie(cat)(m.Source) && Avant(m, ex, t)),
            Somme(Decaissements, m => Categorie(cat)(m.Source) && Pendant(m, ex, t)));

    /// <summary>2.2 Taux d'absorption, du démarrage à la fin du trimestre.</summary>
    public Tableau6 AbsorptionCumulee(string ex, int t, string cat)
    {
        var f = Categorie(cat);
        return new(Somme(Decaissements, m => f(m.Source) && (Avant(m, ex, t) || Pendant(m, ex, t))),
                   Somme(Depenses, m => f(m.Source) && Avant(m, ex, t)), Somme(Depenses, m => f(m.Source) && Pendant(m, ex, t)));
    }

    /// <summary>3.2 Taux de financement de l'exercice.</summary>
    public Tableau6 FinancementExercice(string ex, int t, string cat)
    {
        var f = Categorie(cat);
        return new(Vote(ex, f), Somme(Decaissements, m => f(m.Source) && m.Exercice == ex && m.Trimestre < t),
                   Somme(Decaissements, m => f(m.Source) && Pendant(m, ex, t)));
    }

    /// <summary>3.3 Taux d'absorption de l'exercice.</summary>
    public Tableau6 AbsorptionExercice(string ex, int t, string cat)
    {
        var f = Categorie(cat);
        return new(Somme(Decaissements, m => f(m.Source) && m.Exercice == ex && m.Trimestre <= t),
                   Somme(Depenses, m => f(m.Source) && m.Exercice == ex && m.Trimestre < t),
                   Somme(Depenses, m => f(m.Source) && Pendant(m, ex, t)));
    }

    /// <summary>3.4 État d'avancement financier de l'exercice par activité programmée.</summary>
    public IReadOnlyList<LigneFinanciere> FinancierTrimestre(string ex, int t)
    {
        var prog = _d.Programmation(ex);
        var lignes = (prog?.Activites ?? new()).OrderBy(a => a.NoActivite).Select(a => new LigneFinanciere(
            a.NoActivite.ToString("00"), a.Titre ?? _d.TitreActivite(a.NoActivite), a.Cout,
            Somme(Depenses, m => m.Activite == a.NoActivite && m.Exercice == ex && m.Trimestre < t),
            Somme(Depenses, m => m.Activite == a.NoActivite && Pendant(m, ex, t)))).ToList();
        lignes.Add(new LigneFinanciere("TOTAL", "Total", lignes.Sum(l => l.Prevu), lignes.Sum(l => l.Precedent),
                                       lignes.Sum(l => l.Actuel), EstTotal: true));
        return lignes;
    }

    /// <summary>3.6 Avancement physique : quantité programmée, trimestres précédents (rapports validés), trimestre actuel (saisi).</summary>
    public IReadOnlyList<LignePhysique> PhysiqueTrimestre(Rapport r)
    {
        var t = r.Trimestre ?? 1;
        return (_d.Programmation(r.Exercice)?.Activites ?? new()).OrderBy(a => a.NoActivite).Select(a => new LignePhysique(
            a.NoActivite, a.Titre ?? _d.TitreActivite(a.NoActivite), a.Unite, a.Quantite ?? 0,
            Realise(a.NoActivite, x => x.Exercice == r.Exercice && x.Trimestre < t && x.IdRapport != r.IdRapport),
            r.PhysiqueDe(a.NoActivite)?.Quantite ?? 0, a.Indicateur)).ToList();
    }

    // ------------------------------------------------------------------ Bilan annuel (Guide 8)

    /// <summary>2.1 Taux de financement au 30 septembre de l'exercice.</summary>
    public Tableau6 FinancementAnnuel(string ex, string? cat)
    {
        var f = Categorie(cat);
        return new(Prevision(f), Somme(Decaissements, m => f(m.Source) && string.CompareOrdinal(m.Exercice, ex) < 0),
                   Somme(Decaissements, m => f(m.Source) && m.Exercice == ex));
    }

    /// <summary>2.2 Taux d'absorption au 30 septembre de l'exercice.</summary>
    public Tableau6 AbsorptionAnnuelle(string ex, string? cat)
    {
        var f = Categorie(cat);
        return new(Somme(Decaissements, m => f(m.Source) && string.CompareOrdinal(m.Exercice, ex) <= 0),
                   Somme(Depenses, m => f(m.Source) && string.CompareOrdinal(m.Exercice, ex) < 0),
                   Somme(Depenses, m => f(m.Source) && m.Exercice == ex));
    }

    /// <summary>Exercices restants après <paramref name="ex"/> jusqu'à l'achèvement prévu du projet.</summary>
    public IReadOnlyList<string> ExercicesRestants(string ex)
    {
        var p = _d.Projet;
        var fin = p.DateFinPrevue
                  ?? (p.PremierExercice is { } pe ? Calendrier.DebutExercice(pe).AddMonths(p.DureeMois) : (DateTime?)null);
        var dernier = fin is { } f ? Calendrier.Exercice(f) : Calendrier.Suivant(ex);
        var liste = new List<string>();
        for (var e = Calendrier.Suivant(ex); string.CompareOrdinal(e, dernier) <= 0 && liste.Count < 15; e = Calendrier.Suivant(e)) liste.Add(e);
        if (liste.Count == 0) liste.Add(Calendrier.Suivant(ex));
        return liste;
    }

    /// <summary>Répartition de la balance prévisionnelle (prévision - décaissements cumulés) par source et par exercice restant.
    /// Sans saisie, le premier exercice restant est pré-rempli avec les montants votés.</summary>
    public IReadOnlyList<LigneBalance> Balance(Rapport bilan)
    {
        var restants = ExercicesRestants(bilan.Exercice);
        return _d.Sources.Where(s => Sources.Par(s.Source) is not null).Select(s =>
        {
            var bal = Math.Max(0, s.Prevision - Somme(Decaissements, m => m.Source == s.Source && string.CompareOrdinal(m.Exercice, bilan.Exercice) <= 0));
            var rep = restants.Select(e =>
            {
                var saisi = bilan.Balance.FirstOrDefault(b => b.Source == s.Source && b.Exercice == e);
                decimal? val = saisi?.Montant ?? (bilan.Balance.Count == 0 && e == restants[0] && _d.Exercice(e) is { } v ? v.Montant(s.Source) : null);
                return (e, val);
            }).ToList();
            return new LigneBalance(Sources.Par(s.Source)!, bal, rep);
        }).ToList();
    }

    /// <summary>3.1 Avancement physique sur la durée totale ; pour une catégorie, les activités financées par ces ressources.</summary>
    public IReadOnlyList<LignePhysique> PhysiqueAnnuel(string ex, string? categorie = null)
    {
        var lignes = PhysiqueProjet(ex);
        if (categorie is null) return lignes;
        var f = Categorie(categorie);
        var financees = _d.Programmations.Values.SelectMany(p => p.Moyens)
            .Where(m => m.NoActivite is not null && Sources.Toutes.Any(s => f(s.Code) && m.Montant(s.Code) > 0))
            .Select(m => m.NoActivite!.Value).ToHashSet();
        return financees.Count == 0 && Part(categorie) > 0 ? lignes : lignes.Where(l => financees.Contains(l.No)).ToList();
    }

    // ------------------------------------------------------------------ Index mensuels (autorisations et dépenses)

    public IReadOnlyList<LigneMensuelle> IndexMensuel(IEnumerable<(string Cle, DateTime Date, decimal Montant)> mouvements,
                                                      IEnumerable<(string Cle, string Libelle, decimal Programme)> lignes)
    {
        var mv = mouvements.ToList();
        var res = lignes.Select(l =>
        {
            var mois = new decimal[12];
            foreach (var m in mv.Where(x => x.Cle == l.Cle)) mois[Calendrier.MoisExercice(m.Date) - 1] += m.Montant;
            return new LigneMensuelle(l.Cle, l.Libelle, mois, l.Programme);
        }).ToList();
        var tot = new decimal[12];
        foreach (var r in res) for (var i = 0; i < 12; i++) tot[i] += r.Mois[i];
        res.Add(new LigneMensuelle("TOTAL", "Total", tot, res.Sum(r => r.Programme), EstTotal: true));
        return res;
    }

    // ------------------------------------------------------------------ Relevé de dépenses (modèle « avec note »)

    /// <summary>
    /// Lignes chronologiques de la période du rapport : autorisations validées (colonnes E et F, l'autorisation validée valant
    /// mise à disposition des fonds) et dépenses validées (colonne G). Report : solde (F - G) des trimestres antérieurs de l'exercice.
    /// </summary>
    public ReleveDepenses Releve(Rapport r)
    {
        var ex = r.Exercice;
        var debut = r.DebutPeriode;
        var fin = r.FinPeriode;
        var report = r.EstAnnuel ? 0
            : Somme(Decaissements, m => m.Exercice == ex && m.Date < debut) - Somme(Depenses, m => m.Exercice == ex && m.Date < debut);
        var ops = new List<(DateTime Date, string? Ref, string? Desc, string? Benef, decimal E, decimal F, decimal G)>();
        foreach (var a in _d.Autorisations.Where(a => a.Statut == StatutSuivi.Valide && a.Exercice == ex && a.DateAutorisation >= debut && a.DateAutorisation <= fin))
            ops.Add((a.DateAutorisation, a.Reference, "Autorisation de paiement" + (string.IsNullOrWhiteSpace(a.Objet) ? "" : " · " + a.Objet),
                     Sources.Libelle(a.Source), a.Montant, a.Montant, 0));
        foreach (var x in _d.Depenses.Where(x => x.Statut == StatutSuivi.Valide && x.Exercice == ex && x.DateDepense >= debut && x.DateDepense <= fin))
            ops.Add((x.DateDepense, x.Reference, x.Description, x.Beneficiaire, 0, 0, x.Montant));
        var balance = report;
        var lignes = new List<LigneReleve>();
        foreach (var o in ops.OrderBy(o => o.Date).ThenByDescending(o => o.F))
        {
            balance += o.F - o.G;
            lignes.Add(new LigneReleve(o.Date, o.Ref, o.Desc, o.Benef, o.E, o.F, o.G, balance));
        }
        return new ReleveDepenses(debut, fin, ex, Vote(ex, Tout), report, lignes);
    }

    // ------------------------------------------------------------------ Avertissements de saisie (non bloquants)

    /// <summary>Autorisation : cumul de la source au-delà du montant programmé et voté.</summary>
    public string? AvertissementAutorisation(string exercice, string source, decimal montant, int? ignorer)
    {
        var vote = Vote(exercice, s => s == source);
        var cumul = _d.Autorisations.Where(a => a.Exercice == exercice && a.Source == source && a.IdAutorisation != ignorer
                                                && a.Statut != StatutSuivi.Brouillon).Sum(a => a.Montant) + montant;
        return cumul > vote
            ? string.Format(Calendrier.Fr, "Le cumul des autorisations {0} ({1:N0}) dépasse le montant programmé et voté ({2:N0}).", Sources.Libelle(source), cumul, vote)
            : null;
    }

    /// <summary>Dépense : activité au-delà de son coût programmé ; source absente de la ligne des voies et moyens.</summary>
    public IReadOnlyList<string> AvertissementsDepense(string exercice, int? activite, string? rubrique, string? source, decimal montant, int? ignorer)
    {
        var res = new List<string>();
        var prog = _d.Programmation(exercice);
        if (prog is null || activite is null) return res;
        var prevu = prog.CoutActivite(activite.Value);
        var cumul = _d.Depenses.Where(x => x.Exercice == exercice && x.NoActivite == activite && x.IdDepense != ignorer
                                           && x.Statut != StatutSuivi.Brouillon).Sum(x => x.Montant) + montant;
        if (cumul > prevu)
            res.Add(string.Format(Calendrier.Fr, "Les dépenses de l'activité {0} ({1:N0}) dépassent son coût programmé ({2:N0}).", activite, cumul, prevu));
        var ligne = prog.Moyens.FirstOrDefault(m => m.NoActivite == activite && m.Rubrique == rubrique);
        if (ligne is not null && source is not null && ligne.Montant(source) == 0)
            res.Add($"La source {Sources.Libelle(source)} n'est pas prévue sur cette ligne des voies et moyens.");
        return res;
    }
}
