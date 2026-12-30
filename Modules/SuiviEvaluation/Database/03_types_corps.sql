-- =============================================================================
-- SIIP - Module "Suivi-évaluation"
-- 03_types_corps.sql : fonctions communes et corps des types
-- Les règles de complétude et les contrôles bloquants ne sont codés qu'ici (méthodes MANQUES) ;
-- l'application les affiche telles quelles et PKG_SE_SUIVI les applique à la soumission et à la validation.
-- =============================================================================

-- RN : TP, AFC, FP ; RE : PC, BI, MU, PR (même répartition que T_PR_REPARTITION)
CREATE OR REPLACE FUNCTION f_se_categorie (p_source IN VARCHAR2) RETURN VARCHAR2 DETERMINISTIC IS
BEGIN
    RETURN CASE WHEN p_source IN ('TP', 'AFC', 'FP') THEN 'RN'
                WHEN p_source IN ('PC', 'BI', 'MU', 'PR') THEN 'RE' END;
END;
/

-- Code de source de la Banque de projets (T_BP_SOURCE.SOURCE_FIN) -> code à 2-3 lettres
CREATE OR REPLACE FUNCTION f_se_source_bp (p_source_fin IN VARCHAR2) RETURN VARCHAR2 DETERMINISTIC IS
BEGIN
    RETURN CASE p_source_fin WHEN 'TRESOR_PUBLIC' THEN 'TP' WHEN 'AFC' THEN 'AFC' WHEN 'FONDS_PROPRES' THEN 'FP'
                             WHEN 'PETROCARIBE' THEN 'PC' WHEN 'BILATERAL' THEN 'BI' WHEN 'MULTILATERAL' THEN 'MU'
                             WHEN 'PRIVE_ONG' THEN 'PR' END;
END;
/

-- Exercice fiscal d'une date : octobre 2026 -> « 2026-2027 », septembre 2027 -> « 2026-2027 »
CREATE OR REPLACE FUNCTION f_se_exercice (p_date IN DATE) RETURN VARCHAR2 DETERMINISTIC IS
    v_an NUMBER := EXTRACT(YEAR FROM p_date);
BEGIN
    IF p_date IS NULL THEN RETURN NULL; END IF;
    RETURN CASE WHEN EXTRACT(MONTH FROM p_date) >= 10 THEN v_an || '-' || (v_an + 1) ELSE (v_an - 1) || '-' || v_an END;
END;
/

-- Trimestre de l'exercice (1 = oct.-déc. … 4 = juil.-sept.)
CREATE OR REPLACE FUNCTION f_se_trimestre (p_date IN DATE) RETURN NUMBER DETERMINISTIC IS
    v_m NUMBER := EXTRACT(MONTH FROM p_date);
BEGIN
    RETURN CASE WHEN v_m >= 10 THEN 1 WHEN v_m <= 3 THEN 2 WHEN v_m <= 6 THEN 3 ELSE 4 END;
END;
/

-- Mois de l'exercice (1 = octobre … 12 = septembre)
CREATE OR REPLACE FUNCTION f_se_mois (p_date IN DATE) RETURN NUMBER DETERMINISTIC IS
BEGIN
    RETURN MOD(EXTRACT(MONTH FROM p_date) + 2, 12) + 1;
END;
/

-- 1er octobre de l'exercice « 2026-2027 »
CREATE OR REPLACE FUNCTION f_se_debut_exercice (p_exercice IN VARCHAR2) RETURN DATE DETERMINISTIC IS
BEGIN
    RETURN TO_DATE(SUBSTR(p_exercice, 1, 4) || '-10-01', 'YYYY-MM-DD');
EXCEPTION WHEN OTHERS THEN RETURN NULL;
END;
/

-- Montant voté en vigueur (approuvé par le Directeur de la DIP) pour une source ; source NULL = total
CREATE OR REPLACE FUNCTION f_se_vote (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2, p_source IN VARCHAR2) RETURN NUMBER IS
    v NUMBER;
BEGIN
    SELECT CASE WHEN p_source IS NULL THEN x.montants.total() ELSE x.montants.source(p_source) END INTO v
      FROM tb_pr_vote x
     WHERE x.id_dossier = p_id_dossier AND x.exercice = p_exercice AND x.statut = 'APPROUVE';
    RETURN NVL(v, 0);
