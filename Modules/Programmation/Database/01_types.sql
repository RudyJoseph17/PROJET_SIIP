-- =============================================================================
-- SIIP - Module "Programmation"
-- 01_types.sql : types objet Oracle (spécifications)
--
-- Programmation annuelle = fusion du Plan d'opération (Guide DIP) et de la 3e partie de la FIOP
-- (tranche annuelle). Elle est ouverte sur un projet inscrit à la Banque de projets, pour un
-- exercice fiscal (1er octobre - 30 septembre, noté « 2026-2027 »), et suit le même circuit que
-- les modules Identification projet et Banque de projets :
--   promoteur -> UEP -> MPCE (grille : Analyste -> Chef de Service -> Directeur).
-- Après le vote du budget, les montants votés (Chef de Service DIP -> Directeur DIP) sont comparés
-- aux montants programmés, source par source ; s'ils sont égaux, une demande de décaissement peut
-- être formulée (même circuit, avec grille) ; sinon la programmation doit être ajustée.
--
-- Prérequis : modules Identification projet (v3) et Banque de projets (v2) installés.
-- Ordre : 01_types -> 02_tables -> 03_types_corps -> 04_vues -> 05_package
--         -> 06_package_budget -> 07_donnees
-- =============================================================================

-- Montants des 4 trimestres de l'exercice (T1 = oct.-déc., T2 = janv.-mars, T3 = avr.-juin, T4 = juil.-sept.)
CREATE OR REPLACE TYPE t_pr_trim AS OBJECT (
    t1 NUMBER(15,2), t2 NUMBER(15,2), t3 NUMBER(15,2), t4 NUMBER(15,2),

    MEMBER FUNCTION total RETURN NUMBER,
    MEMBER FUNCTION trimestre (p_t IN NUMBER) RETURN NUMBER
);
/

-- Répartition d'un montant entre les 7 sources de financement de la FIOP
--   RN : TP Trésor public, AFC, FP Fonds propres ; RE : PC PetroCaribe, BI Bilatéral, MU Multilatéral, PR Privé / ONG
CREATE OR REPLACE TYPE t_pr_repartition AS OBJECT (
    tp NUMBER(15,2), afc NUMBER(15,2), fp NUMBER(15,2),
    pc NUMBER(15,2), bi NUMBER(15,2), mu NUMBER(15,2), pr NUMBER(15,2),

    MEMBER FUNCTION total    RETURN NUMBER,
    MEMBER FUNCTION total_rn RETURN NUMBER,
    MEMBER FUNCTION total_re RETURN NUMBER,
    MEMBER FUNCTION source (p_code IN VARCHAR2) RETURN NUMBER   -- TP | AFC | FP | PC | BI | MU | PR
);
/

-- PO 4 / FIOP 45-46 : activité du document définitif programmée sur l'exercice
--   NO_ACTIVITE = ORDRE de l'activité dans le dossier Banque de projets
--   MOIS = chronogramme, 12 caractères 0/1 d'octobre à septembre
CREATE OR REPLACE TYPE t_pr_activite AS OBJECT (
    no_activite   NUMBER(3),
    description   VARCHAR2(4000),
    resultats     VARCHAR2(4000),
    indicateur    VARCHAR2(4000),
    unite         VARCHAR2(100),
    quantite      NUMBER(15,2),
    cout_unitaire NUMBER(15,2),
    mois          VARCHAR2(12),
    trimestres    t_pr_trim,      -- calendrier financier de l'activité

    MEMBER FUNCTION cout RETURN NUMBER,
    MEMBER FUNCTION mois_actif (p_mois IN NUMBER) RETURN NUMBER,        -- 1..12
    MEMBER FUNCTION trimestre_actif (p_t IN NUMBER) RETURN NUMBER,      -- 1..4
    MEMBER FUNCTION nb_mois RETURN NUMBER,
    MEMBER FUNCTION dernier_mois RETURN NUMBER
);
/
CREATE OR REPLACE TYPE t_pr_activite_tab AS TABLE OF t_pr_activite;
/

-- FIOP 47 : voies et moyens (une ligne par article budgétaire et par activité)
CREATE OR REPLACE TYPE t_pr_moyen AS OBJECT (
    ordre         NUMBER(3),
    rubrique      VARCHAR2(10),   -- TB_BP_RUBRIQUE.CODE (niveau détail)
    detail        VARCHAR2(500),
    no_activite   NUMBER(3),
    unite         VARCHAR2(100),
    quantite      NUMBER(15,2),
    cout_unitaire NUMBER(15,2),
    repartition   t_pr_repartition,

    MEMBER FUNCTION total RETURN NUMBER
);
/
CREATE OR REPLACE TYPE t_pr_moyen_tab AS TABLE OF t_pr_moyen;
/

