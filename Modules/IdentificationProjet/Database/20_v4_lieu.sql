-- =============================================================================
-- SIIP - Module "Identification projet" — VERSION 4 : gestion de la localisation
-- 20_v4_lieu.sql : archivage des lieux (attribut ACTIF) et historique des modifications
--
-- Rejouable : chaque étape vérifie d'abord si elle a déjà été faite.
--   - Base neuve (00_installer.sql) : T_IP_LIEU a déjà l'attribut ACTIF (06_v2_types.sql).
--   - Base existante : l'attribut est ajouté par évolution du type (données conservées),
--     puis tous les lieux existants sont marqués actifs.
-- Un lieu n'est jamais supprimé : il est archivé (ACTIF = 0). Il n'est plus proposé à la
-- saisie, mais les fiches et dossiers déjà localisés le conservent.
-- =============================================================================

DECLARE
    v_nb PLS_INTEGER;
BEGIN
    -- 1. Attribut ACTIF du type objet T_IP_LIEU (et de la table objet TB_IP_LIEU)
    SELECT COUNT(*) INTO v_nb
      FROM user_type_attrs
     WHERE type_name = 'T_IP_LIEU' AND attr_name = 'ACTIF';
    IF v_nb = 0 THEN
        EXECUTE IMMEDIATE 'ALTER TYPE t_ip_lieu ADD ATTRIBUTE (actif NUMBER(1)) CASCADE INCLUDING TABLE DATA';
    END IF;
END;
/

-- 2. Lieux existants : actifs
UPDATE tb_ip_lieu l SET l.actif = 1 WHERE l.actif IS NULL;
COMMIT;

-- 3. Contrainte sur ACTIF
DECLARE
    v_nb PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_nb FROM user_constraints
     WHERE table_name = 'TB_IP_LIEU' AND constraint_name = 'CK_IP_LIEU_ACTIF';
    IF v_nb = 0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE tb_ip_lieu ADD CONSTRAINT ck_ip_lieu_actif CHECK (actif IN (0, 1))';
    END IF;
END;
/

-- 4. Historique des modifications du référentiel (création, renommage, rattachement,
--    ordre, archivage, réactivation) : qui, quand, ancienne et nouvelle valeur.
DECLARE
    v_nb PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_nb FROM user_sequences WHERE sequence_name = 'SEQ_IP_LIEU_HISTORIQUE';
    IF v_nb = 0 THEN
        EXECUTE IMMEDIATE 'CREATE SEQUENCE seq_ip_lieu_historique START WITH 1 INCREMENT BY 1 NOCACHE';
    END IF;

    SELECT COUNT(*) INTO v_nb FROM user_tables WHERE table_name = 'TB_IP_LIEU_HISTORIQUE';
    IF v_nb = 0 THEN
        EXECUTE IMMEDIATE q'[
            CREATE TABLE tb_ip_lieu_historique (
                id_historique  NUMBER(10)     NOT NULL,
                id_lieu        NUMBER(6)      NOT NULL,
                action         VARCHAR2(20)   NOT NULL,
                ancienne_valeur VARCHAR2(400),
                nouvelle_valeur VARCHAR2(400),
                acteur_id      VARCHAR2(450),
                acteur_nom     VARCHAR2(200),
                date_action    DATE           DEFAULT SYSDATE NOT NULL,
                CONSTRAINT pk_ip_lieu_historique PRIMARY KEY (id_historique),
                CONSTRAINT fk_ip_lieu_historique FOREIGN KEY (id_lieu) REFERENCES tb_ip_lieu (id_lieu),
                CONSTRAINT ck_ip_lieu_hist_action CHECK (action IN
                    ('CREATION', 'RENOMMAGE', 'RATTACHEMENT', 'ORDRE', 'ARCHIVAGE', 'REACTIVATION'))
            )]';
        EXECUTE IMMEDIATE 'CREATE INDEX ix_ip_lieu_historique ON tb_ip_lieu_historique (id_lieu, date_action)';
    END IF;
END;
/
