-- =============================================================================
-- SIIP - Module "Suivi-évaluation" : désinstallation (SUPPRIME LES DONNÉES)
-- Le module Programmation reste installé ; ses contrôles liés au bilan annuel sont alors ignorés.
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
    executer('DROP PACKAGE pkg_se_suivi');
    FOR v IN (SELECT view_name FROM user_views WHERE view_name LIKE 'V\_SE\_%' ESCAPE '\') LOOP
        executer('DROP VIEW ' || v.view_name);
    END LOOP;
    -- Tables : les dépendantes d'abord
    executer('DROP TABLE tb_se_grille PURGE');
    executer('DROP TABLE tb_se_annexe PURGE');
    executer('DROP TABLE tb_se_historique PURGE');
    executer('DROP TABLE tb_se_rapport PURGE');
    executer('DROP TABLE tb_se_cheque PURGE');
    executer('DROP TABLE tb_se_depense PURGE');
    executer('DROP TABLE tb_se_autorisation PURGE');
    executer('DROP TABLE tb_se_demarrage PURGE');
    FOR f IN (SELECT object_name FROM user_objects WHERE object_type = 'FUNCTION' AND object_name LIKE 'F\_SE\_%' ESCAPE '\') LOOP
        executer('DROP FUNCTION ' || f.object_name);
    END LOOP;
    FOR s IN (SELECT sequence_name FROM user_sequences WHERE sequence_name LIKE 'SEQ\_SE\_%' ESCAPE '\') LOOP
        executer('DROP SEQUENCE ' || s.sequence_name);
    END LOOP;
    FOR t IN (SELECT type_name FROM user_types WHERE type_name LIKE 'T\_SE\_%' ESCAPE '\'
               ORDER BY CASE WHEN typecode = 'COLLECTION' THEN 0 ELSE 1 END) LOOP
        executer('DROP TYPE ' || t.type_name || ' FORCE');
    END LOOP;
END;
/
PROMPT Module Suivi-évaluation désinstallé.
