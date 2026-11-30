-- =============================================================================
-- SIIP - Module "Programmation" : test de bout en bout (base de TEST uniquement)
--   SQL> SET SERVEROUTPUT ON
--   SQL> @tests/test_circuit.sql
-- Crée un projet inscrit fictif (coût 120, durée 30 mois), le programme sur 2026-2027, vérifie les
-- contrôles (campagne, coût total, durée), fait passer la programmation par l'UEP et la grille du MPCE,
-- saisit et approuve le vote, formule et valide la demande de décaissement, puis teste l'ajustement
-- après un vote rectificatif. ROLLBACK à la fin.
-- =============================================================================
SET SERVEROUTPUT ON SIZE UNLIMITED
SET DEFINE OFF
DECLARE
    v_fiche   NUMBER;
    v_dossier NUMBER;
    v_prog    NUMBER;
    v_prog2   NUMBER;
    v_prog3   NUMBER;
    v_grille  NUMBER;
    v_camp    NUMBER;
    v_vote    NUMBER;
    v_dec     NUMBER;
    v_annexe  NUMBER;
    v_p       t_pr_programmation;
    v_json    CLOB;
    c_promo   CONSTANT VARCHAR2(10) := 'U-TEST';

    PROCEDURE ok (p_cond BOOLEAN, p_msg VARCHAR2) IS
    BEGIN
        IF NOT NVL(p_cond, FALSE) THEN
            RAISE_APPLICATION_ERROR(-20900, 'ÉCHEC : ' || p_msg);
        END IF;
        DBMS_OUTPUT.PUT_LINE('OK   ' || p_msg);
    END;

    FUNCTION prog (p_id NUMBER) RETURN t_pr_programmation IS
        v t_pr_programmation;
    BEGIN
        SELECT VALUE(p) INTO v FROM tb_pr_programmation p WHERE p.id_programmation = p_id;
        RETURN v;
    END;

    FUNCTION statut_dec RETURN VARCHAR2 IS
        s VARCHAR2(20);
    BEGIN
        SELECT x.statut INTO s FROM tb_pr_decaissement x WHERE x.id_decaissement = v_dec;
        RETURN s;
    END;

    PROCEDURE joindre (p_id NUMBER, p_dec NUMBER, p_cat VARCHAR2) IS
        v NUMBER;
    BEGIN
        pkg_pr_programmation.ajouter_annexe(p_id, p_dec, p_cat, LOWER(p_cat) || '.pdf', 'application/pdf',
                                            UTL_RAW.CAST_TO_RAW('test'), NULL, 'Test', v);
    END;

    -- Répond Oui à tout, décision VALIDEE, et fait passer la grille en cours par les trois signataires
    PROCEDURE valider_grille (p_domaine VARCHAR2, p_id NUMBER) IS
        g NUMBER;
    BEGIN
        SELECT g.id_grille INTO g FROM tb_pr_grille g
         WHERE g.domaine = p_domaine AND NVL(g.id_programmation, g.id_decaissement) = p_id AND g.statut = 'EN_ANALYSE';
        FOR r IN (SELECT r.numero FROM tb_pr_grille x, TABLE(x.reponses) r WHERE x.id_grille = g) LOOP
            pkg_pr_programmation.repondre(g, r.numero, 'OUI', NULL);
        END LOOP;
        pkg_pr_programmation.maj_grille(g, NULL, NULL, 'VALIDEE', NULL);
        pkg_pr_programmation.action_grille(g, 'ANALYSTE_TRANSMETTRE', NULL, 'U-ANA', 'Analyste');
        pkg_pr_programmation.action_grille(g, 'CHEF_VALIDER', NULL, 'U-CHEF', 'Chef');
        pkg_pr_programmation.action_grille(g, 'DIRECTEUR_APPROUVER', NULL, 'U-DIR', 'Directeur');
    END;

    PROCEDURE saisir (p_id NUMBER, p_qte NUMBER, p_tp NUMBER, p_mu NUMBER) IS
    BEGIN
        v_json := '{"activites":[{"noActivite":1,"description":"Gros œuvre","resultats":"Bâtiment hors d''eau","indicateur":"PV de réception",'
               || '"unite":"lot","quantite":' || p_qte || ',"coutUnitaire":1,"mois":"111111111111","trimestres":['
               || (p_qte / 4) || ',' || (p_qte / 4) || ',' || (p_qte / 4) || ',' || (p_qte / 4) || ']}],'
               || '"moyens":[{"rubrique":"46","detail":"Marché de travaux","noActivite":1,"unite":"lot","quantite":1,"coutUnitaire":' || p_qte
               || ',"sources":{"TP":' || p_tp || ',"MU":' || p_mu || '}}],'
               || '"calendrier":[{"categorie":"RN","groupe":"4","montants":[' || (p_tp / 4) || ',' || (p_tp / 4) || ',' || (p_tp / 4) || ',' || (p_tp / 4) || ']},'
               || '{"categorie":"RE","groupe":"4","montants":[' || (p_mu / 4) || ',' || (p_mu / 4) || ',' || (p_mu / 4) || ',' || (p_mu / 4) || ']}],'
               || '"roles":[{"ordre":1,"responsabilites":"Pilote le projet"},{"ordre":2,"responsabilites":"Exécute"}],'
               || '"agents":[{"nom":"UEP","fonction":"Suivi","type":"AGENT_SUIVI"}],'
               || '"risques":[{"description":"Hausse des prix","nature":"ECONOMIQUE","strategie":"Révision des prix"}]}';
        pkg_pr_programmation.maj_programmation(p_id, 'BM-1', 'Test', 'Promoteur', 'Coordonnateur', '2800-0000', NULL,
            'test@exemple.ht', CASE WHEN prog(p_id).type_version <> 'INITIALE' THEN 'Ajustement au vote' END,
            'Résumé du projet', 'Progrès', NULL, 'Objectif de l''exercice', 'Comité trimestriel', NULL, 'Visites mensuelles',
            'Écart justifié', v_json);
    END;
