-- =============================================================================
-- SIIP - Module "Banque de projets" : test de bout en bout du circuit (base de TEST uniquement)
--   SQL> SET SERVEROUTPUT ON
--   SQL> @tests/test_circuit.sql
-- Crée un projet validé fictif, ouvre son dossier, l'enregistre, vérifie les contrôles
-- puis le fait passer par l'UEP et la grille du MPCE jusqu'à l'inscription. ROLLBACK à la fin.
-- =============================================================================
SET SERVEROUTPUT ON SIZE UNLIMITED
SET DEFINE OFF
DECLARE
    v_fiche   NUMBER;
    v_dossier NUMBER;
    v_grille  NUMBER;
    v_annexe  NUMBER;
    v_gc NUMBER; v_pp NUMBER; v_sp NUMBER; v_pb NUMBER; v_spb NUMBER;
    v_dep NUMBER; v_arr NUMBER; v_com NUMBER;
    v_d   t_bp_dossier;
    v_json CLOB;

    PROCEDURE ok (p_cond BOOLEAN, p_msg VARCHAR2) IS
    BEGIN
        IF NOT NVL(p_cond, FALSE) THEN
            RAISE_APPLICATION_ERROR(-20900, 'ÉCHEC : ' || p_msg);
        END IF;
        DBMS_OUTPUT.PUT_LINE('OK   ' || p_msg);
    END;

    PROCEDURE attendu_erreur (p_code NUMBER, p_msg VARCHAR2, p_bloc VARCHAR2) IS
    BEGIN
        EXECUTE IMMEDIATE p_bloc;
        RAISE_APPLICATION_ERROR(-20900, 'ÉCHEC : erreur ' || p_code || ' attendue (' || p_msg || ')');
    EXCEPTION
        WHEN OTHERS THEN
            IF SQLCODE = -p_code THEN
                DBMS_OUTPUT.PUT_LINE('OK   ' || p_msg || ' -> ' || SUBSTR(SQLERRM, 1, 150));
            ELSE
                RAISE;
            END IF;
    END;

    FUNCTION statut RETURN VARCHAR2 IS
        s VARCHAR2(20);
    BEGIN
        SELECT d.statut INTO s FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier;
        RETURN s;
    END;
