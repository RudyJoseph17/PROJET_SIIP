-- =============================================================================
-- SIIP - Module "Banque de projets"
-- 02_tables.sql : tables objet, contraintes, index et séquences
-- =============================================================================

CREATE SEQUENCE seq_bp_dossier     START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_bp_annexe      START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_bp_historique  START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_bp_grille      START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_bp_referentiel START WITH 1 INCREMENT BY 1 NOCACHE;

-- Référentiels PSDH / budgétisation programmatique
CREATE TABLE tb_bp_referentiel OF t_bp_referentiel (
    CONSTRAINT pk_bp_referentiel        PRIMARY KEY (id_referentiel),
    CONSTRAINT fk_bp_referentiel_parent FOREIGN KEY (id_parent) REFERENCES tb_bp_referentiel (id_referentiel),
    CONSTRAINT ck_bp_referentiel_domaine CHECK (domaine IN ('PSDH', 'BUDGET')),
    CONSTRAINT ck_bp_referentiel_niveau CHECK (
        (domaine = 'PSDH'   AND niveau IN ('GRAND_CHANTIER', 'PROGRAMME', 'SOUS_PROGRAMME')) OR
        (domaine = 'BUDGET' AND niveau IN ('PROGRAMME', 'SOUS_PROGRAMME'))),
    CONSTRAINT nn_bp_referentiel_lib    CHECK (libelle IS NOT NULL),
    CONSTRAINT ck_bp_referentiel_actif  CHECK (actif IN (0, 1))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

CREATE INDEX ix_bp_referentiel_parent ON tb_bp_referentiel (domaine, id_parent, ordre);

-- Nomenclature budgétaire
CREATE TABLE tb_bp_rubrique OF t_bp_rubrique (
    CONSTRAINT pk_bp_rubrique        PRIMARY KEY (code),
    CONSTRAINT fk_bp_rubrique_groupe FOREIGN KEY (groupe) REFERENCES tb_bp_rubrique (code),
    CONSTRAINT nn_bp_rubrique_lib    CHECK (libelle IS NOT NULL),
    CONSTRAINT ck_bp_rubrique_src    CHECK (source_doc IN ('FIOP', 'DIP')),
    CONSTRAINT ck_bp_rubrique_actif  CHECK (actif IN (0, 1))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

-- Questions de la grille d'analyse
CREATE TABLE tb_bp_question OF t_bp_question (
    CONSTRAINT pk_bp_question       PRIMARY KEY (numero),
    CONSTRAINT nn_bp_question_lib   CHECK (libelle IS NOT NULL),
    CONSTRAINT ck_bp_question_actif CHECK (actif IN (0, 1))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

-- Dossiers de projet : un seul par projet validé
CREATE TABLE tb_bp_dossier OF t_bp_dossier (
    CONSTRAINT pk_bp_dossier        PRIMARY KEY (id_dossier),
    CONSTRAINT uk_bp_dossier_code   UNIQUE (code_dossier),
    CONSTRAINT uk_bp_dossier_fiche  UNIQUE (id_fiche),
    CONSTRAINT fk_bp_dossier_fiche  FOREIGN KEY (id_fiche) REFERENCES tb_ip_fiche (id_fiche),
    CONSTRAINT nn_bp_dossier_code   CHECK (code_dossier IS NOT NULL),
    CONSTRAINT nn_bp_dossier_promo  CHECK (promoteur_id IS NOT NULL),
    CONSTRAINT ck_bp_dossier_statut CHECK (statut IN (
        'BROUILLON', 'SOUMISE_UEP', 'COMPLEMENT_UEP', 'REJETEE_UEP',
        'TRANSMISE_DIP', 'COMPLEMENT_DIP', 'REJETEE_DIP', 'APPROUVEE_DIP')),
    CONSTRAINT ck_bp_dossier_cible  CHECK (cible_prioritaire IS NULL OR cible_prioritaire IN ('OUI', 'NON')),
    CONSTRAINT ck_bp_dossier_accord CHECK (accords_prealables IS NULL OR accords_prealables IN ('OUI', 'NON')),
    CONSTRAINT ck_bp_dossier_loc    CHECK (type_localisation IS NULL OR type_localisation IN ('GEO', 'INTANGIBLE')),
    CONSTRAINT ck_bp_dossier_duree  CHECK (duree_mois IS NULL OR duree_mois BETWEEN 1 AND 120),
    CONSTRAINT ck_bp_dossier_aucun  CHECK (aucun_marche IN (0, 1) AND aucun_recurrent IN (0, 1)),
    CONSTRAINT fk_bp_dossier_gc     FOREIGN KEY (id_grand_chantier)      REFERENCES tb_bp_referentiel (id_referentiel),
    CONSTRAINT fk_bp_dossier_ppsdh  FOREIGN KEY (id_programme_psdh)      REFERENCES tb_bp_referentiel (id_referentiel),
    CONSTRAINT fk_bp_dossier_sppsdh FOREIGN KEY (id_sous_programme_psdh) REFERENCES tb_bp_referentiel (id_referentiel),
    CONSTRAINT fk_bp_dossier_pbudg  FOREIGN KEY (id_programme_budg)      REFERENCES tb_bp_referentiel (id_referentiel),
    CONSTRAINT fk_bp_dossier_spbudg FOREIGN KEY (id_sous_programme_budg) REFERENCES tb_bp_referentiel (id_referentiel)
)
OBJECT IDENTIFIER IS PRIMARY KEY
NESTED TABLE objectifs  STORE AS tb_bp_dossier_objectifs
NESTED TABLE effets     STORE AS tb_bp_dossier_effets
NESTED TABLE extrants   STORE AS tb_bp_dossier_extrants
NESTED TABLE sites      STORE AS tb_bp_dossier_sites
NESTED TABLE emplois    STORE AS tb_bp_dossier_emplois
NESTED TABLE activites  STORE AS tb_bp_dossier_activites
NESTED TABLE couts      STORE AS tb_bp_dossier_couts
NESTED TABLE recurrents STORE AS tb_bp_dossier_recurrents
NESTED TABLE phases     STORE AS tb_bp_dossier_phases
NESTED TABLE sources    STORE AS tb_bp_dossier_sources
NESTED TABLE parties    STORE AS tb_bp_dossier_parties
NESTED TABLE cadre      STORE AS tb_bp_dossier_cadre
NESTED TABLE marches    STORE AS tb_bp_dossier_marches;

CREATE INDEX ix_bp_dossier_promoteur ON tb_bp_dossier (promoteur_id);
CREATE INDEX ix_bp_dossier_statut    ON tb_bp_dossier (statut);

-- Annexes (le maximum est contrôlé par le package)
CREATE TABLE tb_bp_annexe OF t_bp_annexe (
    CONSTRAINT pk_bp_annexe         PRIMARY KEY (id_annexe),
    CONSTRAINT fk_bp_annexe_dossier FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier) ON DELETE CASCADE,
    CONSTRAINT nn_bp_annexe_nom     CHECK (nom_fichier IS NOT NULL),
    CONSTRAINT ck_bp_annexe_cat     CHECK (categorie IN ('ETUDE', 'PLAN_DEVIS', 'CARTE', 'PHOTO', 'GRAPHIQUE', 'ORGANIGRAMME',
                                                         'CONVENTION', 'ENGAGEMENT_BAILLEUR', 'REMBOURSEMENT',
                                                         'BIBLIOGRAPHIE', 'DOCUMENT_BASE', 'AUTRE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY
LOB (contenu) STORE AS SECUREFILE (ENABLE STORAGE IN ROW);

CREATE INDEX ix_bp_annexe_dossier ON tb_bp_annexe (id_dossier);

-- Historique
CREATE TABLE tb_bp_historique OF t_bp_historique (
    CONSTRAINT pk_bp_historique         PRIMARY KEY (id_historique),
    CONSTRAINT fk_bp_historique_dossier FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier) ON DELETE CASCADE
)
OBJECT IDENTIFIER IS PRIMARY KEY;

CREATE INDEX ix_bp_historique_dossier ON tb_bp_historique (id_dossier, date_action);

-- Grilles d'analyse : une par arrivée du dossier au MPCE
CREATE TABLE tb_bp_grille OF t_bp_grille (
    CONSTRAINT pk_bp_grille          PRIMARY KEY (id_grille),
    CONSTRAINT fk_bp_grille_dossier  FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier) ON DELETE CASCADE,
    CONSTRAINT uk_bp_grille_numero   UNIQUE (id_dossier, numero),
    CONSTRAINT ck_bp_grille_statut   CHECK (statut IN ('EN_ANALYSE', 'AU_CHEF_SERVICE', 'AU_DIRECTEUR', 'APPROUVEE')),
    CONSTRAINT ck_bp_grille_decision CHECK (decision IS NULL OR decision IN ('ACCEPTE', 'A_REVISER', 'REJETE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY
NESTED TABLE reponses STORE AS tb_bp_grille_reponses;

CREATE INDEX ix_bp_grille_statut ON tb_bp_grille (statut);

-- Au plus une grille en cours (non approuvée) par dossier
CREATE UNIQUE INDEX ux_bp_grille_en_cours ON tb_bp_grille (
    CASE WHEN statut <> 'APPROUVEE' THEN id_dossier END);
