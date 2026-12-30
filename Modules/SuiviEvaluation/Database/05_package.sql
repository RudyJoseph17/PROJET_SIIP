-- =============================================================================
-- SIIP - Module "Suivi-évaluation"
-- 05_package.sql : PKG_SE_SUIVI, seul point d'écriture du module
--
-- Date de démarrage effective, autorisations de paiement et dépenses (validation par l'UEP seule) :
--   (BROUILLON) --SOUMETTRE--> SOUMIS_UEP --UEP_VALIDER--> VALIDE
--                              SOUMIS_UEP --UEP_COMPLEMENT--> COMPLEMENT_UEP --SOUMETTRE--> SOUMIS_UEP
--   Une date de démarrage validée n'est modifiable que par l'Admin. Une autorisation validée vaut décaissement.
--   Contrôle bloquant des dépenses : cumul par source et par exercice <= décaissements validés.
--
-- Rapports trimestriels et bilans annuels (circuit habituel, sans rejet) :
--   BROUILLON --SOUMETTRE (100 %)--> SOUMIS_UEP --UEP_APPROUVER--> TRANSMIS_DSEIP
--   SOUMIS_UEP --UEP_COMPLEMENT--> COMPLEMENT_UEP --SOUMETTRE--> SOUMIS_UEP
--   TRANSMIS_DSEIP : une GRILLE (canevas SESPIP) est générée : Analyste DSEIP -> Chef de Service SESPIP -> Directeur DSEIP ;
--   l'approbation du Directeur applique la décision :
--     VALIDE     -> VALIDE
--     A_CORRIGER -> A_CORRIGER --SOUMETTRE--> TRANSMIS_DSEIP (nouvelle grille)
--
-- Erreurs métier (affichées telles quelles à l'utilisateur) :
--   20001 élément introuvable          20002 non modifiable           20003 incomplet / contrôle bloquant
--   20004 action impossible            20005 commentaire obligatoire  20006 trop de pièces jointes
--   20007 pièce jointe introuvable     20008 suppression impossible   20009 action inconnue
--   20010 fichier refusé               20011 grille incomplète        20013 grille introuvable / non modifiable
--   20016 création refusée             20017 données invalides
-- =============================================================================

CREATE OR REPLACE PACKAGE pkg_se_suivi AS

    c_max_annexes     CONSTANT PLS_INTEGER := 20;
    c_taille_max_octs CONSTANT PLS_INTEGER := 20 * 1024 * 1024;  -- 20 Mo

    -- Date de démarrage effective ---------------------------------------------
    PROCEDURE saisir_demarrage (
        p_id_dossier IN NUMBER,
        p_date       IN DATE,
        p_type       IN VARCHAR2,
        p_acteur_id  IN VARCHAR2,
        p_acteur_nom IN VARCHAR2,
        p_admin      IN NUMBER DEFAULT 0);

    PROCEDURE action_demarrage (
        p_id_dossier  IN NUMBER,
        p_action      IN VARCHAR2,      -- UEP_VALIDER | UEP_COMPLEMENT
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2);

    -- Autorisations de paiement -----------------------------------------------
    PROCEDURE enregistrer_autorisation (
        p_id_autorisation IN OUT NUMBER,
        p_id_dossier      IN NUMBER,
        p_exercice        IN VARCHAR2,
        p_date            IN DATE,
        p_reference       IN VARCHAR2,
        p_source          IN VARCHAR2,
        p_montant         IN NUMBER,
        p_objet           IN VARCHAR2,
        p_acteur_id       IN VARCHAR2,
        p_acteur_nom      IN VARCHAR2,
        p_ministere       IN VARCHAR2);

    PROCEDURE action_autorisation (
        p_id_autorisation IN NUMBER,
        p_action          IN VARCHAR2,  -- SOUMETTRE | UEP_VALIDER | UEP_COMPLEMENT
        p_commentaire     IN VARCHAR2,
        p_acteur_id       IN VARCHAR2,
        p_acteur_nom      IN VARCHAR2);

    PROCEDURE supprimer_autorisation (p_id_autorisation IN NUMBER);

    -- Dépenses ------------------------------------------------------------------
    PROCEDURE enregistrer_depense (
        p_id_depense   IN OUT NUMBER,
        p_id_dossier   IN NUMBER,
        p_exercice     IN VARCHAR2,
        p_date         IN DATE,
        p_reference    IN VARCHAR2,
        p_description  IN VARCHAR2,
        p_beneficiaire IN VARCHAR2,
        p_no_activite  IN NUMBER,
        p_rubrique     IN VARCHAR2,
        p_source       IN VARCHAR2,
        p_montant      IN NUMBER,
        p_acteur_id    IN VARCHAR2,
        p_acteur_nom   IN VARCHAR2,
        p_ministere    IN VARCHAR2);

    PROCEDURE action_depense (
        p_id_depense  IN NUMBER,
        p_action      IN VARCHAR2,      -- SOUMETTRE | UEP_VALIDER | UEP_COMPLEMENT
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2);

    PROCEDURE supprimer_depense (p_id_depense IN NUMBER);

    -- Chèques non retrouvés (Analyste DSEIP) ------------------------------------
    PROCEDURE maj_cheque (
        p_id_dossier IN NUMBER,
        p_exercice   IN VARCHAR2,
        p_source     IN VARCHAR2,
        p_montant    IN NUMBER,
        p_acteur_id  IN VARCHAR2,
        p_acteur_nom IN VARCHAR2);

    -- Rapports trimestriels et bilans annuels ------------------------------------
    PROCEDURE creer_rapport (
        p_id_dossier    IN  NUMBER,
        p_type          IN  VARCHAR2,   -- TRIMESTRIEL | ANNUEL
        p_exercice      IN  VARCHAR2,
        p_trimestre     IN  NUMBER,
        p_promoteur_id  IN  VARCHAR2,
        p_promoteur_nom IN  VARCHAR2,
        p_ministere     IN  VARCHAR2,
        p_id_rapport    OUT NUMBER);

    -- P_COLLECTIONS : {"textes":[{"cle","texte"}], "physique":[{"noActivite","quantite","resultats","ecarts","remarques"}],
    --                  "balance":[{"source","exercice","montant"}]}
    PROCEDURE maj_rapport (p_id_rapport IN NUMBER, p_collections IN CLOB);

    PROCEDURE action_rapport (
        p_id_rapport  IN NUMBER,
        p_action      IN VARCHAR2,      -- SOUMETTRE | UEP_APPROUVER | UEP_COMPLEMENT
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2);

    PROCEDURE supprimer_rapport (p_id_rapport IN NUMBER);

    PROCEDURE ajouter_annexe (
        p_id_rapport  IN  NUMBER,
        p_categorie   IN  VARCHAR2,     -- RELEVE | AUTRE
        p_nom_fichier IN  VARCHAR2,
        p_type_mime   IN  VARCHAR2,
        p_contenu     IN  BLOB,
        p_description IN  VARCHAR2,
        p_ajoute_par  IN  VARCHAR2,
        p_id_annexe   OUT NUMBER);

    PROCEDURE supprimer_annexe (p_id_rapport IN NUMBER, p_id_annexe IN NUMBER);

    -- Grille de la DSEIP ---------------------------------------------------------
    PROCEDURE maj_grille (
        p_id_grille         IN NUMBER,
        p_reference         IN CLOB,
        p_historique        IN CLOB,
        p_formule           IN NUMBER,
        p_docs_admin        IN VARCHAR2,
        p_analyse_admin     IN CLOB,
        p_docs_reporting    IN VARCHAR2,
        p_analyse_reporting IN CLOB,
        p_conclusion        IN CLOB,
        p_recommandations   IN CLOB,
        p_decision          IN VARCHAR2);

    PROCEDURE action_grille (
        p_id_grille   IN NUMBER,
        p_action      IN VARCHAR2,      -- ANALYSTE_TRANSMETTRE | CHEF_VALIDER | CHEF_RENVOYER | DIRECTEUR_APPROUVER | DIRECTEUR_RENVOYER
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2);

    PROCEDURE journaliser (
        p_objet IN VARCHAR2, p_id_objet IN NUMBER, p_id_dossier IN NUMBER, p_action IN VARCHAR2,
        p_ancien IN VARCHAR2, p_nouveau IN VARCHAR2, p_commentaire IN VARCHAR2,
        p_acteur_id IN VARCHAR2, p_acteur_nom IN VARCHAR2);

END pkg_se_suivi;
/

CREATE OR REPLACE PACKAGE BODY pkg_se_suivi AS

    -- =========================================================================
    -- Outils
    -- =========================================================================
    PROCEDURE journaliser (
        p_objet IN VARCHAR2, p_id_objet IN NUMBER, p_id_dossier IN NUMBER, p_action IN VARCHAR2,
        p_ancien IN VARCHAR2, p_nouveau IN VARCHAR2, p_commentaire IN VARCHAR2,
        p_acteur_id IN VARCHAR2, p_acteur_nom IN VARCHAR2)
    IS
    BEGIN
        INSERT INTO tb_se_historique
        VALUES (t_se_historique(seq_se_historique.NEXTVAL, p_objet, p_id_objet, p_id_dossier, p_action,
                                p_ancien, p_nouveau, SUBSTR(p_commentaire, 1, 4000), p_acteur_id, p_acteur_nom, SYSDATE));
    END journaliser;

    PROCEDURE verifier_valeur (p_valeur IN VARCHAR2, p_liste IN VARCHAR2, p_champ IN VARCHAR2) IS
    BEGIN
        IF p_valeur IS NOT NULL AND INSTR(',' || p_liste || ',', ',' || p_valeur || ',') = 0 THEN
            RAISE_APPLICATION_ERROR(-20017, 'Valeur non valide pour « ' || p_champ || ' » : ' || p_valeur || '.');
        END IF;
    END verifier_valeur;

    PROCEDURE verifier_exercice (p_exercice IN VARCHAR2) IS
    BEGIN
        IF p_exercice IS NULL OR NOT REGEXP_LIKE(p_exercice, '^[0-9]{4}-[0-9]{4}$')
           OR TO_NUMBER(SUBSTR(p_exercice, 6, 4)) <> TO_NUMBER(SUBSTR(p_exercice, 1, 4)) + 1 THEN
            RAISE_APPLICATION_ERROR(-20017, 'Exercice fiscal non valide : utilisez le format « 2026-2027 ».');
        END IF;
    END verifier_exercice;

    PROCEDURE exiger_commentaire (p_commentaire IN VARCHAR2, p_quoi IN VARCHAR2) IS
    BEGIN
        IF TRIM(p_commentaire) IS NULL THEN
            RAISE_APPLICATION_ERROR(-20005, 'Un commentaire est obligatoire pour ' || p_quoi || '.');
        END IF;
    END exiger_commentaire;

    -- Premier élément d'une liste « a|b » ou « n:a|n:!b », sans préfixe
    FUNCTION premier (p_liste IN VARCHAR2) RETURN VARCHAR2 IS
        v VARCHAR2(4000) := REGEXP_SUBSTR(p_liste, '[^|]+', 1, 1);
    BEGIN
        v := REGEXP_REPLACE(v, '^[0-9]+:', '');
        RETURN LTRIM(v, '!');
    END premier;

    -- Premier contrôle BLOQUANT (« ! ») d'une liste ; NULL s'il n'y en a pas
    FUNCTION premier_bloquant (p_liste IN VARCHAR2) RETURN VARCHAR2 IS
        v VARCHAR2(4000);
        i PLS_INTEGER := 1;
    BEGIN
        LOOP
            v := REGEXP_SUBSTR(p_liste, '[^|]+', 1, i);
            EXIT WHEN v IS NULL;
            v := REGEXP_REPLACE(v, '^[0-9]+:', '');
            IF SUBSTR(v, 1, 1) = '!' THEN RETURN SUBSTR(v, 2); END IF;
            i := i + 1;
        END LOOP;
        RETURN NULL;
    END premier_bloquant;

    -- Dossier inscrit ayant une programmation validée ; renvoie le promoteur
    FUNCTION promoteur_projet (p_id_dossier IN NUMBER) RETURN VARCHAR2 IS
        v_promo VARCHAR2(450);
        v_nb    PLS_INTEGER;
    BEGIN
        BEGIN
            SELECT d.promoteur_id INTO v_promo FROM tb_bp_dossier d WHERE d.id_dossier = p_id_dossier AND d.statut = 'APPROUVEE_DIP';
        EXCEPTION WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20016, 'Projet introuvable ou non inscrit à la Banque de projets.');
        END;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_programmation p WHERE p.id_dossier = p_id_dossier AND p.statut = 'APPROUVEE_DIP';
        IF v_nb = 0 THEN
            RAISE_APPLICATION_ERROR(-20016, 'Le projet n''a aucune programmation validée.');
        END IF;
        RETURN v_promo;
    END promoteur_projet;

    PROCEDURE verifier_promoteur (p_id_dossier IN NUMBER, p_acteur_id IN VARCHAR2) IS
    BEGIN
        IF promoteur_projet(p_id_dossier) <> p_acteur_id THEN
            RAISE_APPLICATION_ERROR(-20016, 'Seul le promoteur du projet peut faire cette saisie.');
        END IF;
    END verifier_promoteur;

    PROCEDURE verifier_exercice_vote (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2) IS
    BEGIN
        verifier_exercice(p_exercice);
        IF f_se_exercice_vote(p_id_dossier, p_exercice) = 0 THEN
            RAISE_APPLICATION_ERROR(-20016, 'L''exercice ' || p_exercice || ' n''a pas de montants votés approuvés pour ce projet.');
        END IF;
    END verifier_exercice_vote;

    -- =========================================================================
    -- Date de démarrage effective
    -- =========================================================================
    PROCEDURE saisir_demarrage (
        p_id_dossier IN NUMBER,
        p_date       IN DATE,
        p_type       IN VARCHAR2,
        p_acteur_id  IN VARCHAR2,
        p_acteur_nom IN VARCHAR2,
        p_admin      IN NUMBER DEFAULT 0)
    IS
        v_statut VARCHAR2(20);
        v_promo  VARCHAR2(450) := promoteur_projet(p_id_dossier);
        v_admin  BOOLEAN := NVL(p_admin, 0) = 1;
    BEGIN
        IF p_date IS NULL THEN
            RAISE_APPLICATION_ERROR(-20017, 'La date de démarrage effective est obligatoire.');
        END IF;
        IF TRUNC(p_date) > TRUNC(SYSDATE) THEN
            RAISE_APPLICATION_ERROR(-20017, 'La date de démarrage effective ne peut pas être postérieure à aujourd''hui.');
        END IF;
        IF p_type IS NULL THEN
            RAISE_APPLICATION_ERROR(-20017, 'Le type d''investissement est obligatoire.');
        END IF;
        verifier_valeur(p_type, 'ETUDE,EXECUTION,EVALUATION', 'Type d''investissement');
        IF NOT v_admin AND v_promo <> p_acteur_id THEN
            RAISE_APPLICATION_ERROR(-20016, 'Seul le promoteur du projet peut saisir la date de démarrage effective.');
        END IF;
        BEGIN
            SELECT x.statut INTO v_statut FROM tb_se_demarrage x WHERE x.id_dossier = p_id_dossier FOR UPDATE;
        EXCEPTION WHEN NO_DATA_FOUND THEN v_statut := NULL;
        END;

        IF v_statut = 'VALIDE' THEN
            IF NOT v_admin THEN
                RAISE_APPLICATION_ERROR(-20002, 'La date de démarrage effective est validée : seul l''Admin peut la modifier.');
            END IF;
            UPDATE tb_se_demarrage x
               SET x.date_demarrage = TRUNC(p_date), x.type_investissement = p_type,
                   x.saisi_par_id = p_acteur_id, x.saisi_par = p_acteur_nom, x.date_saisie = SYSDATE
             WHERE x.id_dossier = p_id_dossier;
            journaliser('DEMARRAGE', p_id_dossier, p_id_dossier, 'MODIFICATION_ADMIN', 'VALIDE', 'VALIDE',
                        'Date de démarrage effective : ' || TO_CHAR(p_date, 'DD/MM/YYYY'), p_acteur_id, p_acteur_nom);
            RETURN;
        END IF;
        IF v_statut = 'SOUMIS_UEP' AND NOT v_admin THEN
            RAISE_APPLICATION_ERROR(-20002, 'La date de démarrage effective est en cours d''examen par l''UEP.');
        END IF;

        IF v_statut IS NULL THEN
            INSERT INTO tb_se_demarrage
            VALUES (t_se_demarrage(p_id_dossier, TRUNC(p_date), p_type, 'SOUMIS_UEP', p_acteur_id, p_acteur_nom, SYSDATE,
                                   NULL, NULL, NULL));
        ELSE
            UPDATE tb_se_demarrage x
               SET x.date_demarrage = TRUNC(p_date), x.type_investissement = p_type, x.statut = 'SOUMIS_UEP',
                   x.saisi_par_id = p_acteur_id, x.saisi_par = p_acteur_nom, x.date_saisie = SYSDATE
             WHERE x.id_dossier = p_id_dossier;
        END IF;
        journaliser('DEMARRAGE', p_id_dossier, p_id_dossier, 'SOUMETTRE', v_statut, 'SOUMIS_UEP',
                    'Date de démarrage effective : ' || TO_CHAR(p_date, 'DD/MM/YYYY'), p_acteur_id, p_acteur_nom);
    END saisir_demarrage;

    PROCEDURE action_demarrage (
        p_id_dossier  IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v_statut  VARCHAR2(20);
        v_nouveau VARCHAR2(20);
    BEGIN
        BEGIN
            SELECT x.statut INTO v_statut FROM tb_se_demarrage x WHERE x.id_dossier = p_id_dossier FOR UPDATE;
        EXCEPTION WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20001, 'Aucune date de démarrage effective n''est saisie pour ce projet.');
        END;
        CASE p_action
            WHEN 'UEP_VALIDER'    THEN v_nouveau := 'VALIDE';
            WHEN 'UEP_COMPLEMENT' THEN v_nouveau := 'COMPLEMENT_UEP'; exiger_commentaire(p_commentaire, 'demander un complément');
            ELSE RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;
        IF v_statut <> 'SOUMIS_UEP' THEN
            RAISE_APPLICATION_ERROR(-20004, 'Action impossible : la date de démarrage n''est pas soumise à l''UEP.');
        END IF;
        UPDATE tb_se_demarrage x
           SET x.statut          = v_nouveau,
               x.valide_par_id   = CASE WHEN v_nouveau = 'VALIDE' THEN p_acteur_id END,
               x.valide_par      = CASE WHEN v_nouveau = 'VALIDE' THEN p_acteur_nom END,
               x.date_validation = CASE WHEN v_nouveau = 'VALIDE' THEN SYSDATE END
         WHERE x.id_dossier = p_id_dossier;
        journaliser('DEMARRAGE', p_id_dossier, p_id_dossier, p_action, v_statut, v_nouveau, p_commentaire, p_acteur_id, p_acteur_nom);
    END action_demarrage;

    -- =========================================================================
    -- Autorisations de paiement
    -- =========================================================================
    FUNCTION charger_autorisation (p_id IN NUMBER) RETURN t_se_autorisation IS
        v t_se_autorisation;
    BEGIN
        SELECT VALUE(a) INTO v FROM tb_se_autorisation a WHERE a.id_autorisation = p_id FOR UPDATE;
        RETURN v;
    EXCEPTION WHEN NO_DATA_FOUND THEN
        RAISE_APPLICATION_ERROR(-20001, 'Autorisation introuvable.');
    END charger_autorisation;

    PROCEDURE enregistrer_autorisation (
        p_id_autorisation IN OUT NUMBER,
        p_id_dossier      IN NUMBER,
        p_exercice        IN VARCHAR2,
        p_date            IN DATE,
        p_reference       IN VARCHAR2,
        p_source          IN VARCHAR2,
        p_montant         IN NUMBER,
        p_objet           IN VARCHAR2,
        p_acteur_id       IN VARCHAR2,
        p_acteur_nom      IN VARCHAR2,
        p_ministere       IN VARCHAR2)
    IS
        v t_se_autorisation;
    BEGIN
        verifier_exercice_vote(p_id_dossier, p_exercice);
        verifier_valeur(p_source, 'TP,AFC,FP,PC,BI,MU,PR', 'Source de financement');
        IF p_date IS NULL OR p_source IS NULL OR NVL(p_montant, 0) <= 0 THEN
            RAISE_APPLICATION_ERROR(-20017, 'Date, source et montant (positif) sont obligatoires.');
        END IF;
        IF p_id_autorisation IS NULL THEN
            verifier_promoteur(p_id_dossier, p_acteur_id);
            p_id_autorisation := seq_se_autorisation.NEXTVAL;
            INSERT INTO tb_se_autorisation
            VALUES (t_se_autorisation(p_id_autorisation, p_id_dossier, p_exercice, TRUNC(p_date), SUBSTR(TRIM(p_reference), 1, 60),
                                      p_source, ROUND(p_montant, 2), SUBSTR(p_objet, 1, 500), 'BROUILLON',
                                      p_acteur_id, p_acteur_nom, p_ministere, SYSDATE, SYSDATE, NULL, NULL));
            journaliser('AUTORISATION', p_id_autorisation, p_id_dossier, 'CREATION', NULL, 'BROUILLON', NULL, p_acteur_id, p_acteur_nom);
        ELSE
            v := charger_autorisation(p_id_autorisation);
            IF v.id_dossier <> p_id_dossier OR v.promoteur_id <> p_acteur_id THEN
                RAISE_APPLICATION_ERROR(-20002, 'Seul le promoteur qui a saisi l''autorisation peut la modifier.');
            END IF;
            IF v.est_modifiable() = 0 THEN
                RAISE_APPLICATION_ERROR(-20002, 'L''autorisation n''est pas modifiable dans son statut actuel.');
            END IF;
            UPDATE tb_se_autorisation a
               SET a.exercice = p_exercice, a.date_autorisation = TRUNC(p_date), a.reference = SUBSTR(TRIM(p_reference), 1, 60),
                   a.source = p_source, a.montant = ROUND(p_montant, 2), a.objet = SUBSTR(p_objet, 1, 500),
                   a.date_modification = SYSDATE
             WHERE a.id_autorisation = p_id_autorisation;
        END IF;
    END enregistrer_autorisation;

    PROCEDURE action_autorisation (
        p_id_autorisation IN NUMBER,
        p_action          IN VARCHAR2,
        p_commentaire     IN VARCHAR2,
        p_acteur_id       IN VARCHAR2,
        p_acteur_nom      IN VARCHAR2)
    IS
        v         t_se_autorisation := charger_autorisation(p_id_autorisation);
        v_nouveau VARCHAR2(20);
        v_manques VARCHAR2(4000);
    BEGIN
        CASE p_action
            WHEN 'SOUMETTRE' THEN
                IF v.est_modifiable() = 0 THEN
                    RAISE_APPLICATION_ERROR(-20004, 'L''autorisation ne peut pas être soumise dans son statut actuel.');
                END IF;
                v_manques := v.manques();
                IF v_manques IS NOT NULL THEN
                    RAISE_APPLICATION_ERROR(-20003, 'L''autorisation ne peut pas être soumise : ' || premier(v_manques) || '.');
                END IF;
                v_nouveau := 'SOUMIS_UEP';
            WHEN 'UEP_VALIDER' THEN
                IF v.statut <> 'SOUMIS_UEP' THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Action impossible : l''autorisation est au statut ' || v.statut || '.');
                END IF;
                v_manques := premier_bloquant(v.manques());
                IF v_manques IS NOT NULL THEN
                    RAISE_APPLICATION_ERROR(-20003, 'Validation impossible : ' || v_manques || '.');
                END IF;
                v_nouveau := 'VALIDE';
            WHEN 'UEP_COMPLEMENT' THEN
                IF v.statut <> 'SOUMIS_UEP' THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Action impossible : l''autorisation est au statut ' || v.statut || '.');
                END IF;
                exiger_commentaire(p_commentaire, 'demander un complément');
                v_nouveau := 'COMPLEMENT_UEP';
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;
        UPDATE tb_se_autorisation a
           SET a.statut            = v_nouveau,
               a.date_soumission   = CASE WHEN p_action = 'SOUMETTRE' THEN SYSDATE ELSE a.date_soumission END,
               a.date_validation   = CASE WHEN v_nouveau = 'VALIDE' THEN SYSDATE ELSE a.date_validation END,
               a.date_modification = SYSDATE
         WHERE a.id_autorisation = p_id_autorisation;
        journaliser('AUTORISATION', p_id_autorisation, v.id_dossier, p_action, v.statut, v_nouveau, p_commentaire, p_acteur_id, p_acteur_nom);
    END action_autorisation;

    PROCEDURE supprimer_autorisation (p_id_autorisation IN NUMBER) IS
        v t_se_autorisation := charger_autorisation(p_id_autorisation);
    BEGIN
        IF v.statut <> 'BROUILLON' THEN
            RAISE_APPLICATION_ERROR(-20008, 'Seule une autorisation en brouillon peut être supprimée.');
        END IF;
        DELETE FROM tb_se_historique h WHERE h.objet = 'AUTORISATION' AND h.id_objet = p_id_autorisation;
        DELETE FROM tb_se_autorisation a WHERE a.id_autorisation = p_id_autorisation;
    END supprimer_autorisation;

    -- =========================================================================
    -- Dépenses
    -- =========================================================================
    FUNCTION charger_depense (p_id IN NUMBER) RETURN t_se_depense IS
        v t_se_depense;
    BEGIN
        SELECT VALUE(x) INTO v FROM tb_se_depense x WHERE x.id_depense = p_id FOR UPDATE;
        RETURN v;
    EXCEPTION WHEN NO_DATA_FOUND THEN
        RAISE_APPLICATION_ERROR(-20001, 'Dépense introuvable.');
    END charger_depense;

    PROCEDURE enregistrer_depense (
        p_id_depense   IN OUT NUMBER,
        p_id_dossier   IN NUMBER,
        p_exercice     IN VARCHAR2,
        p_date         IN DATE,
        p_reference    IN VARCHAR2,
        p_description  IN VARCHAR2,
        p_beneficiaire IN VARCHAR2,
        p_no_activite  IN NUMBER,
        p_rubrique     IN VARCHAR2,
        p_source       IN VARCHAR2,
        p_montant      IN NUMBER,
        p_acteur_id    IN VARCHAR2,
        p_acteur_nom   IN VARCHAR2,
        p_ministere    IN VARCHAR2)
    IS
        v    t_se_depense;
        v_nb PLS_INTEGER;
    BEGIN
        verifier_exercice_vote(p_id_dossier, p_exercice);
        verifier_valeur(p_source, 'TP,AFC,FP,PC,BI,MU,PR', 'Source de financement');
        IF p_date IS NULL OR p_source IS NULL OR NVL(p_montant, 0) <= 0 THEN
            RAISE_APPLICATION_ERROR(-20017, 'Date, source et montant (positif) sont obligatoires.');
        END IF;
        IF p_rubrique IS NOT NULL THEN
            SELECT COUNT(*) INTO v_nb FROM tb_bp_rubrique r WHERE r.code = p_rubrique AND r.groupe IS NOT NULL;
            IF v_nb = 0 THEN RAISE_APPLICATION_ERROR(-20017, 'Article budgétaire inconnu : ' || p_rubrique || '.'); END IF;
        END IF;
        IF p_id_depense IS NULL THEN
            verifier_promoteur(p_id_dossier, p_acteur_id);
            p_id_depense := seq_se_depense.NEXTVAL;
            INSERT INTO tb_se_depense
            VALUES (t_se_depense(p_id_depense, p_id_dossier, p_exercice, TRUNC(p_date), SUBSTR(TRIM(p_reference), 1, 60),
                                 SUBSTR(p_description, 1, 1000), SUBSTR(p_beneficiaire, 1, 300), p_no_activite, p_rubrique,
                                 p_source, ROUND(p_montant, 2), 'BROUILLON', p_acteur_id, p_acteur_nom, p_ministere,
                                 SYSDATE, SYSDATE, NULL, NULL));
            journaliser('DEPENSE', p_id_depense, p_id_dossier, 'CREATION', NULL, 'BROUILLON', NULL, p_acteur_id, p_acteur_nom);
        ELSE
            v := charger_depense(p_id_depense);
            IF v.id_dossier <> p_id_dossier OR v.promoteur_id <> p_acteur_id THEN
                RAISE_APPLICATION_ERROR(-20002, 'Seul le promoteur qui a saisi la dépense peut la modifier.');
            END IF;
            IF v.est_modifiable() = 0 THEN
                RAISE_APPLICATION_ERROR(-20002, 'La dépense n''est pas modifiable dans son statut actuel.');
            END IF;
            UPDATE tb_se_depense x
               SET x.exercice = p_exercice, x.date_depense = TRUNC(p_date), x.reference = SUBSTR(TRIM(p_reference), 1, 60),
                   x.description = SUBSTR(p_description, 1, 1000), x.beneficiaire = SUBSTR(p_beneficiaire, 1, 300),
                   x.no_activite = p_no_activite, x.rubrique = p_rubrique, x.source = p_source,
                   x.montant = ROUND(p_montant, 2), x.date_modification = SYSDATE
             WHERE x.id_depense = p_id_depense;
        END IF;
    END enregistrer_depense;

    PROCEDURE action_depense (
        p_id_depense  IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v         t_se_depense := charger_depense(p_id_depense);
        v_nouveau VARCHAR2(20);
        v_manques VARCHAR2(4000);
    BEGIN
        CASE p_action
            WHEN 'SOUMETTRE' THEN
                IF v.est_modifiable() = 0 THEN
                    RAISE_APPLICATION_ERROR(-20004, 'La dépense ne peut pas être soumise dans son statut actuel.');
                END IF;
                v_manques := v.manques();
                IF v_manques IS NOT NULL THEN
                    RAISE_APPLICATION_ERROR(-20003, 'La dépense ne peut pas être soumise : ' || premier(v_manques) || '.');
                END IF;
                v_nouveau := 'SOUMIS_UEP';
            WHEN 'UEP_VALIDER' THEN
                IF v.statut <> 'SOUMIS_UEP' THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Action impossible : la dépense est au statut ' || v.statut || '.');
                END IF;
                v_manques := premier_bloquant(v.manques());
                IF v_manques IS NOT NULL THEN
                    RAISE_APPLICATION_ERROR(-20003, 'Validation impossible : ' || v_manques || '.');
                END IF;
                v_nouveau := 'VALIDE';
            WHEN 'UEP_COMPLEMENT' THEN
                IF v.statut <> 'SOUMIS_UEP' THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Action impossible : la dépense est au statut ' || v.statut || '.');
                END IF;
                exiger_commentaire(p_commentaire, 'demander un complément');
                v_nouveau := 'COMPLEMENT_UEP';
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;
        UPDATE tb_se_depense x
           SET x.statut            = v_nouveau,
               x.date_soumission   = CASE WHEN p_action = 'SOUMETTRE' THEN SYSDATE ELSE x.date_soumission END,
               x.date_validation   = CASE WHEN v_nouveau = 'VALIDE' THEN SYSDATE ELSE x.date_validation END,
               x.date_modification = SYSDATE
         WHERE x.id_depense = p_id_depense;
        journaliser('DEPENSE', p_id_depense, v.id_dossier, p_action, v.statut, v_nouveau, p_commentaire, p_acteur_id, p_acteur_nom);
    END action_depense;

    PROCEDURE supprimer_depense (p_id_depense IN NUMBER) IS
        v t_se_depense := charger_depense(p_id_depense);
    BEGIN
        IF v.statut <> 'BROUILLON' THEN
            RAISE_APPLICATION_ERROR(-20008, 'Seule une dépense en brouillon peut être supprimée.');
        END IF;
        DELETE FROM tb_se_historique h WHERE h.objet = 'DEPENSE' AND h.id_objet = p_id_depense;
        DELETE FROM tb_se_depense x WHERE x.id_depense = p_id_depense;
    END supprimer_depense;

    -- =========================================================================
    -- Chèques non retrouvés
    -- =========================================================================
    PROCEDURE maj_cheque (
        p_id_dossier IN NUMBER,
        p_exercice   IN VARCHAR2,
        p_source     IN VARCHAR2,
        p_montant    IN NUMBER,
        p_acteur_id  IN VARCHAR2,
        p_acteur_nom IN VARCHAR2)
    IS
        v_ancien NUMBER;
    BEGIN
        verifier_exercice_vote(p_id_dossier, p_exercice);
        verifier_valeur(p_source, 'TP,AFC,FP,PC,BI,MU,PR', 'Source de financement');
        IF p_source IS NULL OR NVL(p_montant, 0) < 0 THEN
            RAISE_APPLICATION_ERROR(-20017, 'Source et montant (positif ou nul) sont obligatoires.');
        END IF;
        SELECT MAX(c.montant) INTO v_ancien FROM tb_se_cheque c
         WHERE c.id_dossier = p_id_dossier AND c.exercice = p_exercice AND c.source = p_source;
        MERGE INTO tb_se_cheque c
        USING (SELECT p_id_dossier AS id_dossier, p_exercice AS exercice, p_source AS source FROM dual) s
           ON (c.id_dossier = s.id_dossier AND c.exercice = s.exercice AND c.source = s.source)
         WHEN MATCHED THEN UPDATE SET c.montant = ROUND(NVL(p_montant, 0), 2), c.saisi_par_id = p_acteur_id,
                                      c.saisi_par = p_acteur_nom, c.date_saisie = SYSDATE
         WHEN NOT MATCHED THEN INSERT (c.id_dossier, c.exercice, c.source, c.montant, c.saisi_par_id, c.saisi_par, c.date_saisie)
                               VALUES (p_id_dossier, p_exercice, p_source, ROUND(NVL(p_montant, 0), 2),
                                       p_acteur_id, p_acteur_nom, SYSDATE);
        journaliser('CHEQUE', p_id_dossier, p_id_dossier, 'CHEQUES_NON_RETROUVES', NULL, NULL,
                    p_exercice || ' ' || p_source || ' : ' || f_se_montant(v_ancien) || ' -> ' || f_se_montant(p_montant) || ' HTG',
                    p_acteur_id, p_acteur_nom);
    END maj_cheque;

    -- =========================================================================
    -- Rapports
    -- =========================================================================
    FUNCTION charger_rapport (p_id IN NUMBER) RETURN t_se_rapport IS
        v t_se_rapport;
    BEGIN
        SELECT VALUE(r) INTO v FROM tb_se_rapport r WHERE r.id_rapport = p_id FOR UPDATE;
        RETURN v;
    EXCEPTION WHEN NO_DATA_FOUND THEN
        RAISE_APPLICATION_ERROR(-20001, 'Rapport introuvable.');
    END charger_rapport;

    PROCEDURE verifier_rapport_modifiable (p_id IN NUMBER) IS
        v t_se_rapport := charger_rapport(p_id);
    BEGIN
        IF v.est_modifiable() = 0 THEN
            RAISE_APPLICATION_ERROR(-20002, 'Le rapport ' || v.code_rapport || ' n''est pas modifiable dans son statut actuel.');
        END IF;
    END verifier_rapport_modifiable;

    PROCEDURE creer_rapport (
        p_id_dossier    IN  NUMBER,
        p_type          IN  VARCHAR2,
        p_exercice      IN  VARCHAR2,
        p_trimestre     IN  NUMBER,
        p_promoteur_id  IN  VARCHAR2,
        p_promoteur_nom IN  VARCHAR2,
        p_ministere     IN  VARCHAR2,
        p_id_rapport    OUT NUMBER)
    IS
        v_nb       PLS_INTEGER;
        v_debut    DATE;
        v_prog     NUMBER;
        v_physique t_se_physique_tab;
        v_code     VARCHAR2(20);
    BEGIN
        verifier_valeur(p_type, 'TRIMESTRIEL,ANNUEL', 'Type de rapport');
        verifier_promoteur(p_id_dossier, p_promoteur_id);
        verifier_exercice_vote(p_id_dossier, p_exercice);
        IF f_se_demarrage(p_id_dossier) IS NULL THEN
            RAISE_APPLICATION_ERROR(-20016, 'La date de démarrage effective du projet doit d''abord être validée par l''UEP.');
        END IF;
        v_prog := f_se_programmation(p_id_dossier, p_exercice);
        IF v_prog IS NULL THEN
            RAISE_APPLICATION_ERROR(-20016, 'Aucune programmation validée pour l''exercice ' || p_exercice || '.');
        END IF;
        IF p_type = 'TRIMESTRIEL' THEN
            IF p_trimestre IS NULL OR p_trimestre NOT BETWEEN 1 AND 4 THEN
                RAISE_APPLICATION_ERROR(-20017, 'Trimestre non valide (1 à 4).');
            END IF;
            v_debut := ADD_MONTHS(f_se_debut_exercice(p_exercice), 3 * (p_trimestre - 1));
            IF TRUNC(SYSDATE) < v_debut THEN
                RAISE_APPLICATION_ERROR(-20016, 'Le trimestre ' || p_trimestre || ' de ' || p_exercice || ' n''a pas commencé.');
            END IF;
            SELECT t_se_physique(x.no_activite, NULL, NULL, NULL, NULL) BULK COLLECT INTO v_physique
              FROM tb_pr_programmation p, TABLE(p.activites) x WHERE p.id_programmation = v_prog ORDER BY x.no_activite;
        ELSE
            IF TRUNC(SYSDATE) < ADD_MONTHS(f_se_debut_exercice(p_exercice), 12) THEN
                RAISE_APPLICATION_ERROR(-20016, 'Le bilan annuel de ' || p_exercice || ' s''ouvre après le 30 septembre '
                                                || SUBSTR(p_exercice, 6, 4) || '.');
            END IF;
            SELECT t_se_physique(x.ordre, NULL, NULL, NULL, NULL) BULK COLLECT INTO v_physique
              FROM tb_bp_dossier d, TABLE(d.activites) x WHERE d.id_dossier = p_id_dossier ORDER BY x.ordre;
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_se_rapport r
         WHERE r.id_dossier = p_id_dossier AND r.exercice = p_exercice AND r.type_rapport = p_type
           AND NVL(r.trimestre, 0) = CASE WHEN p_type = 'TRIMESTRIEL' THEN p_trimestre ELSE 0 END;
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20016, CASE WHEN p_type = 'TRIMESTRIEL'
                THEN 'Le rapport du trimestre ' || p_trimestre || ' de ' || p_exercice || ' existe déjà.'
                ELSE 'Le bilan annuel de ' || p_exercice || ' existe déjà.' END);
        END IF;

        p_id_rapport := seq_se_rapport.NEXTVAL;
        v_code := CASE WHEN p_type = 'TRIMESTRIEL' THEN 'RT' ELSE 'BA' END || '-' || SUBSTR(p_exercice, 1, 4)
                  || CASE WHEN p_type = 'TRIMESTRIEL' THEN 'T' || p_trimestre END || '-' || LPAD(p_id_rapport, 5, '0');
        INSERT INTO tb_se_rapport
        VALUES (t_se_rapport(p_id_rapport, v_code, p_type, p_id_dossier, p_exercice,
                             CASE WHEN p_type = 'TRIMESTRIEL' THEN p_trimestre END, 'BROUILLON',
                             p_promoteur_id, p_promoteur_nom, p_ministere,
                             t_se_texte_tab(), v_physique, t_se_balance_tab(),
                             SYSDATE, SYSDATE, NULL, NULL));
        journaliser('RAPPORT', p_id_rapport, p_id_dossier, 'CREATION', NULL, 'BROUILLON', NULL, p_promoteur_id, p_promoteur_nom);
    END creer_rapport;

    PROCEDURE maj_rapport (p_id_rapport IN NUMBER, p_collections IN CLOB) IS
        v_json     CLOB := NVL(p_collections, '{}');
        v_textes   t_se_texte_tab;
        v_physique t_se_physique_tab;
        v_balance  t_se_balance_tab;
    BEGIN
        verifier_rapport_modifiable(p_id_rapport);
        BEGIN
            SELECT t_se_texte(j.cle, j.texte) BULK COLLECT INTO v_textes
              FROM JSON_TABLE(v_json, '$.textes[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       cle VARCHAR2(10) PATH '$.cle', texte CLOB PATH '$.texte')) j
             WHERE j.cle IS NOT NULL;

            SELECT t_se_physique(j.nact, j.qte, j.res, j.ecarts, j.rq) BULK COLLECT INTO v_physique
              FROM JSON_TABLE(v_json, '$.physique[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       nact NUMBER(3) PATH '$.noActivite', qte NUMBER(15,2) PATH '$.quantite',
                       res VARCHAR2(4000) PATH '$.resultats', ecarts VARCHAR2(4000) PATH '$.ecarts',
                       rq VARCHAR2(4000) PATH '$.remarques')) j
             WHERE j.nact IS NOT NULL;

            SELECT t_se_balance(j.src, j.ex, j.mt) BULK COLLECT INTO v_balance
              FROM JSON_TABLE(v_json, '$.balance[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       src VARCHAR2(3) PATH '$.source', ex VARCHAR2(9) PATH '$.exercice', mt NUMBER(17,2) PATH '$.montant')) j
             WHERE j.src IS NOT NULL AND j.ex IS NOT NULL;
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE BETWEEN -20999 AND -20000 THEN RAISE; END IF;
                RAISE_APPLICATION_ERROR(-20017, 'Données du rapport invalides (texte trop long ou nombre mal formé) : '
                                                || SUBSTR(SQLERRM, 1, 200));
        END;
        FOR i IN 1 .. v_physique.COUNT LOOP
            IF v_physique(i).quantite < 0 THEN
                RAISE_APPLICATION_ERROR(-20017, 'Activité ' || v_physique(i).no_activite || ' : réalisation négative.');
            END IF;
        END LOOP;
        FOR i IN 1 .. v_balance.COUNT LOOP
            verifier_valeur(v_balance(i).source, 'TP,AFC,FP,PC,BI,MU,PR', 'Source de financement');
            verifier_exercice(v_balance(i).exercice);
            IF v_balance(i).montant < 0 THEN
                RAISE_APPLICATION_ERROR(-20017, 'Répartition de la balance : montant négatif.');
            END IF;
        END LOOP;
        UPDATE tb_se_rapport r
           SET r.textes = v_textes, r.physique = v_physique, r.balance = v_balance, r.date_modification = SYSDATE
         WHERE r.id_rapport = p_id_rapport;
    END maj_rapport;

    -- Texte d'historique de la grille (B. Considérations générales), pré-rempli à partir des données du projet
    FUNCTION historique_projet (p_id_dossier IN NUMBER) RETURN CLOB IS
        v       CLOB;
        v_code  VARCHAR2(20);
        v_insc  DATE;
        v_duree NUMBER;
        v_cout  NUMBER;
        v_dem   DATE := f_se_demarrage(p_id_dossier);
        v_dec   NUMBER := f_se_decaisse(p_id_dossier, NULL, NULL);
        v_dep   NUMBER;
        v_ex    VARCHAR2(4000);
    BEGIN
        SELECT d.code_dossier, d.date_inscription, d.duree_mois, d.cout_total()
          INTO v_code, v_insc, v_duree, v_cout FROM tb_bp_dossier d WHERE d.id_dossier = p_id_dossier;
        SELECT NVL(SUM(x.montant), 0) INTO v_dep FROM tb_se_depense x WHERE x.id_dossier = p_id_dossier AND x.statut = 'VALIDE';
        SELECT LISTAGG(v.exercice, ', ') WITHIN GROUP (ORDER BY v.exercice) INTO v_ex
          FROM tb_pr_vote v WHERE v.id_dossier = p_id_dossier AND v.statut = 'APPROUVE';
        v := 'Projet inscrit à la Banque de projets le ' || TO_CHAR(v_insc, 'DD/MM/YYYY') || ' (' || v_code || ').'
             || CASE WHEN v_dem IS NOT NULL THEN ' Démarrage effectif le ' || TO_CHAR(v_dem, 'DD/MM/YYYY')
                     || ', pour une durée de ' || v_duree || ' mois (achèvement prévu le '
                     || TO_CHAR(ADD_MONTHS(v_dem, v_duree), 'DD/MM/YYYY') || ').' END
             || ' Coût total : ' || f_se_montant(v_cout) || ' HTG.'
             || CASE WHEN v_ex IS NOT NULL THEN ' Exercices votés : ' || v_ex || '.' END
             || ' Décaissements cumulés : ' || f_se_montant(v_dec) || ' HTG (taux de financement '
             || CASE WHEN v_cout > 0 THEN TO_CHAR(ROUND(100 * v_dec / v_cout, 1), 'FM990D0', 'NLS_NUMERIC_CHARACTERS='', ''') ELSE '0' END
             || ' %). Dépenses cumulées : ' || f_se_montant(v_dep) || ' HTG (taux d''absorption '
             || CASE WHEN v_dec > 0 THEN TO_CHAR(ROUND(100 * v_dep / v_dec, 1), 'FM990D0', 'NLS_NUMERIC_CHARACTERS='', ''') ELSE '0' END
             || ' %).';
        RETURN v;
    END historique_projet;

    PROCEDURE generer_grille (p_id_rapport IN NUMBER) IS
        v          t_se_rapport;
        v_en_cours PLS_INTEGER;
        v_numero   NUMBER;
        v_prec_hist CLOB;
        v_prec_form NUMBER;
        v_prec_nb   PLS_INTEGER;
        v_titre    VARCHAR2(500);
        v_min      VARCHAR2(300);
        v_code     VARCHAR2(200);
        v_doc      VARCHAR2(200);
    BEGIN
        SELECT VALUE(r) INTO v FROM tb_se_rapport r WHERE r.id_rapport = p_id_rapport;
        SELECT COUNT(*) INTO v_en_cours FROM tb_se_grille g WHERE g.id_rapport = p_id_rapport AND g.statut <> 'APPROUVEE';
        IF v_en_cours > 0 THEN RETURN; END IF;
        SELECT NVL(MAX(g.numero), 0) + 1 INTO v_numero FROM tb_se_grille g WHERE g.id_rapport = p_id_rapport;
        -- La grille précédente (rapport renvoyé « À corriger ») transmet son historique et sa formule
        SELECT COUNT(*) INTO v_prec_nb FROM tb_se_grille g WHERE g.id_rapport = p_id_rapport AND g.numero = v_numero - 1;
        IF v_prec_nb > 0 THEN
            SELECT g.historique, g.formule INTO v_prec_hist, v_prec_form
              FROM tb_se_grille g WHERE g.id_rapport = p_id_rapport AND g.numero = v_numero - 1;
        ELSE
            v_prec_hist := historique_projet(v.id_dossier);
        END IF;
        SELECT f.titre_projet, f.contact.nom_organisation,
               d.code_dossier || NVL((SELECT ' · PIP ' || MAX(x.code_pip) KEEP (DENSE_RANK LAST ORDER BY x.date_approbation)
                                        FROM tb_pr_vote x WHERE x.id_dossier = d.id_dossier AND x.code_pip IS NOT NULL
                                         AND x.statut IN ('APPROUVE', 'ARCHIVE')), '')
          INTO v_titre, v_min, v_code
          FROM tb_bp_dossier d JOIN tb_ip_fiche f ON f.id_fiche = d.id_fiche WHERE d.id_dossier = v.id_dossier;
        v_doc := CASE WHEN v.type_rapport = 'ANNUEL' THEN 'Bilan annuel de l''exercice ' || v.exercice
                      ELSE 'Rapport trimestriel ' || v.trimestre || ' de l''exercice ' || v.exercice END;
        INSERT INTO tb_se_grille
        VALUES (t_se_grille(seq_se_grille.NEXTVAL, p_id_rapport, v_numero, 'EN_ANALYSE',
                            NULL, v_prec_hist, v_prec_form, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
                            NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
                            SYSDATE, SYSDATE, v_min, v_titre, v_code, v.exercice, v_doc));
        journaliser('RAPPORT', p_id_rapport, v.id_dossier, 'GRILLE_GENEREE', NULL, NULL,
                    'Grille d''analyse n° ' || v_numero || ' générée.', NULL, 'Système');
    END generer_grille;

    PROCEDURE appliquer_transition (
        p_id          IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v         t_se_rapport := charger_rapport(p_id);
        v_attendu VARCHAR2(20);
        v_nouveau VARCHAR2(20);
        v_manques VARCHAR2(32767);
    BEGIN
        CASE p_action
            WHEN 'SOUMETTRE' THEN
                IF v.est_modifiable() = 0 THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Le rapport ne peut pas être soumis dans son statut actuel.');
                END IF;
                v_manques := v.manques();
                IF v_manques IS NOT NULL THEN
                    RAISE_APPLICATION_ERROR(-20003, 'Le rapport ne peut pas être soumis (' || v.progression() || ' %). '
                                                    || premier(v_manques) || '…');
                END IF;
                v_attendu := v.statut;
                v_nouveau := CASE v.statut WHEN 'A_CORRIGER' THEN 'TRANSMIS_DSEIP' ELSE 'SOUMIS_UEP' END;
            WHEN 'UEP_APPROUVER'   THEN v_attendu := 'SOUMIS_UEP';     v_nouveau := 'TRANSMIS_DSEIP';
            WHEN 'UEP_COMPLEMENT'  THEN v_attendu := 'SOUMIS_UEP';     v_nouveau := 'COMPLEMENT_UEP';
                                        exiger_commentaire(p_commentaire, 'demander un complément');
            WHEN 'DSEIP_VALIDER'   THEN v_attendu := 'TRANSMIS_DSEIP'; v_nouveau := 'VALIDE';
            WHEN 'DSEIP_CORRIGER'  THEN v_attendu := 'TRANSMIS_DSEIP'; v_nouveau := 'A_CORRIGER';
                                        exiger_commentaire(p_commentaire, 'renvoyer le rapport au promoteur');
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;
        IF v.statut <> v_attendu THEN
            RAISE_APPLICATION_ERROR(-20004, 'Action impossible : le rapport est au statut ' || v.statut || '.');
        END IF;
        UPDATE tb_se_rapport r
           SET r.statut            = v_nouveau,
               r.date_soumission   = CASE WHEN p_action = 'SOUMETTRE' THEN SYSDATE ELSE r.date_soumission END,
               r.date_validation   = CASE WHEN v_nouveau = 'VALIDE' THEN SYSDATE ELSE r.date_validation END,
               r.date_modification = SYSDATE
         WHERE r.id_rapport = p_id;
        journaliser('RAPPORT', p_id, v.id_dossier, p_action, v.statut, v_nouveau, p_commentaire, p_acteur_id, p_acteur_nom);
        IF v_nouveau = 'TRANSMIS_DSEIP' THEN
            generer_grille(p_id);
        END IF;
    END appliquer_transition;

    PROCEDURE action_rapport (
        p_id_rapport  IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
    BEGIN
        IF p_action LIKE 'DSEIP\_%' ESCAPE '\' THEN
            RAISE_APPLICATION_ERROR(-20004, 'La décision de la DSEIP est prise par l''approbation de la grille d''analyse.');
        END IF;
        appliquer_transition(p_id_rapport, p_action, p_commentaire, p_acteur_id, p_acteur_nom);
    END action_rapport;

    PROCEDURE supprimer_rapport (p_id_rapport IN NUMBER) IS
        v t_se_rapport := charger_rapport(p_id_rapport);
    BEGIN
        IF v.statut <> 'BROUILLON' THEN
            RAISE_APPLICATION_ERROR(-20008, 'Seul un rapport en brouillon peut être supprimé.');
        END IF;
        DELETE FROM tb_se_historique h WHERE h.objet = 'RAPPORT' AND h.id_objet = p_id_rapport;
        DELETE FROM tb_se_rapport r WHERE r.id_rapport = p_id_rapport;
    END supprimer_rapport;

    PROCEDURE ajouter_annexe (
        p_id_rapport  IN  NUMBER,
        p_categorie   IN  VARCHAR2,
        p_nom_fichier IN  VARCHAR2,
        p_type_mime   IN  VARCHAR2,
        p_contenu     IN  BLOB,
        p_description IN  VARCHAR2,
        p_ajoute_par  IN  VARCHAR2,
        p_id_annexe   OUT NUMBER)
    IS
        v_nb     PLS_INTEGER;
        v_taille NUMBER := NVL(DBMS_LOB.GETLENGTH(p_contenu), 0);
    BEGIN
        verifier_rapport_modifiable(p_id_rapport);
        verifier_valeur(NVL(p_categorie, 'AUTRE'), 'RELEVE,AUTRE', 'Catégorie de pièce jointe');
        SELECT COUNT(*) INTO v_nb FROM tb_se_annexe a WHERE a.id_rapport = p_id_rapport;
        IF v_nb >= c_max_annexes THEN
            RAISE_APPLICATION_ERROR(-20006, 'Pas plus de ' || c_max_annexes || ' pièces jointes.');
        END IF;
        IF v_taille = 0 THEN
            RAISE_APPLICATION_ERROR(-20010, 'Le fichier est vide.');
        END IF;
        IF v_taille > c_taille_max_octs THEN
            RAISE_APPLICATION_ERROR(-20010, 'Le fichier dépasse la taille maximale de 20 Mo.');
        END IF;
        p_id_annexe := seq_se_annexe.NEXTVAL;
        INSERT INTO tb_se_annexe
        VALUES (t_se_annexe(p_id_annexe, p_id_rapport, NVL(p_categorie, 'AUTRE'), p_nom_fichier, p_type_mime, v_taille,
                            p_contenu, p_description, SYSDATE, p_ajoute_par));
        UPDATE tb_se_rapport r SET r.date_modification = SYSDATE WHERE r.id_rapport = p_id_rapport;
    END ajouter_annexe;

    PROCEDURE supprimer_annexe (p_id_rapport IN NUMBER, p_id_annexe IN NUMBER) IS
    BEGIN
        verifier_rapport_modifiable(p_id_rapport);
        DELETE FROM tb_se_annexe a WHERE a.id_annexe = p_id_annexe AND a.id_rapport = p_id_rapport;
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20007, 'Pièce jointe introuvable.');
        END IF;
    END supprimer_annexe;

    -- =========================================================================
    -- Grille : saisie et circuit Analyste DSEIP -> Chef de Service SESPIP -> Directeur DSEIP
    -- =========================================================================
    FUNCTION charger_grille (p_id IN NUMBER) RETURN t_se_grille IS
        v t_se_grille;
    BEGIN
        SELECT VALUE(g) INTO v FROM tb_se_grille g WHERE g.id_grille = p_id FOR UPDATE;
        RETURN v;
    EXCEPTION WHEN NO_DATA_FOUND THEN
        RAISE_APPLICATION_ERROR(-20013, 'Grille d''analyse introuvable.');
    END charger_grille;

    PROCEDURE maj_grille (
        p_id_grille         IN NUMBER,
        p_reference         IN CLOB,
        p_historique        IN CLOB,
        p_formule           IN NUMBER,
        p_docs_admin        IN VARCHAR2,
        p_analyse_admin     IN CLOB,
        p_docs_reporting    IN VARCHAR2,
        p_analyse_reporting IN CLOB,
        p_conclusion        IN CLOB,
        p_recommandations   IN CLOB,
        p_decision          IN VARCHAR2)
    IS
        v t_se_grille := charger_grille(p_id_grille);
    BEGIN
        IF v.statut <> 'EN_ANALYSE' THEN
            RAISE_APPLICATION_ERROR(-20013, 'La grille n''est plus modifiable : elle a été transmise pour validation.');
        END IF;
        IF p_formule IS NOT NULL AND p_formule NOT IN (1, 2) THEN
            RAISE_APPLICATION_ERROR(-20017, 'Formule non valide : choisissez la formule 1 ou 2.');
        END IF;
        verifier_valeur(p_decision, 'VALIDE,A_CORRIGER', 'Décision');
        UPDATE tb_se_grille g
           SET g.reference = p_reference, g.historique = p_historique, g.formule = p_formule,
               g.docs_admin = SUBSTR(p_docs_admin, 1, 200), g.analyse_admin = p_analyse_admin,
               g.docs_reporting = SUBSTR(p_docs_reporting, 1, 200), g.analyse_reporting = p_analyse_reporting,
               g.conclusion = p_conclusion, g.recommandations = p_recommandations, g.decision = p_decision,
               g.date_modification = SYSDATE
         WHERE g.id_grille = p_id_grille;
    END maj_grille;

    PROCEDURE action_grille (
        p_id_grille   IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v          t_se_grille := charger_grille(p_id_grille);
        v_attendu  VARCHAR2(20);
        v_nouveau  VARCHAR2(20);
        v_anomalie VARCHAR2(400);
        v_dossier  NUMBER;
        v_texte    VARCHAR2(4000);
    BEGIN
        CASE p_action
            WHEN 'ANALYSTE_TRANSMETTRE' THEN v_attendu := 'EN_ANALYSE';      v_nouveau := 'AU_CHEF_SERVICE';
            WHEN 'CHEF_VALIDER'         THEN v_attendu := 'AU_CHEF_SERVICE'; v_nouveau := 'AU_DIRECTEUR';
            WHEN 'CHEF_RENVOYER'        THEN v_attendu := 'AU_CHEF_SERVICE'; v_nouveau := 'EN_ANALYSE';
                                             exiger_commentaire(p_commentaire, 'renvoyer la grille à l''analyste');
            WHEN 'DIRECTEUR_APPROUVER'  THEN v_attendu := 'AU_DIRECTEUR';    v_nouveau := 'APPROUVEE';
            WHEN 'DIRECTEUR_RENVOYER'   THEN v_attendu := 'AU_DIRECTEUR';    v_nouveau := 'EN_ANALYSE';
                                             exiger_commentaire(p_commentaire, 'renvoyer la grille à l''analyste');
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;
        IF v.statut <> v_attendu THEN
            RAISE_APPLICATION_ERROR(-20004, 'Action impossible : la grille est au statut ' || v.statut || '.');
        END IF;
        IF p_action IN ('ANALYSTE_TRANSMETTRE', 'DIRECTEUR_APPROUVER') THEN
            v_anomalie := v.anomalie();
            IF v_anomalie IS NOT NULL THEN
                RAISE_APPLICATION_ERROR(-20011, 'Grille incomplète : ' || v_anomalie);
            END IF;
        END IF;

        UPDATE tb_se_grille g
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

        SELECT r.id_dossier INTO v_dossier FROM tb_se_rapport r WHERE r.id_rapport = v.id_rapport;
        journaliser('RAPPORT', v.id_rapport, v_dossier, 'GRILLE_' || p_action, v.statut, v_nouveau, p_commentaire,
                    p_acteur_id, p_acteur_nom);

        -- L'approbation du Directeur applique la décision au rapport
        IF p_action = 'DIRECTEUR_APPROUVER' THEN
            v_texte := NVL(DBMS_LOB.SUBSTR(v.recommandations, 4000, 1),
                           CASE WHEN v.decision = 'VALIDE' THEN 'Le rapport est validé par la DSEIP.' END);
            appliquer_transition(v.id_rapport, CASE v.decision WHEN 'VALIDE' THEN 'DSEIP_VALIDER' ELSE 'DSEIP_CORRIGER' END,
                                 v_texte, p_acteur_id, p_acteur_nom);
        END IF;
    END action_grille;

END pkg_se_suivi;
/
