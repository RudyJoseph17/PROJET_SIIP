-- =============================================================================
-- SIIP - Module "Programmation" : désinstallation (SUPPRIME LES DONNÉES)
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
    executer('DROP PACKAGE pkg_pr_budget');
    executer('DROP PACKAGE pkg_pr_programmation');
    FOR v IN (SELECT view_name FROM user_views WHERE view_name LIKE 'V\_PR\_%' ESCAPE '\') LOOP
        executer('DROP VIEW ' || v.view_name);
    END LOOP;
    -- Tables : les dépendantes d'abord
    executer('DROP TABLE tb_pr_grille PURGE');
    executer('DROP TABLE tb_pr_historique PURGE');
    executer('DROP TABLE tb_pr_annexe PURGE');
    executer('DROP TABLE tb_pr_decaissement PURGE');
    executer('DROP TABLE tb_pr_vote PURGE');
    executer('DROP TABLE tb_pr_campagne PURGE');
    executer('DROP TABLE tb_pr_programmation PURGE');
    executer('DROP TABLE tb_pr_question PURGE');
    executer('DROP FUNCTION f_pr_conforme');
    executer('DROP FUNCTION f_pr_bilan_suivi');
    executer('DROP FUNCTION f_pr_exercice_precedent');
    executer('DROP FUNCTION f_pr_vote_vigueur');
    executer('DROP FUNCTION f_pr_debut_exercice');
    FOR s IN (SELECT sequence_name FROM user_sequences WHERE sequence_name LIKE 'SEQ\_PR\_%' ESCAPE '\') LOOP
        executer('DROP SEQUENCE ' || s.sequence_name);
    END LOOP;
    FOR t IN (SELECT type_name FROM user_types WHERE type_name LIKE 'T\_PR\_%' ESCAPE '\'
               ORDER BY CASE WHEN typecode = 'COLLECTION' THEN 0 ELSE 1 END) LOOP
        executer('DROP TYPE ' || t.type_name || ' FORCE');
    END LOOP;
END;
/
PROMPT Module Programmation désinstallé.
