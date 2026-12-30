using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Infrastructure;

namespace InvestissementsPublics.Starter.Web.Data
{
    public class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            if (services == null) throw new ArgumentNullException(nameof(services));

            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;

            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = sp.GetRequiredService<RoleManager<ApplicationRole>>();
            var db = sp.GetRequiredService<ApplicationDbContext>();

            // =========================
            // 1. ROLES
            // =========================
            // Module IdentificationProjet : UEP (examen sectoriel) ; MPCE/DIP : DIP (consultation),
            // DIP_ANALYSTE, DIP_CHEF_SERVICE, DIP_DIRECTEUR (circuit de la grille d'analyse)
            // Module Suivi-évaluation : DSEIP_ANALYSTE, SESPIP_CHEF_SERVICE, DSEIP_DIRECTEUR (grille de la DSEIP)
            var roles = new[] { "Gestionnaire systeme", "Admin", "UEP", "DIP", "DIP_ANALYSTE", "DIP_CHEF_SERVICE", "DIP_DIRECTEUR",
                                "DSEIP_ANALYSTE", "SESPIP_CHEF_SERVICE", "DSEIP_DIRECTEUR" };

            foreach (var roleName in roles)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    var role = new ApplicationRole
                    {
                        Name = roleName,
                        NormalizedName = roleName.ToUpper()
                    };

                    var res = await roleManager.CreateAsync(role);

