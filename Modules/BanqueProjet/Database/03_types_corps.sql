-- =============================================================================
-- SIIP - Module "Banque de projets"
-- 03_types_corps.sql : corps des types (règles de calcul et de complétude)
-- Les règles de complétude ne sont codées qu'ici (méthode MANQUES) ; l'application
-- les affiche telles quelles et le package les applique à la soumission.
-- =============================================================================

CREATE OR REPLACE TYPE BODY t_bp_montants AS
    MEMBER FUNCTION total RETURN NUMBER IS
    BEGIN
        RETURN NVL(a1, 0) + NVL(a2, 0) + NVL(a3, 0) + NVL(a4, 0) + NVL(a5, 0)
             + NVL(a6, 0) + NVL(a7, 0) + NVL(a8, 0) + NVL(a9, 0) + NVL(a10, 0);
    END;

    MEMBER FUNCTION annee (p_annee IN NUMBER) RETURN NUMBER IS
    BEGIN
        RETURN NVL(CASE p_annee WHEN 1 THEN a1 WHEN 2 THEN a2 WHEN 3 THEN a3 WHEN 4 THEN a4 WHEN 5 THEN a5
                                WHEN 6 THEN a6 WHEN 7 THEN a7 WHEN 8 THEN a8 WHEN 9 THEN a9 WHEN 10 THEN a10 END, 0);
    END;

    MEMBER FUNCTION derniere_annee RETURN NUMBER IS
    BEGIN
        FOR i IN REVERSE 1 .. 10 LOOP
            IF annee(i) <> 0 THEN
                RETURN i;
            END IF;
        END LOOP;
        RETURN 0;
    END;
END;
/

CREATE OR REPLACE TYPE BODY t_bp_population AS
    MEMBER FUNCTION total_directs RETURN NUMBER IS
    BEGIN
        RETURN NVL(garcons_directs, 0) + NVL(filles_directs, 0) + NVL(hommes_directs, 0) + NVL(femmes_directs, 0);
    END;
    MEMBER FUNCTION total_indirects RETURN NUMBER IS
    BEGIN
        RETURN NVL(garcons_indirects, 0) + NVL(filles_indirects, 0) + NVL(hommes_indirects, 0) + NVL(femmes_indirects, 0);
    END;
END;
/

