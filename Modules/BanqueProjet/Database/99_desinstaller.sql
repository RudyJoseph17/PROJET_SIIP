-- =============================================================================
-- SIIP - Module "Banque de projets" : désinstallation (SUPPRIME LES DONNÉES)
-- La vue V_BP_PROJET_VALIDE appartient au module Identification projet : elle est conservée.
-- =============================================================================
SET DEFINE OFF
DECLARE
    PROCEDURE executer (p_sql IN VARCHAR2) IS
    BEGIN
        EXECUTE IMMEDIATE p_sql;
    EXCEPTION
        WHEN OTHERS THEN NULL;   -- objet déjà absent
    END;
BEGIN
    executer('DROP PACKAGE pkg_bp_referentiel');
    executer('DROP PACKAGE pkg_bp_dossier');
    FOR v IN (SELECT view_name FROM user_views
               WHERE view_name LIKE 'V\_BP\_%' ESCAPE '\' AND view_name <> 'V_BP_PROJET_VALIDE') LOOP
        executer('DROP VIEW ' || v.view_name);
    END LOOP;
    executer('DROP TABLE tb_bp_grille PURGE');
    executer('DROP TABLE tb_bp_historique PURGE');
    executer('DROP TABLE tb_bp_annexe PURGE');
    executer('DROP TABLE tb_bp_dossier PURGE');
    executer('DROP TABLE tb_bp_question PURGE');
    executer('DROP TABLE tb_bp_rubrique PURGE');
    executer('DROP TABLE tb_bp_referentiel PURGE');
    FOR s IN (SELECT sequence_name FROM user_sequences WHERE sequence_name LIKE 'SEQ\_BP\_%' ESCAPE '\') LOOP
        executer('DROP SEQUENCE ' || s.sequence_name);
    END LOOP;
    FOR t IN (SELECT type_name FROM user_types WHERE type_name LIKE 'T\_BP\_%' ESCAPE '\'
               ORDER BY CASE WHEN typecode = 'COLLECTION' THEN 0 ELSE 1 END) LOOP
        executer('DROP TYPE ' || t.type_name || ' FORCE');
    END LOOP;
END;
/
PROMPT Module Banque de projets désinstallé.
