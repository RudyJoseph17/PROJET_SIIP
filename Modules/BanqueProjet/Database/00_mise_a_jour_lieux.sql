-- =============================================================================
-- SIIP - Module "Banque de projets" : prise en compte des lieux archivés (données conservées)
-- Les sites d'un dossier ne peuvent plus être localisés dans un lieu archivé, sauf s'ils
-- l'étaient déjà avant l'archivage (valeur conservée).
-- Prérequis : module Identification projet mis à jour en v4
--   (Modules/IdentificationProjet/Database/00_mise_a_jour_v4.sql).
-- Rejouable.
--   SQL> @00_mise_a_jour_lieux.sql
-- =============================================================================
SET DEFINE OFF
WHENEVER SQLERROR EXIT SQL.SQLCODE
@@05_package.sql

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
PROMPT Module Banque de projets mis à jour (lieux archivés).
