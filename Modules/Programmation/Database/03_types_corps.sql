-- =============================================================================
-- SIIP - Module "Programmation"
-- 03_types_corps.sql : fonctions communes et corps des types
-- Les règles de complétude et les contrôles bloquants ne sont codés qu'ici (méthode MANQUES) ;
-- l'application les affiche telles quelles et les packages les appliquent à la soumission.
-- =============================================================================

-- Exercice « 2026-2027 » -> 2026
CREATE OR REPLACE FUNCTION f_pr_debut_exercice (p_exercice IN VARCHAR2) RETURN NUMBER DETERMINISTIC IS
BEGIN
    RETURN TO_NUMBER(SUBSTR(p_exercice, 1, 4));
EXCEPTION
    WHEN VALUE_ERROR THEN RETURN NULL;
END;
/

-- Vote en vigueur (approuvé par le Directeur de la DIP) d'un projet pour un exercice ; NULL si aucun
CREATE OR REPLACE FUNCTION f_pr_vote_vigueur (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2) RETURN NUMBER IS
    v_id NUMBER;
BEGIN
    SELECT MAX(v.id_vote) INTO v_id FROM tb_pr_vote v
     WHERE v.id_dossier = p_id_dossier AND v.exercice = p_exercice AND v.statut = 'APPROUVE';
    RETURN v_id;
END;
/

-- 1 si la programmation est VALIDÉE et que les montants votés en vigueur sont égaux, source par source,
-- aux montants programmés ; 0 sinon (aucun vote, vote différent ou programmation non validée)
CREATE OR REPLACE FUNCTION f_pr_conforme (p_id_programmation IN NUMBER) RETURN NUMBER IS
    v_statut  VARCHAR2(20);
    v_dossier NUMBER;
    v_ex      VARCHAR2(9);
    v_vote    NUMBER;
    v_ecart   NUMBER;
BEGIN
    SELECT p.statut, p.id_dossier, p.exercice INTO v_statut, v_dossier, v_ex
      FROM tb_pr_programmation p WHERE p.id_programmation = p_id_programmation;
    IF v_statut <> 'APPROUVEE_DIP' THEN
        RETURN 0;
    END IF;
    v_vote := f_pr_vote_vigueur(v_dossier, v_ex);
    IF v_vote IS NULL THEN
        RETURN 0;
    END IF;
    SELECT ABS(p.total_source('TP')  - NVL(v.montants.tp, 0)) + ABS(p.total_source('AFC') - NVL(v.montants.afc, 0))
         + ABS(p.total_source('FP')  - NVL(v.montants.fp, 0)) + ABS(p.total_source('PC')  - NVL(v.montants.pc, 0))
         + ABS(p.total_source('BI')  - NVL(v.montants.bi, 0)) + ABS(p.total_source('MU')  - NVL(v.montants.mu, 0))
         + ABS(p.total_source('PR')  - NVL(v.montants.pr, 0))
      INTO v_ecart
      FROM tb_pr_programmation p, tb_pr_vote v
     WHERE p.id_programmation = p_id_programmation AND v.id_vote = v_vote;
    RETURN CASE WHEN v_ecart = 0 THEN 1 ELSE 0 END;
EXCEPTION
    WHEN NO_DATA_FOUND THEN RETURN 0;
END;
/

-- Lien avec le module Suivi-évaluation, installé après celui-ci : F_SE_BILAN_ANNUEL_VALIDE est appelée par SQL
-- dynamique. Renvoie 1 si le bilan annuel de l'exercice est validé par la DSEIP, 0 sinon, NULL si le module
-- Suivi-évaluation n'est pas installé (les contrôles qui en dépendent sont alors ignorés).
CREATE OR REPLACE FUNCTION f_pr_bilan_suivi (p_id_dossier IN NUMBER, p_exercice IN VARCHAR2) RETURN NUMBER IS
    v_nb PLS_INTEGER;
    v    NUMBER;
BEGIN
    SELECT COUNT(*) INTO v_nb FROM user_objects WHERE object_name = 'F_SE_BILAN_ANNUEL_VALIDE' AND object_type = 'FUNCTION';
    IF v_nb = 0 OR p_exercice IS NULL THEN
        RETURN NULL;
    END IF;
    EXECUTE IMMEDIATE 'BEGIN :r := f_se_bilan_annuel_valide(:d, :e); END;' USING OUT v, IN p_id_dossier, IN p_exercice;
    RETURN v;
EXCEPTION
    WHEN OTHERS THEN RETURN NULL;
END;
/

