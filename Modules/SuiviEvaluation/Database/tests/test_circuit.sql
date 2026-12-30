-- =============================================================================
-- SIIP - Module "Suivi-évaluation" : test de bout en bout (base de TEST uniquement)
--   SQL> SET SERVEROUTPUT ON
--   SQL> @tests/test_circuit.sql
-- Crée un projet inscrit fictif (coût 120 : TP 60 + MU 60, 30 mois) programmé et voté sur l'exercice précédent
-- et sur l'exercice courant, puis vérifie : date de démarrage (UEP, Admin), autorisations et dépenses
-- (contrôle bloquant dépenses <= décaissements), rapport trimestriel (UEP, grille DSEIP « À corriger » puis
-- « Validé »), bilan annuel (répartition de la balance) et le lien avec le module Programmation. ROLLBACK à la fin.
-- =============================================================================
SET SERVEROUTPUT ON SIZE UNLIMITED
SET DEFINE OFF
DECLARE
    v_fiche   NUMBER;
    v_dossier NUMBER;
    v_prog_p  NUMBER;
    v_prog_c  NUMBER;
    v_ap      NUMBER;
    v_ap2     NUMBER;
    v_dep     NUMBER;
    v_dep2    NUMBER;
    v_rap     NUMBER;
    v_bil     NUMBER;
    v_grille  NUMBER;
    v_annexe  NUMBER;
    v_nb      NUMBER;
    v_texte   CLOB;
    v_ex      VARCHAR2(9) := f_se_exercice(SYSDATE);
    v_exp     VARCHAR2(9);
    v_ex_suiv VARCHAR2(9);
    v_trim    NUMBER := f_se_trimestre(SYSDATE);
    c_promo   CONSTANT VARCHAR2(10) := 'U-TEST';

    PROCEDURE ok (p_cond BOOLEAN, p_msg VARCHAR2) IS
    BEGIN
        IF NOT NVL(p_cond, FALSE) THEN
            RAISE_APPLICATION_ERROR(-20900, 'ÉCHEC : ' || p_msg);
        END IF;
        DBMS_OUTPUT.PUT_LINE('OK   ' || p_msg);
    END;

    PROCEDURE refus (p_sql VARCHAR2, p_code NUMBER, p_msg VARCHAR2) IS
    BEGIN
        EXECUTE IMMEDIATE 'BEGIN ' || p_sql || '; END;';
        ok(FALSE, p_msg);
    EXCEPTION WHEN OTHERS THEN
        IF SQLCODE = -20900 THEN RAISE; END IF;
        ok(SQLCODE = p_code, p_msg || ' (' || SQLCODE || ')');
    END;

    FUNCTION rapport (p_id NUMBER) RETURN t_se_rapport IS
        v t_se_rapport;
    BEGIN
        SELECT VALUE(r) INTO v FROM tb_se_rapport r WHERE r.id_rapport = p_id;
        RETURN v;
    END;

    FUNCTION grille_en_cours (p_rap NUMBER) RETURN NUMBER IS
        g NUMBER;
    BEGIN
        SELECT g.id_grille INTO g FROM tb_se_grille g WHERE g.id_rapport = p_rap AND g.statut = 'EN_ANALYSE';
        RETURN g;
    END;

    PROCEDURE programmer (p_ex VARCHAR2, p_tp NUMBER, p_mu NUMBER, p_id OUT NUMBER) IS
        q NUMBER := p_tp + p_mu;
    BEGIN
        pkg_pr_programmation.creer_programmation(v_dossier, p_ex, c_promo, 'Promoteur Test', 'MENFP',
                                                 'Test', 'Promoteur', 'test@exemple.ht', '3700-0000', p_id);
        pkg_pr_programmation.maj_programmation(p_id, NULL, 'Test', 'Promoteur', 'Coordonnateur', '2800-0000', NULL,
            'test@exemple.ht', NULL, 'Résumé', 'Progrès', NULL, 'Objectif', NULL, NULL, NULL, NULL,
            '{"activites":[{"noActivite":1,"description":"Gros œuvre","resultats":"Bâtiment","indicateur":"PV","unite":"lot",'
            || '"quantite":' || q || ',"coutUnitaire":1,"mois":"111111111111","trimestres":[' || (q / 4) || ',' || (q / 4) || ','
            || (q / 4) || ',' || (q / 4) || ']}],"moyens":[{"rubrique":"46","detail":"Travaux","noActivite":1,"unite":"lot",'
            || '"quantite":1,"coutUnitaire":' || q || ',"sources":{"TP":' || p_tp || ',"MU":' || p_mu || '}}]}');
        UPDATE tb_pr_programmation p SET p.statut = 'APPROUVEE_DIP', p.date_validation = SYSDATE WHERE p.id_programmation = p_id;
        INSERT INTO tb_pr_vote
        VALUES (t_pr_vote(seq_pr_vote.NEXTVAL, v_dossier, p_ex, 1, 'INITIALE', 'Loi de finances ' || p_ex, 'PIP-TEST',
                          t_pr_repartition(p_tp, 0, 0, 0, 0, p_mu, 0), 'APPROUVE', NULL, 'U-CHEF', 'Chef', SYSDATE,
                          'U-DIR', 'Directeur', SYSDATE, NULL));
    END;

    PROCEDURE joindre_releve (p_rap NUMBER) IS
        v NUMBER;
    BEGIN
        pkg_se_suivi.ajouter_annexe(p_rap, 'RELEVE', 'releve.pdf', 'application/pdf', UTL_RAW.CAST_TO_RAW('test'), NULL, 'Test', v);
    END;

    PROCEDURE grille (p_rap NUMBER, p_decision VARCHAR2, p_reco VARCHAR2) IS
        g NUMBER := grille_en_cours(p_rap);
    BEGIN
        pkg_se_suivi.maj_grille(g, 'Dossier reçu', 'Historique', 1, 'CORR,RELEVE', 'Pièces conformes', 'TRIM', NULL,
                                'Considérant les informations présentées', p_reco, p_decision);
        pkg_se_suivi.action_grille(g, 'ANALYSTE_TRANSMETTRE', NULL, 'U-ANA', 'Analyste DSEIP');
        pkg_se_suivi.action_grille(g, 'CHEF_VALIDER', NULL, 'U-CHEF', 'Chef SESPIP');
        pkg_se_suivi.action_grille(g, 'DIRECTEUR_APPROUVER', NULL, 'U-DIR', 'Directeur DSEIP');
    END;