                    if (!res.Succeeded)
                        Console.WriteLine($"Erreur rôle '{roleName}': {string.Join(", ", res.Errors.Select(e => e.Description))}");
                    else
                        Console.WriteLine($"Rôle créé: {roleName}");
                }
            }

            // =========================
            // 2. USER ADMIN
            // =========================
            // Les identifiants de l'administrateur initial ne sont PAS dans le code :
            // section "AdminInitial" de la configuration propre à chaque machine
            // (appsettings.Development.json, user-secrets ou variables d'environnement).
            var config = sp.GetRequiredService<IConfiguration>();
            var adminCfg = config.GetSection("AdminInitial");
            var adminUserName = adminCfg["UserName"];
            var adminPassword = adminCfg["Password"];

            ApplicationUser? admin = null;

            if (string.IsNullOrWhiteSpace(adminUserName) || string.IsNullOrWhiteSpace(adminPassword))
            {
                Console.WriteLine("⚠ AdminInitial:UserName / AdminInitial:Password non configurés : " +
                                  "aucun administrateur initial créé (voir docs/CONFIGURATION_LOCALE.md).");
            }
            else
            {
                admin = await userManager.FindByNameAsync(adminUserName);

                if (admin == null)
                {
                    admin = new ApplicationUser
                    {
                        UserName = adminUserName,
                        NomUtilisateur = adminUserName,
                        Email = adminCfg["Email"],
                        EmailConfirmed = true,
                        Nom = adminCfg["Nom"] ?? "Administrateur",
                        Prenom = adminCfg["Prenom"] ?? "Systeme",
                        Ministere = adminCfg["Ministere"] ?? "MPCE",
                        Entite = adminCfg["Entite"] ?? "Direction Generale",
                        MustChangePassword = false
                    };

                    var createRes = await userManager.CreateAsync(admin, adminPassword);

                    if (!createRes.Succeeded)
                    {
                        Console.WriteLine($"Erreur création admin: {string.Join(", ", createRes.Errors.Select(e => e.Description))}");
                        admin = null;
                    }
                    else
                    {
                        Console.WriteLine("✅ Utilisateur admin créé");
                    }
                }
            }

            // =========================
            // 2 bis. RÉFÉRENTIEL MINISTÈRES / ENTITÉS (chargement initial, table vide uniquement)
            // =========================
            await SeedOrganismesAsync(db);

            // =========================
            // 3. PRIVILEGES
            // =========================
            var privileges = new[]
            {
                new Privilege { NomPrivilege = "BanqueProjet.Projet.Create", DescriptionPrivilege = "Créer un projet BanqueProjet" },
                new Privilege { NomPrivilege = "BanqueProjet.Projet.Edit", DescriptionPrivilege = "Modifier un projet BanqueProjet" },
                new Privilege { NomPrivilege = "Programmation.Prevision.Approve", DescriptionPrivilege = "Approuver une prévision" },
                new Privilege { NomPrivilege = "IdentificationProjet.Fiche.Create", DescriptionPrivilege = "Créer et soumettre une fiche d'identification d'idée de projet" },
                new Privilege { NomPrivilege = "IdentificationProjet.Fiche.ExamenUEP", DescriptionPrivilege = "Examiner les fiches d'identification (UEP)" },
                new Privilege { NomPrivilege = "IdentificationProjet.Fiche.ExamenDIP", DescriptionPrivilege = "Consulter les fiches et grilles d'analyse (DIP)" },
                new Privilege { NomPrivilege = "IdentificationProjet.Grille.Analyser", DescriptionPrivilege = "Remplir la grille d'analyse (Analyste de projet)" },
                new Privilege { NomPrivilege = "IdentificationProjet.Grille.Valider", DescriptionPrivilege = "Valider la grille d'analyse (Chef de Service)" },
                new Privilege { NomPrivilege = "IdentificationProjet.Grille.Approuver", DescriptionPrivilege = "Approuver la grille d'analyse (Vu et approuvé)" }
            };

            using var tx = await db.Database.BeginTransactionAsync();

            try
            {
                var roleSystem = await roleManager.FindByNameAsync("Gestionnaire systeme");

                foreach (var p in privileges)
                {
                    var privilege = await db.Privileges
                        .FirstOrDefaultAsync(x => x.NomPrivilege == p.NomPrivilege);

                    if (privilege == null)
                    {
                        privilege = new Privilege
                        {
                            NomPrivilege = p.NomPrivilege,
                            DescriptionPrivilege = p.DescriptionPrivilege
                        };

                        db.Privileges.Add(privilege);
                        await db.SaveChangesAsync();

                        Console.WriteLine($"Privilege ajouté: {p.NomPrivilege}");
                    }

                    // =========================
                    // 4. ROLE -> PRIVILEGE LINK
                    // =========================
                    if (roleSystem != null)
                    {
                        var exists = (await db.RolePrivileges.CountAsync(rp =>
                        rp.RoleId == roleSystem.Id &&
                        rp.IdPrivilege == privilege.IdPrivilege)) > 0;

                        if (!exists)
                        {
                            db.RolePrivileges.Add(new RolePrivilege
                            {
                                RoleId = roleSystem.Id,
                                IdPrivilege = privilege.IdPrivilege
                            });

                            Console.WriteLine($"Lien RolePrivilege: {roleSystem.Name} -> {privilege.NomPrivilege}");
                        }
                    }
                }

                await db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur seed privileges: {ex.Message}");
                await tx.RollbackAsync();
            }

            // =========================
            // 5. ROLE ASSIGNMENT
            // =========================
            if (admin != null && !await userManager.IsInRoleAsync(admin, "Admin"))
            {
                var res = await userManager.AddToRoleAsync(admin, "Admin");

                if (res.Succeeded)
                    Console.WriteLine("✅ Admin ajouté au rôle Admin");
                else
                    Console.WriteLine($"Erreur rôle admin: {string.Join(", ", res.Errors.Select(e => e.Description))}");
            }

            Console.WriteLine("Seed Identity terminé.");
        }
    
        /// <summary>Charge le référentiel des ministères et entités s'il est vide (première installation).</summary>
        private static async Task SeedOrganismesAsync(ApplicationDbContext db)
        {
            try
            {
                if (await db.Ministeres.AnyAsync()) return;
            }
            catch (Exception ex)
            {
                // Migration « ReferentielOrganismes » pas encore appliquée : l'application démarre quand même
                Console.WriteLine($"Référentiel des ministères non chargé (table absente ?) : {ex.Message}");
                return;
            }

            var ordreEntite = 0;
            var ordre = 0;
            foreach (var (nom, sigle, entites) in ReferentielOrganismesInitial.Donnees)
            {
                var m = new Ministere { Nom = nom, Sigle = sigle, Ordre = ++ordre, Actif = true };
                foreach (var (nomEntite, sigleEntite) in entites)
                    m.Entites.Add(new Entite { Nom = nomEntite, Sigle = sigleEntite, Ordre = ++ordreEntite, Actif = true });
                db.Ministeres.Add(m);
            }
            await db.SaveChangesAsync();
            Console.WriteLine($"Référentiel des ministères chargé : {ordre} ministères / institutions, {ordreEntite} entités");
        }
}
}