-- Exercice précédent : « 2026-2027 » -> « 2025-2026 »
CREATE OR REPLACE FUNCTION f_pr_exercice_precedent (p_exercice IN VARCHAR2) RETURN VARCHAR2 DETERMINISTIC IS
BEGIN
    RETURN (f_pr_debut_exercice(p_exercice) - 1) || '-' || f_pr_debut_exercice(p_exercice);
END;
/

CREATE OR REPLACE TYPE BODY t_pr_trim AS
    MEMBER FUNCTION total RETURN NUMBER IS
    BEGIN
        RETURN NVL(t1, 0) + NVL(t2, 0) + NVL(t3, 0) + NVL(t4, 0);
    END;
    MEMBER FUNCTION trimestre (p_t IN NUMBER) RETURN NUMBER IS
    BEGIN
        RETURN NVL(CASE p_t WHEN 1 THEN t1 WHEN 2 THEN t2 WHEN 3 THEN t3 WHEN 4 THEN t4 END, 0);
    END;
END;
/

CREATE OR REPLACE TYPE BODY t_pr_repartition AS
    MEMBER FUNCTION total RETURN NUMBER IS
    BEGIN
        RETURN total_rn() + total_re();
    END;
    MEMBER FUNCTION total_rn RETURN NUMBER IS
    BEGIN
        RETURN NVL(tp, 0) + NVL(afc, 0) + NVL(fp, 0);
    END;
    MEMBER FUNCTION total_re RETURN NUMBER IS
    BEGIN
        RETURN NVL(pc, 0) + NVL(bi, 0) + NVL(mu, 0) + NVL(pr, 0);
    END;
    MEMBER FUNCTION source (p_code IN VARCHAR2) RETURN NUMBER IS
    BEGIN
        RETURN NVL(CASE p_code WHEN 'TP' THEN tp WHEN 'AFC' THEN afc WHEN 'FP' THEN fp
                               WHEN 'PC' THEN pc WHEN 'BI' THEN bi WHEN 'MU' THEN mu WHEN 'PR' THEN pr END, 0);
    END;
END;
/

CREATE OR REPLACE TYPE BODY t_pr_activite AS
    MEMBER FUNCTION cout RETURN NUMBER IS
    BEGIN
        RETURN ROUND(NVL(quantite, 0) * NVL(cout_unitaire, 0), 2);
    END;
    MEMBER FUNCTION mois_actif (p_mois IN NUMBER) RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN SUBSTR(mois, p_mois, 1) = '1' THEN 1 ELSE 0 END;
    END;
    MEMBER FUNCTION trimestre_actif (p_t IN NUMBER) RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN INSTR(SUBSTR(mois, (p_t - 1) * 3 + 1, 3), '1') > 0 THEN 1 ELSE 0 END;
    END;
    MEMBER FUNCTION nb_mois RETURN NUMBER IS
    BEGIN
        RETURN NVL(LENGTH(REPLACE(mois, '0', '')), 0);
    END;
    MEMBER FUNCTION dernier_mois RETURN NUMBER IS
    BEGIN
        RETURN NVL(INSTR(mois, '1', -1), 0);
    END;
END;
/

CREATE OR REPLACE TYPE BODY t_pr_moyen AS
    MEMBER FUNCTION total RETURN NUMBER IS
    BEGIN
        RETURN ROUND(NVL(quantite, 0) * NVL(cout_unitaire, 0), 2);
    END;
END;
/

CREATE OR REPLACE TYPE BODY t_pr_campagne AS
    MEMBER FUNCTION est_ouverte RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN statut = 'OUVERTE' AND SYSDATE <= date_limite THEN 1 ELSE 0 END;
    END;
END;
/

