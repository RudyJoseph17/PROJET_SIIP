-- =============================================================================
-- SIIP - Module "Suivi-évaluation"
-- 02_tables.sql : tables objet, contraintes, index et séquences
-- =============================================================================

CREATE SEQUENCE seq_se_autorisation START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_se_depense      START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_se_rapport      START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_se_annexe       START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_se_historique   START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_se_grille       START WITH 1 INCREMENT BY 1 NOCACHE;

-- Date de démarrage effective
CREATE TABLE tb_se_demarrage OF t_se_demarrage (
    CONSTRAINT pk_se_demarrage        PRIMARY KEY (id_dossier),
    CONSTRAINT fk_se_demarrage_dos    FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier),
    CONSTRAINT nn_se_demarrage_date   CHECK (date_demarrage IS NOT NULL),
    CONSTRAINT ck_se_demarrage_type   CHECK (type_investissement IN ('ETUDE', 'EXECUTION', 'EVALUATION')),
    CONSTRAINT ck_se_demarrage_statut CHECK (statut IN ('SOUMIS_UEP', 'COMPLEMENT_UEP', 'VALIDE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

-- Autorisations de paiement
CREATE TABLE tb_se_autorisation OF t_se_autorisation (
    CONSTRAINT pk_se_autorisation        PRIMARY KEY (id_autorisation),
    CONSTRAINT fk_se_autorisation_dos    FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier),
    CONSTRAINT ck_se_autorisation_ex     CHECK (REGEXP_LIKE(exercice, '^[0-9]{4}-[0-9]{4}$')),
    CONSTRAINT ck_se_autorisation_src    CHECK (source IN ('TP', 'AFC', 'FP', 'PC', 'BI', 'MU', 'PR')),
    CONSTRAINT ck_se_autorisation_mt     CHECK (montant > 0),
    CONSTRAINT nn_se_autorisation_date   CHECK (date_autorisation IS NOT NULL),
    CONSTRAINT ck_se_autorisation_statut CHECK (statut IN ('BROUILLON', 'SOUMIS_UEP', 'COMPLEMENT_UEP', 'VALIDE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

CREATE INDEX ix_se_autorisation_ex ON tb_se_autorisation (id_dossier, exercice, source);

-- Dépenses
CREATE TABLE tb_se_depense OF t_se_depense (
    CONSTRAINT pk_se_depense        PRIMARY KEY (id_depense),
    CONSTRAINT fk_se_depense_dos    FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier),
    CONSTRAINT fk_se_depense_rub    FOREIGN KEY (rubrique) REFERENCES tb_bp_rubrique (code),
    CONSTRAINT ck_se_depense_ex     CHECK (REGEXP_LIKE(exercice, '^[0-9]{4}-[0-9]{4}$')),
    CONSTRAINT ck_se_depense_src    CHECK (source IN ('TP', 'AFC', 'FP', 'PC', 'BI', 'MU', 'PR')),
    CONSTRAINT ck_se_depense_mt     CHECK (montant > 0),
    CONSTRAINT nn_se_depense_date   CHECK (date_depense IS NOT NULL),
    CONSTRAINT ck_se_depense_statut CHECK (statut IN ('BROUILLON', 'SOUMIS_UEP', 'COMPLEMENT_UEP', 'VALIDE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

CREATE INDEX ix_se_depense_ex  ON tb_se_depense (id_dossier, exercice, source);
CREATE INDEX ix_se_depense_act ON tb_se_depense (id_dossier, no_activite);

-- Chèques non retrouvés
CREATE TABLE tb_se_cheque OF t_se_cheque (
    CONSTRAINT pk_se_cheque     PRIMARY KEY (id_dossier, exercice, source),
    CONSTRAINT fk_se_cheque_dos FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier),
    CONSTRAINT ck_se_cheque_src CHECK (source IN ('TP', 'AFC', 'FP', 'PC', 'BI', 'MU', 'PR')),
    CONSTRAINT ck_se_cheque_mt  CHECK (montant >= 0)
)
OBJECT IDENTIFIER IS PRIMARY KEY;

-- Rapports trimestriels et bilans annuels
CREATE TABLE tb_se_rapport OF t_se_rapport (
    CONSTRAINT pk_se_rapport        PRIMARY KEY (id_rapport),
    CONSTRAINT uk_se_rapport_code   UNIQUE (code_rapport),
    CONSTRAINT fk_se_rapport_dos    FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier),
    CONSTRAINT nn_se_rapport_promo  CHECK (promoteur_id IS NOT NULL),
    CONSTRAINT ck_se_rapport_type   CHECK ((type_rapport = 'TRIMESTRIEL' AND trimestre BETWEEN 1 AND 4)
                                        OR (type_rapport = 'ANNUEL' AND trimestre IS NULL)),
    CONSTRAINT ck_se_rapport_ex     CHECK (REGEXP_LIKE(exercice, '^[0-9]{4}-[0-9]{4}$')),
    CONSTRAINT ck_se_rapport_statut CHECK (statut IN ('BROUILLON', 'SOUMIS_UEP', 'COMPLEMENT_UEP',
                                                      'TRANSMIS_DSEIP', 'A_CORRIGER', 'VALIDE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY
NESTED TABLE textes   STORE AS tb_se_rapport_textes
NESTED TABLE physique STORE AS tb_se_rapport_physique
NESTED TABLE balance  STORE AS tb_se_rapport_balance;

-- Un seul rapport par projet, exercice et trimestre ; un seul bilan annuel par projet et exercice
CREATE UNIQUE INDEX ux_se_rapport_periode ON tb_se_rapport (id_dossier, exercice, type_rapport, NVL(trimestre, 0));
CREATE INDEX ix_se_rapport_statut ON tb_se_rapport (statut);

-- Pièces jointes (le maximum de 20 est contrôlé par le package)
CREATE TABLE tb_se_annexe OF t_se_annexe (
    CONSTRAINT pk_se_annexe      PRIMARY KEY (id_annexe),
    CONSTRAINT fk_se_annexe_rap  FOREIGN KEY (id_rapport) REFERENCES tb_se_rapport (id_rapport) ON DELETE CASCADE,
    CONSTRAINT nn_se_annexe_nom  CHECK (nom_fichier IS NOT NULL),
    CONSTRAINT ck_se_annexe_cat  CHECK (categorie IN ('RELEVE', 'AUTRE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY
LOB (contenu) STORE AS SECUREFILE (ENABLE STORAGE IN ROW);

CREATE INDEX ix_se_annexe_rap ON tb_se_annexe (id_rapport);

-- Historique
CREATE TABLE tb_se_historique OF t_se_historique (
    CONSTRAINT pk_se_historique    PRIMARY KEY (id_historique),
    CONSTRAINT ck_se_historique_ob CHECK (objet IN ('DEMARRAGE', 'AUTORISATION', 'DEPENSE', 'CHEQUE', 'RAPPORT'))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

CREATE INDEX ix_se_historique_obj ON tb_se_historique (objet, id_objet, date_action);
CREATE INDEX ix_se_historique_dos ON tb_se_historique (id_dossier);

-- Grilles d'analyse de la DSEIP
CREATE TABLE tb_se_grille OF t_se_grille (
    CONSTRAINT pk_se_grille          PRIMARY KEY (id_grille),
    CONSTRAINT fk_se_grille_rap      FOREIGN KEY (id_rapport) REFERENCES tb_se_rapport (id_rapport) ON DELETE CASCADE,
    CONSTRAINT ck_se_grille_statut   CHECK (statut IN ('EN_ANALYSE', 'AU_CHEF_SERVICE', 'AU_DIRECTEUR', 'APPROUVEE')),
    CONSTRAINT ck_se_grille_formule  CHECK (formule IS NULL OR formule IN (1, 2)),
    CONSTRAINT ck_se_grille_decision CHECK (decision IS NULL OR decision IN ('VALIDE', 'A_CORRIGER'))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

CREATE UNIQUE INDEX ux_se_grille_numero ON tb_se_grille (id_rapport, numero);
-- Au plus une grille en cours (non approuvée) par rapport
CREATE UNIQUE INDEX ux_se_grille_en_cours ON tb_se_grille (CASE WHEN statut <> 'APPROUVEE' THEN id_rapport END);
CREATE INDEX ix_se_grille_statut ON tb_se_grille (statut);
