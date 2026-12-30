# Module « Programmation »

Programmation **annuelle** des projets inscrits à la Banque de projets. Elle **fusionne le Plan d'opération**
(Guide d'élaboration du PO, DIP) et la **3e partie de la FIOP** (tranche annuelle). Elle suit le **même circuit
de validation** que les modules Identification projet et Banque de projets. Après le vote du budget, elle ouvre
la **demande de décaissement**.

```
Projet inscrit (Banque de projets)
      │  le promoteur ouvre la programmation d'un exercice (« 2026-2027 », 1er oct. – 30 sept.)
      ▼
BROUILLON ──soumettre (100 %, campagne ouverte)──▶ SOUMISE UEP ──approuver──▶ SOUMISE MPCE ──grille « Validée »──▶ VALIDÉE
              │                                    ├─complément─▶ COMPLÉMENT UEP ─soumettre─▶ SOUMISE UEP
              │                                    └─rejeter────▶ REJETÉE UEP
              │                                  SOUMISE MPCE ─grille « À corriger »─▶ À CORRIGER ─soumettre─▶ SOUMISE MPCE (nouvelle grille)
VALIDÉE ──vote du budget (Chef de Service DIP → Directeur DIP)──▶ montants votés en vigueur
      ├─ voté = programmé (source par source) ─▶ verrouillée ─▶ DEMANDE DE DÉCAISSEMENT (même circuit, grille)
      └─ voté ≠ programmé ─▶ alerte + bouton « Ajuster » ─▶ version n+1 en brouillon ─▶ circuit complet
                                                         (à sa validation, la version précédente est ARCHIVÉE)
```

## Règles

**Contrôles bloquants** : ils sont codés dans la méthode `MANQUES` du type `T_PR_PROGRAMMATION`, préfixés par « ! », et appliqués à la soumission et à la validation.
- **Coût total** : programmations validées des autres exercices + cet exercice ≤ coût total du projet (dossier Banque de projets).
- **Durée** : l'exercice doit être compris dans la durée du projet. L'année 1 est le premier exercice programmé. Les mois du chronogramme au-delà de la fin du projet sont refusés.
- **Exercice** : une seule programmation par projet et par exercice. Les nouvelles versions (ajustement, rectification) remplacent la version validée.
- **Ajustement** : chaque source de financement doit être égale au montant voté en vigueur.
- **Suivi-évaluation** : l'approbation de la demande de décaissement de l'exercice N exige le bilan annuel de N-1 validé par la DSEIP (sauf au premier exercice ; contrôle ignoré si le module n'est pas installé). Mise à jour d'une base existante : `@00_mise_a_jour_suivi.sql`.
- **Décaissement** : aucune demande ne peut être créée, soumise ni validée sans programmation validée dont les montants sont égaux, source par source, aux montants votés en vigueur (`F_PR_CONFORME`).

**Après le vote** :
- Si les montants sont égaux, aucune modification n'est autorisée et la demande de décaissement peut être formulée.
- Sinon, une alerte s'affiche avec le bouton **Ajuster**.
- En cas de **budget rectificatif**, une nouvelle saisie du vote remplace la précédente, qui est archivée, et la comparaison est refaite.

**Campagnes** : le **Directeur de la DIP** ouvre une campagne (initiale ou rectificative) pour un exercice, avec une **date limite**. Un compte à rebours est affiché sur la liste, la fiche et le formulaire.
- Une **première soumission** exige une campagne ouverte.
- Après l'échéance, les **nouvelles soumissions sont bloquées**. Les programmations déjà en circuit continuent : resoumissions après correction et ajustements au budget voté.
- Pendant une **campagne rectificative**, le promoteur peut **demander une modification** de toute programmation validée, même sans écart avec le vote. La modification crée une nouvelle version et suit le circuit complet.
- Le Directeur peut prolonger, clore ou rouvrir une campagne.

**Versions** : une programmation validée ne se modifie jamais en place. Une nouvelle version est refusée si une autre version est en cours, ou si une demande de décaissement est en cours d'examen (soumise à l'UEP ou au MPCE).

**Montants votés** : ils sont saisis par source (Trésor public, AFC, Fonds propres, PetroCaribe, Bilatéral, Multilatéral, Privé / ONG) par le **Chef de Service DIP**, avec le **code PIP** et la référence de la loi de finances.
- Ils sont approuvés ou renvoyés par le **Directeur DIP**, avec séparation des tâches (sauf Admin).
- Ils sont visibles de l'UEP et du promoteur une fois approuvés.

**Demande de décaissement** :
- **une seule** par projet et par exercice (une demande rejetée par l'UEP n'est pas comptée) ;
- elle porte sur le **total programmé (= voté)**, par source ;
- la **lettre de demande signée** est obligatoire, les autres pièces justificatives sont facultatives ;
- les montants sont recalculés à la soumission à partir du vote en vigueur.

## Grilles d'analyse du MPCE

La grille suit la même configuration que le module Identification projet :
- Elle est générée à chaque arrivée au MPCE. Elle contient une copie de l'en-tête et de la brève description, et les grilles précédentes sont conservées.
- Chaque critère reçoit une réponse **Oui / Non**, avec un **commentaire obligatoire si Non**.
- La décision est **Validée** ou **À corriger**. Des recommandations sont obligatoires pour « À corriger ».
- Le circuit est **Analyste → Chef de Service → Directeur (« Vu et approuvé »)**. Une personne ne valide pas une grille qu'elle a rédigée ou validée (sauf Admin), et les renvois internes ne sont pas visibles du promoteur.
- La décision s'applique à l'approbation du Directeur. « À corriger » renvoie au promoteur, qui resoumet directement au MPCE.

| Grille | Critères |
|---|---|
| Programmation | Fusion de la grille PO V2.0 (16 critères) et de la grille FIOP 3e partie (12 critères), doublons regroupés : **25 critères** en 5 parties (description, activités et résultats, calendriers et finances, gestion et suivi, autres considérations) |
| Décaissement | **8 critères proposés** (conformité budgétaire, pièces justificatives, exécution), modifiables |

Les critères sont administrés dans **Critères des grilles** (rôles Admin et Gestionnaire système).

## Contenu du formulaire (prototype validé : `docs/prototype-formulaire.html`)

| Onglet | Contenu | Origine |
|---|---|---|
| 1. Identification | Projet (titre, tutelle, durée, coût repris du dossier), exercice et année du projet, code externe (bailleur), code PIP (saisi par la DIP au vote), responsable (nom, prénom, titre, téléphones, courriel ; pré-rempli depuis le profil), motif de la version | Guide PO, FIOP 1-4 |
| 2. Contexte et objectifs | Mise en contexte, progrès à ce jour (exigés dès l'année 2), obstacles, objectif général (repris), objectif de l'exercice | PO 2-3 |
| 3. Activités et résultats | **Activités du document définitif uniquement** (cochées), description, résultats, IOV, unité × quantité × coût unitaire ; part RN / RE calculée | PO 4, FIOP 45 |
| 4. Chronogramme | Gantt mensuel d'octobre à septembre | PO 5, FIOP 46 |
| 5. Calendrier financier | Coût de chaque activité par trimestre (dépense possible seulement aux trimestres actifs) | PO 5 |
| 6. Voies et moyens | Lignes par article de la nomenclature budgétaire et par activité, réparties sur les 7 sources | FIOP 47 |
| 7. Sources et calendrier | Prévision par source (calculée), calendriers trimestriels RN et RE par grande rubrique, rapprochement avec les activités | FIOP 44, 48-50 |
| 8. Gestion, suivi, risques | Rôles des parties prenantes du document définitif, comité de gestion, cadres de référence, méthodes et agents de suivi, hypothèses / risques | PO 6-8 |
| 9. Écarts et pièces jointes | Écarts avec le document définitif par activité (justification obligatoire s'il y en a), pièces jointes : organigramme et PPM obligatoires, bilan d'exécution dès l'année 2 (le bilan annuel validé dans le module Suivi-évaluation en tient lieu) ; 10 fichiers de 20 Mo au maximum | Grille PO, décret 2016 |

Le formulaire calcule les contrôles en direct. Les avertissements non bloquants (salaires au-delà de 20 %, cumul d'une activité au-delà de son coût prévu) sont laissés à l'appréciation de l'analyste.

## Base de données Oracle

Prérequis : modules Identification projet (v3) et Banque de projets (v2) installés dans le même schéma.
Il faut Oracle **19c ou plus récent**.

```
SQL> @Modules/Programmation/Database/00_installer.sql         -- scripts 01 à 07 + contrôle des objets invalides
SQL> @Modules/Programmation/Database/99_desinstaller.sql      -- suppression complète (données comprises)
SQL> @Modules/Programmation/Database/tests/test_circuit.sql   -- test de bout en bout (base de test ; ROLLBACK)
```

| Objet | Rôle |
|---|---|
| `T_PR_PROGRAMMATION` / `TB_PR_PROGRAMMATION` | Programmation. Les parties répétables sont des **tables imbriquées** (activités avec chronogramme et trimestres, voies et moyens avec répartition par source, calendrier RN / RE, rôles, agents, risques). Méthodes : `annee_projet`, `mois_disponibles`, `prevu_annee`, `cumul_valide`, `total`, `total_source`, `manques`, `progression`, `est_modifiable` |
| `T_PR_TRIM`, `T_PR_REPARTITION` | Montants des 4 trimestres et des 7 sources |
| `TB_PR_CAMPAGNE` | Campagnes (initiale ou rectificative, date limite) ; méthode `est_ouverte` |
| `TB_PR_VOTE` | Montants votés (brouillon → à approuver → en vigueur → archivé), code PIP |
| `TB_PR_DECAISSEMENT` | Demandes de décaissement ; méthodes `montant`, `manques` |
| `TB_PR_GRILLE`, `TB_PR_QUESTION` | Grilles (programmation et décaissement) et critères |
| `TB_PR_ANNEXE`, `TB_PR_HISTORIQUE` | Pièces jointes (BLOB) et historique |
| `F_PR_CONFORME`, `F_PR_VOTE_VIGUEUR` | Conformité vote / programmation, vote en vigueur |
| `PKG_PR_PROGRAMMATION` | **Seul point d'écriture** des programmations, versions, pièces jointes, grilles et décaissements. Les parties répétables sont reçues en JSON (`P_COLLECTIONS`). Les erreurs métier sont affichées telles quelles |
| `PKG_PR_BUDGET` | Campagnes, montants votés, critères des grilles |
| `V_PR_*` | Vues relationnelles lues par EF Core. `V_PR_PROJET` liste les projets inscrits ; la nomenclature est `V_BP_RUBRIQUE` |

## Code

```
Programmation.Application     Domaine (programmation, projet, grille, campagne, vote, décaissement), règles d'accès,
                              contrats, ProgrammationSaisie (JSON du formulaire)
Programmation.Infrastructure  DbContext EF Core sur les vues (lecture) + appels ODP.NET aux packages (écriture)
Programmation.Web             Bibliothèque Razor : Area « Programmation » (Programmations, Decaissements, Grilles,
                              Budget [campagnes, montants votés], Referentiels)
```

Le module est branché dans le Starter (`AddApplicationPart` + `AddProgrammation(...)`). Il utilise les rôles existants :

| Rôle | Droits |
|---|---|
| Promoteur (utilisateur connecté) | Programme ses projets inscrits, ajuste, demande une modification (campagne rectificative), formule la demande de décaissement |
| `UEP` | Examine les programmations et les demandes **de son ministère** |
| `DIP` | Consulte |
| `DIP_ANALYSTE` | Remplit les grilles |
| `DIP_CHEF_SERVICE` | Valide les grilles ; **saisit les montants votés et le code PIP** |
| `DIP_DIRECTEUR` | Approuve les grilles ; **approuve les montants votés** ; **ouvre, prolonge et clôt les campagnes** |
| `Admin` | Tout |
