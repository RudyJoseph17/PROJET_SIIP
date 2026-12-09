-- =============================================================================
-- SIIP - Module "Banque de projets" : INSTALLATION (dossier de projet FIOP + DIP)
-- Prérequis : module Identification projet installé (v4) dans le même schéma.
-- SQL*Plus / SQLcl / SQL Developer (F5), connecté au schéma applicatif :
--   SQL> @00_installer.sql
-- =============================================================================
SET DEFINE OFF
WHENEVER SQLERROR EXIT SQL.SQLCODE
@@01_types.sql
@@02_tables.sql
@@03_types_corps.sql
@@04_vues.sql
@@05_package.sql
@@06_package_referentiel.sql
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
        RAISE_APPLICATION_ERROR(-20999, 'Objets invalides : ' || v_liste
            || '. Consultez USER_ERRORS pour le détail.');
    END IF;
END;
/
PROMPT Module Banque de projets installé.
