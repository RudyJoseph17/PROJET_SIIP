# Configuration locale (par machine / par contributeur)

Aucun identifiant n'est versionné. Chaque machine a **sa propre base Oracle, son propre
utilisateur Oracle et son propre administrateur applicatif**. `appsettings.json` ne contient
que des valeurs vides.

Deux réglages sont à fournir sur chaque machine :

| Clé | Rôle |
|---|---|
| `ConnectionStrings:DefaultConnection` | Connexion Oracle (utilisateur, mot de passe, service) |
| `AdminInitial:UserName`, `AdminInitial:Password`, `AdminInitial:Email` (+ `Nom`, `Prenom`) | Administrateur créé au premier démarrage |

Ils sont lus, la dernière source l'emportant :
`appsettings.json` → `appsettings.Development.json` → **user-secrets** → variables d'environnement.
L'application **et** `dotnet ef` (migrations) utilisent les mêmes sources.

## Méthode recommandée : user-secrets

Les secrets sont stockés hors du dépôt, dans le profil Windows de l'utilisateur
(`%APPDATA%\Microsoft\UserSecrets\investissements-publics-starter-web\secrets.json`).

Depuis la racine de la solution :

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "User Id=MON_USER;Password=MON_MDP;Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=localhost)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=MA_BASE)))" --project Starter/InvestissementsPublics.Starter.Web
```

```bash
dotnet user-secrets set "AdminInitial:UserName" "mon_admin" --project Starter/InvestissementsPublics.Starter.Web
```

```bash
dotnet user-secrets set "AdminInitial:Password" "UnMotDePasseFort!2026" --project Starter/InvestissementsPublics.Starter.Web
```

```bash
dotnet user-secrets set "AdminInitial:Email" "admin@exemple.ht" --project Starter/InvestissementsPublics.Starter.Web
```

Vérifier : `dotnet user-secrets list --project Starter/InvestissementsPublics.Starter.Web`

Dans Visual Studio : clic droit sur le projet *InvestissementsPublics.Starter.Web* →
**Gérer les secrets utilisateur**, puis coller le contenu de `appsettings.Development.example.json`.

## Alternative : fichier local

Copier `Starter/InvestissementsPublics.Starter.Web/appsettings.Development.example.json` en
`appsettings.Development.json` (même dossier) et l'adapter. Ce fichier est dans `.gitignore` :
**ne jamais le committer**.

## Créer les tables de la gestion des utilisateurs (code first)

```bash
dotnet ef database update --context ApplicationDbContext --project Shared/Shared.Infrastructure --startup-project Starter/InvestissementsPublics.Starter.Web
```

Ou générer un script SQL à exécuter soi-même :

```bash
dotnet ef migrations script --idempotent --context ApplicationDbContext --project Shared/Shared.Infrastructure --startup-project Starter/InvestissementsPublics.Starter.Web --output identity.sql
```

`--context ApplicationDbContext` est obligatoire : la solution contient plusieurs DbContext.

Puis lancer l'application : rôles, privilèges et administrateur initial sont créés par
`IdentitySeeder` s'ils n'existent pas.

## Nouveau contributeur : check-list

1. Créer sa base / son schéma Oracle (nom et identifiants de son choix).
2. Exécuter les scripts SQL des modules (`Modules/*/Database`).
3. Configurer ses user-secrets (ci-dessus).
4. `dotnet ef database update --context ApplicationDbContext ...`
5. Lancer l'application et se connecter avec son administrateur.
