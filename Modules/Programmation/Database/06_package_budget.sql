-- =============================================================================
-- SIIP - Module "Programmation"
-- 06_package_budget.sql : PKG_PR_BUDGET (DIP)
--   - campagnes de programmation : ouverture, date limite (compte à rebours), prolongation, clôture
--     par le Directeur de la DIP ;
--   - montants votés : saisie par le Chef de Service DIP, approbation par le Directeur DIP ;
--     le vote approuvé est « en vigueur » (visible de l'UEP et du promoteur) ; un vote rectificatif
--     approuvé archive le précédent ;
--   - critères des grilles d'analyse (programmation et décaissement).
-- Erreurs métier : 20004 action impossible, 20005 commentaire obligatoire, 20007 introuvable,
--   20008 suppression impossible, 20009 action inconnue, 20017 données invalides,
--   20019 campagne, 20020 vote.
-- =============================================================================

CREATE OR REPLACE PACKAGE pkg_pr_budget AS

    -- Campagnes
    PROCEDURE ouvrir_campagne (
        p_exercice    IN  VARCHAR2,
        p_type        IN  VARCHAR2,      -- INITIALE | RECTIFICATIVE
        p_libelle     IN  VARCHAR2,
        p_date_limite IN  DATE,
        p_acteur_id   IN  VARCHAR2,
        p_acteur_nom  IN  VARCHAR2,
        p_id_campagne OUT NUMBER);

    -- Nouvelle date limite (prolongation) ; rouvre une campagne close
    PROCEDURE modifier_echeance (p_id_campagne IN NUMBER, p_date_limite IN DATE);

    PROCEDURE clore_campagne (p_id_campagne IN NUMBER);

    -- Votes : crée ou met à jour le vote en préparation (brouillon) du projet pour l'exercice
    PROCEDURE enregistrer_vote (
        p_id_dossier    IN  NUMBER,
        p_exercice      IN  VARCHAR2,
        p_reference_loi IN  VARCHAR2,
        p_code_pip      IN  VARCHAR2,
        p_tp IN NUMBER, p_afc IN NUMBER, p_fp IN NUMBER,
        p_pc IN NUMBER, p_bi IN NUMBER, p_mu IN NUMBER, p_pr IN NUMBER,
        p_acteur_id     IN  VARCHAR2,
        p_acteur_nom    IN  VARCHAR2,
        p_id_vote       OUT NUMBER);

    PROCEDURE action_vote (
        p_id_vote     IN NUMBER,
        p_action      IN VARCHAR2,       -- SOUMETTRE (Chef de Service) | APPROUVER | RENVOYER (Directeur)
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2);

    PROCEDURE supprimer_vote (p_id_vote IN NUMBER);

    -- Critères des grilles (P_NUMERO NULL = nouveau critère, numéroté à la suite)
    PROCEDURE enregistrer_question (
        p_domaine IN     VARCHAR2,
        p_numero  IN OUT NUMBER,
        p_partie  IN     VARCHAR2,
        p_libelle IN     VARCHAR2,
        p_origine IN     VARCHAR2,
        p_actif   IN     NUMBER);

END pkg_pr_budget;
/

CREATE OR REPLACE PACKAGE BODY pkg_pr_budget AS

    FUNCTION mt (p NUMBER) RETURN VARCHAR2 IS
    BEGIN
        RETURN TRIM(TO_CHAR(NVL(p, 0), 'FM999G999G999G990', 'NLS_NUMERIC_CHARACTERS='', ''')) || ' HTG';
    END mt;

    PROCEDURE verifier_exercice (p_exercice IN VARCHAR2) IS
    BEGIN
        IF p_exercice IS NULL OR NOT REGEXP_LIKE(p_exercice, '^[0-9]{4}-[0-9]{4}$')
           OR f_pr_debut_exercice(p_exercice) + 1 <> TO_NUMBER(SUBSTR(p_exercice, 6, 4)) THEN
            RAISE_APPLICATION_ERROR(-20017, 'Exercice fiscal non valide : utilisez le format « 2026-2027 ».');
        END IF;
    END verifier_exercice;

    -- =========================================================================
    -- Campagnes
    -- =========================================================================
    PROCEDURE ouvrir_campagne (
        p_exercice    IN  VARCHAR2,
        p_type        IN  VARCHAR2,
        p_libelle     IN  VARCHAR2,
        p_date_limite IN  DATE,
        p_acteur_id   IN  VARCHAR2,
        p_acteur_nom  IN  VARCHAR2,
        p_id_campagne OUT NUMBER)
    IS
        v_nb  PLS_INTEGER;
        v_num NUMBER;
    BEGIN
        verifier_exercice(p_exercice);
        IF p_type IS NULL OR p_type NOT IN ('INITIALE', 'RECTIFICATIVE') THEN
            RAISE_APPLICATION_ERROR(-20017, 'Type de campagne non valide (initiale ou rectificative).');
        END IF;
        IF p_date_limite IS NULL OR p_date_limite <= SYSDATE THEN
            RAISE_APPLICATION_ERROR(-20019, 'La date limite doit être postérieure à maintenant.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_campagne c WHERE c.exercice = p_exercice AND c.statut = 'OUVERTE';
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20019, 'Une campagne est déjà ouverte pour l''exercice ' || p_exercice
                                            || ' : prolongez-la ou clôturez-la d''abord.');
        END IF;
        IF p_type = 'INITIALE' THEN
            SELECT COUNT(*) INTO v_nb FROM tb_pr_campagne c WHERE c.exercice = p_exercice AND c.type_campagne = 'INITIALE';
            IF v_nb > 0 THEN
                RAISE_APPLICATION_ERROR(-20019, 'La campagne initiale de l''exercice ' || p_exercice
                                                || ' existe déjà : modifiez sa date limite pour la rouvrir.');
            END IF;
        END IF;
        SELECT NVL(MAX(c.numero), 0) + 1 INTO v_num FROM tb_pr_campagne c
         WHERE c.exercice = p_exercice AND c.type_campagne = p_type;
        p_id_campagne := seq_pr_campagne.NEXTVAL;
        INSERT INTO tb_pr_campagne VALUES (t_pr_campagne(
            p_id_campagne, p_exercice, p_type, v_num,
            NVL(TRIM(p_libelle), CASE p_type WHEN 'INITIALE' THEN 'Programmation initiale ' ELSE 'Programmation rectificative n° ' || v_num || ' ' END
                                 || p_exercice),
            SYSDATE, p_date_limite, 'OUVERTE', p_acteur_id, p_acteur_nom, NULL));
    END ouvrir_campagne;

    PROCEDURE modifier_echeance (p_id_campagne IN NUMBER, p_date_limite IN DATE) IS
        v    t_pr_campagne;
        v_nb PLS_INTEGER;
    BEGIN
        BEGIN
            SELECT VALUE(c) INTO v FROM tb_pr_campagne c WHERE c.id_campagne = p_id_campagne FOR UPDATE;
        EXCEPTION WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20007, 'Campagne introuvable.');
        END;
        IF p_date_limite IS NULL OR p_date_limite <= SYSDATE THEN
            RAISE_APPLICATION_ERROR(-20019, 'La date limite doit être postérieure à maintenant.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_campagne c
         WHERE c.exercice = v.exercice AND c.statut = 'OUVERTE' AND c.id_campagne <> p_id_campagne;
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20019, 'Une autre campagne est ouverte pour l''exercice ' || v.exercice || '.');
        END IF;
        UPDATE tb_pr_campagne c
           SET c.date_limite = p_date_limite, c.statut = 'OUVERTE', c.date_cloture = NULL
         WHERE c.id_campagne = p_id_campagne;
    END modifier_echeance;

    PROCEDURE clore_campagne (p_id_campagne IN NUMBER) IS
    BEGIN
        UPDATE tb_pr_campagne c SET c.statut = 'CLOSE', c.date_cloture = SYSDATE
         WHERE c.id_campagne = p_id_campagne AND c.statut = 'OUVERTE';
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20019, 'Campagne introuvable ou déjà close.');
        END IF;
    END clore_campagne;

    -- =========================================================================
    -- Votes
    -- =========================================================================
    FUNCTION programmation_validee (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2) RETURN NUMBER IS
        v NUMBER;
    BEGIN
        SELECT MAX(p.id_programmation) INTO v FROM tb_pr_programmation p
         WHERE p.id_dossier = p_id_dossier AND p.exercice = p_exercice AND p.statut = 'APPROUVEE_DIP';
        RETURN v;
    END programmation_validee;

    PROCEDURE enregistrer_vote (
        p_id_dossier    IN  NUMBER,
        p_exercice      IN  VARCHAR2,
        p_reference_loi IN  VARCHAR2,
        p_code_pip      IN  VARCHAR2,
        p_tp IN NUMBER, p_afc IN NUMBER, p_fp IN NUMBER,
        p_pc IN NUMBER, p_bi IN NUMBER, p_mu IN NUMBER, p_pr IN NUMBER,
        p_acteur_id     IN  VARCHAR2,
        p_acteur_nom    IN  VARCHAR2,
        p_id_vote       OUT NUMBER)
    IS
        v_statut VARCHAR2(12);
        v_nb     PLS_INTEGER;
        v_num    NUMBER;
        v_mt     t_pr_repartition := t_pr_repartition(NVL(p_tp, 0), NVL(p_afc, 0), NVL(p_fp, 0),
                                                      NVL(p_pc, 0), NVL(p_bi, 0), NVL(p_mu, 0), NVL(p_pr, 0));
    BEGIN
        verifier_exercice(p_exercice);
        IF programmation_validee(p_id_dossier, p_exercice) IS NULL THEN
            RAISE_APPLICATION_ERROR(-20020, 'Ce projet n''a pas de programmation validée pour l''exercice ' || p_exercice || '.');
        END IF;
        IF TRIM(p_code_pip) IS NULL THEN
            RAISE_APPLICATION_ERROR(-20020, 'Le code PIP est obligatoire.');
        END IF;
        IF LEAST(NVL(p_tp, 0), NVL(p_afc, 0), NVL(p_fp, 0), NVL(p_pc, 0), NVL(p_bi, 0), NVL(p_mu, 0), NVL(p_pr, 0)) < 0 THEN
            RAISE_APPLICATION_ERROR(-20020, 'Les montants votés ne peuvent pas être négatifs.');
        END IF;

        BEGIN
            SELECT v.id_vote, v.statut INTO p_id_vote, v_statut FROM tb_pr_vote v
             WHERE v.id_dossier = p_id_dossier AND v.exercice = p_exercice AND v.statut IN ('BROUILLON', 'A_APPROUVER')
               FOR UPDATE;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN p_id_vote := NULL;
        END;
        IF v_statut = 'A_APPROUVER' THEN
            RAISE_APPLICATION_ERROR(-20020, 'Les montants votés de ce projet sont en attente d''approbation par le Directeur.');
        END IF;

        IF p_id_vote IS NOT NULL THEN
            UPDATE tb_pr_vote v
               SET v.reference_loi = p_reference_loi, v.code_pip = TRIM(p_code_pip), v.montants = v_mt,
                   v.saisi_par_id = p_acteur_id, v.saisi_par = p_acteur_nom, v.date_saisie = SYSDATE
             WHERE v.id_vote = p_id_vote;
        ELSE
            SELECT COUNT(*), NVL(MAX(v.numero), 0) + 1 INTO v_nb, v_num FROM tb_pr_vote v
             WHERE v.id_dossier = p_id_dossier AND v.exercice = p_exercice;
            p_id_vote := seq_pr_vote.NEXTVAL;
            INSERT INTO tb_pr_vote VALUES (t_pr_vote(
                p_id_vote, p_id_dossier, p_exercice, v_num,
                CASE WHEN v_nb > 0 THEN 'RECTIFICATIVE' ELSE 'INITIALE' END,
                p_reference_loi, TRIM(p_code_pip), v_mt, 'BROUILLON', NULL,
                p_acteur_id, p_acteur_nom, SYSDATE, NULL, NULL, NULL, NULL));
        END IF;
    END enregistrer_vote;

    PROCEDURE action_vote (
        p_id_vote     IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v       t_pr_vote;
        v_prog  NUMBER;
        v_conf  NUMBER;
    BEGIN
        BEGIN
            SELECT VALUE(x) INTO v FROM tb_pr_vote x WHERE x.id_vote = p_id_vote FOR UPDATE;
        EXCEPTION WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20007, 'Vote introuvable.');
        END;

        CASE p_action
            WHEN 'SOUMETTRE' THEN
                IF v.statut <> 'BROUILLON' THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Action impossible : le vote est au statut ' || v.statut || '.');
                END IF;
                UPDATE tb_pr_vote x SET x.statut = 'A_APPROUVER', x.commentaire = NULL WHERE x.id_vote = p_id_vote;

            WHEN 'RENVOYER' THEN
                IF v.statut <> 'A_APPROUVER' THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Action impossible : le vote est au statut ' || v.statut || '.');
                END IF;
                IF TRIM(p_commentaire) IS NULL THEN
                    RAISE_APPLICATION_ERROR(-20005, 'Un commentaire est obligatoire pour renvoyer la saisie au Chef de Service.');
                END IF;
                UPDATE tb_pr_vote x SET x.statut = 'BROUILLON', x.commentaire = SUBSTR(p_commentaire, 1, 2000)
                 WHERE x.id_vote = p_id_vote;

            WHEN 'APPROUVER' THEN
                IF v.statut <> 'A_APPROUVER' THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Action impossible : le vote est au statut ' || v.statut || '.');
                END IF;
                -- Un vote rectificatif remplace le vote en vigueur, qui est archivé
                UPDATE tb_pr_vote x SET x.statut = 'ARCHIVE', x.date_archivage = SYSDATE
                 WHERE x.id_dossier = v.id_dossier AND x.exercice = v.exercice AND x.statut = 'APPROUVE';
                UPDATE tb_pr_vote x
                   SET x.statut = 'APPROUVE', x.approuve_par_id = p_acteur_id, x.approuve_par = p_acteur_nom,
                       x.date_approbation = SYSDATE, x.commentaire = NULL
                 WHERE x.id_vote = p_id_vote;

                v_prog := programmation_validee(v.id_dossier, v.exercice);
                IF v_prog IS NOT NULL THEN
                    v_conf := f_pr_conforme(v_prog);
                    pkg_pr_programmation.journaliser(v_prog, NULL, 'VOTE_APPROUVE', NULL, NULL,
                        CASE v.type_loi WHEN 'INITIALE' THEN 'Montants votés (loi de finances)' ELSE 'Montants votés (loi de finances rectificative)' END
                        || ' : ' || mt(v.montants.total()) || ', code PIP ' || v.code_pip || '. '
                        || CASE WHEN v_conf = 1 THEN 'Montants égaux aux montants programmés : la demande de décaissement peut être formulée.'
                                ELSE 'Montants différents des montants programmés : la programmation doit être ajustée.' END,
                        p_acteur_id, p_acteur_nom);
                END IF;
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;
    END action_vote;

    PROCEDURE supprimer_vote (p_id_vote IN NUMBER) IS
    BEGIN
        DELETE FROM tb_pr_vote v WHERE v.id_vote = p_id_vote AND v.statut = 'BROUILLON';
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20008, 'Seule une saisie en brouillon peut être supprimée.');
        END IF;
    END supprimer_vote;

    -- =========================================================================
    -- Critères des grilles
    -- =========================================================================
    PROCEDURE enregistrer_question (
        p_domaine IN     VARCHAR2,
        p_numero  IN OUT NUMBER,
        p_partie  IN     VARCHAR2,
        p_libelle IN     VARCHAR2,
        p_origine IN     VARCHAR2,
        p_actif   IN     NUMBER)
    IS
    BEGIN
        IF p_domaine NOT IN ('PROGRAMMATION', 'DECAISSEMENT') THEN
            RAISE_APPLICATION_ERROR(-20017, 'Grille inconnue : ' || p_domaine || '.');
        END IF;
        IF TRIM(p_libelle) IS NULL THEN
            RAISE_APPLICATION_ERROR(-20017, 'Le libellé du critère est obligatoire.');
        END IF;
        IF p_numero IS NULL THEN
            SELECT NVL(MAX(q.numero), 0) + 1 INTO p_numero FROM tb_pr_question q WHERE q.domaine = p_domaine;
            INSERT INTO tb_pr_question VALUES (t_pr_question(p_domaine, p_numero, p_partie, TRIM(p_libelle), p_origine, NVL(p_actif, 1)));
        ELSE
            UPDATE tb_pr_question q
               SET q.partie = p_partie, q.libelle = TRIM(p_libelle), q.origine = p_origine, q.actif = NVL(p_actif, 1)
             WHERE q.domaine = p_domaine AND q.numero = p_numero;
            IF SQL%ROWCOUNT = 0 THEN
                RAISE_APPLICATION_ERROR(-20007, 'Critère introuvable.');
            END IF;
        END IF;
    END enregistrer_question;

END pkg_pr_budget;
/
