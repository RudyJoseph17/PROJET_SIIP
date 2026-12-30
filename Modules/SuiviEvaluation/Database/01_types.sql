-- =============================================================================
-- SIIP - Module "Suivi-évaluation"
-- 01_types.sql : types objet Oracle (spécifications)
--
-- Suivi de l'exécution des projets dont une programmation est validée (module Programmation) :
--   - date de démarrage effective (saisie par le promoteur, validée par l'UEP ; ensuite seul l'Admin la modifie) ;
--   - autorisations de paiement et dépenses, par exercice voté (montants votés approuvés), validées par l'UEP
--     seule (aucune analyse de la DIP). Une autorisation validée vaut décaissement ;
--   - rapports trimestriels (Guide 7) et bilans annuels (Guide 8) : promoteur -> UEP -> DSEIP
--     (grille « Rapport de suivi et d'analyse » : Analyste DSEIP -> Chef de Service SESPIP -> Directeur DSEIP).
--
-- Sources de financement (mêmes codes que le module Programmation) :
--   RN : TP Trésor public, AFC, FP Fonds propres ; RE : PC PetroCaribe, BI Bilatéral, MU Multilatéral, PR Privé / ONG
-- Exercice fiscal « 2026-2027 » : 1er octobre 2026 - 30 septembre 2027 ; T1 = oct.-déc. ... T4 = juil.-sept.
--
-- Prérequis : modules Identification projet (v3), Banque de projets (v2) et Programmation installés.
-- Ordre : 01_types -> 02_tables -> 03_types_corps -> 04_vues -> 05_package
-- =============================================================================

-- Date de démarrage effective d'un projet (une ligne par dossier Banque de projets)
CREATE OR REPLACE TYPE t_se_demarrage AS OBJECT (
    id_dossier          NUMBER(10),
    date_demarrage      DATE,
    type_investissement VARCHAR2(12),    -- ETUDE | EXECUTION | EVALUATION (FIOP 37)
    statut              VARCHAR2(20),    -- SOUMIS_UEP | COMPLEMENT_UEP | VALIDE
    saisi_par_id        VARCHAR2(450),
    saisi_par           VARCHAR2(200),
    date_saisie         DATE,
    valide_par_id       VARCHAR2(450),
    valide_par          VARCHAR2(200),
    date_validation     DATE
);
/

-- Autorisation de paiement (MPCE/DSEIP) : validée par l'UEP, elle vaut décaissement
CREATE OR REPLACE TYPE t_se_autorisation AS OBJECT (
    id_autorisation   NUMBER(10),
    id_dossier        NUMBER(10),
    exercice          VARCHAR2(9),
    date_autorisation DATE,
    reference         VARCHAR2(60),
    source            VARCHAR2(3),       -- TP | AFC | FP | PC | BI | MU | PR
    montant           NUMBER(17,2),
    objet             VARCHAR2(500),
    statut            VARCHAR2(20),      -- BROUILLON | SOUMIS_UEP | COMPLEMENT_UEP | VALIDE
    promoteur_id      VARCHAR2(450),
    promoteur_nom     VARCHAR2(200),
    ministere         VARCHAR2(200),
    date_creation     DATE,
    date_modification DATE,
    date_soumission   DATE,
    date_validation   DATE,

    -- Contrôles : « libellé|!libellé » (« ! » = bloquant), NULL si complet
    MEMBER FUNCTION manques        RETURN VARCHAR2,
    MEMBER FUNCTION est_modifiable RETURN NUMBER
);
/

-- Dépense (colonnes du relevé de dépenses), rattachée à une ligne des voies et moyens de la programmation validée
CREATE OR REPLACE TYPE t_se_depense AS OBJECT (
    id_depense        NUMBER(10),
    id_dossier        NUMBER(10),
    exercice          VARCHAR2(9),
    date_depense      DATE,
    reference         VARCHAR2(60),      -- n° de réquisition ou de bordereau
    description       VARCHAR2(1000),
    beneficiaire      VARCHAR2(300),
    no_activite       NUMBER(3),         -- ORDRE de l'activité (dossier Banque de projets)
    rubrique          VARCHAR2(10),      -- article budgétaire (TB_BP_RUBRIQUE.CODE)
    source            VARCHAR2(3),
    montant           NUMBER(17,2),
    statut            VARCHAR2(20),      -- BROUILLON | SOUMIS_UEP | COMPLEMENT_UEP | VALIDE
    promoteur_id      VARCHAR2(450),
    promoteur_nom     VARCHAR2(200),
    ministere         VARCHAR2(200),
    date_creation     DATE,
    date_modification DATE,
    date_soumission   DATE,
    date_validation   DATE,

    MEMBER FUNCTION manques        RETURN VARCHAR2,
    MEMBER FUNCTION est_modifiable RETURN NUMBER
);
/

-- Chèques non retrouvés, par exercice et par source (saisis par l'Analyste DSEIP)
CREATE OR REPLACE TYPE t_se_cheque AS OBJECT (
    id_dossier   NUMBER(10),
    exercice     VARCHAR2(9),
    source       VARCHAR2(3),
    montant      NUMBER(17,2),
    saisi_par_id VARCHAR2(450),
    saisi_par    VARCHAR2(200),
    date_saisie  DATE
);
/

-- Textes d'un rapport (narratifs, récapitulation…) : CLE = numéro de section (voir 03_types_corps)
CREATE OR REPLACE TYPE t_se_texte AS OBJECT (
    cle   VARCHAR2(10),
    texte CLOB
);
/
CREATE OR REPLACE TYPE t_se_texte_tab AS TABLE OF t_se_texte;
/

-- Avancement physique d'une activité
--   trimestriel : QUANTITE = réalisation du trimestre, RESULTATS = résultats obtenus (IOV), ECARTS = causes des écarts
--   annuel      : RESULTATS = résultats obtenus (3.1 bis), REMARQUES ; la quantité est cumulée des rapports trimestriels
CREATE OR REPLACE TYPE t_se_physique AS OBJECT (
    no_activite NUMBER(3),
    quantite    NUMBER(15,2),
    resultats   VARCHAR2(4000),
    ecarts      VARCHAR2(4000),
    remarques   VARCHAR2(4000)
);
/
CREATE OR REPLACE TYPE t_se_physique_tab AS TABLE OF t_se_physique;
/

-- Bilan annuel : répartition de la balance prévisionnelle par source et par exercice restant
CREATE OR REPLACE TYPE t_se_balance AS OBJECT (
    source   VARCHAR2(3),
    exercice VARCHAR2(9),
    montant  NUMBER(17,2)
);
/
CREATE OR REPLACE TYPE t_se_balance_tab AS TABLE OF t_se_balance;
/

-- Rapport trimestriel (Guide 7) ou bilan annuel (Guide 8)
CREATE OR REPLACE TYPE t_se_rapport AS OBJECT (
    id_rapport        NUMBER(10),
    code_rapport      VARCHAR2(20),
    type_rapport      VARCHAR2(12),      -- TRIMESTRIEL | ANNUEL
    id_dossier        NUMBER(10),
    exercice          VARCHAR2(9),
    trimestre         NUMBER(1),         -- 1..4 (NULL pour le bilan annuel)
    statut            VARCHAR2(20),      -- BROUILLON | SOUMIS_UEP | COMPLEMENT_UEP | TRANSMIS_DSEIP | A_CORRIGER | VALIDE
    promoteur_id      VARCHAR2(450),
    promoteur_nom     VARCHAR2(200),
    ministere         VARCHAR2(200),
    textes            t_se_texte_tab,
    physique          t_se_physique_tab,
    balance           t_se_balance_tab,
    date_creation     DATE,
    date_modification DATE,
    date_soumission   DATE,
    date_validation   DATE,

    MEMBER FUNCTION debut_periode  RETURN DATE,
    MEMBER FUNCTION fin_periode    RETURN DATE,
    MEMBER FUNCTION echeance       RETURN DATE,      -- 15 janv. / 15 avril / 15 juillet / 15 oct. ; 30 oct. (annuel)
    MEMBER FUNCTION texte (p_cle IN VARCHAR2) RETURN CLOB,
    -- Contrôles : « n:libellé|n:!libellé » (n = partie du guide, « ! » = bloquant), NULL si complet
    MEMBER FUNCTION manques        RETURN VARCHAR2,
    -- Avertissements non bloquants (trimestre précédent non validé, échéance dépassée…)
    MEMBER FUNCTION avertissements RETURN VARCHAR2,
    MEMBER FUNCTION progression    RETURN NUMBER,
    MEMBER FUNCTION est_modifiable RETURN NUMBER
);
/

-- Pièces jointes d'un rapport (20 au maximum ; le relevé de dépenses signé est obligatoire)
CREATE OR REPLACE TYPE t_se_annexe AS OBJECT (
    id_annexe   NUMBER(10),
    id_rapport  NUMBER(10),
    categorie   VARCHAR2(10),      -- RELEVE | AUTRE
    nom_fichier VARCHAR2(255),
    type_mime   VARCHAR2(100),
    taille      NUMBER(12),
    contenu     BLOB,
    description VARCHAR2(300),
    date_ajout  DATE,
    ajoute_par  VARCHAR2(200)
);
/

-- Historique des actions (démarrage, autorisations, dépenses, chèques, rapports et grilles)
CREATE OR REPLACE TYPE t_se_historique AS OBJECT (
    id_historique  NUMBER(10),
    objet          VARCHAR2(12),   -- DEMARRAGE | AUTORISATION | DEPENSE | CHEQUE | RAPPORT
    id_objet       NUMBER(10),     -- id du dossier, de l'autorisation, de la dépense ou du rapport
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

-- Grille de la DSEIP : canevas « Rapport de suivi et d'analyse de dossiers de projet » (SESPIP), sans les dates
-- d'élaboration. Une grille par arrivée du rapport à la DSEIP ; les grilles précédentes sont conservées.
CREATE OR REPLACE TYPE t_se_grille AS OBJECT (
    id_grille         NUMBER(10),
    id_rapport        NUMBER(10),
    numero            NUMBER(3),
    statut            VARCHAR2(20),    -- EN_ANALYSE | AU_CHEF_SERVICE | AU_DIRECTEUR | APPROUVEE
    reference         CLOB,            -- A. Référence : présentation du dossier soumis
    historique        CLOB,            -- B. Considérations générales : historique (pré-rempli)
    formule           NUMBER(1),       -- C. Documents techniques : 1 = validés, 2 = non validés
    docs_admin        VARCHAR2(200),   -- C. Documents administratifs et financiers reçus (codes séparés par des virgules)
    analyse_admin     CLOB,
    docs_reporting    VARCHAR2(200),   -- C. Documents de reporting reçus
    analyse_reporting CLOB,
    conclusion        CLOB,            -- D. Conclusion
    recommandations   CLOB,            -- D. « Il est également recommandé de… »
    decision          VARCHAR2(12),    -- VALIDE | A_CORRIGER
    analyste_id       VARCHAR2(450),
    analyste_nom      VARCHAR2(200),
    date_analyste     DATE,
    chef_id           VARCHAR2(450),
    chef_nom          VARCHAR2(200),
    date_chef         DATE,
    directeur_id      VARCHAR2(450),
    directeur_nom     VARCHAR2(200),
    date_directeur    DATE,
    date_creation     DATE,
    date_modification DATE,
    -- En-tête copié à l'arrivée à la DSEIP
    ministere         VARCHAR2(300),
    titre_projet      VARCHAR2(500),
    code_projet       VARCHAR2(200),
    exercice          VARCHAR2(9),
    document          VARCHAR2(200),

    MEMBER FUNCTION anomalie RETURN VARCHAR2
);
/