CREATE OR REPLACE TYPE BODY t_pr_programmation AS

    -- ------------------------------------------------------------------ Projet
    MEMBER FUNCTION duree_projet RETURN NUMBER IS
        v NUMBER;
    BEGIN
        SELECT d.duree_mois INTO v FROM tb_bp_dossier d WHERE d.id_dossier = SELF.id_dossier;
        RETURN NVL(v, 0);
    EXCEPTION WHEN NO_DATA_FOUND THEN RETURN 0;
    END duree_projet;

    MEMBER FUNCTION cout_projet RETURN NUMBER IS
        v NUMBER;
    BEGIN
        SELECT d.cout_total() INTO v FROM tb_bp_dossier d WHERE d.id_dossier = SELF.id_dossier;
        RETURN NVL(v, 0);
    EXCEPTION WHEN NO_DATA_FOUND THEN RETURN 0;
    END cout_projet;

    MEMBER FUNCTION nb_exercices RETURN NUMBER IS
    BEGIN
        RETURN CEIL(duree_projet() / 12);
    END nb_exercices;

    MEMBER FUNCTION premier_exercice RETURN VARCHAR2 IS
        v VARCHAR2(9);
    BEGIN
        SELECT MIN(p.exercice) INTO v FROM tb_pr_programmation p
         WHERE p.id_dossier = SELF.id_dossier AND p.statut <> 'REJETEE_UEP';
        RETURN NVL(v, SELF.exercice);
    END premier_exercice;

    MEMBER FUNCTION annee_projet RETURN NUMBER IS
    BEGIN
        RETURN f_pr_debut_exercice(SELF.exercice) - f_pr_debut_exercice(premier_exercice()) + 1;
    END annee_projet;

    MEMBER FUNCTION mois_disponibles RETURN NUMBER IS
    BEGIN
        RETURN GREATEST(0, LEAST(12, duree_projet() - 12 * (annee_projet() - 1)));
    END mois_disponibles;

    MEMBER FUNCTION prevu_activite (p_no IN NUMBER) RETURN NUMBER IS
        v_an NUMBER := annee_projet();
        v    NUMBER := 0;
    BEGIN
        IF v_an NOT BETWEEN 1 AND 10 THEN
            RETURN 0;
        END IF;
        SELECT NVL(SUM(c.montants.annee(v_an)), 0) INTO v
          FROM tb_bp_dossier d, TABLE(d.couts) c
         WHERE d.id_dossier = SELF.id_dossier AND (p_no IS NULL OR c.no_activite = p_no);
        RETURN v;
    END prevu_activite;

    MEMBER FUNCTION prevu_annee RETURN NUMBER IS
    BEGIN
        RETURN prevu_activite(NULL);
    END prevu_annee;

    MEMBER FUNCTION cumul_valide RETURN NUMBER IS
        v NUMBER;
    BEGIN
        SELECT NVL(SUM(ROUND(NVL(a.quantite, 0) * NVL(a.cout_unitaire, 0), 2)), 0) INTO v
          FROM tb_pr_programmation p, TABLE(p.activites) a
         WHERE p.id_dossier = SELF.id_dossier AND p.exercice <> SELF.exercice AND p.statut = 'APPROUVEE_DIP';
        RETURN v;
    END cumul_valide;

    MEMBER FUNCTION cumul_activite (p_no IN NUMBER) RETURN NUMBER IS
        v NUMBER;
    BEGIN
        SELECT NVL(SUM(ROUND(NVL(a.quantite, 0) * NVL(a.cout_unitaire, 0), 2)), 0) INTO v
          FROM tb_pr_programmation p, TABLE(p.activites) a
         WHERE p.id_dossier = SELF.id_dossier AND p.exercice <> SELF.exercice AND p.statut = 'APPROUVEE_DIP'
           AND a.no_activite = p_no;
        RETURN v;
    END cumul_activite;

    -- ------------------------------------------------------------------ Montants
    MEMBER FUNCTION total RETURN NUMBER IS
        v NUMBER := 0;
    BEGIN
        IF activites IS NOT NULL THEN
            FOR i IN 1 .. activites.COUNT LOOP
                v := v + activites(i).cout();
            END LOOP;
        END IF;
        RETURN v;
    END total;

    MEMBER FUNCTION total_source (p_code IN VARCHAR2) RETURN NUMBER IS
        v NUMBER := 0;
    BEGIN
        IF moyens IS NOT NULL THEN
            FOR i IN 1 .. moyens.COUNT LOOP
                IF moyens(i).repartition IS NOT NULL THEN
                    v := v + moyens(i).repartition.source(p_code);
                END IF;
            END LOOP;
        END IF;
        RETURN v;
    END total_source;

    MEMBER FUNCTION total_rn RETURN NUMBER IS
    BEGIN
        RETURN total_source('TP') + total_source('AFC') + total_source('FP');
    END total_rn;

    MEMBER FUNCTION total_re RETURN NUMBER IS
    BEGIN
        RETURN total_source('PC') + total_source('BI') + total_source('MU') + total_source('PR');
    END total_re;

    MEMBER FUNCTION total_salaires RETURN NUMBER IS
        v  NUMBER := 0;
        nb PLS_INTEGER;
    BEGIN
        IF moyens IS NOT NULL THEN
            FOR i IN 1 .. moyens.COUNT LOOP
                SELECT COUNT(*) INTO nb FROM tb_bp_rubrique r WHERE r.code = moyens(i).rubrique AND r.groupe = '1';
                IF nb > 0 THEN v := v + moyens(i).total(); END IF;
            END LOOP;
        END IF;
        RETURN v;
    END total_salaires;

    -- ------------------------------------------------------------------ Contrôles
    MEMBER FUNCTION manques RETURN VARCHAR2 IS
        v_res   VARCHAR2(32767);
        v_an    NUMBER := annee_projet();
        v_nbex  NUMBER := nb_exercices();
        v_md    NUMBER := mois_disponibles();
        v_total NUMBER := total();
        v_nb    PLS_INTEGER;
        v_ok    BOOLEAN;
        v_x     NUMBER;
        v_y     NUMBER;
        v_vote  NUMBER;
        v_bp_activites t_bp_activite_tab;
        v_bp_parties   t_bp_partie_tab;

        FUNCTION rempli (p CLOB) RETURN BOOLEAN IS
        BEGIN
            RETURN p IS NOT NULL AND DBMS_LOB.GETLENGTH(p) > 0;
        END;
        FUNCTION r (p VARCHAR2) RETURN BOOLEAN IS
        BEGIN
            RETURN TRIM(p) IS NOT NULL;
        END;
        FUNCTION montant (p NUMBER) RETURN VARCHAR2 IS
        BEGIN
            RETURN TRIM(TO_CHAR(NVL(p, 0), 'FM999G999G999G990', 'NLS_NUMERIC_CHARACTERS='', '''));
        END;
        FUNCTION groupe_de (p_code VARCHAR2) RETURN VARCHAR2 IS
            g VARCHAR2(10);
        BEGIN
            SELECT r.groupe INTO g FROM tb_bp_rubrique r WHERE r.code = p_code;
            RETURN g;
        EXCEPTION WHEN NO_DATA_FOUND THEN RETURN NULL;
        END;
        PROCEDURE manque (p_etape IN NUMBER, p_libelle IN VARCHAR2) IS
        BEGIN
            v_res := v_res || CASE WHEN v_res IS NOT NULL THEN '|' END || p_etape || ':' || REPLACE(p_libelle, '|', '/');
        END;
        PROCEDURE bloque (p_etape IN NUMBER, p_libelle IN VARCHAR2) IS
        BEGIN
            manque(p_etape, '!' || p_libelle);
        END;
        FUNCTION est_programmee (p_no NUMBER) RETURN BOOLEAN IS
        BEGIN
            IF activites IS NOT NULL THEN
                FOR k IN 1 .. activites.COUNT LOOP
                    IF activites(k).no_activite = p_no THEN RETURN TRUE; END IF;
                END LOOP;
            END IF;
            RETURN FALSE;
        END;
    BEGIN
        SELECT d.activites, d.parties INTO v_bp_activites, v_bp_parties
          FROM tb_bp_dossier d WHERE d.id_dossier = SELF.id_dossier;

        -- ---------------------------------------------------------- 1. Identification
        IF v_an < 1 THEN
            bloque(1, 'L''exercice ' || exercice || ' précède le premier exercice programmé du projet (' || premier_exercice() || ')');
        END IF;
        IF v_an > v_nbex THEN
            bloque(1, 'Durée du projet dépassée : ' || duree_projet() || ' mois, soit ' || v_nbex || ' exercice(s) à partir de '
                      || premier_exercice() || ' ; l''exercice ' || exercice || ' serait l''année ' || v_an);
        END IF;
        IF type_version = 'INITIALE' THEN
            SELECT COUNT(*) INTO v_nb FROM tb_pr_programmation p
             WHERE p.id_dossier = SELF.id_dossier AND p.exercice = SELF.exercice
               AND p.statut = 'APPROUVEE_DIP' AND p.id_programmation <> SELF.id_programmation;
            IF v_nb > 0 THEN
                bloque(1, 'L''exercice ' || exercice || ' a déjà une programmation validée : une seule programmation par projet et par exercice');
            END IF;
        END IF;
        IF NOT r(resp_nom) OR NOT r(resp_prenom) OR NOT r(resp_titre) OR NOT r(resp_courriel)
           OR (NOT r(resp_tel_bureau) AND NOT r(resp_cellulaire)) THEN
            manque(1, 'Responsable du projet : nom, prénom, titre, courriel et au moins un téléphone');
        END IF;
        IF type_version <> 'INITIALE' AND NOT rempli(motif_version) THEN
            manque(1, CASE type_version WHEN 'AJUSTEMENT' THEN 'Motif de l''ajustement au budget voté'
                                        ELSE 'Motif de la modification (campagne rectificative)' END);
        END IF;

        -- ---------------------------------------------------------- 2. Contexte et objectifs
        IF NOT rempli(contexte) THEN manque(2, 'Mise en contexte : résumé du projet'); END IF;
        IF v_an > 1 AND NOT rempli(progres) THEN manque(2, 'Progrès à ce jour (projet en cours d''exécution)'); END IF;
        IF NOT rempli(objectif_exercice) THEN manque(2, 'Objectif spécifique de l''exercice'); END IF;

        -- ---------------------------------------------------------- 3. Activités et résultats
        IF activites IS NULL OR activites.COUNT = 0 THEN
            manque(3, 'Au moins une activité du document définitif');
        ELSE
            FOR i IN 1 .. activites.COUNT LOOP
                v_nb := 0;
                IF v_bp_activites IS NOT NULL THEN
                    FOR k IN 1 .. v_bp_activites.COUNT LOOP
                        IF v_bp_activites(k).ordre = activites(i).no_activite THEN v_nb := 1; END IF;
                    END LOOP;
                END IF;
                IF v_nb = 0 THEN
                    bloque(3, 'L''activité ' || activites(i).no_activite || ' n''existe pas au document définitif');
                END IF;
                FOR k IN i + 1 .. activites.COUNT LOOP
                    IF activites(k).no_activite = activites(i).no_activite THEN
                        bloque(3, 'L''activité ' || activites(i).no_activite || ' est programmée deux fois');
                    END IF;
                END LOOP;
                IF NOT r(activites(i).description) OR NOT r(activites(i).resultats) OR NOT r(activites(i).indicateur) THEN
                    manque(3, 'Activité ' || activites(i).no_activite || ' : description, résultats attendus et indicateur (IOV)');
                END IF;
                IF NOT r(activites(i).unite) OR NVL(activites(i).quantite, 0) <= 0 OR NVL(activites(i).cout_unitaire, 0) <= 0 THEN
                    manque(3, 'Activité ' || activites(i).no_activite || ' : unité, quantité et coût unitaire');
                END IF;
            END LOOP;
        END IF;
        v_x := cumul_valide();
        IF v_x + v_total > cout_projet() THEN
            bloque(3, 'Coût total du projet dépassé : programmations validées (' || montant(v_x) || ') + cet exercice ('
                      || montant(v_total) || ') = ' || montant(v_x + v_total) || ' HTG > coût total (' || montant(cout_projet()) || ' HTG)');
        END IF;

        -- ---------------------------------------------------------- 4. Chronogramme
        IF activites IS NOT NULL THEN
            FOR i IN 1 .. activites.COUNT LOOP
                IF activites(i).nb_mois() = 0 THEN
                    manque(4, 'Activité ' || activites(i).no_activite || ' : au moins un mois au chronogramme');
                ELSIF activites(i).dernier_mois() > v_md THEN
                    bloque(4, 'Activité ' || activites(i).no_activite || ' : mois au-delà de la fin du projet (' || v_md
                              || ' mois disponibles sur l''exercice)');
                END IF;
            END LOOP;
        END IF;

        -- ---------------------------------------------------------- 5. Calendrier financier
        IF activites IS NOT NULL THEN
            FOR i IN 1 .. activites.COUNT LOOP
                v_x := CASE WHEN activites(i).trimestres IS NULL THEN 0 ELSE activites(i).trimestres.total() END;
                IF v_x <> activites(i).cout() THEN
                    manque(5, 'Activité ' || activites(i).no_activite || ' : calendrier trimestriel (' || montant(v_x)
                              || ') différent du coût de l''activité (' || montant(activites(i).cout()) || ')');
                END IF;
                IF activites(i).trimestres IS NOT NULL THEN
                    FOR t IN 1 .. 4 LOOP
                        IF activites(i).trimestres.trimestre(t) > 0 AND activites(i).trimestre_actif(t) = 0 THEN
                            manque(5, 'Activité ' || activites(i).no_activite || ' : dépense au trimestre ' || t
                                      || ' sans mois d''exécution au chronogramme');
                        END IF;
                    END LOOP;
                END IF;
            END LOOP;
        END IF;

        -- ---------------------------------------------------------- 6. Voies et moyens
        IF moyens IS NULL OR moyens.COUNT = 0 THEN
            manque(6, 'Voies et moyens : au moins une ligne');
        ELSE
            FOR i IN 1 .. moyens.COUNT LOOP
                IF groupe_de(moyens(i).rubrique) IS NULL OR NOT r(moyens(i).detail) OR moyens(i).no_activite IS NULL
                   OR NVL(moyens(i).quantite, 0) <= 0 OR NVL(moyens(i).cout_unitaire, 0) <= 0 THEN
                    manque(6, 'Voies et moyens, ligne ' || i || ' : article budgétaire, détail, activité, quantité et coût unitaire');
                ELSIF moyens(i).repartition IS NULL OR moyens(i).repartition.total() <> moyens(i).total() THEN
                    manque(6, 'Voies et moyens, ligne ' || i || ' : répartition par source ('
                              || montant(CASE WHEN moyens(i).repartition IS NULL THEN 0 ELSE moyens(i).repartition.total() END)
                              || ') différente du total (' || montant(moyens(i).total()) || ')');
                END IF;
                IF moyens(i).no_activite IS NOT NULL AND NOT est_programmee(moyens(i).no_activite) THEN
                    manque(6, 'Voies et moyens, ligne ' || i || ' : l''activité ' || moyens(i).no_activite || ' n''est pas programmée');
                END IF;
            END LOOP;
        END IF;
        IF activites IS NOT NULL THEN
            FOR i IN 1 .. activites.COUNT LOOP
                v_x := 0;
                IF moyens IS NOT NULL THEN
                    FOR k IN 1 .. moyens.COUNT LOOP
                        IF moyens(k).no_activite = activites(i).no_activite THEN v_x := v_x + moyens(k).total(); END IF;
                    END LOOP;
                END IF;
                IF v_x <> activites(i).cout() THEN
                    manque(6, 'Activité ' || activites(i).no_activite || ' : voies et moyens (' || montant(v_x)
                              || ') différents du coût de l''activité (' || montant(activites(i).cout()) || ')');
                END IF;
            END LOOP;
        END IF;

        -- ---------------------------------------------------------- 7. Sources et calendrier des ressources
        FOR g IN (SELECT r.code FROM tb_bp_rubrique r WHERE r.groupe IS NULL ORDER BY r.ordre) LOOP
            FOR c IN (SELECT 'RN' cat FROM dual UNION ALL SELECT 'RE' FROM dual) LOOP
                v_x := 0; v_y := 0;
                IF calendrier IS NOT NULL THEN
                    FOR k IN 1 .. calendrier.COUNT LOOP
                        IF calendrier(k).categorie = c.cat AND calendrier(k).groupe = g.code AND calendrier(k).montants IS NOT NULL THEN
                            v_x := v_x + calendrier(k).montants.total();
                        END IF;
                    END LOOP;
                END IF;
                IF moyens IS NOT NULL THEN
                    FOR k IN 1 .. moyens.COUNT LOOP
                        IF moyens(k).repartition IS NOT NULL AND groupe_de(moyens(k).rubrique) = g.code THEN
                            v_y := v_y + CASE c.cat WHEN 'RN' THEN moyens(k).repartition.total_rn() ELSE moyens(k).repartition.total_re() END;
                        END IF;
                    END LOOP;
                END IF;
                IF v_x <> v_y THEN
                    manque(7, 'Calendrier ' || c.cat || ', rubrique ' || g.code || ' : ' || montant(v_x)
                              || ' différent des voies et moyens (' || montant(v_y) || ')');
                END IF;
            END LOOP;
        END LOOP;
        FOR t IN 1 .. 4 LOOP
            v_x := 0; v_y := 0;
            IF calendrier IS NOT NULL THEN
                FOR k IN 1 .. calendrier.COUNT LOOP
                    IF calendrier(k).montants IS NOT NULL THEN v_x := v_x + calendrier(k).montants.trimestre(t); END IF;
                END LOOP;
            END IF;
            IF activites IS NOT NULL THEN
                FOR k IN 1 .. activites.COUNT LOOP
                    IF activites(k).trimestres IS NOT NULL THEN v_y := v_y + activites(k).trimestres.trimestre(t); END IF;
                END LOOP;
            END IF;
            IF v_x <> v_y THEN
                manque(7, 'Trimestre ' || t || ' : calendrier des ressources (' || montant(v_x)
                          || ') différent du calendrier des activités (' || montant(v_y) || ')');
            END IF;
        END LOOP;
        -- Ajustement au budget voté : chaque source doit égaler le montant voté
        IF type_version = 'AJUSTEMENT' THEN
            v_vote := f_pr_vote_vigueur(id_dossier, exercice);
            IF v_vote IS NULL THEN
                bloque(7, 'Ajustement : aucun montant voté en vigueur pour l''exercice ' || exercice);
            ELSE
                FOR s IN (SELECT 'TP' c, 'Trésor public' l FROM dual UNION ALL SELECT 'AFC', 'AFC' FROM dual
                          UNION ALL SELECT 'FP', 'Fonds propres' FROM dual UNION ALL SELECT 'PC', 'PetroCaribe' FROM dual
                          UNION ALL SELECT 'BI', 'Bilatéral' FROM dual UNION ALL SELECT 'MU', 'Multilatéral' FROM dual
                          UNION ALL SELECT 'PR', 'Privé / ONG' FROM dual) LOOP
                    SELECT v.montants.source(s.c) INTO v_y FROM tb_pr_vote v WHERE v.id_vote = v_vote;
                    v_x := total_source(s.c);
                    IF v_x <> v_y THEN
                        bloque(7, 'Ajustement : ' || s.l || ' programmé ' || montant(v_x) || ' HTG, voté ' || montant(v_y) || ' HTG');
                    END IF;
                END LOOP;
            END IF;
        END IF;

        -- ---------------------------------------------------------- 8. Gestion, suivi, risques
        v_ok := TRUE;
        IF v_bp_parties IS NOT NULL THEN
            FOR k IN 1 .. v_bp_parties.COUNT LOOP
                v_nb := 0;
                IF roles IS NOT NULL THEN
                    FOR i IN 1 .. roles.COUNT LOOP
                        IF roles(i).ordre = v_bp_parties(k).ordre AND r(roles(i).responsabilites) THEN v_nb := 1; END IF;
                    END LOOP;
                END IF;
                IF v_nb = 0 THEN v_ok := FALSE; END IF;
            END LOOP;
        END IF;
        IF NOT v_ok THEN manque(8, 'Rôles et responsabilités de chaque partie prenante'); END IF;
        IF NOT rempli(comite) THEN manque(8, 'Comité de gestion et rapports hiérarchiques'); END IF;
        IF NOT rempli(methodes_suivi) THEN manque(8, 'Méthodes de suivi et de contrôle'); END IF;
        v_nb := 0;
        IF agents IS NOT NULL THEN
            FOR i IN 1 .. agents.COUNT LOOP
                IF r(agents(i).nom) AND r(agents(i).type_agent) THEN v_nb := v_nb + 1; END IF;
            END LOOP;
        END IF;
        IF v_nb = 0 THEN manque(8, 'Au moins un agent de suivi, vérificateur ou comité'); END IF;
        v_ok := risques IS NOT NULL AND risques.COUNT > 0;
        IF v_ok THEN
            FOR i IN 1 .. risques.COUNT LOOP
                IF NOT r(risques(i).description) OR NOT r(risques(i).nature) OR NOT r(risques(i).strategie) THEN v_ok := FALSE; END IF;
            END LOOP;
        END IF;
        IF NOT v_ok THEN manque(8, 'Hypothèses / risques : description, nature et stratégie'); END IF;

        -- ---------------------------------------------------------- 9. Écarts et pièces jointes
        v_x := prevu_annee();
        IF v_total <> v_x AND NOT rempli(justification_ecart) THEN
            manque(9, 'Justification de l''écart avec le document définitif (prévu pour l''année ' || v_an || ' : '
                      || montant(v_x) || ' HTG, programmé : ' || montant(v_total) || ' HTG)');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_annexe a WHERE a.id_programmation = SELF.id_programmation AND a.categorie = 'ORGANIGRAMME';
        IF v_nb = 0 THEN manque(9, 'Pièce jointe : organigramme des rapports hiérarchiques'); END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_annexe a WHERE a.id_programmation = SELF.id_programmation AND a.categorie = 'PPM';
        IF v_nb = 0 THEN manque(9, 'Pièce jointe : plan de passation de marchés de l''exercice'); END IF;
        -- Bilan d'exécution de l'exercice précédent : le bilan annuel validé du module Suivi-évaluation en tient lieu
        IF v_an > 1 THEN
            SELECT COUNT(*) INTO v_nb FROM tb_pr_annexe a WHERE a.id_programmation = SELF.id_programmation AND a.categorie = 'BILAN';
            IF v_nb = 0 AND NVL(f_pr_bilan_suivi(id_dossier, f_pr_exercice_precedent(exercice)), 0) = 0 THEN
                manque(9, 'Bilan d''exécution de l''exercice précédent : bilan annuel validé (Suivi-évaluation) ou pièce jointe');
            END IF;
        END IF;

        RETURN SUBSTR(v_res, 1, 4000);
    END manques;

    MEMBER FUNCTION etape_complete (p_etape IN NUMBER) RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN INSTR('|' || manques(), '|' || p_etape || ':') = 0 THEN 1 ELSE 0 END;
    END etape_complete;

    MEMBER FUNCTION progression RETURN NUMBER IS
        v_m   VARCHAR2(4000) := manques();
        v_tot NUMBER := 0;
    BEGIN
        FOR e IN 1 .. 9 LOOP
            IF INSTR('|' || v_m, '|' || e || ':') = 0 THEN
                v_tot := v_tot + 1;
            END IF;
        END LOOP;
        RETURN ROUND(v_tot * 100 / 9);
    END progression;

    -- Modifiable en brouillon et après une demande de correction (UEP ou MPCE)
    MEMBER FUNCTION est_modifiable RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN statut IN ('BROUILLON', 'COMPLEMENT_UEP', 'COMPLEMENT_DIP') THEN 1 ELSE 0 END;
    END est_modifiable;