-- FIOP 48-49 : calendrier d'utilisation des ressources (RN / RE) par grande rubrique et par trimestre
CREATE OR REPLACE TYPE t_pr_calendrier AS OBJECT (
    categorie VARCHAR2(2),          -- RN | RE
    groupe    VARCHAR2(10),         -- TB_BP_RUBRIQUE.CODE (niveau groupe)
    montants  t_pr_trim
);
/
CREATE OR REPLACE TYPE t_pr_calendrier_tab AS TABLE OF t_pr_calendrier;
/

-- PO 6 : rôle et responsabilités d'une partie prenante du document définitif pour l'exercice
CREATE OR REPLACE TYPE t_pr_role AS OBJECT (
    ordre            NUMBER(3),     -- ORDRE de la partie prenante dans le dossier Banque de projets
    responsabilites  VARCHAR2(2000)
);
/
CREATE OR REPLACE TYPE t_pr_role_tab AS TABLE OF t_pr_role;
/

-- PO 7 : agents de suivi, vérificateurs, membres de l'équipe, comités
CREATE OR REPLACE TYPE t_pr_agent AS OBJECT (
    ordre      NUMBER(3),
    nom        VARCHAR2(300),
    fonction   VARCHAR2(500),
    type_agent VARCHAR2(20)         -- AGENT_SUIVI | VERIFICATEUR | MEMBRE_EQUIPE | COMITE | AUTRE
);
/
CREATE OR REPLACE TYPE t_pr_agent_tab AS TABLE OF t_pr_agent;
/

-- PO 8 : hypothèses / risques
CREATE OR REPLACE TYPE t_pr_risque AS OBJECT (
    ordre       NUMBER(3),
    description VARCHAR2(2000),
    nature      VARCHAR2(20),       -- LEGAL | INSTITUTIONNEL | POLITIQUE | SOCIAL | ECONOMIQUE | TECHNOLOGIQUE | ENVIRONNEMENTAL
    strategie   VARCHAR2(2000)
);
/
CREATE OR REPLACE TYPE t_pr_risque_tab AS TABLE OF t_pr_risque;
/