BEGIN
    -- 1. Projet validé fictif (fiche + études de projet approuvées)
    pkg_ip_identification.creer_fiche('U-TEST', 'Promoteur Test', 'MENFP', 'test@exemple.ht', v_fiche);
    SELECT MIN(id_lieu) INTO v_dep FROM tb_ip_lieu WHERE niveau = 'DEPARTEMENT';
    SELECT MIN(id_lieu) INTO v_arr FROM tb_ip_lieu WHERE niveau = 'ARRONDISSEMENT' AND id_parent = v_dep;
    SELECT MIN(id_lieu) INTO v_com FROM tb_ip_lieu WHERE niveau = 'COMMUNE' AND id_parent = v_arr;
    UPDATE tb_ip_fiche f SET f.statut = 'APPROUVEE_DIP', f.titre_projet = 'Centre de formation (test)',
           f.objectif_general = 'Objectif repris de la fiche',
           f.localisation = t_ip_localisation(v_dep, v_arr, v_com, NULL, 'Localité test', 'URBAIN')
     WHERE f.id_fiche = v_fiche;
    pkg_ip_etude.ouvrir_phase(v_fiche, 'ETUDES_PROJET');
    UPDATE tb_ip_etude e SET e.statut = 'APPROUVEE_DIP', e.date_validation = SYSDATE
     WHERE e.id_fiche = v_fiche AND e.phase = 'ETUDES_PROJET';

    -- 2. Création du dossier
    attendu_erreur(20016, 'Seul le promoteur peut ouvrir le dossier',
        'DECLARE x NUMBER; BEGIN pkg_bp_dossier.creer_dossier(' || v_fiche || ', ''AUTRE'', ''X'', NULL, x); END;');
    pkg_bp_dossier.creer_dossier(v_fiche, 'U-TEST', 'Promoteur Test', 'MENFP', v_dossier);
    SELECT VALUE(d) INTO v_d FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier;
    ok(v_d.statut = 'BROUILLON' AND v_d.code_dossier LIKE 'DP-%', 'Dossier créé en brouillon : ' || v_d.code_dossier);
    ok(DBMS_LOB.SUBSTR(v_d.objectif_general, 100, 1) = 'Objectif repris de la fiche', 'Objectif général repris de la fiche');
    ok(v_d.sites.COUNT = 1 AND v_d.sites(1).id_commune = v_com, 'Site repris de la fiche');
    ok(v_d.progression() < 100, 'Progression initiale ' || v_d.progression() || ' %');
    attendu_erreur(20016, 'Un seul dossier par projet',
        'DECLARE x NUMBER; BEGIN pkg_bp_dossier.creer_dossier(' || v_fiche || ', ''U-TEST'', ''X'', NULL, x); END;');
    attendu_erreur(20003, 'Soumission refusée si incomplet',
        'BEGIN pkg_bp_dossier.changer_statut(' || v_dossier || ', ''SOUMETTRE'', NULL, ''U-TEST'', ''P''); END;');

    -- 3. Référentiels de test
    SELECT id_referentiel INTO v_gc FROM tb_bp_referentiel WHERE niveau = 'GRAND_CHANTIER' AND libelle = 'Refondation sociale';
    SELECT id_referentiel INTO v_pp FROM tb_bp_referentiel WHERE niveau = 'PROGRAMME' AND domaine = 'PSDH' AND id_parent = v_gc AND ROWNUM = 1;
    SELECT id_referentiel INTO v_sp FROM tb_bp_referentiel WHERE niveau = 'SOUS_PROGRAMME' AND domaine = 'PSDH' AND id_parent = v_pp AND ROWNUM = 1;
    v_pb := NULL;
    pkg_bp_referentiel.enregistrer(v_pb, 'BUDGET', 'PROGRAMME', 'P2', 'Formation professionnelle (test)', NULL, 'MENFP', 1, 1);
    v_spb := NULL;
    pkg_bp_referentiel.enregistrer(v_spb, 'BUDGET', 'SOUS_PROGRAMME', 'SP2.1', 'Infrastructures (test)', v_pb, NULL, 1, 1);
    attendu_erreur(20018, 'Sous-programme rattaché au mauvais programme',
        'DECLARE x NUMBER; BEGIN pkg_bp_referentiel.enregistrer(x, ''BUDGET'', ''SOUS_PROGRAMME'', NULL, ''Y'', ' || v_gc || ', NULL, 1, 1); END;');

    -- 4. Enregistrement complet (le coût total est de 3 000 000 ; financement égal)
    v_json := '{"objectifs":[{"texte":"Mettre en fonctionnement le centre"}],'
        || '"effets":[{"effet":"Insertion des jeunes","indicateur":"60 % en emploi"}],'
        || '"extrants":[{"extrant":"Centre construit","indicateur":"Réception","unite":"centre","cible":"1"}],'
        || '"population":{"hommesDirects":600,"femmesDirects":600,"hommesIndirects":100},'
        || '"sites":[{"idDepartement":' || v_dep || ',"idArrondissement":' || v_arr || ',"idCommune":' || v_com || ',"localite":"Chevry"}],'
        || '"emplois":[{"typeEmploi":"Maçon","description":"Fondations","periode":"EXECUTION","hommes":3,"femmes":2,"localisation":"FL"}],'
        || '"activites":[{"titre":"Construction","description":"Gros œuvre","resultats":"Bâtiment réceptionné","unite":"m²","quantite":100,"coutUnitaire":20000,"annees":[1,2],'
        || '   "couts":[{"rubrique":"46","montants":[1500000,500000,0,0,0,0,0,0,0,0]}]},'
        || '  {"titre":"Équipement","description":"Ateliers","resultats":"Ateliers équipés","annees":[2],'
        || '   "couts":[{"rubrique":"40","montants":[0,1000000]}]}],'
        || '"recurrents":[{"groupe":"1","montants":[0,0,300000]}],'
        || '"phases":[{"groupe":"2","elaboration":100000,"planification":50000,"evaluation":0}],'
        || '"sources":[{"categorie":"RN","source":"TRESOR_PUBLIC","bailleur":"État","typeFinancement":"PUBLIC","montants":[1500000,500000]},'
        || '           {"categorie":"RE","source":"MULTILATERAL","bailleur":"BID","typeFinancement":"DON","montants":[0,1000000]}],'
        || '"parties":[{"role":"TUTELLE","nom":"MENFP","contactNom":"Chargé","telephone":"509"},'
        || '           {"role":"EXECUTION","nom":"Firme X","contactNom":"Directeur","courriel":"x@y.ht"}],'
        || '"cadre":[{"niveau":"OG","indicateurs":"i","moyensVerification":"m"},{"niveau":"OS","indicateurs":"i","moyensVerification":"m"},'
        || '         {"niveau":"EX","indicateurs":"i","moyensVerification":"m"},{"niveau":"IN","indicateurs":"i","moyensVerification":"m","hypotheses":"h"}],'
        || '"marches":[{"objet":"Construction","nature":"TRAVAUX","modePassation":"AO_NATIONAL","montant":2000000,"noActivite":1,"dateLancement":"2027-01-15"}]}';

    pkg_bp_dossier.maj_dossier(v_dossier, v_gc, v_pp, v_sp, 'OUI', v_pb, v_spb,
        'Historique', 'Justification', 'Objectif général modifié', 'Jeunes', 'Femmes chefs de ménage',
        'ARRONDISSEMENT', 'GEO', '19.66, -71.83', 24, 'Achats locaux', 'Économie locale', 'Parité 50 %',
        0, 'UGP au MENFP', 'Direction du centre', 'NON', 'Loi sur la formation', 'Convention MENFP / firme', 0,
        'Rappel', 'Motifs', v_json);

    SELECT VALUE(d) INTO v_d FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier;
    ok(v_d.activites.COUNT = 2 AND v_d.couts.COUNT = 2, 'Activités (2) et lignes de coût (2) enregistrées');
    ok(v_d.couts(2).no_activite = 2 AND v_d.couts(2).montants.a2 = 1000000, 'Coût rattaché à la bonne activité et à la bonne année');
    ok(v_d.cout_total() = 3000000 AND v_d.financement_total() = 3000000, 'Coût total = financement = 3 000 000');
    ok(v_d.population.total_directs() = 1200, 'Population directe = 1 200');
    ok(v_d.activites(1).annees = '[1,2]', 'Chronogramme stocké : ' || v_d.activites(1).annees);
    ok(v_d.manques() IS NULL, 'Dossier complet (manques : ' || NVL(v_d.manques(), 'aucun') || ')');
    ok(v_d.progression() = 100, 'Progression 100 %');

    attendu_erreur(20017, 'Rubrique inconnue refusée',
        'BEGIN pkg_bp_dossier.maj_dossier(' || v_dossier || ', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,'
        || ' NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL,'
        || ' ''{"activites":[{"titre":"a","couts":[{"rubrique":"999","montants":[1]}]}]}''); END;');
    attendu_erreur(20017, 'Durée hors limites refusée',
        'BEGIN pkg_bp_dossier.maj_dossier(' || v_dossier || ', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,'
        || ' NULL, NULL, NULL, 200, NULL, NULL, NULL, 0, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, NULL); END;');

    -- Un prêt n'exige plus le calendrier de remboursement (contrôle non bloquant)
    UPDATE TABLE (SELECT d.sources FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier) s
       SET s.type_financement = 'PRET' WHERE s.ordre = 2;
    SELECT VALUE(d) INTO v_d FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier;
    ok(v_d.manques() IS NULL, 'Prêt sans calendrier de remboursement : non bloquant');

    -- Coût par activité = coût par rubrique = coût total : une ligne sans rubrique est bloquante
    UPDATE TABLE (SELECT d.couts FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier) c
       SET c.rubrique = NULL WHERE c.no_activite = 2;
    SELECT VALUE(d) INTO v_d FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier;
    ok(INSTR(v_d.manques(), '4.2 Coût total par activité (3 000 000) = coût total par rubrique (2 000 000)') > 0,
       'Écart activité / rubrique signalé : ' || REGEXP_SUBSTR(v_d.manques(), '4\.2[^|]*'));
    UPDATE TABLE (SELECT d.couts FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier) c
       SET c.rubrique = '40' WHERE c.no_activite = 2;
    pkg_bp_dossier.ajouter_annexe(v_dossier, 'PLAN_DEVIS', 'plans.pdf', 'application/pdf',
                                  UTL_RAW.CAST_TO_RAW('PDF'), 'Plans et devis', 'Promoteur Test', v_annexe);
    ok(v_annexe IS NOT NULL, 'Pièce jointe « plans et devis » ajoutée');

    -- 5. Circuit : soumission -> UEP (complément) -> resoumission -> UEP approuve -> grille
    pkg_bp_dossier.changer_statut(v_dossier, 'SOUMETTRE', NULL, 'U-TEST', 'Promoteur Test');
    ok(statut = 'SOUMISE_UEP', 'Soumis à l''UEP');
    attendu_erreur(20002, 'Dossier non modifiable pendant l''examen',
        'DECLARE x NUMBER; BEGIN pkg_bp_dossier.ajouter_annexe(' || v_dossier || ', ''AUTRE'', ''a.pdf'', NULL, UTL_RAW.CAST_TO_RAW(''x''), NULL, NULL, x); END;');
    attendu_erreur(20005, 'Commentaire obligatoire pour un complément',
        'BEGIN pkg_bp_dossier.changer_statut(' || v_dossier || ', ''UEP_COMPLEMENT'', NULL, ''U-UEP'', ''UEP''); END;');
    pkg_bp_dossier.changer_statut(v_dossier, 'UEP_COMPLEMENT', 'Préciser les coûts', 'U-UEP', 'UEP');
    ok(statut = 'COMPLEMENT_UEP', 'Complément demandé par l''UEP');
    pkg_bp_dossier.changer_statut(v_dossier, 'SOUMETTRE', NULL, 'U-TEST', 'Promoteur Test');
    pkg_bp_dossier.changer_statut(v_dossier, 'UEP_APPROUVER', NULL, 'U-UEP', 'UEP');
    ok(statut = 'TRANSMISE_DIP', 'Transmis au MPCE');
    attendu_erreur(20004, 'Décision du MPCE uniquement par la grille',
        'BEGIN pkg_bp_dossier.changer_statut(' || v_dossier || ', ''DIP_APPROUVER'', NULL, ''U'', ''U''); END;');

    SELECT g.id_grille INTO v_grille FROM tb_bp_grille g WHERE g.id_dossier = v_dossier AND g.statut = 'EN_ANALYSE';
    ok(v_grille IS NOT NULL, 'Grille n° 1 générée');
    FOR g IN (SELECT titre_copie, cout_total, activites, sources_financement, departement, localisation,
                     (SELECT COUNT(*) FROM v_bp_grille_reponse r WHERE r.id_grille = v_grille) nb
                FROM v_bp_grille WHERE id_grille = v_grille) LOOP
        ok(g.titre_copie = 'Centre de formation (test)' AND g.cout_total = 3000000 AND g.nb = 25
           AND DBMS_LOB.INSTR(g.activites, '01. Construction (années 1, 2) : 2 000 000 HTG') > 0
           AND DBMS_LOB.INSTR(g.sources_financement, 'Multilatéral (RE, prêt) — BID : 1 000 000 HTG') > 0
           AND g.localisation = 'DEPARTEMENTALE',
           'Brève description copiée (25 critères, ' || g.departement || ')');
    END LOOP;

    -- 6. Grille « À réviser » -> dossier à corriger -> resoumission -> nouvelle grille
    attendu_erreur(20011, 'Grille incomplète non transmissible',
        'BEGIN pkg_bp_dossier.action_grille(' || v_grille || ', ''ANALYSTE_TRANSMETTRE'', NULL, ''U-AN'', ''Analyste''); END;');
    FOR q IN (SELECT r.numero FROM tb_bp_grille g, TABLE(g.reponses) r WHERE g.id_grille = v_grille) LOOP
        pkg_bp_dossier.repondre(v_grille, q.numero, CASE WHEN q.numero = 12 THEN 'NON' ELSE 'OUI' END,
                                CASE WHEN q.numero = 12 THEN 'Coûts unitaires à justifier' END);
    END LOOP;
    pkg_bp_dossier.maj_grille(v_grille, 'Description conforme', 'RAS', 'A_REVISER', 'Justifier les coûts unitaires');
    pkg_bp_dossier.action_grille(v_grille, 'ANALYSTE_TRANSMETTRE', NULL, 'U-AN', 'Analyste');
    pkg_bp_dossier.action_grille(v_grille, 'CHEF_VALIDER', NULL, 'U-CS', 'Chef');
    pkg_bp_dossier.action_grille(v_grille, 'DIRECTEUR_APPROUVER', NULL, 'U-DIR', 'Directeur');
    ok(statut = 'COMPLEMENT_DIP', 'Résultat « à réviser » appliqué : à corriger (MPCE)');
    pkg_bp_dossier.changer_statut(v_dossier, 'SOUMETTRE', NULL, 'U-TEST', 'Promoteur Test');
    ok(statut = 'TRANSMISE_DIP', 'Resoumission directe au MPCE');
    SELECT g.id_grille INTO v_grille FROM tb_bp_grille g WHERE g.id_dossier = v_dossier AND g.statut = 'EN_ANALYSE';

    -- 7. Grille « Accepté » avec un renvoi du Chef de Service
    FOR q IN (SELECT r.numero FROM tb_bp_grille g, TABLE(g.reponses) r WHERE g.id_grille = v_grille) LOOP
        pkg_bp_dossier.repondre(v_grille, q.numero, 'OUI', NULL);
    END LOOP;
    pkg_bp_dossier.maj_grille(v_grille, NULL, NULL, 'ACCEPTE', NULL);
    pkg_bp_dossier.action_grille(v_grille, 'ANALYSTE_TRANSMETTRE', NULL, 'U-AN', 'Analyste');
    attendu_erreur(20005, 'Renvoi sans commentaire refusé',
        'BEGIN pkg_bp_dossier.action_grille(' || v_grille || ', ''CHEF_RENVOYER'', NULL, ''U-CS'', ''Chef''); END;');
    pkg_bp_dossier.action_grille(v_grille, 'CHEF_RENVOYER', 'Compléter les commentaires', 'U-CS', 'Chef');
    pkg_bp_dossier.action_grille(v_grille, 'ANALYSTE_TRANSMETTRE', NULL, 'U-AN', 'Analyste');
    pkg_bp_dossier.action_grille(v_grille, 'CHEF_VALIDER', NULL, 'U-CS', 'Chef');
    pkg_bp_dossier.action_grille(v_grille, 'DIRECTEUR_APPROUVER', NULL, 'U-DIR', 'Directeur');
    SELECT VALUE(d) INTO v_d FROM tb_bp_dossier d WHERE d.id_dossier = v_dossier;
    ok(v_d.statut = 'APPROUVEE_DIP' AND v_d.date_inscription IS NOT NULL, 'Projet inscrit à la Banque le ' || TO_CHAR(v_d.date_inscription, 'DD/MM/YYYY'));

    -- 8. Vues
    FOR r IN (SELECT progression, cout_total, programme_budg, grand_chantier, nb_grilles FROM v_bp_dossier WHERE id_dossier = v_dossier) LOOP
        ok(r.progression = 100 AND r.cout_total = 3000000 AND r.nb_grilles = 2 AND r.programme_budg = 'P2 - Formation professionnelle (test)',
           'V_BP_DOSSIER : ' || r.grand_chantier || ' / ' || r.programme_budg);
    END LOOP;
    SELECT COUNT(*) INTO v_annexe FROM v_bp_cout WHERE id_dossier = v_dossier AND a1 = 1500000;
    ok(v_annexe = 1, 'V_BP_COUT déplie les montants');
    SELECT COUNT(*) INTO v_annexe FROM v_bp_historique WHERE id_dossier = v_dossier AND action = 'INSCRIPTION';
    ok(v_annexe = 1, 'Historique : inscription journalisée');
    attendu_erreur(20008, 'Référentiel utilisé : suppression refusée',
        'BEGIN pkg_bp_referentiel.supprimer(' || v_spb || '); END;');

    DBMS_OUTPUT.PUT_LINE('=== TOUS LES TESTS SONT PASSÉS');
    ROLLBACK;
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        DBMS_OUTPUT.PUT_LINE(SQLERRM);
        DBMS_OUTPUT.PUT_LINE(DBMS_UTILITY.FORMAT_ERROR_BACKTRACE);
        RAISE;
END;
/
