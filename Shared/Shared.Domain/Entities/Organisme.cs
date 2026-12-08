namespace Shared.Domain.Entities
{
    /// <summary>
    /// Ministère ou institution (Primature, Sénat, CSCCA…) proposé à l'enregistrement des utilisateurs.
    /// Jamais supprimé : désactivé (archivé), il n'est plus proposé mais reste en base. Les comptes
    /// gardent le nom recopié au moment de l'enregistrement (AspNetUsers.Ministere).
    /// </summary>
    public class Ministere
    {
        public int IdMinistere { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string? Sigle { get; set; }
        public int Ordre { get; set; }
        public bool Actif { get; set; } = true;

        public ICollection<Entite> Entites { get; set; } = new List<Entite>();
    }

    /// <summary>Entité (direction, organisme rattaché) d'un ministère ou d'une institution.</summary>
    public class Entite
    {
        public int IdEntite { get; set; }
        public int IdMinistere { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string? Sigle { get; set; }
        public int Ordre { get; set; }
        public bool Actif { get; set; } = true;

        public Ministere? Ministere { get; set; }
    }

    /// <summary>Historique des modifications des ministères et des entités.</summary>
    public class HistoriqueOrganisme
    {
        public const string TypeMinistere = "MINISTERE";
        public const string TypeEntite = "ENTITE";

        public long IdHistorique { get; set; }
        /// <summary>MINISTERE | ENTITE</summary>
        public string TypeElement { get; set; } = string.Empty;
        public int IdElement { get; set; }
        /// <summary>CREATION | RENOMMAGE | SIGLE | RATTACHEMENT | ORDRE | ARCHIVAGE | REACTIVATION</summary>
        public string Action { get; set; } = string.Empty;
        public string? AncienneValeur { get; set; }
        public string? NouvelleValeur { get; set; }
        public string? ActeurId { get; set; }
        public string? ActeurNom { get; set; }
        public DateTime DateAction { get; set; }

        public string LibelleAction => Action switch
        {
            "CREATION" => "Création",
            "RENOMMAGE" => "Renommage",
            "SIGLE" => "Sigle",
            "RATTACHEMENT" => "Rattachement",
            "ORDRE" => "Ordre d'affichage",
            "ARCHIVAGE" => "Désactivation (archivage)",
            "REACTIVATION" => "Réactivation",
            _ => Action,
        };
    }
}
