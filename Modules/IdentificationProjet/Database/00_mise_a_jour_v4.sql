-- =============================================================================
-- SIIP - Module "Identification projet" : MISE À JOUR v3 -> v4 (données conservées)
-- Gestion de la localisation : archivage des lieux (pas de suppression) et historique.
-- Rejouable. À exécuter sur un schéma déjà en v3, connecté au schéma applicatif :
--   SQL> @00_mise_a_jour_v4.sql
-- Ensuite, si le module Banque de projets est installé :
--   SQL> @../../BanqueProjet/Database/00_mise_a_jour_lieux.sql
-- =============================================================================
SET DEFINE OFF
WHENEVER SQLERROR EXIT SQL.SQLCODE
@@20_v4_lieu.sql
@@21_v4_vues.sql
@@22_v4_package_lieu.sql
-- Le package de la fiche refuse désormais les lieux archivés (sauf valeur déjà enregistrée)
@@10_v2_package.sql
PROMPT === Vérification : aucun objet invalide
DECLARE
    v_liste VARCHAR2(4000);
BEGIN
    DBMS_UTILITY.COMPILE_SCHEMA(schema => USER, compile_all => FALSE);
    SELECT LISTAGG(object_type || ' ' || object_name, ', ') WITHIN GROUP (ORDER BY object_name)
      INTO v_liste
      FROM user_objects
     WHERE status = 'INVALID'
       AND (object_name LIKE '%\_IP\_%' ESCAPE '\' OR object_name LIKE 'PKG\_IP\_%' ESCAPE '\');
    IF v_liste IS NOT NULL THEN
        RAISE_APPLICATION_ERROR(-20999, 'Objets invalides : ' || v_liste
            || '. Consultez USER_ERRORS pour le détail.');
    END IF;
END;
/
PROMPT Module Identification projet mis à jour (v4).
