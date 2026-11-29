-- =============================================================================
-- SIIP - Module "Banque de projets" : MISE À JOUR v1 -> v2 (données conservées)
--   - grille d'analyse conforme au modèle « GRILLE D'ANALYSE DE PROJET DIP / DDP » :
--     brève description copiée du dossier, commentaires sur la description, 25 critères ;
--   - contrôle « coût par activité = coût par rubrique = coût total » ; le calendrier de
--     remboursement d'un prêt n'est plus bloquant ;
--   - pièces jointes : 20 par dossier, catégories élargies.
-- Base neuve : utiliser 00_installer.sql (déjà en v2).
--   SQL> @00_mise_a_jour_v2.sql
-- Les grilles déjà générées conservent leurs questions d'origine ; leur brève description reste vide.
-- =============================================================================
SET DEFINE OFF
WHENEVER SQLERROR EXIT SQL.SQLCODE

PROMPT === Grille : en-tête et brève description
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
) CASCADE;

PROMPT === Pièces jointes : nouvelles catégories
ALTER TABLE tb_bp_annexe DROP CONSTRAINT ck_bp_annexe_cat;
ALTER TABLE tb_bp_annexe ADD CONSTRAINT ck_bp_annexe_cat CHECK (categorie IN (
    'ETUDE', 'PLAN_DEVIS', 'CARTE', 'PHOTO', 'GRAPHIQUE', 'ORGANIGRAMME', 'CONVENTION',
    'ENGAGEMENT_BAILLEUR', 'REMBOURSEMENT', 'BIBLIOGRAPHIE', 'DOCUMENT_BASE', 'AUTRE'));

PROMPT === Corps des types, vues et packages
@@03_types_corps.sql
@@04_vues.sql
@@05_package.sql
@@06_package_referentiel.sql

PROMPT === Critères de la grille (remplacent les questions proposées en v1)
DELETE FROM tb_bp_question;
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