END;
/

CREATE OR REPLACE TYPE BODY t_pr_decaissement AS

    MEMBER FUNCTION montant RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN montants IS NULL THEN 0 ELSE montants.total() END;
    END montant;

    -- « 1:libellé|1:!libellé » : lettre de demande ; conformité au budget voté (bloquant)
    MEMBER FUNCTION manques RETURN VARCHAR2 IS
        v_res VARCHAR2(4000);
        v_nb  PLS_INTEGER;
        PROCEDURE manque (p_libelle IN VARCHAR2) IS
        BEGIN
            v_res := v_res || CASE WHEN v_res IS NOT NULL THEN '|' END || '1:' || p_libelle;
        END;
    BEGIN
        SELECT COUNT(*) INTO v_nb FROM tb_pr_annexe a WHERE a.id_decaissement = SELF.id_decaissement AND a.categorie = 'LETTRE';
        IF v_nb = 0 THEN manque('Pièce jointe : lettre de demande signée'); END IF;
        IF f_pr_conforme(id_programmation) = 0 THEN
            manque('!Les montants votés en vigueur ne sont pas égaux aux montants de la programmation validée');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_pr_programmation p
         WHERE p.id_dossier = SELF.id_dossier AND p.exercice = SELF.exercice
           AND p.statut NOT IN ('APPROUVEE_DIP', 'ARCHIVEE', 'REJETEE_UEP');
        IF v_nb > 0 THEN manque('!Une nouvelle version de la programmation est en cours'); END IF;
        IF montant() <= 0 THEN manque('!Montant demandé nul'); END IF;
        RETURN v_res;
    END manques;

    MEMBER FUNCTION est_modifiable RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN statut IN ('BROUILLON', 'COMPLEMENT_UEP', 'COMPLEMENT_DIP') THEN 1 ELSE 0 END;
    END est_modifiable;

