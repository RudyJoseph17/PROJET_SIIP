-- =============================================================================
-- SIIP - Module "Programmation"
-- 02_tables.sql : tables objet, contraintes, index et séquences
-- =============================================================================

CREATE SEQUENCE seq_pr_programmation START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_pr_annexe        START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_pr_historique    START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_pr_grille        START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_pr_campagne      START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_pr_vote          START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE seq_pr_decaissement  START WITH 1 INCREMENT BY 1 NOCACHE;

-- Critères des grilles d'analyse (programmation et décaissement)
CREATE TABLE tb_pr_question OF t_pr_question (
    CONSTRAINT pk_pr_question         PRIMARY KEY (domaine, numero),
    CONSTRAINT ck_pr_question_domaine CHECK (domaine IN ('PROGRAMMATION', 'DECAISSEMENT')),
    CONSTRAINT nn_pr_question_lib     CHECK (libelle IS NOT NULL),
    CONSTRAINT ck_pr_question_actif   CHECK (actif IN (0, 1))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

-- Programmations
CREATE TABLE tb_pr_programmation OF t_pr_programmation (
    CONSTRAINT pk_pr_programmation       PRIMARY KEY (id_programmation),
    CONSTRAINT uk_pr_programmation_code  UNIQUE (code_programmation),
    CONSTRAINT uk_pr_programmation_vers  UNIQUE (id_dossier, exercice, num_version),
    CONSTRAINT fk_pr_programmation_dos   FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier),
    CONSTRAINT fk_pr_programmation_prec  FOREIGN KEY (id_version_precedente) REFERENCES tb_pr_programmation (id_programmation),
    CONSTRAINT nn_pr_programmation_promo CHECK (promoteur_id IS NOT NULL),
    CONSTRAINT ck_pr_programmation_ex    CHECK (REGEXP_LIKE(exercice, '^[0-9]{4}-[0-9]{4}$')
                                                AND TO_NUMBER(SUBSTR(exercice, 6, 4)) = TO_NUMBER(SUBSTR(exercice, 1, 4)) + 1),
    CONSTRAINT ck_pr_programmation_type  CHECK (type_version IN ('INITIALE', 'AJUSTEMENT', 'RECTIFICATIVE')),
    CONSTRAINT ck_pr_programmation_stat  CHECK (statut IN (
        'BROUILLON', 'SOUMISE_UEP', 'COMPLEMENT_UEP', 'REJETEE_UEP',
        'TRANSMISE_DIP', 'COMPLEMENT_DIP', 'APPROUVEE_DIP', 'ARCHIVEE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY
NESTED TABLE activites  STORE AS tb_pr_programmation_activites
NESTED TABLE moyens     STORE AS tb_pr_programmation_moyens
NESTED TABLE calendrier STORE AS tb_pr_programmation_calendrier
NESTED TABLE roles      STORE AS tb_pr_programmation_roles
NESTED TABLE agents     STORE AS tb_pr_programmation_agents
NESTED TABLE risques    STORE AS tb_pr_programmation_risques;

CREATE INDEX ix_pr_programmation_promo  ON tb_pr_programmation (promoteur_id);
CREATE INDEX ix_pr_programmation_statut ON tb_pr_programmation (statut);
CREATE INDEX ix_pr_programmation_ex     ON tb_pr_programmation (id_dossier, exercice);

-- Au plus une version validée et au plus une version en cours (brouillon ou en circuit) par projet et par exercice
CREATE UNIQUE INDEX ux_pr_programmation_validee ON tb_pr_programmation (
    CASE WHEN statut = 'APPROUVEE_DIP' THEN id_dossier END,
    CASE WHEN statut = 'APPROUVEE_DIP' THEN exercice END);
CREATE UNIQUE INDEX ux_pr_programmation_en_cours ON tb_pr_programmation (
    CASE WHEN statut NOT IN ('APPROUVEE_DIP', 'ARCHIVEE', 'REJETEE_UEP') THEN id_dossier END,
    CASE WHEN statut NOT IN ('APPROUVEE_DIP', 'ARCHIVEE', 'REJETEE_UEP') THEN exercice END);

-- Campagnes de programmation (date limite fixée par le Directeur de la DIP)
CREATE TABLE tb_pr_campagne OF t_pr_campagne (
    CONSTRAINT pk_pr_campagne        PRIMARY KEY (id_campagne),
    CONSTRAINT uk_pr_campagne_numero UNIQUE (exercice, type_campagne, numero),
    CONSTRAINT ck_pr_campagne_ex     CHECK (REGEXP_LIKE(exercice, '^[0-9]{4}-[0-9]{4}$')),
    CONSTRAINT ck_pr_campagne_type   CHECK (type_campagne IN ('INITIALE', 'RECTIFICATIVE')),
    CONSTRAINT ck_pr_campagne_statut CHECK (statut IN ('OUVERTE', 'CLOSE')),
    CONSTRAINT nn_pr_campagne_limite CHECK (date_limite IS NOT NULL)
)
OBJECT IDENTIFIER IS PRIMARY KEY;

-- Au plus une campagne ouverte par exercice
CREATE UNIQUE INDEX ux_pr_campagne_ouverte ON tb_pr_campagne (CASE WHEN statut = 'OUVERTE' THEN exercice END);

-- Montants votés
CREATE TABLE tb_pr_vote OF t_pr_vote (
    CONSTRAINT pk_pr_vote         PRIMARY KEY (id_vote),
    CONSTRAINT uk_pr_vote_numero  UNIQUE (id_dossier, exercice, numero),
    CONSTRAINT fk_pr_vote_dossier FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier),
    CONSTRAINT ck_pr_vote_type    CHECK (type_loi IN ('INITIALE', 'RECTIFICATIVE')),
    CONSTRAINT ck_pr_vote_statut  CHECK (statut IN ('BROUILLON', 'A_APPROUVER', 'APPROUVE', 'ARCHIVE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

-- Au plus un vote en vigueur et au plus un vote en préparation par projet et par exercice
CREATE UNIQUE INDEX ux_pr_vote_vigueur ON tb_pr_vote (
    CASE WHEN statut = 'APPROUVE' THEN id_dossier END, CASE WHEN statut = 'APPROUVE' THEN exercice END);
CREATE UNIQUE INDEX ux_pr_vote_en_cours ON tb_pr_vote (
    CASE WHEN statut IN ('BROUILLON', 'A_APPROUVER') THEN id_dossier END,
    CASE WHEN statut IN ('BROUILLON', 'A_APPROUVER') THEN exercice END);

-- Demandes de décaissement
CREATE TABLE tb_pr_decaissement OF t_pr_decaissement (
    CONSTRAINT pk_pr_decaissement       PRIMARY KEY (id_decaissement),
    CONSTRAINT uk_pr_decaissement_code  UNIQUE (code_decaissement),
    CONSTRAINT fk_pr_decaissement_prog  FOREIGN KEY (id_programmation) REFERENCES tb_pr_programmation (id_programmation),
    CONSTRAINT fk_pr_decaissement_vote  FOREIGN KEY (id_vote) REFERENCES tb_pr_vote (id_vote),
    CONSTRAINT fk_pr_decaissement_dos   FOREIGN KEY (id_dossier) REFERENCES tb_bp_dossier (id_dossier),
    CONSTRAINT ck_pr_decaissement_stat  CHECK (statut IN (
        'BROUILLON', 'SOUMISE_UEP', 'COMPLEMENT_UEP', 'REJETEE_UEP',
        'TRANSMISE_DIP', 'COMPLEMENT_DIP', 'APPROUVEE_DIP'))
)
OBJECT IDENTIFIER IS PRIMARY KEY;

-- Une seule demande par projet et par exercice (une demande rejetée par l'UEP n'est pas comptée)
CREATE UNIQUE INDEX ux_pr_decaissement_unique ON tb_pr_decaissement (
    CASE WHEN statut <> 'REJETEE_UEP' THEN id_dossier END, CASE WHEN statut <> 'REJETEE_UEP' THEN exercice END);

-- Pièces jointes (le maximum est contrôlé par le package)
CREATE TABLE tb_pr_annexe OF t_pr_annexe (
    CONSTRAINT pk_pr_annexe       PRIMARY KEY (id_annexe),
    CONSTRAINT fk_pr_annexe_prog  FOREIGN KEY (id_programmation) REFERENCES tb_pr_programmation (id_programmation) ON DELETE CASCADE,
    CONSTRAINT fk_pr_annexe_dec   FOREIGN KEY (id_decaissement) REFERENCES tb_pr_decaissement (id_decaissement) ON DELETE CASCADE,
    CONSTRAINT ck_pr_annexe_objet CHECK ((id_programmation IS NULL AND id_decaissement IS NOT NULL)
                                      OR (id_programmation IS NOT NULL AND id_decaissement IS NULL)),
    CONSTRAINT nn_pr_annexe_nom   CHECK (nom_fichier IS NOT NULL),
    CONSTRAINT ck_pr_annexe_cat   CHECK (categorie IN ('BILAN', 'ORGANIGRAMME', 'PPM', 'TDR', 'LETTRE', 'AUTRE'))
)
OBJECT IDENTIFIER IS PRIMARY KEY
LOB (contenu) STORE AS SECUREFILE (ENABLE STORAGE IN ROW);

CREATE INDEX ix_pr_annexe_prog ON tb_pr_annexe (id_programmation);
CREATE INDEX ix_pr_annexe_dec  ON tb_pr_annexe (id_decaissement);

-- Historique
CREATE TABLE tb_pr_historique OF t_pr_historique (
    CONSTRAINT pk_pr_historique      PRIMARY KEY (id_historique),
    CONSTRAINT fk_pr_historique_prog FOREIGN KEY (id_programmation) REFERENCES tb_pr_programmation (id_programmation) ON DELETE CASCADE,
    CONSTRAINT fk_pr_historique_dec  FOREIGN KEY (id_decaissement) REFERENCES tb_pr_decaissement (id_decaissement) ON DELETE CASCADE
)
OBJECT IDENTIFIER IS PRIMARY KEY;

CREATE INDEX ix_pr_historique_prog ON tb_pr_historique (id_programmation, date_action);
CREATE INDEX ix_pr_historique_dec  ON tb_pr_historique (id_decaissement, date_action);

-- Grilles d'analyse : une par arrivée au MPCE
CREATE TABLE tb_pr_grille OF t_pr_grille (
    CONSTRAINT pk_pr_grille          PRIMARY KEY (id_grille),
    CONSTRAINT fk_pr_grille_prog     FOREIGN KEY (id_programmation) REFERENCES tb_pr_programmation (id_programmation) ON DELETE CASCADE,
    CONSTRAINT fk_pr_grille_dec      FOREIGN KEY (id_decaissement) REFERENCES tb_pr_decaissement (id_decaissement) ON DELETE CASCADE,
    CONSTRAINT ck_pr_grille_domaine  CHECK ((domaine = 'PROGRAMMATION' AND id_programmation IS NOT NULL AND id_decaissement IS NULL)
                                         OR (domaine = 'DECAISSEMENT'  AND id_decaissement IS NOT NULL AND id_programmation IS NULL)),
    CONSTRAINT ck_pr_grille_statut   CHECK (statut IN ('EN_ANALYSE', 'AU_CHEF_SERVICE', 'AU_DIRECTEUR', 'APPROUVEE')),
    CONSTRAINT ck_pr_grille_decision CHECK (decision IS NULL OR decision IN ('VALIDEE', 'A_CORRIGER'))
)
OBJECT IDENTIFIER IS PRIMARY KEY
NESTED TABLE reponses STORE AS tb_pr_grille_reponses;

CREATE INDEX ix_pr_grille_statut ON tb_pr_grille (statut);
CREATE UNIQUE INDEX ux_pr_grille_numero ON tb_pr_grille (domaine, NVL(id_programmation, id_decaissement), numero);

-- Au plus une grille en cours (non approuvée) par programmation / décaissement
CREATE UNIQUE INDEX ux_pr_grille_en_cours ON tb_pr_grille (
    CASE WHEN statut <> 'APPROUVEE' THEN domaine END,
    CASE WHEN statut <> 'APPROUVEE' THEN NVL(id_programmation, id_decaissement) END);