-- Programmation annuelle d'un projet inscrit (une version par ajustement ou rectification)
CREATE OR REPLACE TYPE t_pr_programmation AS OBJECT (
    id_programmation      NUMBER(10),
    code_programmation    VARCHAR2(20),
    id_dossier            NUMBER(10),     -- dossier inscrit à la Banque de projets (TB_BP_DOSSIER)
    exercice              VARCHAR2(9),    -- « 2026-2027 »
    num_version           NUMBER(3),
    type_version          VARCHAR2(15),   -- INITIALE | AJUSTEMENT (budget voté différent) | RECTIFICATIVE (campagne)
    id_version_precedente NUMBER(10),
    motif_version         CLOB,
    statut                VARCHAR2(20),
    promoteur_id          VARCHAR2(450),
    promoteur_nom         VARCHAR2(200),
    ministere             VARCHAR2(200),
    code_externe          VARCHAR2(60),   -- code du bailleur (FIOP 3)

    -- Identification du porteur (Guide PO)
    resp_nom              VARCHAR2(100),
    resp_prenom           VARCHAR2(100),
    resp_titre            VARCHAR2(200),
    resp_tel_bureau       VARCHAR2(50),
    resp_cellulaire       VARCHAR2(50),
    resp_courriel         VARCHAR2(150),

    -- PO 2 et 3
    contexte              CLOB,
    progres               CLOB,
    obstacles             CLOB,
    objectif_exercice     CLOB,

    -- PO 4-5, FIOP 44 à 50
    activites             t_pr_activite_tab,
    moyens                t_pr_moyen_tab,
    calendrier            t_pr_calendrier_tab,

    -- PO 6 à 8
    roles                 t_pr_role_tab,
    comite                CLOB,
    cadres_reference      CLOB,
    methodes_suivi        CLOB,
    agents                t_pr_agent_tab,
    risques               t_pr_risque_tab,

    -- Écarts avec le document définitif (grille PO, autres considérations)
    justification_ecart   CLOB,

    date_creation         DATE,
    date_modification     DATE,
    date_soumission       DATE,
    date_validation       DATE,
    date_archivage        DATE,

    -- Projet (dossier Banque de projets)
    MEMBER FUNCTION duree_projet     RETURN NUMBER,   -- mois
    MEMBER FUNCTION cout_projet      RETURN NUMBER,
    MEMBER FUNCTION nb_exercices     RETURN NUMBER,
    MEMBER FUNCTION premier_exercice RETURN VARCHAR2, -- exercice de la 1re programmation du projet
    MEMBER FUNCTION annee_projet     RETURN NUMBER,   -- 1 = premier exercice programmé
    MEMBER FUNCTION mois_disponibles RETURN NUMBER,   -- 0..12 : mois de l'exercice compris dans la durée
    MEMBER FUNCTION prevu_annee      RETURN NUMBER,   -- coût prévu au document définitif pour cette année
    MEMBER FUNCTION prevu_activite (p_no IN NUMBER) RETURN NUMBER,
    MEMBER FUNCTION cumul_valide     RETURN NUMBER,   -- programmations validées des AUTRES exercices
    MEMBER FUNCTION cumul_activite (p_no IN NUMBER) RETURN NUMBER,

    -- Montants
    MEMBER FUNCTION total            RETURN NUMBER,   -- coût de la tranche annuelle (activités)
    MEMBER FUNCTION total_source (p_code IN VARCHAR2) RETURN NUMBER,
    MEMBER FUNCTION total_rn         RETURN NUMBER,
    MEMBER FUNCTION total_re         RETURN NUMBER,
    MEMBER FUNCTION total_salaires   RETURN NUMBER,   -- grande rubrique 1

    -- Contrôles : « n:libellé|n:!libellé » (n = étape 1 à 9 ; « ! » = contrôle bloquant), NULL si complet
    MEMBER FUNCTION manques          RETURN VARCHAR2,
    MEMBER FUNCTION etape_complete (p_etape IN NUMBER) RETURN NUMBER,
    MEMBER FUNCTION progression      RETURN NUMBER,
    MEMBER FUNCTION est_modifiable   RETURN NUMBER
);
/

-- Pièces jointes d'une programmation ou d'une demande de décaissement
CREATE OR REPLACE TYPE t_pr_annexe AS OBJECT (
    id_annexe        NUMBER(10),
    id_programmation NUMBER(10),
    id_decaissement  NUMBER(10),
    categorie        VARCHAR2(20),   -- BILAN | ORGANIGRAMME | PPM | TDR | LETTRE | AUTRE
    nom_fichier      VARCHAR2(255),
    type_mime        VARCHAR2(100),
    taille           NUMBER(12),
    contenu          BLOB,
    description      VARCHAR2(300),
    date_ajout       DATE,
    ajoute_par       VARCHAR2(200)
);
/

-- Historique (programmation, décaissement, vote)
CREATE OR REPLACE TYPE t_pr_historique AS OBJECT (
    id_historique    NUMBER(10),
    id_programmation NUMBER(10),
    id_decaissement  NUMBER(10),
    action           VARCHAR2(40),
    ancien_statut    VARCHAR2(20),
    nouveau_statut   VARCHAR2(20),
    commentaire      VARCHAR2(4000),
    acteur_id        VARCHAR2(450),
    acteur_nom       VARCHAR2(200),
    date_action      DATE
);
/

-- Campagne de programmation ouverte par le Directeur de la DIP (date limite, compte à rebours)
CREATE OR REPLACE TYPE t_pr_campagne AS OBJECT (
    id_campagne     NUMBER(10),
    exercice        VARCHAR2(9),
    type_campagne   VARCHAR2(15),   -- INITIALE | RECTIFICATIVE
    numero          NUMBER(3),
    libelle         VARCHAR2(300),
    date_ouverture  DATE,
    date_limite     DATE,
    statut          VARCHAR2(10),   -- OUVERTE | CLOSE
    ouverte_par_id  VARCHAR2(450),
    ouverte_par     VARCHAR2(200),
    date_cloture    DATE,

    MEMBER FUNCTION est_ouverte RETURN NUMBER   -- OUVERTE et date limite non dépassée
);
/