EXCEPTION WHEN NO_DATA_FOUND THEN RETURN 0;
END;
/

-- 1 si l'exercice a des montants votés approuvés (référence de la loi de finances publiée au Moniteur)
CREATE OR REPLACE FUNCTION f_se_exercice_vote (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2) RETURN NUMBER IS
    v PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v FROM tb_pr_vote x
     WHERE x.id_dossier = p_id_dossier AND x.exercice = p_exercice AND x.statut = 'APPROUVE';
    RETURN CASE WHEN v > 0 THEN 1 ELSE 0 END;
END;
/

-- Programmation validée en vigueur d'un exercice ; NULL si aucune
CREATE OR REPLACE FUNCTION f_se_programmation (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2) RETURN NUMBER IS
    v NUMBER;
BEGIN
    SELECT MAX(p.id_programmation) INTO v FROM tb_pr_programmation p
     WHERE p.id_dossier = p_id_dossier AND p.exercice = p_exercice AND p.statut = 'APPROUVEE_DIP';
    RETURN v;
END;
/

-- Décaissements = autorisations VALIDÉES ; exercice ou source NULL = tous
CREATE OR REPLACE FUNCTION f_se_decaisse (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2, p_source IN VARCHAR2) RETURN NUMBER IS
    v NUMBER;
BEGIN
    SELECT NVL(SUM(a.montant), 0) INTO v FROM tb_se_autorisation a
     WHERE a.id_dossier = p_id_dossier AND a.statut = 'VALIDE'
       AND (p_exercice IS NULL OR a.exercice = p_exercice) AND (p_source IS NULL OR a.source = p_source);
    RETURN v;
END;
/

-- Prévision de la Banque de projets par source (code TP…PR) ou par catégorie (RN | RE) ; les deux NULL = total
CREATE OR REPLACE FUNCTION f_se_prevision (p_id_dossier IN NUMBER, p_source IN VARCHAR2, p_categorie IN VARCHAR2) RETURN NUMBER IS
    v NUMBER;
BEGIN
    SELECT NVL(SUM(s.montants.total()), 0) INTO v
      FROM tb_bp_dossier d, TABLE(d.sources) s
     WHERE d.id_dossier = p_id_dossier
       AND (p_source IS NULL OR f_se_source_bp(s.source_fin) = p_source)
       AND (p_categorie IS NULL OR s.categorie = p_categorie);
    RETURN v;
END;
/

-- 1 si le bilan annuel de l'exercice est validé par la DSEIP (lu par le module Programmation)
CREATE OR REPLACE FUNCTION f_se_bilan_annuel_valide (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2) RETURN NUMBER IS
    v PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO v FROM tb_se_rapport r
     WHERE r.id_dossier = p_id_dossier AND r.exercice = p_exercice AND r.type_rapport = 'ANNUEL' AND r.statut = 'VALIDE';
    RETURN CASE WHEN v > 0 THEN 1 ELSE 0 END;
END;
/

-- Date de démarrage effective validée par l'UEP ; NULL sinon
CREATE OR REPLACE FUNCTION f_se_demarrage (p_id_dossier IN NUMBER) RETURN DATE IS
    v DATE;
BEGIN
    SELECT MAX(x.date_demarrage) INTO v FROM tb_se_demarrage x WHERE x.id_dossier = p_id_dossier AND x.statut = 'VALIDE';
    RETURN v;
END;
/

-- Montant au format « 1 234 567 »
CREATE OR REPLACE FUNCTION f_se_montant (p IN NUMBER) RETURN VARCHAR2 DETERMINISTIC IS
BEGIN
    RETURN TRIM(TO_CHAR(NVL(p, 0), 'FM999G999G999G990', 'NLS_NUMERIC_CHARACTERS='', '''));
END;
/

