-- =============================================================================
-- SIIP - Module "Suivi-évaluation" : INSTALLATION
-- Prérequis : modules Identification projet (v3), Banque de projets (v2) et Programmation installés
-- dans le même schéma. Oracle 19c ou plus récent (JSON_TABLE … CLOB, NULL ON EMPTY).
-- SQL*Plus / SQLcl / SQL Developer (F5), connecté au schéma applicatif, depuis ce dossier :
--   SQL> @00_installer.sql
-- Le script met aussi à jour le module Programmation (lien bilan annuel / demande de décaissement).
-- =============================================================================
SET DEFINE OFF
WHENEVER SQLERROR EXIT SQL.SQLCODE
PROMPT === Vérification : prérequis et module non encore installé
DECLARE
    v_nb PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_nb FROM user_objects WHERE object_name IN ('TB_PR_PROGRAMMATION', 'TB_PR_VOTE', 'TB_BP_DOSSIER');
    IF v_nb < 3 THEN
        RAISE_APPLICATION_ERROR(-20997, 'Installez d''abord les modules Banque de projets et Programmation dans ce schéma.');
    END IF;
    SELECT COUNT(*) INTO v_nb FROM user_objects WHERE object_name IN ('T_SE_RAPPORT', 'TB_SE_RAPPORT');
    IF v_nb > 0 THEN
        RAISE_APPLICATION_ERROR(-20998, 'Le module Suivi-évaluation est déjà installé dans ce schéma. '
            || 'Pour le réinstaller (données supprimées) : @99_desinstaller.sql puis @00_installer.sql.');
    END IF;
END;
/
@@01_types.sql
@@02_tables.sql
@@03_types_corps.sql
@@04_vues.sql
@@05_package.sql
PROMPT === Mise à jour du module Programmation (lien Suivi-évaluation)
@@../../Programmation/Database/00_mise_a_jour_suivi.sql
PROMPT === Vérification : aucun objet invalide
DECLARE
    v_liste VARCHAR2(4000);
BEGIN
    DBMS_UTILITY.COMPILE_SCHEMA(schema => USER, compile_all => FALSE);
    SELECT LISTAGG(object_type || ' ' || object_name, ', ') WITHIN GROUP (ORDER BY object_name)
      INTO v_liste
      FROM user_objects
     WHERE status = 'INVALID'
       AND (object_name LIKE '%\_SE\_%' ESCAPE '\' OR object_name LIKE 'PKG\_SE\_%' ESCAPE '\'
            OR object_name LIKE 'F\_SE\_%' ESCAPE '\' OR object_name LIKE '%\_PR\_%' ESCAPE '\'
            OR object_name LIKE 'F\_PR\_%' ESCAPE '\' OR object_name LIKE 'PKG\_PR\_%' ESCAPE '\');
    IF v_liste IS NOT NULL THEN
        RAISE_APPLICATION_ERROR(-20999, 'Objets invalides : ' || v_liste
            || '. Consultez USER_ERRORS pour le détail.');
    END IF;
END;
/
PROMPT Module Suivi-évaluation installé.