BEGIN
    v_exp := (TO_NUMBER(SUBSTR(v_ex, 1, 4)) - 1) || '-' || SUBSTR(v_ex, 1, 4);
    v_ex_suiv := SUBSTR(v_ex, 6, 4) || '-' || (TO_NUMBER(SUBSTR(v_ex, 6, 4)) + 1);

    -- 1. Projet inscrit fictif, programmé et voté sur l'exercice précédent et l'exercice courant
    pkg_ip_identification.creer_fiche(c_promo, 'Promoteur Test', 'MENFP', 'test@exemple.ht', v_fiche);
    UPDATE tb_ip_fiche f SET f.statut = 'APPROUVEE_DIP', f.titre_projet = 'Centre de formation (test suivi)' WHERE f.id_fiche = v_fiche;
    pkg_ip_etude.ouvrir_phase(v_fiche, 'ETUDES_PROJET');
    UPDATE tb_ip_etude e SET e.statut = 'APPROUVEE_DIP', e.date_validation = SYSDATE WHERE e.id_fiche = v_fiche AND e.phase = 'ETUDES_PROJET';
    pkg_bp_dossier.creer_dossier(v_fiche, c_promo, 'Promoteur Test', 'MENFP', v_dossier);
    UPDATE tb_bp_dossier d
       SET d.statut = 'APPROUVEE_DIP', d.date_inscription = SYSDATE - 400, d.duree_mois = 30,
           d.activites = t_bp_activite_tab(t_bp_activite(1, 'Construction', 'd', 'r', 'lot', 1, 100, '[1,2]'),
                                           t_bp_activite(2, 'Équipement', 'd', 'r', 'lot', 1, 20, '[2]')),
           d.couts = t_bp_cout_tab(t_bp_cout(1, 1, '46', t_bp_montants(60, 40, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL)),
                                   t_bp_cout(2, 1, '40', t_bp_montants(NULL, 20, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL))),
           d.sources = t_bp_source_tab(
               t_bp_source(1, 'RN', 'TRESOR_PUBLIC', NULL, 'PUBLIC', t_bp_montants(30, 30, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL)),
               t_bp_source(2, 'RE', 'MULTILATERAL', 'BID', 'PRET', t_bp_montants(30, 30, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL))),
           d.parties = t_bp_partie_tab(
               t_bp_partie(1, 'TUTELLE', 'MENFP', NULL, 'ENTITE_PUBLIQUE', 'LOCALE', 'X', NULL, NULL, '1', NULL, NULL),
               t_bp_partie(2, 'EXECUTION', 'UGP', NULL, 'ENTITE_PUBLIQUE', 'LOCALE', 'Y', NULL, NULL, '2', NULL, NULL))
     WHERE d.id_dossier = v_dossier;
    programmer(v_exp, 20, 30, v_prog_p);
    programmer(v_ex, 20, 30, v_prog_c);
    SELECT COUNT(*) INTO v_nb FROM v_se_projet p WHERE p.id_dossier = v_dossier;
    ok(v_nb = 1, 'projet listé (programmation validée) : ' || v_dossier);
    ok(f_se_prevision(v_dossier, NULL, 'RN') = 60 AND f_se_prevision(v_dossier, 'MU', NULL) = 60, 'prévisions : RN 60, MU 60');
    SELECT COUNT(*) INTO v_nb FROM v_se_exercice x WHERE x.id_dossier = v_dossier;
    ok(v_nb = 2, 'deux exercices aux montants votés approuvés');

    -- 2. Date de démarrage effective : promoteur -> UEP ; ensuite seul l'Admin la modifie
    refus('DECLARE x NUMBER; BEGIN pkg_se_suivi.creer_rapport(' || v_dossier || ', ''ANNUEL'', ''' || v_exp
          || ''', NULL, ''U-TEST'', ''P'', ''MENFP'', x); END', -20016, 'rapport refusé sans date de démarrage validée');
    refus('pkg_se_suivi.saisir_demarrage(' || v_dossier || ', SYSDATE, ''EXECUTION'', ''U-AUTRE'', ''Autre'')', -20016,
          'date saisie par un autre que le promoteur refusée');
    pkg_se_suivi.saisir_demarrage(v_dossier, f_se_debut_exercice(v_exp) + 4, 'EXECUTION', c_promo, 'Promoteur');
    refus('pkg_se_suivi.action_demarrage(' || v_dossier || ', ''UEP_COMPLEMENT'', NULL, ''U-UEP'', ''UEP'')', -20005,
          'complément sans commentaire refusé');
    pkg_se_suivi.action_demarrage(v_dossier, 'UEP_VALIDER', NULL, 'U-UEP', 'UEP');
    ok(f_se_demarrage(v_dossier) = f_se_debut_exercice(v_exp) + 4, 'date de démarrage validée par l''UEP');
    refus('pkg_se_suivi.saisir_demarrage(' || v_dossier || ', SYSDATE, ''EXECUTION'', ''U-TEST'', ''P'')', -20002,
          'date validée : modification refusée au promoteur');
    pkg_se_suivi.saisir_demarrage(v_dossier, f_se_debut_exercice(v_exp) + 5, 'EXECUTION', 'U-ADMIN', 'Admin', 1);
    ok(f_se_demarrage(v_dossier) = f_se_debut_exercice(v_exp) + 5, 'date modifiée par l''Admin, toujours validée');

    -- 3. Autorisations (validées par l'UEP = décaissements)
    v_ap := NULL;
    pkg_se_suivi.enregistrer_autorisation(v_ap, v_dossier, v_ex, TRUNC(SYSDATE), 'AP-1', 'TP', 10, 'Tranche 1', c_promo, 'P', 'MENFP');
    v_ap2 := NULL;
    pkg_se_suivi.enregistrer_autorisation(v_ap2, v_dossier, v_ex, f_se_debut_exercice(v_exp) + 10, 'AP-0', 'TP', 5, NULL, c_promo, 'P', 'MENFP');
    refus('pkg_se_suivi.action_autorisation(' || v_ap2 || ', ''SOUMETTRE'', NULL, ''U-TEST'', ''P'')', -20003,
          'autorisation datée hors de l''exercice refusée');
    pkg_se_suivi.supprimer_autorisation(v_ap2);
    pkg_se_suivi.action_autorisation(v_ap, 'SOUMETTRE', NULL, c_promo, 'P');
    ok(f_se_decaisse(v_dossier, v_ex, 'TP') = 0, 'autorisation soumise : pas encore de décaissement');
    pkg_se_suivi.action_autorisation(v_ap, 'UEP_VALIDER', NULL, 'U-UEP', 'UEP');
    ok(f_se_decaisse(v_dossier, v_ex, 'TP') = 10, 'autorisation validée par l''UEP = décaissement de 10');

    -- 4. Dépenses : cumul par source <= décaissements validés ; ligne des voies et moyens
    v_dep := NULL;
    pkg_se_suivi.enregistrer_depense(v_dep, v_dossier, v_ex, TRUNC(SYSDATE), 'RQ-1', 'Décompte 1', 'Entreprise', 1, '46', 'TP', 12,
                                     c_promo, 'P', 'MENFP');
    refus('pkg_se_suivi.action_depense(' || v_dep || ', ''SOUMETTRE'', NULL, ''U-TEST'', ''P'')', -20003,
          'dépense de 12 > décaissement de 10 refusée');
    pkg_se_suivi.enregistrer_depense(v_dep, v_dossier, v_ex, TRUNC(SYSDATE), 'RQ-1', 'Décompte 1', 'Entreprise', 1, '46', 'TP', 8,
                                     c_promo, 'P', 'MENFP');
    pkg_se_suivi.action_depense(v_dep, 'SOUMETTRE', NULL, c_promo, 'P');
    pkg_se_suivi.action_depense(v_dep, 'UEP_VALIDER', NULL, 'U-UEP', 'UEP');
    v_dep2 := NULL;
    pkg_se_suivi.enregistrer_depense(v_dep2, v_dossier, v_ex, TRUNC(SYSDATE), 'RQ-2', 'Mobilier', 'Fournisseur', 2, '40', 'TP', 1,
                                     c_promo, 'P', 'MENFP');
    refus('pkg_se_suivi.action_depense(' || v_dep2 || ', ''SOUMETTRE'', NULL, ''U-TEST'', ''P'')', -20003,
          'dépense hors des voies et moyens de la programmation refusée');
    pkg_se_suivi.enregistrer_depense(v_dep2, v_dossier, v_ex, TRUNC(SYSDATE), 'RQ-2', 'Travaux', 'Entreprise', 1, '46', 'TP', 3,
                                     c_promo, 'P', 'MENFP');
    refus('pkg_se_suivi.action_depense(' || v_dep2 || ', ''SOUMETTRE'', NULL, ''U-TEST'', ''P'')', -20003,
          'cumul des dépenses 8 + 3 > 10 refusé');
    pkg_se_suivi.supprimer_depense(v_dep2);
    pkg_se_suivi.maj_cheque(v_dossier, v_ex, 'TP', 0.5, 'U-ANA', 'Analyste DSEIP');
    SELECT c.montant INTO v_nb FROM tb_se_cheque c WHERE c.id_dossier = v_dossier AND c.exercice = v_ex AND c.source = 'TP';
    ok(v_nb = 0.5, 'chèques non retrouvés saisis par l''Analyste DSEIP');

    -- 5. Rapport trimestriel du trimestre en cours
    pkg_se_suivi.creer_rapport(v_dossier, 'TRIMESTRIEL', v_ex, v_trim, c_promo, 'Promoteur Test', 'MENFP', v_rap);
    ok(rapport(v_rap).physique.COUNT = 1, 'rapport créé avec les activités programmées');
    refus('DECLARE x NUMBER; BEGIN pkg_se_suivi.creer_rapport(' || v_dossier || ', ''TRIMESTRIEL'', ''' || v_ex || ''', '
          || v_trim || ', ''U-TEST'', ''P'', ''MENFP'', x); END', -20016, 'un seul rapport par trimestre');
    refus('pkg_se_suivi.action_rapport(' || v_rap || ', ''SOUMETTRE'', NULL, ''U-TEST'', ''P'')', -20003, 'rapport incomplet refusé');
    pkg_se_suivi.maj_rapport(v_rap,
        '{"textes":[{"cle":"N151","texte":"Conditionnalités BID"},{"cle":"N213","texte":"a"},{"cle":"N223","texte":"b"},'
        || '{"cle":"N323","texte":"c"},{"cle":"N333","texte":"d"},{"cle":"N342","texte":"e"},{"cle":"N362","texte":"f"},'
        || '{"cle":"R411","texte":"g"},{"cle":"R412","texte":"h"},{"cle":"R413","texte":"i"},{"cle":"R42","texte":"j"}],'
        || '"physique":[{"noActivite":1,"quantite":5,"resultats":"Fondations","ecarts":null}]}');
    ok(rapport(v_rap).manques() LIKE '%relevé de dépenses%' AND INSTR(rapport(v_rap).manques(), '|') = 0,
       'seul manque : le relevé de dépenses');
    joindre_releve(v_rap);
    ok(rapport(v_rap).manques() IS NULL AND rapport(v_rap).progression() = 100, 'rapport complet (100 %)');
    pkg_se_suivi.action_rapport(v_rap, 'SOUMETTRE', NULL, c_promo, 'P');
    refus('pkg_se_suivi.action_rapport(' || v_rap || ', ''UEP_COMPLEMENT'', NULL, ''U-UEP'', ''UEP'')', -20005,
          'complément de l''UEP sans commentaire refusé');
    refus('pkg_se_suivi.action_rapport(' || v_rap || ', ''UEP_REJETER'', ''x'', ''U-UEP'', ''UEP'')', -20009, 'pas de rejet');
    pkg_se_suivi.action_rapport(v_rap, 'UEP_APPROUVER', NULL, 'U-UEP', 'UEP');
    ok(rapport(v_rap).statut = 'TRANSMIS_DSEIP', 'transmis à la DSEIP');
    v_grille := grille_en_cours(v_rap);
    SELECT g.historique INTO v_texte FROM tb_se_grille g WHERE g.id_grille = v_grille;
    ok(DBMS_LOB.INSTR(v_texte, 'Démarrage effectif') > 0, 'grille générée, historique pré-rempli');
    refus('pkg_se_suivi.action_grille(' || v_grille || ', ''ANALYSTE_TRANSMETTRE'', NULL, ''U-ANA'', ''A'')', -20011, 'grille incomplète refusée');
    refus('pkg_se_suivi.action_rapport(' || v_rap || ', ''DSEIP_VALIDER'', NULL, ''U-DIR'', ''D'')', -20004,
          'décision de la DSEIP uniquement par la grille');
    grille(v_rap, 'A_CORRIGER', 'Compléter le narratif 3.6.2');
    ok(rapport(v_rap).statut = 'A_CORRIGER', 'grille « À corriger » : rapport renvoyé au promoteur');
    pkg_se_suivi.action_rapport(v_rap, 'SOUMETTRE', NULL, c_promo, 'P');
    SELECT COUNT(*) INTO v_nb FROM tb_se_grille g WHERE g.id_rapport = v_rap;
    ok(rapport(v_rap).statut = 'TRANSMIS_DSEIP' AND v_nb = 2, 'resoumis directement à la DSEIP, nouvelle grille');
    grille(v_rap, 'VALIDE', NULL);
    ok(rapport(v_rap).statut = 'VALIDE', 'rapport trimestriel validé');

    -- 6. Bilan annuel de l'exercice précédent et lien avec la Programmation
    ok(f_pr_bilan_suivi(v_dossier, v_exp) = 0, 'Programmation : bilan annuel ' || v_exp || ' non encore validé');
    v_ap2 := NULL;
    pkg_se_suivi.enregistrer_autorisation(v_ap2, v_dossier, v_exp, f_se_debut_exercice(v_exp) + 20, 'AP-0', 'TP', 20, NULL, c_promo, 'P', 'MENFP');
    pkg_se_suivi.action_autorisation(v_ap2, 'SOUMETTRE', NULL, c_promo, 'P');
    pkg_se_suivi.action_autorisation(v_ap2, 'UEP_VALIDER', NULL, 'U-UEP', 'UEP');
    pkg_se_suivi.creer_rapport(v_dossier, 'ANNUEL', v_exp, NULL, c_promo, 'Promoteur Test', 'MENFP', v_bil);
    ok(rapport(v_bil).physique.COUNT = 2, 'bilan annuel créé avec les 2 activités du dossier');
    refus('DECLARE x NUMBER; BEGIN pkg_se_suivi.creer_rapport(' || v_dossier || ', ''ANNUEL'', ''' || v_ex
          || ''', NULL, ''U-TEST'', ''P'', ''MENFP'', x); END', -20016, 'bilan de l''exercice en cours refusé');
    pkg_se_suivi.maj_rapport(v_bil,
        '{"textes":[{"cle":"N143","texte":"BID"},{"cle":"N214","texte":"a"},{"cle":"N224","texte":"b"},{"cle":"N234","texte":"c"},'
        || '{"cle":"N314","texte":"d"},{"cle":"P41A","texte":"e"},{"cle":"P41B","texte":"f"},{"cle":"P41C","texte":"g"},'
        || '{"cle":"P41D","texte":"h"},{"cle":"C511","texte":"i"},{"cle":"C512","texte":"j"},{"cle":"C513","texte":"k"}],'
        || '"physique":[{"noActivite":1,"resultats":"Gros œuvre achevé"},{"noActivite":2,"resultats":"Non commencé"}],'
        || '"balance":[{"source":"TP","exercice":"' || v_ex || '","montant":30},{"source":"MU","exercice":"' || v_ex || '","montant":60}]}');
    joindre_releve(v_bil);
    ok(rapport(v_bil).manques() LIKE '%2:!Répartition de la balance TP%', 'bloquant : balance TP répartie 30 au lieu de 40');
    pkg_se_suivi.maj_rapport(v_bil,
        REPLACE(REPLACE(
        '{"textes":[{"cle":"N143","texte":"BID"},{"cle":"N214","texte":"a"},{"cle":"N224","texte":"b"},{"cle":"N234","texte":"c"},'
        || '{"cle":"N314","texte":"d"},{"cle":"P41A","texte":"e"},{"cle":"P41B","texte":"f"},{"cle":"P41C","texte":"g"},'
        || '{"cle":"P41D","texte":"h"},{"cle":"C511","texte":"i"},{"cle":"C512","texte":"j"},{"cle":"C513","texte":"k"}],'
        || '"physique":[{"noActivite":1,"resultats":"Gros œuvre achevé"},{"noActivite":2,"resultats":"Non commencé"}],'
        || '"balance":[{"source":"TP","exercice":"#EX#","montant":30},{"source":"TP","exercice":"#SUIV#","montant":10},'
        || '{"source":"MU","exercice":"#EX#","montant":60}]}', '#EX#', v_ex), '#SUIV#', v_ex_suiv));
    ok(rapport(v_bil).manques() IS NULL, 'bilan annuel complet : ' || NVL(rapport(v_bil).manques(), '(aucun manque)'));
    pkg_se_suivi.action_rapport(v_bil, 'SOUMETTRE', NULL, c_promo, 'P');
    pkg_se_suivi.action_rapport(v_bil, 'UEP_APPROUVER', NULL, 'U-UEP', 'UEP');
    grille(v_bil, 'VALIDE', NULL);
    ok(rapport(v_bil).statut = 'VALIDE' AND f_se_bilan_annuel_valide(v_dossier, v_exp) = 1, 'bilan annuel validé par la DSEIP');
    ok(f_pr_bilan_suivi(v_dossier, v_exp) = 1, 'Programmation : le bilan annuel validé est vu (approbation du décaissement possible)');
    SELECT p.manques() INTO v_texte FROM tb_pr_programmation p WHERE p.id_programmation = v_prog_c;
    ok(v_texte IS NULL OR DBMS_LOB.INSTR(v_texte, 'Bilan d''exécution') = 0,
       'Programmation ' || v_ex || ' : le bilan annuel validé tient lieu de pièce jointe « bilan »');

    DBMS_OUTPUT.PUT_LINE('=== Tous les tests sont passés.');
    ROLLBACK;
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        RAISE;
END;
/