BEGIN
    -- 1. Projet inscrit fictif : 2 activités (coût 120 sur 3 années), 30 mois, 2 parties prenantes
    pkg_ip_identification.creer_fiche(c_promo, 'Promoteur Test', 'MENFP', 'test@exemple.ht', v_fiche);
    UPDATE tb_ip_fiche f SET f.statut = 'APPROUVEE_DIP', f.titre_projet = 'Centre de formation (test)' WHERE f.id_fiche = v_fiche;
    pkg_ip_etude.ouvrir_phase(v_fiche, 'ETUDES_PROJET');
    UPDATE tb_ip_etude e SET e.statut = 'APPROUVEE_DIP', e.date_validation = SYSDATE
     WHERE e.id_fiche = v_fiche AND e.phase = 'ETUDES_PROJET';
    pkg_bp_dossier.creer_dossier(v_fiche, c_promo, 'Promoteur Test', 'MENFP', v_dossier);
    UPDATE tb_bp_dossier d
       SET d.statut = 'APPROUVEE_DIP', d.date_inscription = SYSDATE, d.duree_mois = 30,
           d.activites = t_bp_activite_tab(t_bp_activite(1, 'Construction', 'd', 'r', 'lot', 1, 100, '[1,2]'),
                                           t_bp_activite(2, 'Équipement', 'd', 'r', 'lot', 1, 20, '[2]')),
           d.couts = t_bp_cout_tab(t_bp_cout(1, 1, '46', t_bp_montants(60, 40, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL)),
                                   t_bp_cout(2, 1, '40', t_bp_montants(NULL, 20, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL))),
           d.parties = t_bp_partie_tab(
               t_bp_partie(1, 'TUTELLE', 'MENFP', NULL, 'ENTITE_PUBLIQUE', 'LOCALE', 'X', NULL, NULL, '1', NULL, NULL),
               t_bp_partie(2, 'EXECUTION', 'UGP', NULL, 'ENTITE_PUBLIQUE', 'LOCALE', 'Y', NULL, NULL, '2', NULL, NULL))
     WHERE d.id_dossier = v_dossier;
    ok(TRUE, 'projet inscrit fictif ' || v_dossier);

    -- 2. Création et saisie
    pkg_pr_programmation.creer_programmation(v_dossier, '2026-2027', c_promo, 'Promoteur Test', 'MENFP',
                                             'Test', 'Promoteur', 'test@exemple.ht', '3700-0000', v_prog);
    v_p := prog(v_prog);
    ok(v_p.statut = 'BROUILLON' AND v_p.annee_projet() = 1 AND v_p.nb_exercices() = 3 AND v_p.mois_disponibles() = 12,
       'programmation créée : année 1 sur 3, 12 mois disponibles');
    ok(v_p.roles.COUNT = 2, 'rôles des 2 parties prenantes repris du document définitif');
    BEGIN
        pkg_pr_programmation.creer_programmation(v_dossier, '2026-2027', c_promo, 'P', NULL, NULL, NULL, NULL, NULL, v_prog2);
        ok(FALSE, 'doublon d''exercice refusé');
    EXCEPTION WHEN OTHERS THEN ok(SQLCODE = -20016, 'une seule programmation par projet et par exercice');
    END;

    saisir(v_prog, 60, 20, 40);
    joindre(v_prog, NULL, 'ORGANIGRAMME');
    joindre(v_prog, NULL, 'PPM');
    v_p := prog(v_prog);
    ok(v_p.total() = 60 AND v_p.total_rn() = 20 AND v_p.total_re() = 40, 'totaux : 60 = RN 20 + RE 40');
    ok(v_p.manques() IS NULL, 'programmation complète : ' || NVL(v_p.manques(), '(aucun manque)'));

    -- 3. Campagne : pas de soumission sans campagne ouverte
    BEGIN
        pkg_pr_programmation.changer_statut(v_prog, 'SOUMETTRE', NULL, c_promo, 'Promoteur');
        ok(FALSE, 'soumission sans campagne refusée');
    EXCEPTION WHEN OTHERS THEN ok(SQLCODE = -20019, 'soumission refusée sans campagne ouverte');
    END;
    pkg_pr_budget.ouvrir_campagne('2026-2027', 'INITIALE', NULL, SYSDATE + 30, 'U-DIR', 'Directeur', v_camp);
    ok(pkg_pr_programmation.campagne_ouverte('2026-2027') = 1, 'campagne initiale ouverte (date limite J+30)');

    -- 4. Circuit : UEP puis grille MPCE
    pkg_pr_programmation.changer_statut(v_prog, 'SOUMETTRE', NULL, c_promo, 'Promoteur');
    pkg_pr_programmation.changer_statut(v_prog, 'UEP_APPROUVER', NULL, 'U-UEP', 'UEP');
    ok(prog(v_prog).statut = 'TRANSMISE_DIP', 'transmise au MPCE');
    SELECT COUNT(*) INTO v_grille FROM tb_pr_grille g WHERE g.id_programmation = v_prog AND g.statut = 'EN_ANALYSE';
    ok(v_grille = 1, 'grille d''analyse générée');
    SELECT g.id_grille INTO v_grille FROM tb_pr_grille g WHERE g.id_programmation = v_prog;
    BEGIN
        pkg_pr_programmation.action_grille(v_grille, 'ANALYSTE_TRANSMETTRE', NULL, 'U-ANA', 'Analyste');
        ok(FALSE, 'grille incomplète refusée');
    EXCEPTION WHEN OTHERS THEN ok(SQLCODE = -20011, 'grille incomplète refusée');
    END;
    FOR r IN (SELECT r.numero FROM tb_pr_grille x, TABLE(x.reponses) r WHERE x.id_grille = v_grille) LOOP
        pkg_pr_programmation.repondre(v_grille, r.numero, CASE WHEN r.numero = 1 THEN 'NON' ELSE 'OUI' END, NULL);
    END LOOP;
    pkg_pr_programmation.maj_grille(v_grille, NULL, NULL, 'VALIDEE', NULL);
    BEGIN
        pkg_pr_programmation.action_grille(v_grille, 'ANALYSTE_TRANSMETTRE', NULL, 'U-ANA', 'Analyste');
        ok(FALSE, 'réponse Non sans commentaire refusée');
    EXCEPTION WHEN OTHERS THEN ok(SQLCODE = -20011, 'commentaire obligatoire pour une réponse Non');
    END;
    valider_grille('PROGRAMMATION', v_prog);
    v_p := prog(v_prog);
    ok(v_p.statut = 'APPROUVEE_DIP' AND v_p.date_validation IS NOT NULL, 'programmation validée par le Directeur');

    -- 5. Pas de décaissement sans vote
    BEGIN
        pkg_pr_programmation.creer_decaissement(v_prog, c_promo, 'Promoteur', v_dec);
        ok(FALSE, 'décaissement sans vote refusé');
    EXCEPTION WHEN OTHERS THEN ok(SQLCODE = -20021, 'décaissement refusé : aucun montant voté');
    END;

    -- 6. Vote : Chef de Service DIP -> Directeur DIP
    pkg_pr_budget.enregistrer_vote(v_dossier, '2026-2027', 'Loi de finances 2026-2027', 'PIP-001',
                                   20, 0, 0, 0, 0, 40, 0, 'U-CHEF', 'Chef', v_vote);
    pkg_pr_budget.action_vote(v_vote, 'SOUMETTRE', NULL, 'U-CHEF', 'Chef');
    ok(f_pr_conforme(v_prog) = 0, 'vote non encore approuvé : pas de conformité');
    pkg_pr_budget.action_vote(v_vote, 'APPROUVER', NULL, 'U-DIR', 'Directeur');
    ok(f_pr_conforme(v_prog) = 1, 'vote approuvé égal aux montants programmés');
    BEGIN
        pkg_pr_programmation.nouvelle_version(v_prog, 'AJUSTEMENT', 'test', c_promo, 'Promoteur', v_prog2);
        ok(FALSE, 'ajustement refusé si conforme');
    EXCEPTION WHEN OTHERS THEN ok(SQLCODE = -20022, 'aucune modification autorisée quand voté = programmé');
    END;

    -- 7. Demande de décaissement (même circuit, grille DECAISSEMENT)
    pkg_pr_programmation.creer_decaissement(v_prog, c_promo, 'Promoteur', v_dec);
    BEGIN
        pkg_pr_programmation.changer_statut_decaissement(v_dec, 'SOUMETTRE', NULL, c_promo, 'Promoteur');
        ok(FALSE, 'demande sans lettre refusée');
    EXCEPTION WHEN OTHERS THEN ok(SQLCODE = -20003, 'demande refusée sans lettre de demande signée');
    END;
    joindre(NULL, v_dec, 'LETTRE');
    pkg_pr_programmation.changer_statut_decaissement(v_dec, 'SOUMETTRE', NULL, c_promo, 'Promoteur');
    pkg_pr_programmation.changer_statut_decaissement(v_dec, 'UEP_APPROUVER', NULL, 'U-UEP', 'UEP');
    valider_grille('DECAISSEMENT', v_dec);
    ok(statut_dec = 'APPROUVEE_DIP', 'demande de décaissement validée (60)');
    BEGIN
        pkg_pr_programmation.creer_decaissement(v_prog, c_promo, 'Promoteur', v_annexe);
        ok(FALSE, 'deuxième demande refusée');
    EXCEPTION WHEN OTHERS THEN ok(SQLCODE = -20021, 'une seule demande par projet et par exercice');
    END;

    -- 8. Vote rectificatif différent -> ajustement (circuit complet), contrôle bloquant source par source
    pkg_pr_budget.enregistrer_vote(v_dossier, '2026-2027', 'Loi rectificative', 'PIP-001',
                                   16, 0, 0, 0, 0, 40, 0, 'U-CHEF', 'Chef', v_vote);
    pkg_pr_budget.action_vote(v_vote, 'SOUMETTRE', NULL, 'U-CHEF', 'Chef');
    pkg_pr_budget.action_vote(v_vote, 'APPROUVER', NULL, 'U-DIR', 'Directeur');
    ok(f_pr_conforme(v_prog) = 0, 'vote rectificatif différent : alerte « Ajuster »');
    pkg_pr_programmation.nouvelle_version(v_prog, 'AJUSTEMENT', 'Ajustement au vote rectificatif', c_promo, 'Promoteur', v_prog2);
    ok(prog(v_prog2).num_version = 2 AND prog(v_prog2).statut = 'BROUILLON', 'version 2 créée en brouillon');
    ok(prog(v_prog2).manques() LIKE '%:!Ajustement : Trésor public%', 'bloquant : Trésor public programmé ≠ voté');
    saisir(v_prog2, 56, 16, 40);
    ok(prog(v_prog2).manques() IS NULL, 'version 2 ajustée et complète : ' || NVL(prog(v_prog2).manques(), '(aucun manque)'));
    pkg_pr_budget.clore_campagne(v_camp);
    pkg_pr_programmation.changer_statut(v_prog2, 'SOUMETTRE', NULL, c_promo, 'Promoteur');
    ok(prog(v_prog2).statut = 'SOUMISE_UEP', 'ajustement soumis malgré la campagne close');
    pkg_pr_programmation.changer_statut(v_prog2, 'UEP_APPROUVER', NULL, 'U-UEP', 'UEP');
    valider_grille('PROGRAMMATION', v_prog2);
    ok(prog(v_prog2).statut = 'APPROUVEE_DIP' AND prog(v_prog).statut = 'ARCHIVEE', 'version 2 validée, version 1 archivée');
    ok(f_pr_conforme(v_prog2) = 1, 'version 2 conforme au vote rectificatif');

    -- 9. Coût total et durée (exercices suivants)
    pkg_pr_programmation.creer_programmation(v_dossier, '2027-2028', c_promo, 'Promoteur Test', 'MENFP',
                                             'Test', 'Promoteur', 'test@exemple.ht', NULL, v_prog3);
    saisir(v_prog3, 72, 32, 40);
    ok(prog(v_prog3).annee_projet() = 2, 'exercice 2027-2028 = année 2');
    ok(prog(v_prog3).manques() LIKE '%:!Coût total du projet dépassé%', 'bloquant : 56 + 72 > coût total 120');
    pkg_pr_programmation.supprimer_programmation(v_prog3);
    pkg_pr_programmation.creer_programmation(v_dossier, '2029-2030', c_promo, 'Promoteur Test', 'MENFP',
                                             'Test', 'Promoteur', 'test@exemple.ht', NULL, v_prog3);
    ok(prog(v_prog3).annee_projet() = 4 AND prog(v_prog3).manques() LIKE '%1:!Durée du projet dépassée%',
       'bloquant : 2029-2030 = année 4 > 3 exercices (30 mois)');

    DBMS_OUTPUT.PUT_LINE('=== Tous les tests sont passés.');
    ROLLBACK;
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        RAISE;
END;
/
