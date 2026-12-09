# Configuration locale (par machine / par contributeur)

Aucun identifiant n'est versionné. Chaque machine a **sa propre base Oracle, son propre
utilisateur Oracle et son propre administrateur applicatif**. `appsettings.json` ne contient
que des valeurs vides.

Ce guide couvre la **gestion des utilisateurs et des privilèges** (ASP.NET Identity, code first).
Les tables des modules (IdentificationProjet, BanqueProjet…) se créent avec leurs propres
scripts SQL dans `Modules/*/Database`, **dans le même schéma Oracle** : l'application n'utilise
qu'une seule connexion.

---

## Check-list d'une nouvelle machine

1. [Prérequis](#1-prérequis) : Git, **SDK .NET 8**, Oracle, Smart App Control désactivé
2. [Récupérer le projet](#2-récupérer-le-projet) et restaurer les outils
3. [Préparer Oracle](#3-préparer-oracle) : utilisateur, nom du service, scripts des modules
4. [Saisir ses identifiants](#4-saisir-ses-identifiants-user-secrets) (user-secrets)
5. [Créer les tables des utilisateurs](#5-créer-les-tables-des-utilisateurs-et-des-privilèges)
6. [Premier lancement](#6-premier-lancement) et connexion

En cas de problème : [Dépannage](#dépannage).

---

## 1. Prérequis

### SDK .NET 8 (obligatoire, même si une version plus récente est installée)

Le projet cible .NET 8. Le fichier `global.json` à la racine impose un SDK **8.0.x** : un SDK
plus récent (10, 11…) casse la compilation de `Starter.Web` (erreur *« scoped css bundles do not
have matching endpoints »*).

```powershell
winget install Microsoft.DotNet.SDK.8
```

ou installeur « SDK 8.0.x – Windows x64 » sur https://dotnet.microsoft.com/download/dotnet/8.0.
Les SDK cohabitent : inutile de désinstaller les autres. Rouvrir PowerShell ensuite.

Vérifier, **depuis le dossier du projet** :

```powershell
dotnet --list-sdks
dotnet --version
```

`dotnet --version` doit afficher `8.0.xxx`. S'il affiche une autre version, `global.json` est
absent (mauvaise branche / pull non fait).

> `dotnet add package …` ne sert **pas** à installer le SDK : c'est pour ajouter une bibliothèque
> à un projet.

### Windows 11 : Smart App Control

Smart App Control bloque les DLL que l'on compile soi-même. Symptôme :
*« An Application Control policy has blocked this file (0x800711C7) »* (visible avec `--verbose`),
ou *« Could not load assembly 'Shared.Infrastructure' »*.

Désactivation : **Sécurité Windows → Contrôle des applications et du navigateur → Paramètres de
Smart App Control → Désactivé**, puis redémarrer.

- Microsoft Defender, SmartScreen et le pare-feu restent actifs.
- Sur la plupart des versions de Windows 11, il **ne peut pas être réactivé** sans réinitialiser
  Windows.
- Alternative si on ne veut pas le désactiver : développer dans **WSL2**.
- Sur un poste géré par l'institution (politique WDAC/AppLocker), demander au service
  informatique d'autoriser le dossier de développement.

### Oracle

Oracle (19c ou autre) installé et démarré, avec SQL Developer.

---

## 2. Récupérer le projet

```powershell
git clone https://github.com/RudyJoseph17/PROJET_SIIP.git
cd PROJET_SIIP
```

Restaurer les outils du projet (`dotnet-ef` **8.0.3**, défini dans `.config/dotnet-tools.json`) :

```powershell
dotnet tool restore
dotnet ef --version
```

Compiler :

```powershell
dotnet build
```

Si une compilation a déjà été faite avec un autre SDK, nettoyer d'abord :

```powershell
Get-ChildItem -Recurse -Directory -Include bin,obj | Remove-Item -Recurse -Force
```

---

## 3. Préparer Oracle

1. Créer (ou choisir) **son** utilisateur Oracle, avec son propre mot de passe.
2. Exécuter avec cet utilisateur les scripts des modules (`Modules/*/Database`).
3. Relever le **nom du service** de la base.

### Trouver le nom du service

```powershell
lsnrctl status
```

Section *Services Summary* : ignorer les services en `…XDB`, `CLRExtProc` et ceux en hexadécimal.
Il reste généralement :

| Type | Exemple | Remarque |
|---|---|---|
| Base conteneur (CDB) | `systeme_informations`, `XE`, `FREE` | n'accepte que des utilisateurs `C##…` |
| Base enfichable (PDB) | `SYSTEME_INFORMATIONS1`, `XEPDB1`, `FREEPDB1` | là où l'on crée normalement l'utilisateur applicatif |

Le plus sûr : se connecter dans SQL Developer avec l'utilisateur du projet et exécuter

```sql
SELECT sys_context('USERENV','SERVICE_NAME') AS service,
       sys_context('USERENV','CON_NAME')     AS conteneur,
       USER                                  AS utilisateur
FROM dual;
```

---

## 4. Saisir ses identifiants (user-secrets)

Deux réglages sont propres à chaque machine :

| Clé | Rôle |
|---|---|
| `ConnectionStrings:DefaultConnection` | Connexion Oracle (utilisateur, mot de passe, service) |
| `AdminInitial:UserName`, `AdminInitial:Password`, `AdminInitial:Email` (+ `Nom`, `Prenom`) | Administrateur créé au premier démarrage |

Ils sont stockés hors du dépôt, dans le profil Windows
(`%APPDATA%\Microsoft\UserSecrets\investissements-publics-starter-web\secrets.json`).

Depuis la racine du projet, en remplaçant **toutes** les valeurs d'exemple
(`MON_USER`, `MON_MDP`, `MON_SERVICE`…) :

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "User Id=MON_USER;Password=MON_MDP;Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=localhost)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=MON_SERVICE)))" --project Starter/InvestissementsPublics.Starter.Web
```

```powershell
dotnet user-secrets set "AdminInitial:UserName" "mon_admin" --project Starter/InvestissementsPublics.Starter.Web
```

```powershell
dotnet user-secrets set "AdminInitial:Password" "MonMotDePasse@2026" --project Starter/InvestissementsPublics.Starter.Web
```

```powershell
dotnet user-secrets set "AdminInitial:Email" "admin@exemple.ht" --project Starter/InvestissementsPublics.Starter.Web
```

> **Règles du mot de passe administrateur** (règles par défaut d'Identity) : au moins
> 6 caractères, **une majuscule, une minuscule, un chiffre et un caractère spécial**
> (`@ ! # $ . …`). Sinon l'administrateur n'est pas créé.

Vérifier (4 lignes attendues) :

```powershell
dotnet user-secrets list --project Starter/InvestissementsPublics.Starter.Web
```

Pour corriger une valeur, relancer la même commande `set` : la nouvelle valeur remplace l'ancienne.

Dans Visual Studio : clic droit sur *InvestissementsPublics.Starter.Web* → **Gérer les secrets
utilisateur**.

### Alternative : fichier local

Copier `Starter/InvestissementsPublics.Starter.Web/appsettings.Development.example.json` en
`appsettings.Development.json` (même dossier) et l'adapter. Ce fichier est dans `.gitignore` :
**ne jamais le committer**.

Ordre de lecture (la dernière source l'emporte) : `appsettings.json` →
`appsettings.Development.json` → user-secrets → variables d'environnement. L'application et
`dotnet ef` utilisent les mêmes sources.

---

## 5. Créer les tables des utilisateurs et des privilèges

```powershell
dotnet ef database update --context ApplicationDbContext --project Shared/Shared.Infrastructure --startup-project Starter/InvestissementsPublics.Starter.Web
```

- `--context ApplicationDbContext` est **obligatoire** (la solution contient plusieurs DbContext).
- La commande doit se terminer par `Done.`.

Tables créées : `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`,
`AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `Privileges`, `RolePrivileges`,
`__EFMigrationsHistory`.

### Alternative : script SQL

`Shared/Shared.Infrastructure/Database/01_identity_idempotent.sql` fait la même chose. L'exécuter
dans SQL Developer avec l'utilisateur du projet, **en mode script (F5)**. Il est idempotent
(relançable sans risque) et renseigne `__EFMigrationsHistory`.

Après une nouvelle migration, régénérer ce script :

```powershell
dotnet ef migrations script --idempotent --context ApplicationDbContext --project Shared/Shared.Infrastructure --startup-project Starter/InvestissementsPublics.Starter.Web --output Shared/Shared.Infrastructure/Database/01_identity_idempotent.sql
```

---

## 6. Premier lancement

```powershell
dotnet run --project Starter/InvestissementsPublics.Starter.Web
```

Au démarrage, `IdentitySeeder` crée ce qui manque : rôles, privilèges (liés au rôle
« Gestionnaire systeme ») et l'administrateur avec le rôle Admin. Messages attendus dans la
console : `Rôle créé : …`, `Privilege ajouté : …`, `✅ Utilisateur admin créé`.

Se connecter avec le **nom d'utilisateur** (`AdminInitial:UserName`, pas l'e-mail) et le mot de
passe.

Vérification en base (guillemets obligatoires : EF crée les noms en respectant la casse) :

```sql
SELECT "UserName", "Email" FROM "AspNetUsers";
SELECT "Name" FROM "AspNetRoles";
SELECT "NomPrivilege" FROM "Privileges";
```

---

## Dépannage

| Symptôme | Cause / solution |
|---|---|
| `scoped css bundles do not have matching endpoints` (chemin `sdk\11.0…`) | Mauvais SDK : installer le SDK .NET 8 et vérifier que `global.json` est présent (§1) |
| `dotnet --version` n'affiche pas `8.0.x` | `global.json` absent : `git pull`, vérifier la branche, `Test-Path global.json` |
| `Could not load assembly 'Shared.Infrastructure'` | Relancer avec `--verbose`. Si `Application Control policy has blocked this file` : Smart App Control (§1). Sinon vérifier `dotnet ef --version` = 8.0.3 (`dotnet tool restore`) |
| `More than one DbContext was found` | Ajouter `--context ApplicationDbContext` |
| `Chaîne de connexion 'DefaultConnection' introuvable / non configurée` | User-secrets non saisis, ou commande lancée hors du dossier du projet (§4) |
| `ORA-12514 … Service X is not registered with the listener` | Mauvais `SERVICE_NAME` (souvent la valeur d'exemple restée) : voir §3 |
| `ORA-01017` | Utilisateur ou mot de passe Oracle incorrect |
| `ORA-12541` | Listener Oracle arrêté ou mauvais port |
| `ORA-00942` au démarrage | Tables Identity absentes : faire le §5 avant de lancer l'application |
| Console : `AdminInitial … non configurés` | Saisir `AdminInitial:UserName` et `AdminInitial:Password` (§4) |
| Console : `Erreur création admin: Passwords must have …` | Mot de passe trop faible (caractère spécial manquant, etc.) : le changer puis relancer |
| Écran de connexion : « Utilisateur introuvable » | L'administrateur n'a pas été créé (voir les deux lignes précédentes), ou saisie de l'e-mail au lieu du nom d'utilisateur |

---

## Machine déjà configurée avant ce changement

`appsettings.json` ne contient plus de connexion : sur une machine qui fonctionnait déjà, après
le `git pull`, l'application refuse de démarrer tant que la connexion n'est pas saisie.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "User Id=...;Password=...;Data Source=..." --project Starter/InvestissementsPublics.Starter.Web
dotnet tool restore
```

Les clés `AdminInitial` y sont facultatives si l'administrateur existe déjà dans la base.

---

## Bonnes pratiques

- Identifiants **différents** sur chaque machine et pour chaque contributeur.
- Ne jamais committer de mot de passe (`appsettings.json`, code, scripts).
- Ne jamais coller de mot de passe dans un ticket, un chat ou une capture : masquer
  (`Password=****`). Un mot de passe exposé doit être changé
  (`ALTER USER … IDENTIFIED BY "…";` côté Oracle, puis mise à jour des user-secrets).
