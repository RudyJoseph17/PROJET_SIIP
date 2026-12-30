-- =============================================================================
-- SIIP - Module "Programmation" : MISE À JOUR « lien Suivi-évaluation » (données conservées)
-- À exécuter une fois sur une base où le module Programmation est déjà installé
-- (le script d'installation du module Suivi-évaluation l'exécute lui-même) :
--   SQL> @00_mise_a_jour_suivi.sql
-- Apports :
--   - F_PR_BILAN_SUIVI, F_PR_EXERCICE_PRECEDENT ;
--   - pièce jointe « bilan » (année 2 et suivantes) : le bilan annuel validé du module Suivi-évaluation en tient lieu ;
--   - demande de décaissement : son approbation exige le bilan annuel validé de l'exercice précédent ;
--   - colonne BILAN_SUIVI_VALIDE de V_PR_PROGRAMMATION.
-- Les scripts rejoués ne contiennent que des CREATE OR REPLACE.
-- =============================================================================
SET DEFINE OFF
WHENEVER SQLERROR EXIT SQL.SQLCODE
PROMPT === Programmation : fonctions et corps des types
@@03_types_corps.sql
PROMPT === Programmation : vues
@@04_vues.sql
PROMPT === Programmation : package
@@05_package.sql
BEGIN
    DBMS_UTILITY.COMPILE_SCHEMA(schema => USER, compile_all => FALSE);
END;
/
PROMPT Module Programmation mis à jour (lien Suivi-évaluation).
