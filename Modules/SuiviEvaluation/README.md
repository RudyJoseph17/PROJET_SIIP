# Module « Suivi-évaluation »

Suivi de l'exécution des projets dont une **programmation est validée** (module Programmation) :
date de démarrage effective, autorisations de paiement, dépenses, rapports trimestriels (Guide 7) et
bilans annuels (Guide 8), analysés par la **DSEIP** avec la grille « Rapport de suivi et d'analyse de
dossiers de projet » (canevas SESPIP, sans les dates d'élaboration).

```
Date de démarrage, autorisations, dépenses (validation par l'UEP seule, aucune analyse de la DIP)
  BROUILLON --soumettre--> SOUMIS_UEP --valider--> VALIDE          (une autorisation validée vaut décaissement)
                           SOUMIS_UEP --complément--> COMPLEMENT_UEP --soumettre--> SOUMIS_UEP

Rapports trimestriels et bilans annuels (circuit habituel, sans rejet)
  BROUILLON --soumettre (100 %)--> SOUMIS_UEP --approuver--> TRANSMIS_DSEIP --grille « Validé »--> VALIDE
                                   SOUMIS_UEP --complément--> COMPLEMENT_UEP --soumettre--> SOUMIS_UEP
                                   TRANSMIS_DSEIP --grille « À corriger »--> A_CORRIGER --soumettre--> TRANSMIS_DSEIP (nouvelle grille)
  Grille : Analyste DSEIP -> Chef de Service SESPIP (analyse vue / renvoi) -> Directeur DSEIP (approbation / renvoi)
```

Le prototype validé est conservé dans `docs/prototype-formulaire.html`.

## Écrans

| Écran | Contenu |
|---|---|
| **Index** (`Projets/Index`) | Projets aux programmations validées. Une ligne déroule les tableaux de la feuille « liste » de la FIOP 3 : 35 évolution temporelle (durée de la Banque de projets, démarrage, temps écoulé à ce jour **et** au dernier rapport validé, temps restant, achèvement), 37 type d'investissement, 38 PIP, 39-40 évolution financière et taux par source, 41 résumé par rubrique. Bouton **Ajouter date de démarrage effective** tant qu'elle n'est pas saisie. Prochaine échéance avec compte à rebours. |
| **Vue détaillée** (`Projets/Details`) | Situation financière sur plusieurs exercices : un tableau par source et un tableau total (1re ligne : solde antérieur = coût du projet). Tableaux FIOP 42 à 46 (Bilan #14 à #21) et tranche annuelle 44 à 50 (Annuel #22 à #37, lus dans la programmation validée). Boutons Autorisations, Dépenses, Bilan trimestriel, Bilan annuel. |
| **Autorisations** / **Dépenses** | Choix de l'exercice voté (référence de la loi de finances, code PIP), saisie avec date, liste et circuit, index **mensuel, trimestriel et annuel** (dépenses : par activité, par source ou par article). Une dépense est rattachée à une ligne des voies et moyens (activité · article) de la programmation validée. |
| **Rapports et bilans** | Plan des guides 7 et 8 ; tableaux pré-remplis par les autorisations et les dépenses validées ; avancement physique saisi par trimestre ; répartition de la balance prévisionnelle (bilan annuel) ; section 4.2 du guide 8 retirée. Pièces jointes : 20 au maximum (20 Mo chacune), **relevé de dépenses signé obligatoire** ; bouton **Relevé de dépenses pré-rempli** (modèle officiel Excel). Version imprimable. |
| **Grilles DSEIP** | Canevas SESPIP : A référence, B historique (pré-rempli), C formule 1 / 2 et documents reçus, D conclusion et recommandations, décision Validé / À corriger. Impression et export Word. |
| **À examiner (UEP)** | Dates de démarrage, autorisations, dépenses et rapports soumis par les promoteurs du ministère. |

## Règles

- **Exercices** : ceux pour lesquels le module Programmation a des montants votés approuvés.
- **Date de démarrage effective** : saisie par le promoteur avec le type d'investissement, validée par l'UEP ; une date validée n'est modifiable que par l'Admin. Les bilans s'ouvrent quand elle est validée.
- **Autorisations** : date comprise dans l'exercice (bloquant) ; avertissement si le cumul d'une source dépasse le montant voté.
- **Dépenses** : date comprise dans l'exercice, ligne présente aux voies et moyens, **cumul par source ≤ décaissements validés de l'exercice** (bloquants) ; avertissement si une activité dépasse son coût programmé ou si la source n'est pas prévue sur la ligne.
- **Rapports trimestriels** : un par trimestre et par exercice ; échéances 15 janvier, 15 avril, 15 juillet, 15 octobre (compte à rebours, sans blocage) ; soumission possible avant la validation du trimestre précédent (avertissement).
- **Bilans annuels** : un par exercice, après le 30 septembre ; échéance 30 octobre ; avertissement si des rapports trimestriels de l'exercice ne sont pas validés.
- **Montant prévu par rubrique ou par activité, national / externe** : coût du dossier (Banque de projets) au prorata des sources RN / RE du dossier.
- **Sources** : RN = Trésor public, AFC, Fonds propres ; RE = PetroCaribe, Bilatéral, Multilatéral, Privé / ONG (comme le module Programmation et la FIOP).
- **Chèques non retrouvés** : saisis par exercice et par source par l'Analyste DSEIP (vue détaillée).
- **Séparation des tâches** : on ne valide pas une grille qu'on a rédigée ou vue (sauf Admin). Commentaire obligatoire pour un complément ou un renvoi.

## Lien avec le module Programmation

- La pièce jointe « bilan d'exécution » (année 2 et suivantes) n'est plus exigée quand le bilan annuel de l'exercice précédent est validé ici.
- **L'approbation** de la demande de décaissement de l'exercice N est bloquée tant que le **bilan annuel de N-1** n'est pas validé par la DSEIP (sauf au premier exercice du projet). La création et la soumission restent possibles.
- Le lien passe par `F_PR_BILAN_SUIVI` (SQL dynamique) : sans le module Suivi-évaluation, ces contrôles sont ignorés.

## Base de données Oracle

Prérequis : modules Identification projet (v3), Banque de projets (v2) et Programmation installés dans le même schéma ; Oracle 19c ou plus récent.

```
SQL> @Modules/SuiviEvaluation/Database/00_installer.sql        -- scripts 01 à 05 + mise à jour de Programmation + contrôle des objets invalides
SQL> @Modules/SuiviEvaluation/Database/99_desinstaller.sql     -- suppression complète (données comprises)
SQL> @Modules/SuiviEvaluation/Database/tests/test_circuit.sql  -- test de bout en bout (base de test ; ROLLBACK)
```

Sur une base où Programmation est déjà installé, l'installateur rejoue `Modules/Programmation/Database/00_mise_a_jour_suivi.sql`
(03 corps des types, 04 vues, 05 package : uniquement des `CREATE OR REPLACE`, données conservées).

| Objet | Rôle |
|---|---|
| `TB_SE_DEMARRAGE` | Date de démarrage effective et type d'investissement |
| `T_SE_AUTORISATION`, `T_SE_DEPENSE` | Autorisations et dépenses ; méthodes `manques` (contrôles, « ! » = bloquant) et `est_modifiable` |
| `TB_SE_CHEQUE` | Chèques non retrouvés par exercice et par source |
| `T_SE_RAPPORT` / `TB_SE_RAPPORT` | Rapport trimestriel ou bilan annuel ; tables imbriquées textes, physique, balance ; méthodes `echeance`, `manques`, `avertissements`, `progression` |
| `TB_SE_ANNEXE`, `TB_SE_HISTORIQUE` | Pièces jointes (BLOB) et historique |
| `T_SE_GRILLE` / `TB_SE_GRILLE` | Grille DSEIP ; méthode `anomalie` |
| `PKG_SE_SUIVI` | **Seul point d'écriture**. Erreurs métier `ORA-20001` à `ORA-20017`, affichées telles quelles |
| `F_SE_*` | Exercice, trimestre, vote, décaissement, prévision, bilan annuel validé… |
| `V_SE_*` | Vues lues par EF Core (le module lit aussi `V_PR_ACTIVITE`, `V_PR_MOYEN`, `V_PR_CALENDRIER`, `V_BP_RUBRIQUE`, `V_BP_OBJECTIF`, `V_BP_EXTRANT`) |

## Code

```
SuiviEvaluation.Application     Domaine, calculs (Calculs/Synthese : situation financière, FIOP, guides 7 et 8, index, relevé),
                                règles d'accès, contrats
SuiviEvaluation.Infrastructure  DbContext EF Core sur les vues (lecture) + appels ODP.NET à PKG_SE_SUIVI (écriture)
                                + export Excel du relevé (Modeles/RELEVE_DEPENSES.xlsx, ClosedXML)
SuiviEvaluation.Web             Bibliothèque Razor : Area « SuiviEvaluation » (Projets, Autorisations, Depenses, Rapports, Grilles)
```

Le module est branché dans le Starter (`AddApplicationPart` + `AddSuiviEvaluation(...)`).

| Rôle | Droits |
|---|---|
| Promoteur (responsable du dossier) | Saisit la date de démarrage, les autorisations, les dépenses, les rapports et les bilans |
| `UEP` | Valide (ou renvoie) les saisies et approuve (ou renvoie) les rapports **de son ministère** |
| `DSEIP_ANALYSTE` (nouveau) | Rédige la grille ; saisit les chèques non retrouvés |
| `SESPIP_CHEF_SERVICE` (nouveau) | Analyse vue, ou renvoi à l'analyste |
| `DSEIP_DIRECTEUR` (nouveau) | Approuve la grille (la décision s'applique au rapport), ou la renvoie |
| `DIP` | Consultation |
| `Admin` | Tout, dont la modification d'une date de démarrage validée |

Les trois rôles DSEIP sont créés au démarrage par `IdentitySeeder` et sont protégés (`RolesSecurite.Systeme`).