CREATE OR REPLACE TYPE BODY t_se_autorisation AS
    MEMBER FUNCTION manques RETURN VARCHAR2 IS
        v_res VARCHAR2(4000);
        PROCEDURE m (p IN VARCHAR2) IS BEGIN v_res := v_res || CASE WHEN v_res IS NOT NULL THEN '|' END || p; END;
    BEGIN
        IF f_se_exercice_vote(id_dossier, exercice) = 0 THEN
            m('!Aucun montant voté approuvé pour l''exercice ' || exercice);
        END IF;
        IF date_autorisation IS NULL THEN
            m('Date de l''autorisation');
        ELSIF f_se_exercice(date_autorisation) <> exercice THEN
            m('!La date doit être comprise dans l''exercice ' || exercice || ' (1er octobre - 30 septembre)');
        ELSIF TRUNC(date_autorisation) > TRUNC(SYSDATE) THEN
            m('!La date de l''autorisation ne peut pas être postérieure à aujourd''hui');
        END IF;
        IF TRIM(reference) IS NULL THEN m('Numéro de l''autorisation'); END IF;
        IF source IS NULL THEN m('Source de financement'); END IF;
        IF NVL(montant, 0) <= 0 THEN m('Montant'); END IF;
        RETURN v_res;
    END manques;

    MEMBER FUNCTION est_modifiable RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN statut IN ('BROUILLON', 'COMPLEMENT_UEP') THEN 1 ELSE 0 END;
    END est_modifiable;
END;
/

CREATE OR REPLACE TYPE BODY t_se_depense AS
    MEMBER FUNCTION manques RETURN VARCHAR2 IS
        v_res  VARCHAR2(4000);
        v_prog NUMBER;
        v_nb   PLS_INTEGER;
        v_dec  NUMBER;
        v_cum  NUMBER;
        PROCEDURE m (p IN VARCHAR2) IS BEGIN v_res := v_res || CASE WHEN v_res IS NOT NULL THEN '|' END || p; END;
    BEGIN
        IF f_se_exercice_vote(id_dossier, exercice) = 0 THEN
            m('!Aucun montant voté approuvé pour l''exercice ' || exercice);
        END IF;
        IF date_depense IS NULL THEN
            m('Date de la dépense');
        ELSIF f_se_exercice(date_depense) <> exercice THEN
            m('!La date doit être comprise dans l''exercice ' || exercice || ' (1er octobre - 30 septembre)');
        ELSIF TRUNC(date_depense) > TRUNC(SYSDATE) THEN
            m('!La date de la dépense ne peut pas être postérieure à aujourd''hui');
        END IF;
        IF TRIM(reference) IS NULL THEN m('N° de réquisition ou de bordereau'); END IF;
        IF TRIM(description) IS NULL THEN m('Description de la dépense'); END IF;
        IF TRIM(beneficiaire) IS NULL THEN m('Bénéficiaire'); END IF;
        IF no_activite IS NULL OR rubrique IS NULL THEN
            m('Ligne de la programmation (activité et article budgétaire)');
        ELSE
            v_prog := f_se_programmation(id_dossier, exercice);
            SELECT COUNT(*) INTO v_nb FROM tb_pr_programmation p, TABLE(p.moyens) x
             WHERE p.id_programmation = v_prog AND x.no_activite = SELF.no_activite AND x.rubrique = SELF.rubrique;
            IF v_nb = 0 THEN
                m('!L''activité ' || no_activite || ' et l''article ' || rubrique
                  || ' ne figurent pas aux voies et moyens de la programmation validée de ' || exercice);
            END IF;
        END IF;
        IF source IS NULL THEN m('Source de financement'); END IF;
        IF NVL(montant, 0) <= 0 THEN m('Montant'); END IF;
        -- Contrôle bloquant : cumul des dépenses <= décaissements validés, par source et par exercice
        IF source IS NOT NULL AND NVL(montant, 0) > 0 THEN
            v_dec := f_se_decaisse(id_dossier, exercice, source);
            SELECT NVL(SUM(x.montant), 0) INTO v_cum FROM tb_se_depense x
             WHERE x.id_dossier = SELF.id_dossier AND x.exercice = SELF.exercice AND x.source = SELF.source
               AND x.statut IN ('SOUMIS_UEP', 'VALIDE') AND x.id_depense <> NVL(SELF.id_depense, -1);
            IF v_cum + montant > v_dec THEN
                m('!Cumul des dépenses ' || source || ' (' || f_se_montant(v_cum + montant)
                  || ') supérieur aux décaissements validés (' || f_se_montant(v_dec) || ')');
            END IF;
        END IF;
        RETURN v_res;
    END manques;

    MEMBER FUNCTION est_modifiable RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN statut IN ('BROUILLON', 'COMPLEMENT_UEP') THEN 1 ELSE 0 END;
    END est_modifiable;
