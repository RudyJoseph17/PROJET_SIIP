# Module « Banque de projets »

Dossier de projet qui **fusionne la FIOP** (Fiche d'Identité et d'Opérations de Projet, 1re partie)
et le **Document définitif de projet** (Guide d'élaboration de la DIP). Le dossier s'ouvre sur un projet
dont les études de projet ont été validées dans le module **Identification projet**. Il suit le **même
circuit de validation** que ce module. La validation finale **inscrit le projet à la Banque de projets**.

```
Études de projet validées (Identification projet)
        │  le promoteur ouvre le dossier
        ▼
BROUILLON ──soumettre (100 %)──▶ SOUMIS UEP ──approuver──▶ SOUMIS MPCE ──grille approuvée « Accepté »──▶ INSCRIT
             │                      ├─complément─▶ COMPLÉMENT UEP ─soumettre─▶ SOUMIS UEP
             │                      └─rejeter────▶ REJETÉ UEP
             │                    SOUMIS MPCE ├─« À réviser »─▶ À CORRIGER (MPCE) ─soumettre─▶ SOUMIS MPCE (nouvelle grille)
             │                                └─« Rejeté »───▶ REJETÉ MPCE
```

- **Grille d'analyse du MPCE**, conforme au modèle « GRILLE D'ANALYSE DE PROJET DIP / DDP » : elle est générée
  à chaque arrivée du dossier au MPCE avec l'en-tête et la **brève description du projet copiés du dossier**
  (localisation, échelon, objectifs, activités, durée, coût, sources de financement, résultats prévus, réalisations).
  L'analyste commente la description, apprécie les **25 critères** (parties 1 à 6 et autres considérations) et rend
  l'avis (résultat et recommandations). Bouton **Excel** : le modèle officiel est rempli. L'**Analyste**
  (`DIP_ANALYSTE`) la remplit et la transmet. Le **Chef de Service** (`DIP_CHEF_SERVICE`) la valide ou la
  renvoie. Le **Directeur** (`DIP_DIRECTEUR`) l'approuve (« Vu et approuvé ») ou la renvoie.
  - Chaque question reçoit une réponse Oui ou Non. Un commentaire est obligatoire pour une réponse Non.
  - Le résultat (Accepté, À réviser, Rejeté) s'applique au dossier à l'approbation du Directeur.
  - Séparation des tâches : une personne ne valide pas une grille qu'elle a rédigée ou validée (sauf Admin).
  - Les renvois internes du MPCE ne sont pas visibles du promoteur.
- **UEP** : elle examine les dossiers **de son ministère** (`AspNetUsers.Ministere`).
- Un commentaire est obligatoire pour un complément, un rejet ou un renvoi. Chaque transition est historisée.
- **Date d'inscription** : elle est fournie automatiquement à la validation par la DIP.

## Contenu du dossier (formulaire validé)

| Onglet | Contenu | Origine |
|---|---|---|
| Projet et porteur | Titre, ministère de tutelle, date de validation, date d'inscription ; responsable = **utilisateur connecté** | Repris du module Identification et du profil (non saisis) |
| 1. Résumé | 1.2 PSDH (grand chantier, programme, sous-programme) et cible prioritaire · 1.3 **budgétisation programmatique** · historique · justification · objectif général · objectifs spécifiques · **effets avec leur indicateur** · extrants · population · échelon · localisation · **durée en mois** (convertie en années) · coût total (calculé) · emplois et bénéfices · genre | FIOP 5 à 27 + Guide DIP partie 1 |
| 2. Études | **Description** des études de préfaisabilité et de faisabilité | Reprise du module Identification (lecture seule) |
| 3. Activités | Activités (description, résultats, quantité, coût unitaire) · chronogramme sur les années 1 à 10 | FIOP 31-33, DIP partie 3 |
| 4. Finances | 4.1 **coût de chaque activité par rubrique** et par année · 4.2 **synthèses** par activité et par rubrique · 4.3 coûts récurrents · 4.4 sources RN / RE · 4.5 budget par phases | FIOP 28, 29, 31, 34, 35, DIP partie 4 |
| 5. Gestion | Parties prenantes (un seul tableau pour la tutelle, la supervision, l'exécution, les bailleurs et les agences) · structures · cadre logique | FIOP 13 à 19, DIP partie 5 |
| 6. Aspects légaux | Accords préalables, lois et décrets, aspects juridiques, plan d'appel d'offres | FIOP 12, DIP partie 6 |
| Conclusion | Rappel, motifs d'inscription au PIP | DIP |
| Pièces jointes | Études, plans et devis, cartes, photos, organigrammes, conventions, lettres d'engagement, calendrier de remboursement… 20 fichiers au maximum, 20 Mo chacun. Ajout et retrait aussi depuis la fiche du dossier tant qu'il est modifiable | DIP (annexes) |

Retirés à la demande : l'exercice et les codes externe (bailleur) et interne (PIP) passent au module
Programmation ; le projet-maître et la phase actuelle sont supprimés.

**Règles de complétude** (soumission à 100 %), codées une seule fois dans la méthode `MANQUES` du type `T_BP_DOSSIER` :
- tous les champs marqués d'un astérisque ;
- chaque effet a son indicateur ;
- chaque activité a un coût et une place dans le chronogramme, dans les limites de la durée ;
- **coût total par activité = coût total par rubrique = coût total** ;
- **total des sources = coût total** ;
- la tutelle et l'exécution figurent parmi les parties prenantes ;
- les 4 niveaux du cadre logique sont renseignés.

Le calendrier de remboursement d'un prêt peut être joint, mais il n'est pas exigé.

La barre latérale du formulaire liste les éléments manquants.

## Sorties

- **Version imprimable DIP** (`Dossiers/Imprimer/{id}`) : le dossier complet selon le plan du Guide DIP.
- **Résumé exécutif** (`Dossiers/Resume/{id}`) : titre, durée, coût, activités (chronogramme et coûts par année)
  et cadre logique.

## Administration (rôles `Admin` et `Gestionnaire systeme`)

Écran **Référentiels**, accessible par l'onglet du module ou par le menu Administration :
- **PSDH** : grand chantier > programme > sous-programme. Les 4 grands chantiers et l'exemple du Guide DIP sont pré-chargés.
- **Budgétisation programmatique** : programme > sous-programme. Ce référentiel est **livré vide** et doit être saisi.
  Un programme peut être réservé à un ministère.
- **Critères de la grille** : les 25 critères du modèle DIP / DDP, modifiables et désactivables. L'export Excel
  place les critères 1 à 25 sur les lignes du modèle ; un critère ajouté au-delà n'apparaît qu'à l'écran.
- **Nomenclature budgétaire** (lecture seule) : rubriques de la FIOP, plus deux postes du Guide DIP sans code
  (`DIP-1` Indemnités et primes diverses, `DIP-7` Indemnisation pour dommages et préjudices).

Un élément de référentiel utilisé par un dossier ne peut pas être supprimé : il faut le désactiver.

## Base de données Oracle

Prérequis : module Identification projet installé (v3) dans le même schéma. Oracle **19c ou plus récent**
(`JSON_TABLE … NULL ON EMPTY`). Testé sur Oracle Database 23ai Free.

```
SQL> @Modules/BanqueProjet/Database/00_installer.sql      -- base neuve : scripts 01 à 07 + contrôle des objets invalides
SQL> @Modules/BanqueProjet/Database/00_mise_a_jour_v2.sql -- base en v1 : grille DIP / DDP, contrôles, pièces jointes (données conservées)
SQL> @Modules/BanqueProjet/Database/99_desinstaller.sql   -- suppression complète (données comprises)
SQL> @Modules/BanqueProjet/Database/tests/test_circuit.sql -- test de bout en bout (base de test ; ROLLBACK)
```

| Objet | Rôle |
|---|---|
| `T_BP_DOSSIER` / `TB_BP_DOSSIER` | Dossier ; les parties répétables sont des **tables imbriquées** (objectifs, effets, extrants, sites, emplois, activités, coûts, récurrents, phases, sources, parties prenantes, cadre logique, marchés) ; méthodes `cout_total`, `financement_total`, `manques`, `progression`, `est_modifiable` |
| `T_BP_MONTANTS` | Montants des années 1 à 10 (méthodes `total`, `annee`, `derniere_annee`) |
| `TB_BP_ANNEXE`, `TB_BP_HISTORIQUE` | Annexes (BLOB) et historique |
| `T_BP_GRILLE` / `TB_BP_GRILLE` | Grille d'analyse : copie de la brève description, réponses en table imbriquée ; méthodes `anomalie`, `nb_non` |
| `TB_BP_REFERENTIEL`, `TB_BP_RUBRIQUE`, `TB_BP_QUESTION` | Référentiels PSDH / budget, nomenclature, questions de la grille |
| `PKG_BP_DOSSIER` | **Seul point d'écriture** du dossier et de la grille. Les parties répétables sont reçues en JSON (`P_COLLECTIONS`). Erreurs métier `ORA-20001` à `ORA-20018`, affichées telles quelles |
| `PKG_BP_REFERENTIEL` | Administration des référentiels et des questions |
| `V_BP_*` | Vues relationnelles lues par EF Core (`V_BP_PROJET_ELIGIBLE` : projets aux études de projet validées) |

## Code

```
BanqueProjet.Application     Domaine (dossier, grille, statuts, listes), règles d'accès, contrats, DossierSaisie (JSON du formulaire)
BanqueProjet.Infrastructure  DbContext EF Core sur les vues (lecture) + appels ODP.NET aux packages (écriture)
                             + export Excel de la grille (Modeles/GRILLE_ANALYSE_PROJET_DIP_DDP.xlsx, ClosedXML)
BanqueProjet.Web             Bibliothèque Razor : Area « BanqueProjet » (Projets, Dossiers, Grilles, Referentiels)
```

Le module est branché dans le Starter (`AddApplicationPart` + `AddBanqueProjet(...)`). Il utilise les rôles
`UEP`, `DIP`, `DIP_ANALYSTE`, `DIP_CHEF_SERVICE` et `DIP_DIRECTEUR`, déjà créés par `IdentitySeeder`.

Le prototype validé du formulaire est conservé dans `docs/prototype-formulaire.html`.