-- Montants votés d'un projet pour un exercice (loi de finances initiale ou rectificative)
CREATE OR REPLACE TYPE t_pr_vote AS OBJECT (
    id_vote          NUMBER(10),
    id_dossier       NUMBER(10),
    exercice         VARCHAR2(9),
    numero           NUMBER(3),
    type_loi         VARCHAR2(15),   -- INITIALE | RECTIFICATIVE
    reference_loi    VARCHAR2(300),
    code_pip         VARCHAR2(60),   -- code interne PIP, saisi par la DIP au vote
    montants         t_pr_repartition,
    statut           VARCHAR2(12),   -- BROUILLON | A_APPROUVER | APPROUVE (en vigueur) | ARCHIVE
    commentaire      VARCHAR2(2000), -- dernier renvoi du Directeur
    saisi_par_id     VARCHAR2(450),
    saisi_par        VARCHAR2(200),
    date_saisie      DATE,
    approuve_par_id  VARCHAR2(450),
    approuve_par     VARCHAR2(200),
    date_approbation DATE,
    date_archivage   DATE
);
/

-- Demande de décaissement : une par projet et par exercice, sur le total programmé (= voté)
CREATE OR REPLACE TYPE t_pr_decaissement AS OBJECT (
    id_decaissement   NUMBER(10),
    code_decaissement VARCHAR2(20),
    id_programmation  NUMBER(10),   -- programmation validée
    id_vote           NUMBER(10),   -- vote en vigueur à la création
    id_dossier        NUMBER(10),
    exercice          VARCHAR2(9),
    montants          t_pr_repartition,
    statut            VARCHAR2(20),
    promoteur_id      VARCHAR2(450),
    promoteur_nom     VARCHAR2(200),
    ministere         VARCHAR2(200),
    date_creation     DATE,
    date_modification DATE,
    date_soumission   DATE,
    date_validation   DATE,

    MEMBER FUNCTION montant   RETURN NUMBER,
    MEMBER FUNCTION manques   RETURN VARCHAR2,
    MEMBER FUNCTION est_modifiable RETURN NUMBER
);
/

-- Grille d'analyse du MPCE (même configuration que le module Identification projet)
CREATE OR REPLACE TYPE t_pr_question AS OBJECT (
    domaine VARCHAR2(15),            -- PROGRAMMATION | DECAISSEMENT
    numero  NUMBER(3),
    partie  VARCHAR2(80),
    libelle VARCHAR2(500),
    origine VARCHAR2(60),            -- origine du critère (PO, FIOP n…)
    actif   NUMBER(1)
);
/
CREATE OR REPLACE TYPE t_pr_reponse AS OBJECT (
    numero      NUMBER(3),
    partie      VARCHAR2(80),
    question    VARCHAR2(500),
    reponse     VARCHAR2(3),         -- OUI | NON | NULL
    commentaire VARCHAR2(2000)
);
/
CREATE OR REPLACE TYPE t_pr_reponse_tab AS TABLE OF t_pr_reponse;
/

CREATE OR REPLACE TYPE t_pr_grille AS OBJECT (
    id_grille             NUMBER(10),
    domaine               VARCHAR2(15),    -- PROGRAMMATION | DECAISSEMENT
    id_programmation      NUMBER(10),
    id_decaissement       NUMBER(10),
    numero                NUMBER(3),
    statut                VARCHAR2(20),    -- EN_ANALYSE | AU_CHEF_SERVICE | AU_DIRECTEUR | APPROUVEE
    date_soumission_uep   DATE,
    date_reception_dip    DATE,
    reponses              t_pr_reponse_tab,
    commentaires_description CLOB,
    commentaires_generaux CLOB,
    decision              VARCHAR2(12),    -- VALIDEE | A_CORRIGER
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

    -- En-tête et brève description COPIÉS à l'arrivée au MPCE
    ministere             VARCHAR2(300),
    titre_projet          VARCHAR2(500),
    code_projet           VARCHAR2(200),
    exercice              VARCHAR2(9),
    annee_projet          VARCHAR2(30),
    objectif_general      CLOB,
    objectif_exercice     CLOB,
    activites             CLOB,
    duree                 VARCHAR2(100),
    cout_total            NUMBER(17,2),
    sources_financement   CLOB,
    montant_exercice      NUMBER(17,2),
    montant_cumule        NUMBER(17,2),   -- programmations validées des autres exercices
    resultats_prevus      CLOB,
    documents_annexes     CLOB,

    MEMBER FUNCTION anomalie RETURN VARCHAR2,
    MEMBER FUNCTION nb_non   RETURN NUMBER
);
/
