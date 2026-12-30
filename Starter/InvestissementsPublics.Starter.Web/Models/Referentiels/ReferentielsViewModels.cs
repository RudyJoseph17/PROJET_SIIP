using System.ComponentModel.DataAnnotations;
using IdentificationProjet.Application.Domain;
using InvestissementsPublics.Starter.Web.Service;
using Microsoft.AspNetCore.Mvc.Rendering;
using Shared.Domain.Entities;

namespace InvestissementsPublics.Starter.Web.Models.Referentiels
{
    // ================================================== Ministères et entités

    public class MinistereLigneViewModel
    {
        public int Id { get; set; }
        public string Nom { get; set; } = "";
        public string? Sigle { get; set; }
        public int Ordre { get; set; }
        public bool Actif { get; set; }
        public int NbEntites { get; set; }
        public int NbEntitesActives { get; set; }
        /// <summary>Comptes enregistrés avec ce nom exact (AspNetUsers.Ministere).</summary>
        public int NbUtilisateurs { get; set; }
    }

    public class EntiteLigneViewModel
    {
        public int Id { get; set; }
        public string Nom { get; set; } = "";
        public string? Sigle { get; set; }
        public int Ordre { get; set; }
        public bool Actif { get; set; }
        public int NbUtilisateurs { get; set; }
    }

    public class MinisteresIndexViewModel
    {
        public List<MinistereLigneViewModel> Ministeres { get; set; } = new();
        public MinistereLigneViewModel? Selection { get; set; }
        public List<EntiteLigneViewModel> Entites { get; set; } = new();
        public bool AfficherArchives { get; set; }
        public int NbActifs { get; set; }
        public int NbArchives { get; set; }
    }

    /// <summary>Formulaire d'un ministère / institution ou d'une entité.</summary>
    public class OrganismeFormViewModel
    {
        public int? Id { get; set; }

        /// <summary>Entité : ministère de rattachement.</summary>
        [Display(Name = "Ministère / Institution")]
        public int? IdMinistere { get; set; }

        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [StringLength(250, ErrorMessage = "250 caractères au maximum.")]
        [Display(Name = "Nom")]
        public string Nom { get; set; } = "";

        [StringLength(50, ErrorMessage = "50 caractères au maximum.")]
        [Display(Name = "Sigle")]
        public string? Sigle { get; set; }

        [Range(0, 999999, ErrorMessage = "Ordre non valide.")]
        [Display(Name = "Ordre d'affichage")]
        public int? Ordre { get; set; }

        public bool Actif { get; set; } = true;
        public int NbUtilisateurs { get; set; }

        // Affichage
        public bool EstEntite { get; set; }
        public List<Ministere> MinisteresDisponibles { get; set; } = new();
        public List<HistoriqueOrganisme> Historique { get; set; } = new();
    }

    /// <summary>Import CSV : choix du fichier puis aperçu.</summary>
    public class ImportOrganismesViewModel
    {
        public string? NomFichier { get; set; }
        /// <summary>Fichier vérifié, en base64 : renvoyé tel quel à la confirmation.</summary>
        public string? Contenu { get; set; }
        public ResultatImport? Resultat { get; set; }
    }

    // ============================================================ Localisation

    public class LocalisationColonneViewModel
    {
        public string Niveau { get; set; } = "";
        public int? IdParent { get; set; }
        /// <summary>false : niveau supérieur non choisi.</summary>
        public bool Disponible { get; set; }
        public bool ParentArchive { get; set; }
        public int? Selection { get; set; }
        public List<LieuAdmin> Lieux { get; set; } = new();
    }

    public class LocalisationIndexViewModel
    {
        public int? Departement { get; set; }
        public int? Arrondissement { get; set; }
        public int? Commune { get; set; }
        public List<LieuAdmin> Chemin { get; set; } = new();
        public List<LocalisationColonneViewModel> Colonnes { get; set; } = new();
        public Dictionary<string, (int Actifs, int Archives)> Totaux { get; set; } = new();
        public string? Recherche { get; set; }
        /// <summary>Résultats de recherche : chemin complet de chaque lieu trouvé.</summary>
        public List<List<LieuAdmin>> Resultats { get; set; } = new();
    }

    public class LieuFormViewModel
    {
        public int? Id { get; set; }
        public string Niveau { get; set; } = NiveauLieu.Departement;

        [Display(Name = "Niveau supérieur")]
        public int? IdParent { get; set; }

        [Required(ErrorMessage = "Le libellé est obligatoire.")]
        [StringLength(150, ErrorMessage = "150 caractères au maximum.")]
        [Display(Name = "Libellé")]
        public string Libelle { get; set; } = "";

        [Range(0, 99999, ErrorMessage = "Ordre non valide.")]
        [Display(Name = "Ordre d'affichage")]
        public int? Ordre { get; set; }

        // Affichage
        public bool Actif { get; set; } = true;
        public int NbEnfants { get; set; }
        public int NbFiches { get; set; }
        public List<LieuAdmin> Chemin { get; set; } = new();
        /// <summary>Niveaux supérieurs possibles (actifs, plus l'actuel), groupés par leur propre niveau supérieur.</summary>
        public List<SelectListItem> ParentsDisponibles { get; set; } = new();
        public List<HistoriqueLieu> Historique { get; set; } = new();
    }
}

namespace InvestissementsPublics.Starter.Web.Models.Referentiels
{
    /// <summary>Bouton Désactiver / Réactiver (Views/Shared/Referentiels/_BoutonStatut.cshtml).</summary>
    public sealed record BoutonStatutViewModel(bool Actif, string Url, string Confirmation);
}
