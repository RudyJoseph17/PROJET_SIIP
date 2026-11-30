-- =============================================================================
-- SIIP - Module "Banque de projets" : MISE À JOUR v1 -> v2 (données conservées)
--   - grille d'analyse conforme au modèle « GRILLE D'ANALYSE DE PROJET DIP / DDP » :
--     brève description copiée du dossier, commentaires sur la description, 25 critères ;
--   - contrôle « coût par activité = coût par rubrique = coût total » ; le calendrier de
--     remboursement d'un prêt n'est plus bloquant ;
--   - pièces jointes : 20 par dossier, catégories élargies.
-- Base neuve : utiliser 00_installer.sql (déjà en v2).
--   SQL> @00_mise_a_jour_v2.sql
-- Rejouable : sur une base déjà en v2 (installée avec 00_installer.sql), il ne modifie pas la structure.
-- Les grilles déjà générées conservent leurs questions d'origine ; leur brève description reste vide.
-- =============================================================================
SET DEFINE OFF
SET SERVEROUTPUT ON
WHENEVER SQLERROR EXIT SQL.SQLCODE

PROMPT === Grille : en-tête et brève description (ignoré si déjà en v2)
DECLARE
    v_nb PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_nb FROM user_type_attrs
     WHERE type_name = 'T_BP_GRILLE' AND attr_name = 'COMMENTAIRES_DESCRIPTION';
    IF v_nb = 0 THEN
        EXECUTE IMMEDIATE q'[
ALTER TYPE t_bp_grille ADD ATTRIBUTE (
    ministere             VARCHAR2(300),
    titre_projet          VARCHAR2(500),
    code_projet           VARCHAR2(60),
    localisation          VARCHAR2(20),
    departements          VARCHAR2(1000),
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
    commentaires_description CLOB
) CASCADE]';
        DBMS_OUTPUT.PUT_LINE('T_BP_GRILLE : 21 attributs ajoutés.');
    ELSE
        DBMS_OUTPUT.PUT_LINE('T_BP_GRILLE : déjà en v2, rien à faire.');
    END IF;
END;
/

PROMPT === Pièces jointes : nouvelles catégories (ignoré si déjà en v2)
DECLARE
    v_nb PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_nb FROM user_constraints
     WHERE table_name = 'TB_BP_ANNEXE' AND constraint_name = 'CK_BP_ANNEXE_CAT'
       AND search_condition_vc LIKE '%PLAN_DEVIS%';
    IF v_nb = 0 THEN
        BEGIN
            EXECUTE IMMEDIATE 'ALTER TABLE tb_bp_annexe DROP CONSTRAINT ck_bp_annexe_cat';
        EXCEPTION WHEN OTHERS THEN NULL;   -- contrainte absente
        END;
        EXECUTE IMMEDIATE q'[ALTER TABLE tb_bp_annexe ADD CONSTRAINT ck_bp_annexe_cat CHECK (categorie IN (
            'ETUDE', 'PLAN_DEVIS', 'CARTE', 'PHOTO', 'GRAPHIQUE', 'ORGANIGRAMME', 'CONVENTION',
            'ENGAGEMENT_BAILLEUR', 'REMBOURSEMENT', 'BIBLIOGRAPHIE', 'DOCUMENT_BASE', 'AUTRE'))]';
        DBMS_OUTPUT.PUT_LINE('TB_BP_ANNEXE : catégories mises à jour.');
    ELSE
        DBMS_OUTPUT.PUT_LINE('TB_BP_ANNEXE : déjà en v2, rien à faire.');
    END IF;
END;
/

PROMPT === Corps des types, vues et packages
@@03_types_corps.sql
@@04_vues.sql
@@05_package.sql
@@06_package_referentiel.sql

PROMPT === Critères de la grille : les 20 questions proposées en v1 sont remplacées par les 25 critères
-- (seulement si la base est encore en v1 : les critères modifiés par l'administrateur sont conservés)
DECLARE
    v_nb PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_nb FROM tb_bp_question WHERE numero = 25;
    IF v_nb = 0 THEN
        DELETE FROM tb_bp_question;
    END IF;
END;
/
@@07_donnees.sql

PROMPT === Vérification : aucun objet invalide
DECLARE
    v_liste VARCHAR2(4000);
BEGIN
    DBMS_UTILITY.COMPILE_SCHEMA(schema => USER, compile_all => FALSE);
    SELECT LISTAGG(object_type || ' ' || object_name, ', ') WITHIN GROUP (ORDER BY object_name)
      INTO v_liste
      FROM user_objects
     WHERE status = 'INVALID'
       AND (object_name LIKE '%\_BP\_%' ESCAPE '\' OR object_name LIKE 'PKG\_BP\_%' ESCAPE '\');
    IF v_liste IS NOT NULL THEN
        RAISE_APPLICATION_ERROR(-20999, 'Objets invalides : ' || v_liste || '. Consultez USER_ERRORS pour le détail.');
    END IF;
END;
/
PROMPT Module Banque de projets mis à jour (v2).