CREATE OR REPLACE TYPE BODY t_bp_dossier AS

    MEMBER FUNCTION cout_activite (p_no IN NUMBER) RETURN NUMBER IS
        v NUMBER := 0;
    BEGIN
        IF couts IS NOT NULL THEN
            FOR i IN 1 .. couts.COUNT LOOP
                IF couts(i).no_activite = p_no AND couts(i).montants IS NOT NULL THEN
                    v := v + couts(i).montants.total();
                END IF;
            END LOOP;
        END IF;
        RETURN v;
    END cout_activite;

    MEMBER FUNCTION cout_total RETURN NUMBER IS
        v NUMBER := 0;
    BEGIN
        IF couts IS NOT NULL THEN
            FOR i IN 1 .. couts.COUNT LOOP
                IF couts(i).montants IS NOT NULL THEN
                    v := v + couts(i).montants.total();
                END IF;
            END LOOP;
        END IF;
        RETURN v;
    END cout_total;

    MEMBER FUNCTION financement_total RETURN NUMBER IS
        v NUMBER := 0;
    BEGIN
        IF sources IS NOT NULL THEN
            FOR i IN 1 .. sources.COUNT LOOP
                IF sources(i).montants IS NOT NULL THEN
                    v := v + sources(i).montants.total();
                END IF;
            END LOOP;
        END IF;
        RETURN v;
    END financement_total;

    MEMBER FUNCTION recurrent_total RETURN NUMBER IS
        v NUMBER := 0;
    BEGIN
        IF recurrents IS NOT NULL THEN
            FOR i IN 1 .. recurrents.COUNT LOOP
                IF recurrents(i).montants IS NOT NULL THEN
                    v := v + recurrents(i).montants.total();
                END IF;
            END LOOP;
        END IF;
        RETURN v;
    END recurrent_total;

    MEMBER FUNCTION nb_annees RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN duree_mois > 0 THEN CEIL(duree_mois / 12) ELSE 0 END;
    END nb_annees;

    MEMBER FUNCTION manques RETURN VARCHAR2 IS
        v_res   VARCHAR2(32767);
        v_nb    PLS_INTEGER;
        v_ok    BOOLEAN;
        v_an    NUMBER;
        v_k     PLS_INTEGER;
        v_annees NUMBER := nb_annees();
        v_par_activite NUMBER := 0;
        v_par_rubrique NUMBER := 0;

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
            RETURN TRIM(TO_CHAR(p, 'FM999G999G999G990', 'NLS_NUMERIC_CHARACTERS='', '''));
        END;
        PROCEDURE manque (p_etape IN NUMBER, p_libelle IN VARCHAR2) IS
        BEGIN
            v_res := v_res || CASE WHEN v_res IS NOT NULL THEN '|' END || p_etape || ':' || p_libelle;
        END;
    BEGIN
        -- ---------------------------------------------------------------- 1. Résumé
        IF id_grand_chantier IS NULL OR id_programme_psdh IS NULL OR id_sous_programme_psdh IS NULL THEN
            manque(1, '1.2 Lien au PSDH (grand chantier, programme, sous-programme)');
        END IF;
        IF cible_prioritaire IS NULL THEN manque(1, '1.2 Cible prioritaire du gouvernement'); END IF;
        IF id_programme_budg IS NULL OR id_sous_programme_budg IS NULL THEN
            manque(1, '1.3 Programme et sous-programme budgétaires');
        END IF;
        IF NOT rempli(historique)       THEN manque(1, '1.4 Historique'); END IF;
        IF NOT rempli(justification)    THEN manque(1, '1.5 Justification et contexte'); END IF;
        IF NOT rempli(objectif_general) THEN manque(1, '1.6 Objectif général'); END IF;

        v_nb := 0;
        IF objectifs IS NOT NULL THEN
            FOR i IN 1 .. objectifs.COUNT LOOP
                IF r(objectifs(i).texte) THEN v_nb := v_nb + 1; END IF;
            END LOOP;
        END IF;
        IF v_nb = 0 THEN manque(1, '1.7 Au moins un objectif spécifique'); END IF;

        v_ok := effets IS NOT NULL AND effets.COUNT > 0;
        IF v_ok THEN
            FOR i IN 1 .. effets.COUNT LOOP
                IF NOT r(effets(i).effet) OR NOT r(effets(i).indicateur) THEN v_ok := FALSE; END IF;
            END LOOP;
        END IF;
        IF NOT v_ok THEN manque(1, '1.8 Chaque effet attendu a son indicateur de résultat'); END IF;

        v_nb := 0;
        IF extrants IS NOT NULL THEN
            FOR i IN 1 .. extrants.COUNT LOOP
                IF r(extrants(i).extrant) AND r(extrants(i).indicateur) THEN v_nb := v_nb + 1; END IF;
            END LOOP;
        END IF;
        IF v_nb = 0 THEN manque(1, '1.9 Au moins un extrant avec son indicateur'); END IF;

        IF population IS NULL OR population.total_directs() = 0 THEN
            manque(1, '1.10 Population visée (bénéficiaires directs)');
        END IF;
        IF echelon IS NULL THEN manque(1, '1.11 Échelon territorial'); END IF;

        v_nb := 0;
        IF sites IS NOT NULL THEN
            FOR i IN 1 .. sites.COUNT LOOP
                IF sites(i).id_departement IS NOT NULL AND sites(i).id_commune IS NOT NULL THEN v_nb := v_nb + 1; END IF;
            END LOOP;
        END IF;
        IF type_localisation IS NULL OR (type_localisation = 'GEO' AND v_nb = 0) THEN
            manque(1, '1.12 Localisation (département et commune)');
        END IF;
        IF duree_mois IS NULL THEN manque(1, '1.13 Durée d''exécution (mois)'); END IF;
        IF emplois IS NULL OR emplois.COUNT = 0 THEN manque(1, '1.15 Emplois créés'); END IF;
        IF NOT rempli(benefices_indirects) THEN manque(1, '1.15 Bénéfices indirects'); END IF;
        IF NOT rempli(genre) THEN manque(1, '1.16 Prise en compte du genre'); END IF;

        -- ---------------------------------------------------------------- 2. Activités
        IF activites IS NULL OR activites.COUNT = 0 THEN
            manque(2, '3.1 Au moins une activité');
        ELSE
            v_ok := TRUE;
            FOR i IN 1 .. activites.COUNT LOOP
                IF NOT r(activites(i).titre) OR NOT r(activites(i).description) OR NOT r(activites(i).resultats) THEN
                    v_ok := FALSE;
                END IF;
            END LOOP;
            IF NOT v_ok THEN manque(2, '3.1 Titre, description et résultats de chaque activité'); END IF;

            v_ok := TRUE;
            FOR i IN 1 .. activites.COUNT LOOP
                IF REGEXP_SUBSTR(activites(i).annees, '[0-9]+') IS NULL THEN v_ok := FALSE; END IF;
            END LOOP;
            IF NOT v_ok THEN manque(2, '3.2 Chaque activité est placée dans le chronogramme'); END IF;

            IF v_annees > 0 THEN
                v_ok := TRUE;
                FOR i IN 1 .. activites.COUNT LOOP
                    v_k := 1;
                    LOOP
                        v_an := TO_NUMBER(REGEXP_SUBSTR(activites(i).annees, '[0-9]+', 1, v_k));
                        EXIT WHEN v_an IS NULL;
                        IF v_an > v_annees THEN v_ok := FALSE; END IF;
                        v_k := v_k + 1;
                    END LOOP;
                END LOOP;
                IF NOT v_ok THEN manque(2, '3.2 Chronogramme compris dans la durée du projet'); END IF;
            END IF;
        END IF;

        -- ---------------------------------------------------------------- 3. Finances
        v_ok := activites IS NOT NULL AND activites.COUNT > 0;
        IF v_ok THEN
            FOR i IN 1 .. activites.COUNT LOOP
                IF cout_activite(activites(i).ordre) <= 0 THEN v_ok := FALSE; END IF;
            END LOOP;
        END IF;
        IF NOT v_ok THEN manque(3, '4.1 Coût par rubrique de chaque activité'); END IF;

        v_ok := TRUE;
        IF couts IS NOT NULL THEN
            FOR i IN 1 .. couts.COUNT LOOP
                IF couts(i).rubrique IS NULL THEN v_ok := FALSE; END IF;
                IF v_annees > 0 AND couts(i).montants IS NOT NULL AND couts(i).montants.derniere_annee() > v_annees THEN
                    manque(3, '4.1 Dépenses prévues au-delà de la durée du projet');
                    EXIT;
                END IF;
            END LOOP;
        END IF;
        IF NOT v_ok THEN manque(3, '4.1 Rubrique de chaque ligne de coût'); END IF;

        -- Coût total par activité = coût total par rubrique = coût total d'exécution
        IF activites IS NOT NULL THEN
            FOR i IN 1 .. activites.COUNT LOOP
                v_par_activite := v_par_activite + cout_activite(activites(i).ordre);
            END LOOP;
        END IF;
        IF couts IS NOT NULL THEN
            FOR i IN 1 .. couts.COUNT LOOP
                IF couts(i).rubrique IS NOT NULL AND couts(i).montants IS NOT NULL THEN
                    SELECT COUNT(*) INTO v_nb FROM tb_bp_rubrique r WHERE r.code = couts(i).rubrique AND r.groupe IS NOT NULL;
                    IF v_nb > 0 THEN v_par_rubrique := v_par_rubrique + couts(i).montants.total(); END IF;
                END IF;
            END LOOP;
        END IF;
        IF cout_total() <= 0 OR v_par_activite <> cout_total() OR v_par_rubrique <> cout_total() THEN
            manque(3, '4.2 Coût total par activité (' || montant(v_par_activite) || ') = coût total par rubrique ('
                      || montant(v_par_rubrique) || ') = coût total (' || montant(cout_total()) || ')');
        END IF;

        IF cout_total() <= 0 OR financement_total() <> cout_total() THEN
            manque(3, '4.4 Total des sources de financement (' || montant(financement_total()) || ') égal au coût total (' || montant(cout_total()) || ')');
        END IF;
        v_ok := TRUE;
        IF sources IS NOT NULL THEN
            FOR i IN 1 .. sources.COUNT LOOP
                IF sources(i).source_fin IS NULL OR sources(i).type_financement IS NULL THEN v_ok := FALSE; END IF;
            END LOOP;
        END IF;
        IF NOT v_ok THEN manque(3, '4.4 Source et type de chaque financement'); END IF;
        IF recurrent_total() <= 0 AND NVL(aucun_recurrent, 0) = 0 THEN
            manque(3, '4.3 Coûts récurrents (ou « aucun coût récurrent »)');
        END IF;

        -- ---------------------------------------------------------------- 4. Gestion et suivi
        DECLARE
            v_tutelle   BOOLEAN := FALSE;
            v_execution BOOLEAN := FALSE;
            v_contacts  BOOLEAN := TRUE;
        BEGIN
            IF parties IS NOT NULL THEN
                FOR i IN 1 .. parties.COUNT LOOP
                    IF parties(i).role_partie = 'TUTELLE'   AND r(parties(i).nom) THEN v_tutelle := TRUE; END IF;
                    IF parties(i).role_partie = 'EXECUTION' AND r(parties(i).nom) THEN v_execution := TRUE; END IF;
                    IF NOT r(parties(i).contact_nom) OR (NOT r(parties(i).telephone) AND NOT r(parties(i).courriel)) THEN
                        v_contacts := FALSE;
                    END IF;
                END LOOP;
            END IF;
            IF NOT (v_tutelle AND v_execution) THEN manque(4, '5.1 Ministère de tutelle et entité d''exécution'); END IF;
            IF NOT v_contacts THEN manque(4, '5.1 Contact (nom et téléphone ou courriel) de chaque partie prenante'); END IF;
        END;
        IF NOT rempli(structure_execution)   THEN manque(4, '5.2 Structure organisationnelle d''exécution'); END IF;
        IF NOT rempli(structure_post_projet) THEN manque(4, '5.3 Structure organisationnelle post-projet'); END IF;
        v_nb := 0;
        IF cadre IS NOT NULL THEN
            FOR i IN 1 .. cadre.COUNT LOOP
                IF cadre(i).niveau IN ('OG', 'OS', 'EX', 'IN') AND r(cadre(i).indicateurs) AND r(cadre(i).moyens_verification) THEN
                    v_nb := v_nb + 1;
                END IF;
            END LOOP;
        END IF;
        IF v_nb < 4 THEN manque(4, '5.4 Cadre logique : indicateurs et moyens de vérification des 4 niveaux'); END IF;

        -- ---------------------------------------------------------------- 5. Aspects légaux
        IF accords_prealables IS NULL THEN manque(5, '6.1 Accords légaux préalables (oui / non)'); END IF;
        IF NOT rempli(lois_decrets)       THEN manque(5, '6.1 Lois et décrets'); END IF;
        IF NOT rempli(aspects_juridiques) THEN manque(5, '6.2 Aspects juridiques'); END IF;
        IF (marches IS NULL OR marches.COUNT = 0) AND NVL(aucun_marche, 0) = 0 THEN
            manque(5, '6.3 Plan d''appel d''offres (ou « aucun marché »)');
        END IF;

        -- ---------------------------------------------------------------- 6. Conclusion
        IF NOT rempli(conclusion_rappel) THEN manque(6, 'Rappel des grandes lignes du projet'); END IF;
        IF NOT rempli(conclusion_motifs) THEN manque(6, 'Motifs d''inscription au PIP'); END IF;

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
        FOR e IN 1 .. 6 LOOP
            IF INSTR('|' || v_m, '|' || e || ':') = 0 THEN
                v_tot := v_tot + 1;
            END IF;
        END LOOP;
        RETURN ROUND(v_tot * 100 / 6);
    END progression;

    -- Modifiable en brouillon et après une demande de correction (UEP ou MPCE)
    MEMBER FUNCTION est_modifiable RETURN NUMBER IS
    BEGIN
        RETURN CASE WHEN statut IN ('BROUILLON', 'COMPLEMENT_UEP', 'COMPLEMENT_DIP') THEN 1 ELSE 0 END;
    END est_modifiable;

