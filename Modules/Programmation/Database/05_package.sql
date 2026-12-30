-- =============================================================================
-- SIIP - Module "Programmation"
-- 05_package.sql : PKG_PR_PROGRAMMATION, seul point d'écriture des programmations,
--                  des grilles d'analyse et des demandes de décaissement
--
-- Circuit (identique aux modules Identification projet et Banque de projets) :
--   BROUILLON --SOUMETTRE (100 %, campagne ouverte)--> SOUMISE_UEP --UEP_APPROUVER--> TRANSMISE_DIP
--   SOUMISE_UEP --UEP_COMPLEMENT--> COMPLEMENT_UEP --SOUMETTRE--> SOUMISE_UEP
--   SOUMISE_UEP --UEP_REJETER--> REJETEE_UEP
--   TRANSMISE_DIP : une GRILLE D'ANALYSE est générée (Analyste -> Chef de Service -> Directeur) ;
--   l'approbation du Directeur applique la décision :
--     VALIDEE    -> APPROUVEE_DIP (la version validée précédente du même exercice passe à ARCHIVEE)
--     A_CORRIGER -> COMPLEMENT_DIP --SOUMETTRE--> TRANSMISE_DIP (nouvelle grille)
--
-- Versions : une programmation validée ne se modifie pas. Une nouvelle version (copie en brouillon)
--   est créée par « Ajuster » (montants votés différents) ou, pendant une campagne rectificative,
--   par « Demander une modification ». Elle suit le circuit complet.
-- Date limite : une PREMIÈRE soumission (statut BROUILLON) exige une campagne ouverte pour l'exercice
--   (rectificative pour une version rectificative). Les resoumissions après correction et les
--   ajustements au budget voté ne sont pas soumis à la date limite.
-- Décaissement : une demande par projet et par exercice, sur le total programmé = voté ;
--   même circuit et même grille (critères du domaine DECAISSEMENT).
--
-- Erreurs métier (affichées telles quelles à l'utilisateur) :
--   20001 programmation introuvable   20002 non modifiable           20003 incomplète
--   20004 action impossible           20005 commentaire obligatoire  20006 trop de pièces jointes
--   20007 élément introuvable         20008 suppression impossible   20009 action inconnue
--   20010 fichier refusé              20011 grille incomplète        20013 grille introuvable / non modifiable
--   20014 réponse invalide            20016 création refusée         20017 données invalides
--   20019 campagne / date limite      20021 décaissement refusé      20022 nouvelle version refusée
--   20023 demande de décaissement introuvable
-- =============================================================================

CREATE OR REPLACE PACKAGE pkg_pr_programmation AS

    c_max_annexes     CONSTANT PLS_INTEGER := 10;
    c_taille_max_octs CONSTANT PLS_INTEGER := 20 * 1024 * 1024;  -- 20 Mo

    PROCEDURE creer_programmation (
        p_id_dossier       IN  NUMBER,
        p_exercice         IN  VARCHAR2,
        p_promoteur_id     IN  VARCHAR2,
        p_promoteur_nom    IN  VARCHAR2,
        p_ministere        IN  VARCHAR2,
        p_resp_nom         IN  VARCHAR2,
        p_resp_prenom      IN  VARCHAR2,
        p_resp_courriel    IN  VARCHAR2,
        p_resp_telephone   IN  VARCHAR2,
        p_id_programmation OUT NUMBER);

    -- Enregistre la programmation. Les parties répétables (activités, voies et moyens, calendrier,
    -- rôles, agents, risques) sont transmises en JSON dans P_COLLECTIONS et remplacent les précédentes.
    PROCEDURE maj_programmation (
        p_id_programmation    IN NUMBER,
        p_code_externe        IN VARCHAR2,
        p_resp_nom            IN VARCHAR2,
        p_resp_prenom         IN VARCHAR2,
        p_resp_titre          IN VARCHAR2,
        p_resp_tel_bureau     IN VARCHAR2,
        p_resp_cellulaire     IN VARCHAR2,
        p_resp_courriel       IN VARCHAR2,
        p_motif_version       IN CLOB,
        p_contexte            IN CLOB,
        p_progres             IN CLOB,
        p_obstacles           IN CLOB,
        p_objectif_exercice   IN CLOB,
        p_comite              IN CLOB,
        p_cadres_reference    IN CLOB,
        p_methodes_suivi      IN CLOB,
        p_justification_ecart IN CLOB,
        p_collections         IN CLOB);

    -- Pièces jointes d'une programmation (P_ID_DECAISSEMENT NULL) ou d'une demande de décaissement
    PROCEDURE ajouter_annexe (
        p_id_programmation IN  NUMBER,
        p_id_decaissement  IN  NUMBER,
        p_categorie        IN  VARCHAR2,
        p_nom_fichier      IN  VARCHAR2,
        p_type_mime        IN  VARCHAR2,
        p_contenu          IN  BLOB,
        p_description      IN  VARCHAR2,
        p_ajoute_par       IN  VARCHAR2,
        p_id_annexe        OUT NUMBER);

    PROCEDURE supprimer_annexe (p_id_programmation IN NUMBER, p_id_decaissement IN NUMBER, p_id_annexe IN NUMBER);

    -- Actions du promoteur et de l'UEP ; la décision du MPCE passe par la grille
    PROCEDURE changer_statut (
        p_id_programmation IN NUMBER,
        p_action           IN VARCHAR2,
        p_commentaire      IN VARCHAR2,
        p_acteur_id        IN VARCHAR2,
        p_acteur_nom       IN VARCHAR2);

    PROCEDURE supprimer_programmation (p_id_programmation IN NUMBER);

    -- « Ajuster » (P_TYPE = AJUSTEMENT) ou « Demander une modification » (P_TYPE = RECTIFICATIVE)
    PROCEDURE nouvelle_version (
        p_id_programmation IN  NUMBER,
        p_type             IN  VARCHAR2,
        p_motif            IN  CLOB,
        p_acteur_id        IN  VARCHAR2,
        p_acteur_nom       IN  VARCHAR2,
        p_id_nouvelle      OUT NUMBER);

    -- Demande de décaissement
    PROCEDURE creer_decaissement (
        p_id_programmation IN  NUMBER,
        p_acteur_id        IN  VARCHAR2,
        p_acteur_nom       IN  VARCHAR2,
        p_id_decaissement  OUT NUMBER);

    PROCEDURE changer_statut_decaissement (
        p_id_decaissement IN NUMBER,
        p_action          IN VARCHAR2,
        p_commentaire     IN VARCHAR2,
        p_acteur_id       IN VARCHAR2,
        p_acteur_nom      IN VARCHAR2);

    PROCEDURE supprimer_decaissement (p_id_decaissement IN NUMBER);

    -- Grille d'analyse (programmation ou décaissement)
    PROCEDURE maj_grille (
        p_id_grille                IN NUMBER,
        p_commentaires_description IN CLOB,
        p_commentaires_generaux    IN CLOB,
        p_decision                 IN VARCHAR2,
        p_recommandations          IN CLOB);

    PROCEDURE repondre (
        p_id_grille   IN NUMBER,
        p_numero      IN NUMBER,
        p_reponse     IN VARCHAR2,
        p_commentaire IN VARCHAR2);

    PROCEDURE action_grille (
        p_id_grille   IN NUMBER,
        p_action      IN VARCHAR2,   -- ANALYSTE_TRANSMETTRE | CHEF_VALIDER | CHEF_RENVOYER
                                     -- | DIRECTEUR_APPROUVER | DIRECTEUR_RENVOYER
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2);

    -- Journal (utilisé aussi par PKG_PR_BUDGET)
    PROCEDURE journaliser (
        p_id_programmation IN NUMBER, p_id_decaissement IN NUMBER, p_action IN VARCHAR2,
        p_ancien IN VARCHAR2, p_nouveau IN VARCHAR2, p_commentaire IN VARCHAR2,
        p_acteur_id IN VARCHAR2, p_acteur_nom IN VARCHAR2);

    -- Campagne ouverte (date limite non dépassée) pour l'exercice ; P_TYPE NULL = tout type
    FUNCTION campagne_ouverte (p_exercice IN VARCHAR2, p_type IN VARCHAR2 DEFAULT NULL) RETURN NUMBER;

END pkg_pr_programmation;
/

CREATE OR REPLACE PACKAGE BODY pkg_pr_programmation AS

    -- =========================================================================
    -- Utilitaires
    -- =========================================================================
    FUNCTION charger (p_id IN NUMBER) RETURN t_pr_programmation IS
        v t_pr_programmation;
    BEGIN
        SELECT VALUE(p) INTO v FROM tb_pr_programmation p WHERE p.id_programmation = p_id FOR UPDATE;
        RETURN v;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20001, 'Programmation introuvable.');
    END charger;

    FUNCTION charger_decaissement (p_id IN NUMBER) RETURN t_pr_decaissement IS
        v t_pr_decaissement;
    BEGIN
        SELECT VALUE(x) INTO v FROM tb_pr_decaissement x WHERE x.id_decaissement = p_id FOR UPDATE;
        RETURN v;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20023, 'Demande de décaissement introuvable.');
    END charger_decaissement;

    FUNCTION charger_grille (p_id_grille IN NUMBER) RETURN t_pr_grille IS
        v t_pr_grille;
    BEGIN
        SELECT VALUE(g) INTO v FROM tb_pr_grille g WHERE g.id_grille = p_id_grille FOR UPDATE;
        RETURN v;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20013, 'Grille d''analyse introuvable.');
    END charger_grille;

    PROCEDURE verifier_modifiable (p_id IN NUMBER) IS
        v t_pr_programmation := charger(p_id);
    BEGIN
        IF v.est_modifiable() = 0 THEN
            RAISE_APPLICATION_ERROR(-20002,
                'La programmation ' || v.code_programmation || ' n''est pas modifiable dans son statut actuel.');
        END IF;
    END verifier_modifiable;

    PROCEDURE verifier_decaissement_modifiable (p_id IN NUMBER) IS
        v t_pr_decaissement := charger_decaissement(p_id);
    BEGIN
        IF v.est_modifiable() = 0 THEN
            RAISE_APPLICATION_ERROR(-20002,
                'La demande ' || v.code_decaissement || ' n''est pas modifiable dans son statut actuel.');
        END IF;
    END verifier_decaissement_modifiable;

    PROCEDURE journaliser (
        p_id_programmation IN NUMBER, p_id_decaissement IN NUMBER, p_action IN VARCHAR2,
        p_ancien IN VARCHAR2, p_nouveau IN VARCHAR2, p_commentaire IN VARCHAR2,
        p_acteur_id IN VARCHAR2, p_acteur_nom IN VARCHAR2)
    IS
    BEGIN
        INSERT INTO tb_pr_historique
        VALUES (t_pr_historique(seq_pr_historique.NEXTVAL, p_id_programmation, p_id_decaissement, p_action,
                                p_ancien, p_nouveau, SUBSTR(p_commentaire, 1, 4000), p_acteur_id, p_acteur_nom, SYSDATE));
    END journaliser;

    -- Valeur d'une liste fermée (p_liste = 'A,B,C') ; NULL accepté
    PROCEDURE verifier_valeur (p_valeur IN VARCHAR2, p_liste IN VARCHAR2, p_champ IN VARCHAR2) IS
    BEGIN
        IF p_valeur IS NOT NULL AND INSTR(',' || p_liste || ',', ',' || p_valeur || ',') = 0 THEN
            RAISE_APPLICATION_ERROR(-20017, 'Valeur non valide pour « ' || p_champ || ' » : ' || p_valeur || '.');
        END IF;
    END verifier_valeur;

    PROCEDURE verifier_exercice (p_exercice IN VARCHAR2) IS
    BEGIN
        IF p_exercice IS NULL OR NOT REGEXP_LIKE(p_exercice, '^[0-9]{4}-[0-9]{4}$')
           OR f_pr_debut_exercice(p_exercice) + 1 <> TO_NUMBER(SUBSTR(p_exercice, 6, 4)) THEN
            RAISE_APPLICATION_ERROR(-20017, 'Exercice fiscal non valide : utilisez le format « 2026-2027 ».');
        END IF;
    END verifier_exercice;

    FUNCTION campagne_ouverte (p_exercice IN VARCHAR2, p_type IN VARCHAR2 DEFAULT NULL) RETURN NUMBER IS
        v_nb PLS_INTEGER;
    BEGIN
        SELECT COUNT(*) INTO v_nb FROM tb_pr_campagne c
         WHERE c.exercice = p_exercice AND c.statut = 'OUVERTE' AND SYSDATE <= c.date_limite
           AND (p_type IS NULL OR c.type_campagne = p_type);
        RETURN CASE WHEN v_nb > 0 THEN 1 ELSE 0 END;
    END campagne_ouverte;

    FUNCTION mt (p NUMBER) RETURN VARCHAR2 IS
    BEGIN
        RETURN TRIM(TO_CHAR(NVL(p, 0), 'FM999G999G999G990', 'NLS_NUMERIC_CHARACTERS='', ''')) || ' HTG';
    END mt;

    -- Première ligne lisible de MANQUES (sans le numéro d'étape ni le marqueur « ! »)
    FUNCTION premier_manque (p_manques IN VARCHAR2) RETURN VARCHAR2 IS
        v VARCHAR2(4000) := REGEXP_SUBSTR(p_manques, '[^|]+');
    BEGIN
        -- Un contrôle bloquant est cité en priorité
        IF INSTR(p_manques, ':!') > 0 THEN
            v := REGEXP_SUBSTR(p_manques, '[0-9]+:![^|]+');
        END IF;
        RETURN REGEXP_REPLACE(v, '^[0-9]+:!?', '');
    END premier_manque;

    -- =========================================================================
    -- Création
    -- =========================================================================
    PROCEDURE creer_programmation (
        p_id_dossier       IN  NUMBER,
        p_exercice         IN  VARCHAR2,
        p_promoteur_id     IN  VARCHAR2,
        p_promoteur_nom    IN  VARCHAR2,
        p_ministere        IN  VARCHAR2,
        p_resp_nom         IN  VARCHAR2,
        p_resp_prenom      IN  VARCHAR2,
        p_resp_courriel    IN  VARCHAR2,
        p_resp_telephone   IN  VARCHAR2,
        p_id_programmation OUT NUMBER)
    IS
        v_dossier  t_bp_dossier;
        v_nb       PLS_INTEGER;
        v_prec     t_pr_programmation;
        v_nouv     t_pr_programmation;
        v_roles    t_pr_role_tab := t_pr_role_tab();
        v_code     VARCHAR2(20);
        v_premier  VARCHAR2(9);
    BEGIN
        verifier_exercice(p_exercice);
        BEGIN
            SELECT VALUE(d) INTO v_dossier FROM tb_bp_dossier d WHERE d.id_dossier = p_id_dossier;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                RAISE_APPLICATION_ERROR(-20016, 'Projet introuvable.');
        END;
        IF v_dossier.statut <> 'APPROUVEE_DIP' THEN
            RAISE_APPLICATION_ERROR(-20016, 'Seul un projet inscrit à la Banque de projets peut être programmé.');
        END IF;
        IF v_dossier.promoteur_id <> p_promoteur_id THEN
            RAISE_APPLICATION_ERROR(-20016, 'Seul le promoteur du projet peut ouvrir sa programmation.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_programmation p
         WHERE p.id_dossier = p_id_dossier AND p.exercice = p_exercice AND p.statut NOT IN ('ARCHIVEE', 'REJETEE_UEP');
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20016, 'Une programmation existe déjà pour ce projet et l''exercice ' || p_exercice || '.');
        END IF;
        SELECT MIN(p.exercice) INTO v_premier FROM tb_pr_programmation p
         WHERE p.id_dossier = p_id_dossier AND p.statut IN ('APPROUVEE_DIP', 'ARCHIVEE');
        IF v_premier IS NOT NULL AND p_exercice < v_premier THEN
            RAISE_APPLICATION_ERROR(-20016, 'L''exercice ' || p_exercice || ' précède le premier exercice programmé du projet ('
                                            || v_premier || ').');
        END IF;

        -- Rôles des parties prenantes du document définitif (à compléter)
        IF v_dossier.parties IS NOT NULL THEN
            FOR i IN 1 .. v_dossier.parties.COUNT LOOP
                v_roles.EXTEND;
                v_roles(v_roles.COUNT) := t_pr_role(v_dossier.parties(i).ordre, NULL);
            END LOOP;
        END IF;

        p_id_programmation := seq_pr_programmation.NEXTVAL;
        v_code := 'PR-' || TO_CHAR(SYSDATE, 'YYYY') || '-' || LPAD(p_id_programmation, 4, '0');

        -- Reprise de la dernière programmation validée du projet (autre exercice), si elle existe
        BEGIN
            SELECT VALUE(p) INTO v_prec FROM tb_pr_programmation p
             WHERE p.id_dossier = p_id_dossier AND p.statut = 'APPROUVEE_DIP'
               AND p.exercice = (SELECT MAX(q.exercice) FROM tb_pr_programmation q
                                  WHERE q.id_dossier = p_id_dossier AND q.statut = 'APPROUVEE_DIP');
        EXCEPTION
            WHEN NO_DATA_FOUND THEN v_prec := NULL;
        END;

        v_nouv := t_pr_programmation(
            p_id_programmation, v_code, p_id_dossier, p_exercice, 1, 'INITIALE', NULL, NULL, 'BROUILLON',
            p_promoteur_id, p_promoteur_nom, NVL(p_ministere, v_dossier.ministere), NULL,
            p_resp_nom, p_resp_prenom, NULL, NULL, p_resp_telephone, p_resp_courriel,
            v_dossier.historique, NULL, NULL, NULL,
            t_pr_activite_tab(), t_pr_moyen_tab(), t_pr_calendrier_tab(), v_roles,
            NULL, NULL, NULL, t_pr_agent_tab(), t_pr_risque_tab(), NULL,
            SYSDATE, SYSDATE, NULL, NULL, NULL);
        IF v_prec IS NOT NULL THEN
            v_nouv.code_externe     := v_prec.code_externe;
            v_nouv.resp_titre       := v_prec.resp_titre;
            v_nouv.resp_tel_bureau  := v_prec.resp_tel_bureau;
            v_nouv.resp_cellulaire  := NVL(p_resp_telephone, v_prec.resp_cellulaire);
            v_nouv.contexte         := v_prec.contexte;
            v_nouv.roles            := v_prec.roles;
            v_nouv.comite           := v_prec.comite;
            v_nouv.cadres_reference := v_prec.cadres_reference;
            v_nouv.methodes_suivi   := v_prec.methodes_suivi;
            v_nouv.agents           := v_prec.agents;
            v_nouv.risques          := v_prec.risques;
        END IF;
        INSERT INTO tb_pr_programmation VALUES (v_nouv);

        journaliser(p_id_programmation, NULL, 'CREATION', NULL, 'BROUILLON',
                    'Programmation de l''exercice ' || p_exercice || ' ouverte pour le projet ' || v_dossier.code_dossier || '.',
                    p_promoteur_id, p_promoteur_nom);
    END creer_programmation;

    -- =========================================================================
    -- Enregistrement
    -- =========================================================================
    PROCEDURE maj_programmation (
        p_id_programmation    IN NUMBER,
        p_code_externe        IN VARCHAR2,
        p_resp_nom            IN VARCHAR2,
        p_resp_prenom         IN VARCHAR2,
        p_resp_titre          IN VARCHAR2,
        p_resp_tel_bureau     IN VARCHAR2,
        p_resp_cellulaire     IN VARCHAR2,
        p_resp_courriel       IN VARCHAR2,
        p_motif_version       IN CLOB,
        p_contexte            IN CLOB,
        p_progres             IN CLOB,
        p_obstacles           IN CLOB,
        p_objectif_exercice   IN CLOB,
        p_comite              IN CLOB,
        p_cadres_reference    IN CLOB,
        p_methodes_suivi      IN CLOB,
        p_justification_ecart IN CLOB,
        p_collections         IN CLOB)
    IS
        v_json       CLOB := NVL(p_collections, '{}');
        v_activites  t_pr_activite_tab;
        v_moyens     t_pr_moyen_tab;
        v_calendrier t_pr_calendrier_tab;
        v_roles      t_pr_role_tab;
        v_agents     t_pr_agent_tab;
        v_risques    t_pr_risque_tab;
        v_nb         PLS_INTEGER;
    BEGIN
        verifier_modifiable(p_id_programmation);

        BEGIN
            SELECT t_pr_activite(j.nact, j.descr, j.res, j.iov, j.unite, j.qte, j.cu, j.mois, t_pr_trim(j.t1, j.t2, j.t3, j.t4))
              BULK COLLECT INTO v_activites
              FROM JSON_TABLE(v_json, '$.activites[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       nact NUMBER(3) PATH '$.noActivite', descr VARCHAR2(4000) PATH '$.description',
                       res VARCHAR2(4000) PATH '$.resultats', iov VARCHAR2(4000) PATH '$.indicateur',
                       unite VARCHAR2(100) PATH '$.unite', qte NUMBER(15,2) PATH '$.quantite',
                       cu NUMBER(15,2) PATH '$.coutUnitaire', mois VARCHAR2(12) PATH '$.mois',
                       t1 NUMBER(15,2) PATH '$.trimestres[0]', t2 NUMBER(15,2) PATH '$.trimestres[1]',
                       t3 NUMBER(15,2) PATH '$.trimestres[2]', t4 NUMBER(15,2) PATH '$.trimestres[3]')) j;

            SELECT t_pr_moyen(j.rn, j.rub, j.det, j.nact, j.unite, j.qte, j.cu,
                              t_pr_repartition(j.tp, j.afc, j.fp, j.pc, j.bi, j.mu, j.pr))
              BULK COLLECT INTO v_moyens
              FROM JSON_TABLE(v_json, '$.moyens[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, rub VARCHAR2(10) PATH '$.rubrique', det VARCHAR2(500) PATH '$.detail',
                       nact NUMBER(3) PATH '$.noActivite', unite VARCHAR2(100) PATH '$.unite',
                       qte NUMBER(15,2) PATH '$.quantite', cu NUMBER(15,2) PATH '$.coutUnitaire',
                       tp NUMBER(15,2) PATH '$.sources.TP', afc NUMBER(15,2) PATH '$.sources.AFC',
                       fp NUMBER(15,2) PATH '$.sources.FP', pc NUMBER(15,2) PATH '$.sources.PC',
                       bi NUMBER(15,2) PATH '$.sources.BI', mu NUMBER(15,2) PATH '$.sources.MU',
                       pr NUMBER(15,2) PATH '$.sources.PR')) j;

            SELECT t_pr_calendrier(j.cat, j.grp, t_pr_trim(j.t1, j.t2, j.t3, j.t4))
              BULK COLLECT INTO v_calendrier
              FROM JSON_TABLE(v_json, '$.calendrier[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       cat VARCHAR2(2) PATH '$.categorie', grp VARCHAR2(10) PATH '$.groupe',
                       t1 NUMBER(15,2) PATH '$.montants[0]', t2 NUMBER(15,2) PATH '$.montants[1]',
                       t3 NUMBER(15,2) PATH '$.montants[2]', t4 NUMBER(15,2) PATH '$.montants[3]')) j;

            SELECT t_pr_role(j.ordre, j.resp) BULK COLLECT INTO v_roles
              FROM JSON_TABLE(v_json, '$.roles[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       ordre NUMBER(3) PATH '$.ordre', resp VARCHAR2(2000) PATH '$.responsabilites')) j;

            SELECT t_pr_agent(j.rn, j.nom, j.fonction, j.typ) BULK COLLECT INTO v_agents
              FROM JSON_TABLE(v_json, '$.agents[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, nom VARCHAR2(300) PATH '$.nom', fonction VARCHAR2(500) PATH '$.fonction',
                       typ VARCHAR2(20) PATH '$.type')) j;

            SELECT t_pr_risque(j.rn, j.descr, j.nature, j.strat) BULK COLLECT INTO v_risques
              FROM JSON_TABLE(v_json, '$.risques[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, descr VARCHAR2(2000) PATH '$.description',
                       nature VARCHAR2(20) PATH '$.nature', strat VARCHAR2(2000) PATH '$.strategie')) j;
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE BETWEEN -20999 AND -20000 THEN RAISE; END IF;
                RAISE_APPLICATION_ERROR(-20017,
                    'Données de la programmation invalides (texte trop long ou nombre mal formé) : ' || SUBSTR(SQLERRM, 1, 200));
        END;

        -- Contrôle des listes fermées et des codes
        FOR i IN 1 .. v_activites.COUNT LOOP
            IF v_activites(i).no_activite IS NULL THEN
                RAISE_APPLICATION_ERROR(-20017, 'Activité ' || i || ' : numéro d''activité manquant.');
            END IF;
            IF v_activites(i).mois IS NOT NULL AND NOT REGEXP_LIKE(v_activites(i).mois, '^[01]{12}$') THEN
                RAISE_APPLICATION_ERROR(-20017, 'Chronogramme de l''activité ' || v_activites(i).no_activite || ' non valide (12 mois).');
            END IF;
        END LOOP;
        FOR i IN 1 .. v_moyens.COUNT LOOP
            IF v_moyens(i).rubrique IS NOT NULL THEN
                SELECT COUNT(*) INTO v_nb FROM tb_bp_rubrique r WHERE r.code = v_moyens(i).rubrique AND r.groupe IS NOT NULL;
                IF v_nb = 0 THEN
                    RAISE_APPLICATION_ERROR(-20017, 'Article budgétaire inconnu : ' || v_moyens(i).rubrique || '.');
                END IF;
            END IF;
        END LOOP;
        FOR i IN 1 .. v_calendrier.COUNT LOOP
            verifier_valeur(v_calendrier(i).categorie, 'RN,RE', 'Catégorie de ressources');
            SELECT COUNT(*) INTO v_nb FROM tb_bp_rubrique r WHERE r.code = v_calendrier(i).groupe AND r.groupe IS NULL;
            IF v_nb = 0 THEN RAISE_APPLICATION_ERROR(-20017, 'Grande rubrique inconnue : ' || v_calendrier(i).groupe || '.'); END IF;
        END LOOP;
        FOR i IN 1 .. v_agents.COUNT LOOP
            verifier_valeur(v_agents(i).type_agent, 'AGENT_SUIVI,VERIFICATEUR,MEMBRE_EQUIPE,COMITE,AUTRE', 'Type d''agent de suivi');
        END LOOP;
        FOR i IN 1 .. v_risques.COUNT LOOP
            verifier_valeur(v_risques(i).nature,
                'LEGAL,INSTITUTIONNEL,POLITIQUE,SOCIAL,ECONOMIQUE,TECHNOLOGIQUE,ENVIRONNEMENTAL', 'Nature du risque');
        END LOOP;

        UPDATE tb_pr_programmation p
           SET p.code_externe        = p_code_externe,
               p.resp_nom            = p_resp_nom,
               p.resp_prenom         = p_resp_prenom,
               p.resp_titre          = p_resp_titre,
               p.resp_tel_bureau     = p_resp_tel_bureau,
               p.resp_cellulaire     = p_resp_cellulaire,
               p.resp_courriel       = p_resp_courriel,
               p.motif_version       = p_motif_version,
               p.contexte            = p_contexte,
               p.progres             = p_progres,
               p.obstacles           = p_obstacles,
               p.objectif_exercice   = p_objectif_exercice,
               p.activites           = v_activites,
               p.moyens              = v_moyens,
               p.calendrier          = v_calendrier,
               p.roles               = v_roles,
               p.comite              = p_comite,
               p.cadres_reference    = p_cadres_reference,
               p.methodes_suivi      = p_methodes_suivi,
               p.agents              = v_agents,
               p.risques             = v_risques,
               p.justification_ecart = p_justification_ecart,
               p.date_modification   = SYSDATE
         WHERE p.id_programmation = p_id_programmation;
    END maj_programmation;

    -- =========================================================================
    -- Pièces jointes
    -- =========================================================================
    PROCEDURE ajouter_annexe (
        p_id_programmation IN  NUMBER,
        p_id_decaissement  IN  NUMBER,
        p_categorie        IN  VARCHAR2,
        p_nom_fichier      IN  VARCHAR2,
        p_type_mime        IN  VARCHAR2,
        p_contenu          IN  BLOB,
        p_description      IN  VARCHAR2,
        p_ajoute_par       IN  VARCHAR2,
        p_id_annexe        OUT NUMBER)
    IS
        v_nb     PLS_INTEGER;
        v_taille NUMBER := NVL(DBMS_LOB.GETLENGTH(p_contenu), 0);
    BEGIN
        IF p_id_decaissement IS NULL THEN
            verifier_modifiable(p_id_programmation);   -- verrouille la programmation
            verifier_valeur(NVL(p_categorie, 'AUTRE'), 'BILAN,ORGANIGRAMME,PPM,TDR,AUTRE', 'Catégorie de pièce jointe');
            SELECT COUNT(*) INTO v_nb FROM tb_pr_annexe a WHERE a.id_programmation = p_id_programmation;
        ELSE
            verifier_decaissement_modifiable(p_id_decaissement);
            verifier_valeur(NVL(p_categorie, 'AUTRE'), 'LETTRE,AUTRE', 'Catégorie de pièce jointe');
            SELECT COUNT(*) INTO v_nb FROM tb_pr_annexe a WHERE a.id_decaissement = p_id_decaissement;
        END IF;
        IF v_nb >= c_max_annexes THEN
            RAISE_APPLICATION_ERROR(-20006, 'Pas plus de ' || c_max_annexes || ' pièces jointes.');
        END IF;
        IF v_taille = 0 THEN
            RAISE_APPLICATION_ERROR(-20010, 'Le fichier est vide.');
        END IF;
        IF v_taille > c_taille_max_octs THEN
            RAISE_APPLICATION_ERROR(-20010, 'Le fichier dépasse la taille maximale de 20 Mo.');
        END IF;
        p_id_annexe := seq_pr_annexe.NEXTVAL;
        INSERT INTO tb_pr_annexe
        VALUES (t_pr_annexe(p_id_annexe, CASE WHEN p_id_decaissement IS NULL THEN p_id_programmation END, p_id_decaissement,
                            NVL(p_categorie, 'AUTRE'), p_nom_fichier, p_type_mime, v_taille, p_contenu, p_description,
                            SYSDATE, p_ajoute_par));
        IF p_id_decaissement IS NULL THEN
            UPDATE tb_pr_programmation p SET p.date_modification = SYSDATE WHERE p.id_programmation = p_id_programmation;
        ELSE
            UPDATE tb_pr_decaissement x SET x.date_modification = SYSDATE WHERE x.id_decaissement = p_id_decaissement;
        END IF;
    END ajouter_annexe;

    PROCEDURE supprimer_annexe (p_id_programmation IN NUMBER, p_id_decaissement IN NUMBER, p_id_annexe IN NUMBER) IS
    BEGIN
        IF p_id_decaissement IS NULL THEN
            verifier_modifiable(p_id_programmation);
            DELETE FROM tb_pr_annexe a WHERE a.id_annexe = p_id_annexe AND a.id_programmation = p_id_programmation;
        ELSE
            verifier_decaissement_modifiable(p_id_decaissement);
            DELETE FROM tb_pr_annexe a WHERE a.id_annexe = p_id_annexe AND a.id_decaissement = p_id_decaissement;
        END IF;
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20007, 'Pièce jointe introuvable.');
        END IF;
    END supprimer_annexe;

    -- =========================================================================
    -- Grille d'analyse : générée à chaque arrivée au MPCE (copie de l'objet analysé)
    -- =========================================================================
    PROCEDURE ligne (p_clob IN OUT NOCOPY CLOB, p_texte IN VARCHAR2) IS
    BEGIN
        IF p_texte IS NULL THEN RETURN; END IF;
        p_clob := p_clob || CASE WHEN p_clob IS NOT NULL THEN CHR(10) END || p_texte;
    END ligne;

    FUNCTION texte_sources (p IN t_pr_repartition) RETURN CLOB IS
        v CLOB;
    BEGIN
        IF p IS NULL THEN RETURN NULL; END IF;
        IF NVL(p.tp, 0)  <> 0 THEN ligne(v, 'Trésor public (RN) : ' || mt(p.tp)); END IF;
        IF NVL(p.afc, 0) <> 0 THEN ligne(v, 'AFC (RN) : ' || mt(p.afc)); END IF;
        IF NVL(p.fp, 0)  <> 0 THEN ligne(v, 'Fonds propres (RN) : ' || mt(p.fp)); END IF;
        IF NVL(p.pc, 0)  <> 0 THEN ligne(v, 'PetroCaribe (RE) : ' || mt(p.pc)); END IF;
        IF NVL(p.bi, 0)  <> 0 THEN ligne(v, 'Bilatéral (RE) : ' || mt(p.bi)); END IF;
        IF NVL(p.mu, 0)  <> 0 THEN ligne(v, 'Multilatéral (RE) : ' || mt(p.mu)); END IF;
        IF NVL(p.pr, 0)  <> 0 THEN ligne(v, 'Privé / ONG (RE) : ' || mt(p.pr)); END IF;
        RETURN v;
    END texte_sources;

    FUNCTION categorie_pj (p IN VARCHAR2) RETURN VARCHAR2 IS
    BEGIN
        RETURN CASE p WHEN 'BILAN' THEN 'Bilan d''exécution' WHEN 'ORGANIGRAMME' THEN 'Organigramme'
                      WHEN 'PPM' THEN 'Plan de passation de marchés' WHEN 'TDR' THEN 'Cadres de référence'
                      WHEN 'LETTRE' THEN 'Lettre de demande' ELSE 'Autre document' END;
    END categorie_pj;

    PROCEDURE generer_grille (p_domaine IN VARCHAR2, p_id IN NUMBER) IS
        v_en_cours PLS_INTEGER;
        v_numero   NUMBER;
        v_date_uep DATE;
        v_reponses t_pr_reponse_tab;
        v          t_pr_programmation;
        v_dec      t_pr_decaissement;
        v_dossier  t_bp_dossier;
        v_fiche    t_ip_fiche;
        v_acts     CLOB; v_res CLOB; v_docs CLOB; v_srcs CLOB;
        v_titre    VARCHAR2(500);
        v_pip      VARCHAR2(60);
        v_rep      t_pr_repartition;
        v_code     VARCHAR2(200);
        v_montant  NUMBER;
        v_annee    VARCHAR2(30);
        v_duree    VARCHAR2(100);
        v_cout     NUMBER;
        v_cumul    NUMBER;
    BEGIN
        SELECT COUNT(*) INTO v_en_cours FROM tb_pr_grille g
         WHERE g.domaine = p_domaine AND NVL(g.id_programmation, g.id_decaissement) = p_id AND g.statut <> 'APPROUVEE';
        IF v_en_cours > 0 THEN
            RETURN;
        END IF;
        SELECT NVL(MAX(g.numero), 0) + 1 INTO v_numero FROM tb_pr_grille g
         WHERE g.domaine = p_domaine AND NVL(g.id_programmation, g.id_decaissement) = p_id;
        SELECT t_pr_reponse(q.numero, q.partie, q.libelle, NULL, NULL)
          BULK COLLECT INTO v_reponses
          FROM tb_pr_question q WHERE q.domaine = p_domaine AND q.actif = 1 ORDER BY q.numero;

        IF p_domaine = 'PROGRAMMATION' THEN
            SELECT VALUE(p) INTO v FROM tb_pr_programmation p WHERE p.id_programmation = p_id;
            SELECT MAX(h.date_action) INTO v_date_uep FROM tb_pr_historique h
             WHERE h.id_programmation = p_id AND h.action = 'UEP_APPROUVER';
        ELSE
            SELECT VALUE(x) INTO v_dec FROM tb_pr_decaissement x WHERE x.id_decaissement = p_id;
            SELECT VALUE(p) INTO v FROM tb_pr_programmation p WHERE p.id_programmation = v_dec.id_programmation;
            SELECT MAX(h.date_action) INTO v_date_uep FROM tb_pr_historique h
             WHERE h.id_decaissement = p_id AND h.action = 'UEP_APPROUVER';
        END IF;
        SELECT VALUE(d) INTO v_dossier FROM tb_bp_dossier d WHERE d.id_dossier = v.id_dossier;
        SELECT VALUE(f) INTO v_fiche FROM tb_ip_fiche f WHERE f.id_fiche = v_dossier.id_fiche;
        SELECT MAX(x.code_pip) KEEP (DENSE_RANK LAST ORDER BY x.date_approbation) INTO v_pip
          FROM tb_pr_vote x WHERE x.id_dossier = v.id_dossier AND x.statut IN ('APPROUVE', 'ARCHIVE') AND x.code_pip IS NOT NULL;

        IF v.activites IS NOT NULL AND v_dossier.activites IS NOT NULL THEN
            FOR i IN 1 .. v.activites.COUNT LOOP
                v_titre := NULL;
                FOR k IN 1 .. v_dossier.activites.COUNT LOOP
                    IF v_dossier.activites(k).ordre = v.activites(i).no_activite THEN v_titre := v_dossier.activites(k).titre; END IF;
                END LOOP;
                ligne(v_acts, LPAD(v.activites(i).no_activite, 2, '0') || '. ' || v_titre || ' : ' || mt(v.activites(i).cout())
                              || ' (' || v.activites(i).nb_mois() || ' mois)');
                ligne(v_res, '- ' || v.activites(i).resultats
                             || CASE WHEN v.activites(i).indicateur IS NOT NULL THEN ' (IOV : ' || v.activites(i).indicateur || ')' END);
            END LOOP;
        END IF;

        IF p_domaine = 'PROGRAMMATION' THEN
            v_rep := t_pr_repartition(v.total_source('TP'), v.total_source('AFC'), v.total_source('FP'), v.total_source('PC'),
                                      v.total_source('BI'), v.total_source('MU'), v.total_source('PR'));
            FOR a IN (SELECT a.categorie, a.nom_fichier FROM tb_pr_annexe a WHERE a.id_programmation = p_id ORDER BY a.date_ajout) LOOP
                ligne(v_docs, '- ' || categorie_pj(a.categorie) || ' : ' || a.nom_fichier);
            END LOOP;
        ELSE
            v_rep := v_dec.montants;
            FOR a IN (SELECT a.categorie, a.nom_fichier FROM tb_pr_annexe a WHERE a.id_decaissement = p_id ORDER BY a.date_ajout) LOOP
                ligne(v_docs, '- ' || categorie_pj(a.categorie) || ' : ' || a.nom_fichier);
            END LOOP;
        END IF;
        v_srcs := texte_sources(v_rep);
        v_code := SUBSTR(CASE WHEN p_domaine = 'DECAISSEMENT' THEN v_dec.code_decaissement || ' · ' END
                         || v.code_programmation || ' (version ' || v.num_version || ') · dossier ' || v_dossier.code_dossier
                         || CASE WHEN v_pip IS NOT NULL THEN ' · PIP ' || v_pip END
                         || CASE WHEN v.code_externe IS NOT NULL THEN ' · bailleur ' || v.code_externe END, 1, 200);
        v_montant := CASE WHEN p_domaine = 'PROGRAMMATION' THEN v.total() ELSE v_dec.montant() END;
        v_annee   := 'Année ' || v.annee_projet() || ' sur ' || v.nb_exercices();
        v_duree   := v.duree_projet() || ' mois';
        v_cout    := v.cout_projet();
        v_cumul   := v.cumul_valide();

        INSERT INTO tb_pr_grille VALUES (t_pr_grille(
            seq_pr_grille.NEXTVAL, p_domaine,
            CASE WHEN p_domaine = 'PROGRAMMATION' THEN p_id END,
            CASE WHEN p_domaine = 'DECAISSEMENT' THEN p_id END,
            v_numero, 'EN_ANALYSE', v_date_uep, SYSDATE,
            v_reponses, NULL, NULL, NULL, NULL,
            NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
            SYSDATE, SYSDATE,
            NVL(v_fiche.contact.nom_organisation, v.ministere), v_fiche.titre_projet, v_code,
            v.exercice, v_annee, v_dossier.objectif_general, v.objectif_exercice, v_acts,
            v_duree, v_cout, v_srcs, v_montant, v_cumul, v_res, v_docs));

        IF p_domaine = 'PROGRAMMATION' THEN
            journaliser(p_id, NULL, 'GRILLE_GENEREE', NULL, 'EN_ANALYSE', 'Grille d''analyse n° ' || v_numero || ' générée.', NULL, 'Système');
        ELSE
            journaliser(NULL, p_id, 'GRILLE_GENEREE', NULL, 'EN_ANALYSE', 'Grille d''analyse n° ' || v_numero || ' générée.', NULL, 'Système');
        END IF;
    END generer_grille;

    -- =========================================================================
    -- Transitions de la programmation
    -- =========================================================================
    PROCEDURE appliquer_transition (
        p_id          IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v         t_pr_programmation := charger(p_id);
        v_attendu VARCHAR2(20);
        v_nouveau VARCHAR2(20);
        v_manques VARCHAR2(4000);

        PROCEDURE exiger_commentaire IS
        BEGIN
            IF TRIM(p_commentaire) IS NULL THEN
                RAISE_APPLICATION_ERROR(-20005,
                    'Un commentaire est obligatoire pour demander un complément ou rejeter la programmation.');
            END IF;
        END;
    BEGIN
        CASE p_action
            WHEN 'SOUMETTRE' THEN
                IF v.est_modifiable() = 0 THEN
                    RAISE_APPLICATION_ERROR(-20004, 'La programmation ne peut pas être soumise dans son statut actuel.');
                END IF;
                v_manques := v.manques();
                IF v_manques IS NOT NULL THEN
                    RAISE_APPLICATION_ERROR(-20003, 'La programmation ne peut pas être soumise ('
                        || v.progression() || ' %). ' || premier_manque(v_manques) || '…');
                END IF;
                -- Première soumission : campagne ouverte (date limite fixée par le Directeur de la DIP)
                IF v.statut = 'BROUILLON' AND v.type_version <> 'AJUSTEMENT' THEN
                    IF v.type_version = 'RECTIFICATIVE' AND campagne_ouverte(v.exercice, 'RECTIFICATIVE') = 0 THEN
                        RAISE_APPLICATION_ERROR(-20019, 'Aucune campagne rectificative n''est ouverte pour l''exercice '
                            || v.exercice || ' (ou sa date limite est dépassée).');
                    ELSIF campagne_ouverte(v.exercice) = 0 THEN
                        RAISE_APPLICATION_ERROR(-20019, 'Aucune campagne de programmation n''est ouverte pour l''exercice '
                            || v.exercice || ' (ou sa date limite est dépassée).');
                    END IF;
                END IF;
                v_attendu := v.statut;
                v_nouveau := CASE v.statut WHEN 'COMPLEMENT_DIP' THEN 'TRANSMISE_DIP' ELSE 'SOUMISE_UEP' END;
            WHEN 'UEP_APPROUVER'  THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'TRANSMISE_DIP';
            WHEN 'UEP_COMPLEMENT' THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'COMPLEMENT_UEP'; exiger_commentaire;
            WHEN 'UEP_REJETER'    THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'REJETEE_UEP';    exiger_commentaire;
            WHEN 'DIP_APPROUVER'  THEN v_attendu := 'TRANSMISE_DIP'; v_nouveau := 'APPROUVEE_DIP';
            WHEN 'DIP_COMPLEMENT' THEN v_attendu := 'TRANSMISE_DIP'; v_nouveau := 'COMPLEMENT_DIP'; exiger_commentaire;
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;

        IF v.statut <> v_attendu THEN
            RAISE_APPLICATION_ERROR(-20004, 'Action impossible : la programmation est au statut ' || v.statut || '.');
        END IF;

        -- Validation : la version validée précédente du même exercice est archivée
        IF v_nouveau = 'APPROUVEE_DIP' THEN
            IF v.manques() LIKE '%:!%' THEN
                RAISE_APPLICATION_ERROR(-20003, 'Validation impossible : ' || premier_manque(v.manques()) || '.');
            END IF;
            FOR a IN (SELECT p.id_programmation, p.code_programmation FROM tb_pr_programmation p
                       WHERE p.id_dossier = v.id_dossier AND p.exercice = v.exercice AND p.statut = 'APPROUVEE_DIP') LOOP
                UPDATE tb_pr_programmation p SET p.statut = 'ARCHIVEE', p.date_archivage = SYSDATE, p.date_modification = SYSDATE
                 WHERE p.id_programmation = a.id_programmation;
                journaliser(a.id_programmation, NULL, 'ARCHIVAGE', 'APPROUVEE_DIP', 'ARCHIVEE',
                            'Remplacée par la version ' || v.num_version || ' (' || v.code_programmation || ').', p_acteur_id, p_acteur_nom);
            END LOOP;
        END IF;

        UPDATE tb_pr_programmation p
           SET p.statut            = v_nouveau,
               p.date_soumission   = CASE WHEN p_action = 'SOUMETTRE' THEN SYSDATE ELSE p.date_soumission END,
               p.date_validation   = CASE WHEN v_nouveau = 'APPROUVEE_DIP' THEN SYSDATE ELSE p.date_validation END,
               p.date_modification = SYSDATE
         WHERE p.id_programmation = p_id;

        journaliser(p_id, NULL, p_action, v.statut, v_nouveau, p_commentaire, p_acteur_id, p_acteur_nom);

        IF v_nouveau = 'TRANSMISE_DIP' THEN
            generer_grille('PROGRAMMATION', p_id);
        END IF;
    END appliquer_transition;

    PROCEDURE changer_statut (
        p_id_programmation IN NUMBER,
        p_action           IN VARCHAR2,
        p_commentaire      IN VARCHAR2,
        p_acteur_id        IN VARCHAR2,
        p_acteur_nom       IN VARCHAR2)
    IS
    BEGIN
        IF p_action LIKE 'DIP\_%' ESCAPE '\' THEN
            RAISE_APPLICATION_ERROR(-20004, 'La décision du MPCE est prise par l''approbation de la grille d''analyse.');
        END IF;
        appliquer_transition(p_id_programmation, p_action, p_commentaire, p_acteur_id, p_acteur_nom);
    END changer_statut;

    PROCEDURE supprimer_programmation (p_id_programmation IN NUMBER) IS
        v t_pr_programmation := charger(p_id_programmation);
    BEGIN
        IF v.statut <> 'BROUILLON' THEN
            RAISE_APPLICATION_ERROR(-20008, 'Seule une programmation en brouillon peut être supprimée.');
        END IF;
        DELETE FROM tb_pr_programmation p WHERE p.id_programmation = p_id_programmation;
    END supprimer_programmation;

    -- =========================================================================
    -- Nouvelle version (ajustement au budget voté ou modification rectificative)
    -- =========================================================================
    PROCEDURE nouvelle_version (
        p_id_programmation IN  NUMBER,
        p_type             IN  VARCHAR2,
        p_motif            IN  CLOB,
        p_acteur_id        IN  VARCHAR2,
        p_acteur_nom       IN  VARCHAR2,
        p_id_nouvelle      OUT NUMBER)
    IS
        v      t_pr_programmation := charger(p_id_programmation);
        v_nb   PLS_INTEGER;
        v_num  NUMBER;
        v_code_source VARCHAR2(20) := v.code_programmation;
    BEGIN
        verifier_valeur(p_type, 'AJUSTEMENT,RECTIFICATIVE', 'Type de version');
        IF p_type IS NULL THEN
            RAISE_APPLICATION_ERROR(-20017, 'Type de version manquant.');
        END IF;
        IF v.statut <> 'APPROUVEE_DIP' THEN
            RAISE_APPLICATION_ERROR(-20022, 'Seule la programmation validée en vigueur peut faire l''objet d''une nouvelle version.');
        END IF;
        IF v.promoteur_id <> p_acteur_id THEN
            RAISE_APPLICATION_ERROR(-20022, 'Seul le promoteur du projet peut modifier sa programmation.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_programmation p
         WHERE p.id_dossier = v.id_dossier AND p.exercice = v.exercice
           AND p.statut NOT IN ('APPROUVEE_DIP', 'ARCHIVEE', 'REJETEE_UEP');
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20022, 'Une nouvelle version de cette programmation est déjà en cours.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_decaissement x
         WHERE x.id_dossier = v.id_dossier AND x.exercice = v.exercice AND x.statut IN ('SOUMISE_UEP', 'TRANSMISE_DIP');
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20022, 'Une demande de décaissement est en cours d''examen : la programmation ne peut pas être modifiée.');
        END IF;
        IF p_type = 'AJUSTEMENT' THEN
            IF f_pr_vote_vigueur(v.id_dossier, v.exercice) IS NULL THEN
                RAISE_APPLICATION_ERROR(-20022, 'Aucun montant voté n''est en vigueur : il n''y a rien à ajuster.');
            END IF;
            IF f_pr_conforme(p_id_programmation) = 1 THEN
                RAISE_APPLICATION_ERROR(-20022, 'Les montants votés sont égaux aux montants programmés : aucune modification n''est autorisée.');
            END IF;
        ELSIF campagne_ouverte(v.exercice, 'RECTIFICATIVE') = 0 THEN
            RAISE_APPLICATION_ERROR(-20019, 'Une modification n''est possible que pendant une campagne rectificative ouverte pour l''exercice '
                                            || v.exercice || '.');
        END IF;

        SELECT NVL(MAX(p.num_version), 0) + 1 INTO v_num FROM tb_pr_programmation p
         WHERE p.id_dossier = v.id_dossier AND p.exercice = v.exercice;
        p_id_nouvelle := seq_pr_programmation.NEXTVAL;

        v.id_programmation      := p_id_nouvelle;
        v.code_programmation    := 'PR-' || TO_CHAR(SYSDATE, 'YYYY') || '-' || LPAD(p_id_nouvelle, 4, '0');
        v.num_version           := v_num;
        v.type_version          := p_type;
        v.id_version_precedente := p_id_programmation;
        v.motif_version         := p_motif;
        v.statut                := 'BROUILLON';
        v.date_creation         := SYSDATE;
        v.date_modification     := SYSDATE;
        v.date_soumission       := NULL;
        v.date_validation       := NULL;
        v.date_archivage        := NULL;
        INSERT INTO tb_pr_programmation VALUES (v);

        -- Les pièces jointes sont reprises (le promoteur peut les remplacer)
        INSERT INTO tb_pr_annexe
        SELECT t_pr_annexe(seq_pr_annexe.NEXTVAL, p_id_nouvelle, NULL, a.categorie, a.nom_fichier, a.type_mime, a.taille,
                           a.contenu, a.description, a.date_ajout, a.ajoute_par)
          FROM tb_pr_annexe a WHERE a.id_programmation = p_id_programmation;

        journaliser(p_id_nouvelle, NULL, 'CREATION_' || p_type, NULL, 'BROUILLON',
                    'Version ' || v_num || ' créée à partir de ' || v_code_source || '. '
                    || DBMS_LOB.SUBSTR(p_motif, 3500, 1), p_acteur_id, p_acteur_nom);
        journaliser(p_id_programmation, NULL, 'NOUVELLE_VERSION', NULL, NULL,
                    CASE p_type WHEN 'AJUSTEMENT' THEN 'Ajustement au budget voté demandé' ELSE 'Modification rectificative demandée' END
                    || ' : version ' || v_num || ' en préparation (' || v.code_programmation || ').', p_acteur_id, p_acteur_nom);
    END nouvelle_version;

    -- =========================================================================
    -- Demande de décaissement
    -- =========================================================================
    PROCEDURE creer_decaissement (
        p_id_programmation IN  NUMBER,
        p_acteur_id        IN  VARCHAR2,
        p_acteur_nom       IN  VARCHAR2,
        p_id_decaissement  OUT NUMBER)
    IS
        v      t_pr_programmation := charger(p_id_programmation);
        v_nb   PLS_INTEGER;
        v_vote NUMBER;
        v_mt   t_pr_repartition;
    BEGIN
        IF v.promoteur_id <> p_acteur_id THEN
            RAISE_APPLICATION_ERROR(-20021, 'Seul le promoteur du projet peut formuler la demande de décaissement.');
        END IF;
        IF f_pr_conforme(p_id_programmation) = 0 THEN
            RAISE_APPLICATION_ERROR(-20021, 'Demande impossible : les montants votés et programmés (programmation validée) ne sont pas égaux.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_programmation p
         WHERE p.id_dossier = v.id_dossier AND p.exercice = v.exercice AND p.statut NOT IN ('APPROUVEE_DIP', 'ARCHIVEE', 'REJETEE_UEP');
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20021, 'Demande impossible : une nouvelle version de la programmation est en cours.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_decaissement x
         WHERE x.id_dossier = v.id_dossier AND x.exercice = v.exercice AND x.statut <> 'REJETEE_UEP';
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20021, 'Une demande de décaissement existe déjà pour ce projet et l''exercice ' || v.exercice || '.');
        END IF;
        v_vote := f_pr_vote_vigueur(v.id_dossier, v.exercice);
        SELECT x.montants INTO v_mt FROM tb_pr_vote x WHERE x.id_vote = v_vote;

        p_id_decaissement := seq_pr_decaissement.NEXTVAL;
        INSERT INTO tb_pr_decaissement VALUES (t_pr_decaissement(
            p_id_decaissement, 'DC-' || TO_CHAR(SYSDATE, 'YYYY') || '-' || LPAD(p_id_decaissement, 4, '0'),
            p_id_programmation, v_vote, v.id_dossier, v.exercice, v_mt, 'BROUILLON',
            p_acteur_id, p_acteur_nom, v.ministere, SYSDATE, SYSDATE, NULL, NULL));
        journaliser(NULL, p_id_decaissement, 'CREATION', NULL, 'BROUILLON',
                    'Demande de décaissement de ' || mt(v_mt.total()) || ' pour l''exercice ' || v.exercice || '.', p_acteur_id, p_acteur_nom);
        journaliser(p_id_programmation, NULL, 'DECAISSEMENT', NULL, NULL,
                    'Demande de décaissement ouverte (' || mt(v_mt.total()) || ').', p_acteur_id, p_acteur_nom);
    END creer_decaissement;

    PROCEDURE transition_decaissement (
        p_id          IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v         t_pr_decaissement := charger_decaissement(p_id);
        v_attendu VARCHAR2(20);
        v_nouveau VARCHAR2(20);
        v_manques VARCHAR2(4000);
        v_prog    NUMBER;
        v_vote    NUMBER;
        v_prec    VARCHAR2(9);
        v_nb      PLS_INTEGER;

        PROCEDURE exiger_commentaire IS
        BEGIN
            IF TRIM(p_commentaire) IS NULL THEN
                RAISE_APPLICATION_ERROR(-20005, 'Un commentaire est obligatoire pour demander un complément ou rejeter la demande.');
            END IF;
        END;
    BEGIN
        CASE p_action
            WHEN 'SOUMETTRE' THEN
                IF v.est_modifiable() = 0 THEN
                    RAISE_APPLICATION_ERROR(-20004, 'La demande ne peut pas être soumise dans son statut actuel.');
                END IF;
                -- La demande porte sur la programmation validée et le vote en vigueur au moment de la soumission
                SELECT MAX(p.id_programmation) INTO v_prog FROM tb_pr_programmation p
                 WHERE p.id_dossier = v.id_dossier AND p.exercice = v.exercice AND p.statut = 'APPROUVEE_DIP';
                v_vote := f_pr_vote_vigueur(v.id_dossier, v.exercice);
                IF v_prog IS NOT NULL AND v_vote IS NOT NULL THEN
                    UPDATE tb_pr_decaissement x
                       SET x.id_programmation = v_prog, x.id_vote = v_vote,
                           x.montants = (SELECT o.montants FROM tb_pr_vote o WHERE o.id_vote = v_vote)
                     WHERE x.id_decaissement = p_id;
                    v := charger_decaissement(p_id);
                END IF;
                v_manques := v.manques();
                IF v_manques IS NOT NULL THEN
                    RAISE_APPLICATION_ERROR(CASE WHEN INSTR(v_manques, ':!') > 0 THEN -20021 ELSE -20003 END,
                        'La demande ne peut pas être soumise : ' || premier_manque(v_manques) || '.');
                END IF;
                v_attendu := v.statut;
                v_nouveau := CASE v.statut WHEN 'COMPLEMENT_DIP' THEN 'TRANSMISE_DIP' ELSE 'SOUMISE_UEP' END;
            WHEN 'UEP_APPROUVER'  THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'TRANSMISE_DIP';
            WHEN 'UEP_COMPLEMENT' THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'COMPLEMENT_UEP'; exiger_commentaire;
            WHEN 'UEP_REJETER'    THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'REJETEE_UEP';    exiger_commentaire;
            WHEN 'DIP_APPROUVER'  THEN
                v_attendu := 'TRANSMISE_DIP'; v_nouveau := 'APPROUVEE_DIP';
                IF f_pr_conforme(v.id_programmation) = 0 THEN
                    RAISE_APPLICATION_ERROR(-20021, 'Validation impossible : les montants votés en vigueur ne sont plus égaux aux montants programmés.');
                END IF;
                -- Suivi-évaluation : le bilan annuel de l'exercice précédent doit être validé par la DSEIP
                -- (sauf au premier exercice du projet ; contrôle ignoré si le module n'est pas installé)
                v_prec := f_pr_exercice_precedent(v.exercice);
                SELECT COUNT(*) INTO v_nb FROM tb_pr_programmation p
                 WHERE p.id_dossier = v.id_dossier AND p.exercice = v_prec AND p.statut IN ('APPROUVEE_DIP', 'ARCHIVEE');
                IF v_nb > 0 AND f_pr_bilan_suivi(v.id_dossier, v_prec) = 0 THEN
                    RAISE_APPLICATION_ERROR(-20021, 'Validation impossible : le bilan annuel de l''exercice ' || v_prec
                        || ' n''est pas validé par la DSEIP (module Suivi-évaluation).');
                END IF;
            WHEN 'DIP_COMPLEMENT' THEN v_attendu := 'TRANSMISE_DIP'; v_nouveau := 'COMPLEMENT_DIP'; exiger_commentaire;
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;

        IF v.statut <> v_attendu THEN
            RAISE_APPLICATION_ERROR(-20004, 'Action impossible : la demande est au statut ' || v.statut || '.');
        END IF;

        UPDATE tb_pr_decaissement x
           SET x.statut            = v_nouveau,
               x.date_soumission   = CASE WHEN p_action = 'SOUMETTRE' THEN SYSDATE ELSE x.date_soumission END,
               x.date_validation   = CASE WHEN v_nouveau = 'APPROUVEE_DIP' THEN SYSDATE ELSE x.date_validation END,
               x.date_modification = SYSDATE
         WHERE x.id_decaissement = p_id;

        journaliser(NULL, p_id, p_action, v.statut, v_nouveau, p_commentaire, p_acteur_id, p_acteur_nom);
        IF v_nouveau = 'APPROUVEE_DIP' THEN
            journaliser(v.id_programmation, NULL, 'DECAISSEMENT_VALIDE', NULL, NULL,
                        'Demande de décaissement ' || v.code_decaissement || ' validée par le MPCE (' || mt(v.montant()) || ').',
                        p_acteur_id, p_acteur_nom);
        END IF;

        IF v_nouveau = 'TRANSMISE_DIP' THEN
            generer_grille('DECAISSEMENT', p_id);
        END IF;
    END transition_decaissement;

    PROCEDURE changer_statut_decaissement (
        p_id_decaissement IN NUMBER,
        p_action          IN VARCHAR2,
        p_commentaire     IN VARCHAR2,
        p_acteur_id       IN VARCHAR2,
        p_acteur_nom      IN VARCHAR2)
    IS
    BEGIN
        IF p_action LIKE 'DIP\_%' ESCAPE '\' THEN
            RAISE_APPLICATION_ERROR(-20004, 'La décision du MPCE est prise par l''approbation de la grille d''analyse.');
        END IF;
        transition_decaissement(p_id_decaissement, p_action, p_commentaire, p_acteur_id, p_acteur_nom);
    END changer_statut_decaissement;

    PROCEDURE supprimer_decaissement (p_id_decaissement IN NUMBER) IS
        v t_pr_decaissement := charger_decaissement(p_id_decaissement);
    BEGIN
        IF v.statut <> 'BROUILLON' THEN
            RAISE_APPLICATION_ERROR(-20008, 'Seule une demande en brouillon peut être supprimée.');
        END IF;
        DELETE FROM tb_pr_historique h WHERE h.id_decaissement = p_id_decaissement;
        DELETE FROM tb_pr_decaissement x WHERE x.id_decaissement = p_id_decaissement;
    END supprimer_decaissement;

    -- =========================================================================
    -- Grille : saisie et circuit Analyste -> Chef de Service -> Directeur
    -- =========================================================================
    PROCEDURE verifier_grille_en_analyse (p_id_grille IN NUMBER) IS
        v t_pr_grille := charger_grille(p_id_grille);
    BEGIN
        IF v.statut <> 'EN_ANALYSE' THEN
            RAISE_APPLICATION_ERROR(-20013, 'La grille n''est plus modifiable : elle a été transmise pour validation.');
        END IF;
    END verifier_grille_en_analyse;

    PROCEDURE maj_grille (
        p_id_grille                IN NUMBER,
        p_commentaires_description IN CLOB,
        p_commentaires_generaux    IN CLOB,
        p_decision                 IN VARCHAR2,
        p_recommandations          IN CLOB)
    IS
    BEGIN
        verifier_grille_en_analyse(p_id_grille);
        verifier_valeur(p_decision, 'VALIDEE,A_CORRIGER', 'Décision');
        UPDATE tb_pr_grille g
           SET g.commentaires_description = p_commentaires_description,
               g.commentaires_generaux    = p_commentaires_generaux,
               g.decision                 = p_decision,
               g.recommandations          = p_recommandations,
               g.date_modification        = SYSDATE
         WHERE g.id_grille = p_id_grille;
    END maj_grille;

    PROCEDURE repondre (
        p_id_grille   IN NUMBER,
        p_numero      IN NUMBER,
        p_reponse     IN VARCHAR2,
        p_commentaire IN VARCHAR2)
    IS
    BEGIN
        IF p_reponse IS NOT NULL AND p_reponse NOT IN ('OUI', 'NON') THEN
            RAISE_APPLICATION_ERROR(-20014, 'Réponse invalide : choisissez Oui ou Non.');
        END IF;
        verifier_grille_en_analyse(p_id_grille);
        UPDATE TABLE (SELECT g.reponses FROM tb_pr_grille g WHERE g.id_grille = p_id_grille) r
           SET r.reponse     = p_reponse,
               r.commentaire = CASE WHEN p_reponse = 'NON' THEN SUBSTR(p_commentaire, 1, 2000) END
         WHERE r.numero = p_numero;
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20014, 'Critère ' || p_numero || ' introuvable dans la grille.');
        END IF;
        UPDATE tb_pr_grille g SET g.date_modification = SYSDATE WHERE g.id_grille = p_id_grille;
    END repondre;

    PROCEDURE action_grille (
        p_id_grille   IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v          t_pr_grille := charger_grille(p_id_grille);
        v_attendu  VARCHAR2(20);
        v_nouveau  VARCHAR2(20);
        v_anomalie VARCHAR2(400);
        v_action   VARCHAR2(20);
        v_texte    VARCHAR2(4000);

        PROCEDURE exiger_commentaire IS
        BEGIN
            IF TRIM(p_commentaire) IS NULL THEN
                RAISE_APPLICATION_ERROR(-20005, 'Un commentaire est obligatoire pour renvoyer la grille à l''analyste.');
            END IF;
        END;
    BEGIN
        CASE p_action
            WHEN 'ANALYSTE_TRANSMETTRE' THEN v_attendu := 'EN_ANALYSE';      v_nouveau := 'AU_CHEF_SERVICE';
            WHEN 'CHEF_VALIDER'         THEN v_attendu := 'AU_CHEF_SERVICE'; v_nouveau := 'AU_DIRECTEUR';
            WHEN 'CHEF_RENVOYER'        THEN v_attendu := 'AU_CHEF_SERVICE'; v_nouveau := 'EN_ANALYSE'; exiger_commentaire;
            WHEN 'DIRECTEUR_APPROUVER'  THEN v_attendu := 'AU_DIRECTEUR';    v_nouveau := 'APPROUVEE';
            WHEN 'DIRECTEUR_RENVOYER'   THEN v_attendu := 'AU_DIRECTEUR';    v_nouveau := 'EN_ANALYSE'; exiger_commentaire;
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;

        IF v.statut <> v_attendu THEN
            RAISE_APPLICATION_ERROR(-20004, 'Action impossible : la grille est au statut ' || v.statut || '.');
        END IF;
        IF p_action = 'ANALYSTE_TRANSMETTRE' THEN
            v_anomalie := v.anomalie();
            IF v_anomalie IS NOT NULL THEN
                RAISE_APPLICATION_ERROR(-20011, 'Grille incomplète : ' || v_anomalie);
            END IF;
        END IF;

        UPDATE tb_pr_grille g
           SET g.statut         = v_nouveau,
               g.analyste_id    = CASE WHEN p_action = 'ANALYSTE_TRANSMETTRE' THEN p_acteur_id  ELSE g.analyste_id END,
               g.analyste_nom   = CASE WHEN p_action = 'ANALYSTE_TRANSMETTRE' THEN p_acteur_nom ELSE g.analyste_nom END,
               g.date_analyste  = CASE WHEN p_action = 'ANALYSTE_TRANSMETTRE' THEN SYSDATE
                                       WHEN v_nouveau = 'EN_ANALYSE' THEN NULL ELSE g.date_analyste END,
               g.chef_id        = CASE WHEN p_action = 'CHEF_VALIDER' THEN p_acteur_id
                                       WHEN v_nouveau = 'EN_ANALYSE' THEN NULL ELSE g.chef_id END,
               g.chef_nom       = CASE WHEN p_action = 'CHEF_VALIDER' THEN p_acteur_nom
                                       WHEN v_nouveau = 'EN_ANALYSE' THEN NULL ELSE g.chef_nom END,
               g.date_chef      = CASE WHEN p_action = 'CHEF_VALIDER' THEN SYSDATE
                                       WHEN v_nouveau = 'EN_ANALYSE' THEN NULL ELSE g.date_chef END,
               g.directeur_id   = CASE WHEN p_action = 'DIRECTEUR_APPROUVER' THEN p_acteur_id  ELSE g.directeur_id END,
               g.directeur_nom  = CASE WHEN p_action = 'DIRECTEUR_APPROUVER' THEN p_acteur_nom ELSE g.directeur_nom END,
               g.date_directeur = CASE WHEN p_action = 'DIRECTEUR_APPROUVER' THEN SYSDATE ELSE g.date_directeur END,
               g.date_modification = SYSDATE
         WHERE g.id_grille = p_id_grille;

        journaliser(v.id_programmation, v.id_decaissement, 'GRILLE_' || p_action, v.statut, v_nouveau,
                    p_commentaire, p_acteur_id, p_acteur_nom);

        -- L'approbation du Directeur applique la décision
        IF p_action = 'DIRECTEUR_APPROUVER' THEN
            v_action := CASE v.decision WHEN 'VALIDEE' THEN 'DIP_APPROUVER' ELSE 'DIP_COMPLEMENT' END;
            v_texte  := NVL(DBMS_LOB.SUBSTR(v.recommandations, 4000, 1),
                            CASE WHEN v.decision = 'VALIDEE' THEN
                                 CASE v.domaine WHEN 'PROGRAMMATION' THEN 'La programmation est validée.'
                                                ELSE 'La demande de décaissement est validée.' END END);
            IF v.domaine = 'PROGRAMMATION' THEN
                appliquer_transition(v.id_programmation, v_action, v_texte, p_acteur_id, p_acteur_nom);
            ELSE
                transition_decaissement(v.id_decaissement, v_action, v_texte, p_acteur_id, p_acteur_nom);
            END IF;
        END IF;
    END action_grille;

END pkg_pr_programmation;
/