END;
/

CREATE OR REPLACE TYPE BODY t_se_rapport AS

    MEMBER FUNCTION debut_periode RETURN DATE IS
    BEGIN
        RETURN ADD_MONTHS(f_se_debut_exercice(exercice), CASE WHEN type_rapport = 'ANNUEL' THEN 0 ELSE 3 * (trimestre - 1) END);
    END debut_periode;

    MEMBER FUNCTION fin_periode RETURN DATE IS
    BEGIN
        RETURN ADD_MONTHS(debut_periode(), CASE WHEN type_rapport = 'ANNUEL' THEN 12 ELSE 3 END) - 1;
    END fin_periode;

    MEMBER FUNCTION echeance RETURN DATE IS
    BEGIN
        RETURN fin_periode() + CASE WHEN type_rapport = 'ANNUEL' THEN 30 ELSE 15 END;
    END echeance;

    MEMBER FUNCTION texte (p_cle IN VARCHAR2) RETURN CLOB IS
    BEGIN
        IF textes IS NOT NULL THEN
            FOR i IN 1 .. textes.COUNT LOOP
                IF textes(i).cle = p_cle THEN RETURN textes(i).texte; END IF;
            END LOOP;
        END IF;
        RETURN NULL;
    END texte;

    -- Textes obligatoires :
    --   TRIMESTRIEL : N151 (conditionnalités, si ressources externes), N213, N223, N323, N333, N342, N362, R411, R412, R413, R42
    --   ANNUEL      : N143 (conditionnalités, si ressources externes), N214, N224, N234, N314, P41A à P41D, C511, C512, C513
    MEMBER FUNCTION manques RETURN VARCHAR2 IS
        v_res  VARCHAR2(32767);
        v_prog NUMBER;
        v_nb   PLS_INTEGER;
        v_x    NUMBER;
        v_y    NUMBER;

        PROCEDURE manque (p_partie IN NUMBER, p_libelle IN VARCHAR2) IS
        BEGIN
            v_res := v_res || CASE WHEN v_res IS NOT NULL THEN '|' END || p_partie || ':' || REPLACE(p_libelle, '|', '/');
        END;
        PROCEDURE bloque (p_partie IN NUMBER, p_libelle IN VARCHAR2) IS
        BEGIN
            manque(p_partie, '!' || p_libelle);
        END;
        PROCEDURE exiger (p_partie IN NUMBER, p_cle IN VARCHAR2, p_libelle IN VARCHAR2) IS
            t CLOB := texte(p_cle);
        BEGIN
            IF t IS NULL OR DBMS_LOB.GETLENGTH(t) = 0 OR TRIM(DBMS_LOB.SUBSTR(t, 200, 1)) IS NULL THEN
                manque(p_partie, p_libelle);
            END IF;
        END;
        FUNCTION physique_de (p_no IN NUMBER) RETURN t_se_physique IS
        BEGIN
            IF physique IS NOT NULL THEN
                FOR k IN 1 .. physique.COUNT LOOP
                    IF physique(k).no_activite = p_no THEN RETURN physique(k); END IF;
                END LOOP;
            END IF;
            RETURN NULL;
        END;
    BEGIN
        IF f_se_demarrage(id_dossier) IS NULL THEN
            bloque(1, 'La date de démarrage effective du projet doit être validée par l''UEP');
        END IF;

        IF type_rapport = 'TRIMESTRIEL' THEN
            IF f_se_prevision(id_dossier, NULL, 'RE') > 0 THEN
                exiger(1, 'N151', '1.5.3 Rappel des conditionnalités des ressources externes');
            END IF;
            exiger(2, 'N213', '2.1.3 Narratif sur le taux de financement');
            exiger(2, 'N223', '2.2.3 Narratif sur le taux d''absorption');
            exiger(3, 'N323', '3.2.3 Narratif sur le taux de financement de l''exercice');
            exiger(3, 'N333', '3.3.3 Narratif sur le taux d''absorption de l''exercice');
            exiger(3, 'N342', '3.4.2 Narratif sur l''avancement financier des activités');
            v_prog := f_se_programmation(id_dossier, exercice);
            IF v_prog IS NULL THEN
                bloque(3, 'Aucune programmation validée pour l''exercice ' || exercice);
            ELSE
                FOR a IN (SELECT x.no_activite FROM tb_pr_programmation p, TABLE(p.activites) x
                           WHERE p.id_programmation = v_prog ORDER BY x.no_activite) LOOP
                    IF physique_de(a.no_activite) IS NULL OR physique_de(a.no_activite).quantite IS NULL THEN
                        manque(3, '3.6 Réalisation du trimestre : activité ' || a.no_activite);
                    END IF;
                END LOOP;
            END IF;
            exiger(3, 'N362', '3.6.2 Narratif sur l''avancement physique');
            exiger(4, 'R411', '4.1.1 Aspect administratif');
            exiger(4, 'R412', '4.1.2 Aspect financier');
            exiger(4, 'R413', '4.1.3 Aspect technique');
            exiger(4, 'R42', '4.2 Recommandations et suggestions');
        ELSE
            IF f_se_prevision(id_dossier, NULL, 'RE') > 0 THEN
                exiger(1, 'N143', '1.4.3 Rappel des conditionnalités des ressources externes');
            END IF;
            exiger(2, 'N214', '2.1.4 Narratif sur le taux de financement');
            exiger(2, 'N224', '2.2.4 Narratif sur le taux d''absorption');
            exiger(2, 'N234', '2.3.4 Narratif sur l''avancement financier des activités');
            -- Répartition de la balance prévisionnelle : somme par source = prévision - décaissements cumulés
            FOR s IN (SELECT f_se_source_bp(x.source_fin) AS code, SUM(x.montants.total()) AS prevision
                        FROM tb_bp_dossier d, TABLE(d.sources) x
                       WHERE d.id_dossier = SELF.id_dossier
                       GROUP BY f_se_source_bp(x.source_fin)) LOOP
                SELECT NVL(SUM(a.montant), 0) INTO v_x FROM tb_se_autorisation a
                 WHERE a.id_dossier = SELF.id_dossier AND a.source = s.code AND a.statut = 'VALIDE' AND a.exercice <= SELF.exercice;
                v_y := 0;
                IF balance IS NOT NULL THEN
                    FOR k IN 1 .. balance.COUNT LOOP
                        IF balance(k).source = s.code THEN v_y := v_y + NVL(balance(k).montant, 0); END IF;
                    END LOOP;
                END IF;
                IF ROUND(v_y, 2) <> ROUND(GREATEST(s.prevision - v_x, 0), 2) THEN
                    bloque(2, 'Répartition de la balance ' || s.code || ' : ' || f_se_montant(v_y)
                              || ' au lieu de ' || f_se_montant(GREATEST(s.prevision - v_x, 0)) || ' HTG');
                END IF;
            END LOOP;
            exiger(3, 'N314', '3.1.4 Narratif sur l''avancement physique');
            FOR a IN (SELECT x.ordre FROM tb_bp_dossier d, TABLE(d.activites) x WHERE d.id_dossier = SELF.id_dossier ORDER BY x.ordre) LOOP
                IF physique_de(a.ordre) IS NULL OR TRIM(physique_de(a.ordre).resultats) IS NULL THEN
                    manque(3, '3.1 bis Résultats obtenus : activité ' || a.ordre);
                END IF;
            END LOOP;
            exiger(4, 'P41A', '4.1 a) Pérennisation des acquis');
            exiger(4, 'P41B', '4.1 b) Performance vers l''objectif général');
            exiger(4, 'P41C', '4.1 c) Emplois créés');
            exiger(4, 'P41D', '4.1 d) Appropriation par la population cible');
            exiger(5, 'C511', '5.1.1 Aspect administratif');
            exiger(5, 'C512', '5.1.2 Aspect financier');
            exiger(5, 'C513', '5.1.3 Aspect technique');
        END IF;

        SELECT COUNT(*) INTO v_nb FROM tb_se_annexe x WHERE x.id_rapport = SELF.id_rapport AND x.categorie = 'RELEVE';
        IF v_nb = 0 THEN
            manque(6, 'Pièce jointe : relevé de dépenses signé (modèle « Relevé de dépenses avec note »)');
        END IF;
        RETURN v_res;
    END manques;

    MEMBER FUNCTION avertissements RETURN VARCHAR2 IS
        v_res VARCHAR2(4000);
        v_nb  PLS_INTEGER;
        PROCEDURE a (p IN VARCHAR2) IS BEGIN v_res := v_res || CASE WHEN v_res IS NOT NULL THEN '|' END || p; END;
    BEGIN
        IF type_rapport = 'TRIMESTRIEL' AND trimestre > 1 THEN
            SELECT COUNT(*) INTO v_nb FROM tb_se_rapport r
             WHERE r.id_dossier = SELF.id_dossier AND r.exercice = SELF.exercice AND r.type_rapport = 'TRIMESTRIEL'
               AND r.trimestre = SELF.trimestre - 1 AND r.statut = 'VALIDE';
            IF v_nb = 0 THEN a('Le rapport du trimestre ' || (trimestre - 1) || ' n''est pas encore validé'); END IF;
        END IF;
        IF type_rapport = 'ANNUEL' THEN
            SELECT COUNT(*) INTO v_nb FROM tb_se_rapport r
             WHERE r.id_dossier = SELF.id_dossier AND r.exercice = SELF.exercice AND r.type_rapport = 'TRIMESTRIEL' AND r.statut = 'VALIDE';
            IF v_nb < 4 THEN a((4 - v_nb) || ' rapport(s) trimestriel(s) de l''exercice non validé(s)'); END IF;
        END IF;
        IF statut IN ('BROUILLON', 'COMPLEMENT_UEP') AND TRUNC(SYSDATE) > echeance() THEN
            a('Échéance de transmission dépassée (' || TO_CHAR(echeance(), 'DD/MM/YYYY') || ')');
        END IF;
        RETURN v_res;
    END avertissements;

    MEMBER FUNCTION progression RETURN NUMBER IS
        v_manques VARCHAR2(32767) := manques();
        v_nb      NUMBER;
        v_requis  NUMBER;
        v_act     NUMBER;
    BEGIN
        IF v_manques IS NULL THEN RETURN 100; END IF;
        v_nb := REGEXP_COUNT(v_manques, '\|') + 1;
        IF type_rapport = 'TRIMESTRIEL' THEN
            SELECT COUNT(*) INTO v_act FROM tb_pr_programmation p, TABLE(p.activites) x
             WHERE p.id_programmation = f_se_programmation(SELF.id_dossier, SELF.exercice);
            v_requis := 12 + v_act + 1;
        ELSE
            SELECT COUNT(*) INTO v_act FROM tb_bp_dossier d, TABLE(d.activites) x WHERE d.id_dossier = SELF.id_dossier;
            v_requis := 13 + v_act + 3 + 1;
        END IF;
        RETURN GREATEST(0, LEAST(99, ROUND(100 * (v_requis - v_nb) / GREATEST(v_requis, 1))));
    END progression;

    MEMBER FUNCTION est_modifiable RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN statut IN ('BROUILLON', 'COMPLEMENT_UEP', 'A_CORRIGER') THEN 1 ELSE 0 END;
    END est_modifiable;
END;
/

CREATE OR REPLACE TYPE BODY t_se_grille AS
    MEMBER FUNCTION anomalie RETURN VARCHAR2 IS
        FUNCTION vide (p CLOB) RETURN BOOLEAN IS
        BEGIN
            RETURN p IS NULL OR DBMS_LOB.GETLENGTH(p) = 0 OR TRIM(DBMS_LOB.SUBSTR(p, 200, 1)) IS NULL;
        END;
    BEGIN
        IF vide(reference) THEN RETURN 'A. Référence : présentation du dossier soumis.'; END IF;
        IF vide(historique) THEN RETURN 'B. Considérations générales : historique du projet.'; END IF;
        IF formule IS NULL THEN RETURN 'C. Documents techniques : choisissez la formule 1 ou 2.'; END IF;
        IF vide(conclusion) THEN RETURN 'D. Conclusion.'; END IF;
        IF decision IS NULL THEN RETURN 'Décision : Validé ou À corriger.'; END IF;
        IF decision = 'A_CORRIGER' AND vide(recommandations) THEN
            RETURN 'Recommandations obligatoires pour une décision « À corriger ».';
        END IF;
        RETURN NULL;
    END anomalie;
END;
/