END;
/

CREATE OR REPLACE TYPE BODY t_bp_grille AS

    MEMBER FUNCTION anomalie RETURN VARCHAR2 IS
        FUNCTION rempli (p CLOB) RETURN BOOLEAN IS
        BEGIN
            RETURN p IS NOT NULL AND DBMS_LOB.GETLENGTH(p) > 0;
        END;
    BEGIN
        IF reponses IS NULL OR reponses.COUNT = 0 THEN
            RETURN 'La grille ne contient aucune question.';
        END IF;
        FOR i IN 1 .. reponses.COUNT LOOP
            IF reponses(i).reponse IS NULL THEN
                RETURN 'Répondez par Oui ou Non à la question ' || reponses(i).numero || '.';
            END IF;
            IF reponses(i).reponse = 'NON' AND TRIM(reponses(i).commentaire) IS NULL THEN
                RETURN 'Un commentaire est obligatoire pour la question ' || reponses(i).numero || ' (réponse Non).';
            END IF;
        END LOOP;
        IF decision IS NULL THEN
            RETURN 'Choisissez le résultat de l''analyse.';
        END IF;
        IF decision IN ('A_REVISER', 'REJETE') AND NOT rempli(recommandations) THEN
            RETURN 'Les recommandations sont obligatoires lorsque le dossier doit être révisé ou est rejeté.';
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