END;
/

CREATE OR REPLACE TYPE BODY t_pr_grille AS

    MEMBER FUNCTION anomalie RETURN VARCHAR2 IS
        FUNCTION rempli (p CLOB) RETURN BOOLEAN IS
        BEGIN
            RETURN p IS NOT NULL AND DBMS_LOB.GETLENGTH(p) > 0;
        END;
    BEGIN
        IF reponses IS NULL OR reponses.COUNT = 0 THEN
            RETURN 'La grille ne contient aucun critère.';
        END IF;
        FOR i IN 1 .. reponses.COUNT LOOP
            IF reponses(i).reponse IS NULL THEN
                RETURN 'Répondez par Oui ou Non au critère ' || reponses(i).numero || '.';
            END IF;
            IF reponses(i).reponse = 'NON' AND TRIM(reponses(i).commentaire) IS NULL THEN
                RETURN 'Un commentaire est obligatoire pour le critère ' || reponses(i).numero || ' (réponse Non).';
            END IF;
        END LOOP;
        IF decision IS NULL THEN
            RETURN 'Choisissez la décision : Validée ou À corriger.';
        END IF;
        IF decision = 'A_CORRIGER' AND NOT rempli(recommandations) THEN
            RETURN 'Les recommandations sont obligatoires pour la décision « À corriger ».';
        END IF;
        RETURN NULL;
    END anomalie;

    MEMBER FUNCTION nb_non RETURN NUMBER IS
        v_nb NUMBER := 0;
    BEGIN
        IF reponses IS NOT NULL THEN
            FOR i IN 1 .. reponses.COUNT LOOP
                IF reponses(i).reponse = 'NON' THEN v_nb := v_nb + 1; END IF;
            END LOOP;
        END IF;
        RETURN v_nb;
    END nb_non;

END;
/
