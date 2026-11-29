-- =============================================================================
-- SIIP - Module "Banque de projets"
-- 01_types.sql : types objet Oracle (spécifications)
--
-- Dossier de projet = fusion de la FIOP (Fiche d'Identité et d'Opérations de Projet)
-- et du Document définitif de projet (Guide DIP). Il est ouvert sur un projet dont les
-- études de projet ont été validées dans le module Identification projet, puis suit le
-- même circuit : promoteur -> UEP -> MPCE (grille : Analyste -> Chef de Service -> Directeur).
-- La validation finale inscrit le projet à la Banque de projets (date d'inscription).
--
-- Prérequis : module Identification projet installé (TB_IP_FICHE, TB_IP_ETUDE, TB_IP_LIEU).
-- Ordre : 01_types -> 02_tables -> 03_types_corps -> 04_vues -> 05_package
--         -> 06_package_referentiel -> 07_donnees
-- =============================================================================

-- Montants des années 1 à 10 (gourdes)
CREATE OR REPLACE TYPE t_bp_montants AS OBJECT (
    a1 NUMBER(15,2), a2 NUMBER(15,2), a3 NUMBER(15,2), a4 NUMBER(15,2), a5 NUMBER(15,2),
    a6 NUMBER(15,2), a7 NUMBER(15,2), a8 NUMBER(15,2), a9 NUMBER(15,2), a10 NUMBER(15,2),

    MEMBER FUNCTION total RETURN NUMBER,
    MEMBER FUNCTION annee (p_annee IN NUMBER) RETURN NUMBER,
    -- Dernière année portant un montant non nul (0 si aucun)
    MEMBER FUNCTION derniere_annee RETURN NUMBER
);
/

-- 1.7 Objectif spécifique
CREATE OR REPLACE TYPE t_bp_objectif AS OBJECT (
    ordre NUMBER(3),
    texte VARCHAR2(4000)
);
/
CREATE OR REPLACE TYPE t_bp_objectif_tab AS TABLE OF t_bp_objectif;
/

-- 1.8 Effet attendu et son indicateur de résultat (FIOP 25-26)
CREATE OR REPLACE TYPE t_bp_effet AS OBJECT (
    ordre      NUMBER(3),
    effet      VARCHAR2(4000),
    indicateur VARCHAR2(4000)
);
/
CREATE OR REPLACE TYPE t_bp_effet_tab AS TABLE OF t_bp_effet;
/

-- 1.9 Extrant (FIOP 27)
CREATE OR REPLACE TYPE t_bp_extrant AS OBJECT (
    ordre      NUMBER(3),
    extrant    VARCHAR2(1000),
    indicateur VARCHAR2(1000),
    unite      VARCHAR2(100),
    cible      VARCHAR2(100)
);
/
CREATE OR REPLACE TYPE t_bp_extrant_tab AS TABLE OF t_bp_extrant;
/

-- 1.10 Population visée (FIOP 11) : bénéficiaires directs / indirects
CREATE OR REPLACE TYPE t_bp_population AS OBJECT (
    garcons_directs   NUMBER(10), garcons_indirects NUMBER(10),
    filles_directs    NUMBER(10), filles_indirects  NUMBER(10),
    hommes_directs    NUMBER(10), hommes_indirects  NUMBER(10),
    femmes_directs    NUMBER(10), femmes_indirects  NUMBER(10),

    MEMBER FUNCTION total_directs   RETURN NUMBER,
    MEMBER FUNCTION total_indirects RETURN NUMBER
);
/

-- 1.12 Site du projet (référentiel géographique TB_IP_LIEU)
CREATE OR REPLACE TYPE t_bp_site AS OBJECT (
    ordre             NUMBER(3),
    id_departement    NUMBER(6),
    id_arrondissement NUMBER(6),
    id_commune        NUMBER(6),
    id_section        NUMBER(6),
    localite          VARCHAR2(200)
);
/
CREATE OR REPLACE TYPE t_bp_site_tab AS TABLE OF t_bp_site;
/

-- 1.15 Emplois créés (pendant l'exécution / post-projet)
CREATE OR REPLACE TYPE t_bp_emploi AS OBJECT (
    ordre        NUMBER(3),
    type_emploi  VARCHAR2(200),
    description  VARCHAR2(1000),
    periode      VARCHAR2(12),     -- EXECUTION | POST_PROJET
    hommes       NUMBER(8),
    femmes       NUMBER(8),
    localisation VARCHAR2(200)
);
/
CREATE OR REPLACE TYPE t_bp_emploi_tab AS TABLE OF t_bp_emploi;
/

-- 3.1 Activité ; ANNEES = années du chronogramme au format JSON, ex. [1,2]
CREATE OR REPLACE TYPE t_bp_activite AS OBJECT (
    ordre         NUMBER(3),
    titre         VARCHAR2(500),
    description   VARCHAR2(4000),
    resultats     VARCHAR2(4000),
    unite         VARCHAR2(100),
    quantite      NUMBER(15,2),
    cout_unitaire NUMBER(15,2),
    annees        VARCHAR2(100)
);
/
CREATE OR REPLACE TYPE t_bp_activite_tab AS TABLE OF t_bp_activite;
/

-- 4.1 Coût d'une activité pour une rubrique budgétaire
CREATE OR REPLACE TYPE t_bp_cout AS OBJECT (
    no_activite NUMBER(3),         -- ORDRE de l'activité
    ordre       NUMBER(3),
    rubrique    VARCHAR2(10),      -- TB_BP_RUBRIQUE.CODE (niveau détail)
    montants    t_bp_montants
);
/
CREATE OR REPLACE TYPE t_bp_cout_tab AS TABLE OF t_bp_cout;
/

-- 4.3 Coûts récurrents (par grande rubrique) et 4.5 budget par phases
CREATE OR REPLACE TYPE t_bp_recurrent AS OBJECT (
    groupe   VARCHAR2(10),         -- TB_BP_RUBRIQUE.CODE (niveau groupe)
    montants t_bp_montants
);
/
CREATE OR REPLACE TYPE t_bp_recurrent_tab AS TABLE OF t_bp_recurrent;
/
CREATE OR REPLACE TYPE t_bp_phase AS OBJECT (
    groupe        VARCHAR2(10),
    elaboration   NUMBER(15,2),
    planification NUMBER(15,2),
    evaluation    NUMBER(15,2)     -- la phase Exécution est calculée à partir de 4.1
);
/
CREATE OR REPLACE TYPE t_bp_phase_tab AS TABLE OF t_bp_phase;
/

-- 4.4 Source de financement (FIOP 29)
CREATE OR REPLACE TYPE t_bp_source AS OBJECT (
    ordre            NUMBER(3),
    categorie        VARCHAR2(2),     -- RN | RE
    source_fin       VARCHAR2(50),
    bailleur         VARCHAR2(300),
    type_financement VARCHAR2(20),    -- PUBLIC | DON | PRET | ONG_PRIVE
    montants         t_bp_montants
);
/
CREATE OR REPLACE TYPE t_bp_source_tab AS TABLE OF t_bp_source;
/

-- 5.1 Partie prenante (FIOP 13 à 19)
CREATE OR REPLACE TYPE t_bp_partie AS OBJECT (
    ordre             NUMBER(3),
    role_partie       VARCHAR2(30),   -- TUTELLE | SUPERVISION | EXECUTION | BAILLEUR | AGENCE | AUTRE
    nom               VARCHAR2(300),
    description_role  VARCHAR2(1000),
    type_organisation VARCHAR2(20),   -- ENTITE_PUBLIQUE | ONG | FIRME | AUTRES
    portee            VARCHAR2(15),   -- LOCALE | INTERNATIONALE
    contact_nom       VARCHAR2(200),
    contact_titre     VARCHAR2(200),
    adresse           VARCHAR2(300),
    telephone         VARCHAR2(50),
    site_web          VARCHAR2(200),
    courriel          VARCHAR2(150)
);
/
CREATE OR REPLACE TYPE t_bp_partie_tab AS TABLE OF t_bp_partie;
/

-- 5.4 Ligne du cadre logique (le résumé narratif est repris des parties 1 et 4)
CREATE OR REPLACE TYPE t_bp_cadre AS OBJECT (
    niveau              VARCHAR2(2),  -- OG | OS | EX | IN
    indicateurs         VARCHAR2(4000),
    moyens_verification VARCHAR2(4000),
    hypotheses          VARCHAR2(4000)
);
/
CREATE OR REPLACE TYPE t_bp_cadre_tab AS TABLE OF t_bp_cadre;
/

-- 6.3 Marché du plan d'appel d'offres
CREATE OR REPLACE TYPE t_bp_marche AS OBJECT (
    ordre            NUMBER(3),
    objet            VARCHAR2(500),
    nature           VARCHAR2(20),    -- TRAVAUX | BIENS | SERVICES | CONSULTANTS
    mode_passation   VARCHAR2(30),
    montant          NUMBER(15,2),
    no_activite      NUMBER(3),
    date_lancement   DATE,
    date_attribution DATE
);
/
CREATE OR REPLACE TYPE t_bp_marche_tab AS TABLE OF t_bp_marche;
/

-- Dossier de projet
CREATE OR REPLACE TYPE t_bp_dossier AS OBJECT (
    id_dossier            NUMBER(10),
    code_dossier          VARCHAR2(20),
    id_fiche              NUMBER(10),     -- projet validé (module Identification projet)
    statut                VARCHAR2(20),
    promoteur_id          VARCHAR2(450),  -- responsable du projet = utilisateur créateur
    promoteur_nom         VARCHAR2(200),
    ministere             VARCHAR2(200),  -- ministère du promoteur (UEP compétente)

    -- Partie 1
    id_grand_chantier     NUMBER(10),     -- 1.2 PSDH (TB_BP_REFERENTIEL)
    id_programme_psdh     NUMBER(10),
    id_sous_programme_psdh NUMBER(10),
    cible_prioritaire     VARCHAR2(3),    -- OUI | NON
    id_programme_budg     NUMBER(10),     -- 1.3 budgétisation programmatique
    id_sous_programme_budg NUMBER(10),
    historique            CLOB,           -- 1.4
    justification         CLOB,           -- 1.5
    objectif_general      CLOB,           -- 1.6
    objectifs             t_bp_objectif_tab,
    effets                t_bp_effet_tab,
    extrants              t_bp_extrant_tab,
    population            t_bp_population,
    population_description CLOB,
    groupes_vulnerables   CLOB,
    echelon               VARCHAR2(30),   -- 1.11
    type_localisation     VARCHAR2(10),   -- 1.12 GEO | INTANGIBLE
    gps                   VARCHAR2(100),
    sites                 t_bp_site_tab,
    duree_mois            NUMBER(4),      -- 1.13
    emplois               t_bp_emploi_tab,
    biens_services_locaux CLOB,           -- 1.15
    benefices_indirects   CLOB,
    genre                 CLOB,           -- 1.16

    -- Parties 3 et 4
    activites             t_bp_activite_tab,
    couts                 t_bp_cout_tab,
    recurrents            t_bp_recurrent_tab,
    aucun_recurrent       NUMBER(1),
    phases                t_bp_phase_tab,
    sources               t_bp_source_tab,

    -- Partie 5
    parties               t_bp_partie_tab,
    structure_execution   CLOB,
    structure_post_projet CLOB,
    cadre                 t_bp_cadre_tab,

    -- Partie 6 et conclusion
    accords_prealables    VARCHAR2(3),    -- OUI | NON
    lois_decrets          CLOB,
    aspects_juridiques    CLOB,
    marches               t_bp_marche_tab,
    aucun_marche          NUMBER(1),
    conclusion_rappel     CLOB,
    conclusion_motifs     CLOB,

    -- Suivi
    date_creation         DATE,
    date_modification     DATE,
    date_soumission       DATE,
    date_inscription      DATE,           -- validation par la DIP (inscription à la Banque)

    -- Coûts
    MEMBER FUNCTION cout_total      RETURN NUMBER,
    MEMBER FUNCTION cout_activite (p_no IN NUMBER) RETURN NUMBER,
    MEMBER FUNCTION financement_total RETURN NUMBER,
    MEMBER FUNCTION recurrent_total RETURN NUMBER,
    MEMBER FUNCTION nb_annees       RETURN NUMBER,
    -- Éléments manquants pour la soumission : « n:libellé|n:libellé » (n = étape 1 à 6), NULL si complet
    MEMBER FUNCTION manques         RETURN VARCHAR2,
    MEMBER FUNCTION etape_complete (p_etape IN NUMBER) RETURN NUMBER,
    MEMBER FUNCTION progression     RETURN NUMBER,   -- 0..100
    MEMBER FUNCTION est_modifiable  RETURN NUMBER
);
/

-- Annexes du dossier (cartes, organigrammes, calendrier de remboursement…)
CREATE OR REPLACE TYPE t_bp_annexe AS OBJECT (
    id_annexe   NUMBER(10),
    id_dossier  NUMBER(10),
    categorie   VARCHAR2(20),   -- voir CK_BP_ANNEXE_CAT (études, plans et devis, photos, conventions, cartes…)
    nom_fichier VARCHAR2(255),
    type_mime   VARCHAR2(100),
    taille      NUMBER(12),
    contenu     BLOB,
    description VARCHAR2(300),
    date_ajout  DATE,
    ajoute_par  VARCHAR2(200)
);
/

-- Historique des transitions du dossier et de ses grilles
CREATE OR REPLACE TYPE t_bp_historique AS OBJECT (
    id_historique  NUMBER(10),
    id_dossier     NUMBER(10),
    action         VARCHAR2(40),
    ancien_statut  VARCHAR2(20),
    nouveau_statut VARCHAR2(20),
    commentaire    VARCHAR2(4000),
    acteur_id      VARCHAR2(450),
    acteur_nom     VARCHAR2(200),
    date_action    DATE
);
/

-- Référentiels gérés par l'administrateur : PSDH et budgétisation programmatique
CREATE OR REPLACE TYPE t_bp_referentiel AS OBJECT (
    id_referentiel NUMBER(10),
    domaine        VARCHAR2(10),    -- PSDH | BUDGET
    niveau         VARCHAR2(20),    -- PSDH : GRAND_CHANTIER > PROGRAMME > SOUS_PROGRAMME ; BUDGET : PROGRAMME > SOUS_PROGRAMME
    code           VARCHAR2(30),
    libelle        VARCHAR2(500),
    id_parent      NUMBER(10),
    ministere      VARCHAR2(200),   -- BUDGET / PROGRAMME : ministère concerné (NULL = tous)
    ordre          NUMBER(5),
    actif          NUMBER(1)
);
/

-- Nomenclature budgétaire (FIOP 34 + deux postes du Guide DIP)
CREATE OR REPLACE TYPE t_bp_rubrique AS OBJECT (
    code       VARCHAR2(10),
    libelle    VARCHAR2(200),
    groupe     VARCHAR2(10),    -- code du groupe (NULL pour un groupe)
    ordre      NUMBER(5),
    source_doc VARCHAR2(4),     -- FIOP | DIP
    actif      NUMBER(1)
);
/

-- Grille d'analyse du dossier (MPCE)
CREATE OR REPLACE TYPE t_bp_question AS OBJECT (
    numero  NUMBER(3),
    partie  VARCHAR2(60),
    libelle VARCHAR2(400),
    actif   NUMBER(1)
);
/
CREATE OR REPLACE TYPE t_bp_reponse AS OBJECT (
    numero      NUMBER(3),
    partie      VARCHAR2(60),
    question    VARCHAR2(400),
    reponse     VARCHAR2(3),      -- OUI | NON | NULL
    commentaire VARCHAR2(2000)
);
/
CREATE OR REPLACE TYPE t_bp_reponse_tab AS TABLE OF t_bp_reponse;
/

CREATE OR REPLACE TYPE t_bp_grille AS OBJECT (
    id_grille             NUMBER(10),
    id_dossier            NUMBER(10),
    numero                NUMBER(3),
    statut                VARCHAR2(20),   -- EN_ANALYSE | AU_CHEF_SERVICE | AU_DIRECTEUR | APPROUVEE
    date_soumission_uep   DATE,
    date_reception_dip    DATE,
    reponses              t_bp_reponse_tab,
    commentaires_generaux CLOB,
    decision              VARCHAR2(12),   -- ACCEPTE | A_REVISER | REJETE
    recommandations       CLOB,
    analyste_id           VARCHAR2(450),
    analyste_nom          VARCHAR2(200),
    date_analyste         DATE,
    chef_id               VARCHAR2(450),
    chef_nom              VARCHAR2(200),
    date_chef             DATE,
    directeur_id          VARCHAR2(450),
    directeur_nom         VARCHAR2(200),
    date_directeur        DATE,
    date_creation         DATE,
    date_modification     DATE,

    -- v2 : en-tête et « Brève description du projet » du modèle DIP, COPIÉS du dossier
    -- à l'arrivée au MPCE (la grille reste conforme à la version analysée)
    ministere             VARCHAR2(300),
    titre_projet          VARCHAR2(500),
    code_projet           VARCHAR2(60),
    localisation          VARCHAR2(20),   -- NATIONALE | DEPARTEMENTALE | INTANGIBLE
    departements          VARCHAR2(1000), -- départements concernés
    departement           VARCHAR2(150),
    arrondissement        VARCHAR2(150),
    commune               VARCHAR2(150),
    section_communale     VARCHAR2(150),
    localite              VARCHAR2(200),
    milieu                VARCHAR2(20),
    echelon               VARCHAR2(30),
    objectif_general      CLOB,
    objectifs_specifiques CLOB,
    activites             CLOB,
    duree                 VARCHAR2(100),
    cout_total            NUMBER(17,2),
    sources_financement   CLOB,
    resultats_prevus      CLOB,
    realisations          CLOB,
    commentaires_description CLOB,

    MEMBER FUNCTION anomalie RETURN VARCHAR2,
    MEMBER FUNCTION nb_non   RETURN NUMBER
);
/
