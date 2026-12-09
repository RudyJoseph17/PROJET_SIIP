-- =============================================================================
-- SIIP - Module "Banque de projets"
-- 05_package.sql : PKG_BP_DOSSIER, seul point d'écriture du dossier de projet
--
-- Circuit (identique au module Identification projet) :
--   BROUILLON --SOUMETTRE (100 %)--> SOUMISE_UEP --UEP_APPROUVER--> TRANSMISE_DIP
--   SOUMISE_UEP --UEP_COMPLEMENT--> COMPLEMENT_UEP --SOUMETTRE--> SOUMISE_UEP
--   SOUMISE_UEP --UEP_REJETER--> REJETEE_UEP
--   TRANSMISE_DIP : une GRILLE D'ANALYSE est générée (Analyste -> Chef de Service -> Directeur) ;
--   l'approbation du Directeur applique le résultat :
--     ACCEPTE -> APPROUVEE_DIP (inscription à la Banque de projets, DATE_INSCRIPTION)
--     A_REVISER -> COMPLEMENT_DIP --SOUMETTRE--> TRANSMISE_DIP (nouvelle grille)
--     REJETE -> REJETEE_DIP
--
-- Erreurs métier (affichées telles quelles à l'utilisateur) :
--   20001 dossier introuvable          20002 dossier non modifiable
--   20003 dossier incomplet            20004 action impossible dans ce statut
--   20005 commentaire obligatoire      20006 trop d'annexes
--   20007 élément introuvable          20008 suppression impossible
--   20009 action inconnue              20010 fichier refusé
--   20011 grille incomplète            20013 grille introuvable / non modifiable
--   20014 réponse invalide             20016 projet non éligible
--   20017 données invalides            20018 référentiel invalide
-- =============================================================================

CREATE OR REPLACE PACKAGE pkg_bp_dossier AS

    c_max_annexes     CONSTANT PLS_INTEGER := 20;
    c_taille_max_octs CONSTANT PLS_INTEGER := 20 * 1024 * 1024;  -- 20 Mo

    PROCEDURE creer_dossier (
        p_id_fiche      IN  NUMBER,
        p_promoteur_id  IN  VARCHAR2,
        p_promoteur_nom IN  VARCHAR2,
        p_ministere     IN  VARCHAR2,
        p_id_dossier    OUT NUMBER);

    -- Enregistre le dossier. Les parties répétables (objectifs, effets, activités, coûts…)
    -- sont transmises en JSON dans P_COLLECTIONS et remplacent les précédentes.
    PROCEDURE maj_dossier (
        p_id_dossier             IN NUMBER,
        p_id_grand_chantier      IN NUMBER,
        p_id_programme_psdh      IN NUMBER,
        p_id_sous_programme_psdh IN NUMBER,
        p_cible_prioritaire      IN VARCHAR2,
        p_id_programme_budg      IN NUMBER,
        p_id_sous_programme_budg IN NUMBER,
        p_historique             IN CLOB,
        p_justification          IN CLOB,
        p_objectif_general       IN CLOB,
        p_population_description IN CLOB,
        p_groupes_vulnerables    IN CLOB,
        p_echelon                IN VARCHAR2,
        p_type_localisation      IN VARCHAR2,
        p_gps                    IN VARCHAR2,
        p_duree_mois             IN NUMBER,
        p_biens_services_locaux  IN CLOB,
        p_benefices_indirects    IN CLOB,
        p_genre                  IN CLOB,
        p_aucun_recurrent        IN NUMBER,
        p_structure_execution    IN CLOB,
        p_structure_post_projet  IN CLOB,
        p_accords_prealables     IN VARCHAR2,
        p_lois_decrets           IN CLOB,
        p_aspects_juridiques     IN CLOB,
        p_aucun_marche           IN NUMBER,
        p_conclusion_rappel      IN CLOB,
        p_conclusion_motifs      IN CLOB,
        p_collections            IN CLOB);

    PROCEDURE ajouter_annexe (
        p_id_dossier  IN  NUMBER,
        p_categorie   IN  VARCHAR2,
        p_nom_fichier IN  VARCHAR2,
        p_type_mime   IN  VARCHAR2,
        p_contenu     IN  BLOB,
        p_description IN  VARCHAR2,
        p_ajoute_par  IN  VARCHAR2,
        p_id_annexe   OUT NUMBER);

    PROCEDURE supprimer_annexe (p_id_dossier IN NUMBER, p_id_annexe IN NUMBER);

    -- Actions du promoteur et de l'UEP ; la décision du MPCE passe par la grille
    PROCEDURE changer_statut (
        p_id_dossier  IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2);

    PROCEDURE supprimer_dossier (p_id_dossier IN NUMBER);

    -- Grille d'analyse
    PROCEDURE maj_grille (
        p_id_grille                IN NUMBER,
        p_commentaires_description IN CLOB,
        p_commentaires_generaux    IN CLOB,
        p_decision              IN VARCHAR2,
        p_recommandations       IN CLOB);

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

END pkg_bp_dossier;
/

CREATE OR REPLACE PACKAGE BODY pkg_bp_dossier AS

    -- =========================================================================
    -- Utilitaires
    -- =========================================================================
    FUNCTION charger (p_id_dossier IN NUMBER) RETURN t_bp_dossier IS
        v t_bp_dossier;
    BEGIN
        SELECT VALUE(d) INTO v FROM tb_bp_dossier d WHERE d.id_dossier = p_id_dossier FOR UPDATE;
        RETURN v;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20001, 'Dossier de projet introuvable.');
    END charger;

    FUNCTION charger_grille (p_id_grille IN NUMBER) RETURN t_bp_grille IS
        v t_bp_grille;
    BEGIN
        SELECT VALUE(g) INTO v FROM tb_bp_grille g WHERE g.id_grille = p_id_grille FOR UPDATE;
        RETURN v;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20013, 'Grille d''analyse introuvable.');
    END charger_grille;

    PROCEDURE verifier_modifiable (p_id_dossier IN NUMBER) IS
        v t_bp_dossier := charger(p_id_dossier);
    BEGIN
        IF v.est_modifiable() = 0 THEN
            RAISE_APPLICATION_ERROR(-20002,
                'Le dossier ' || v.code_dossier || ' n''est pas modifiable dans son statut actuel.');
        END IF;
    END verifier_modifiable;

    PROCEDURE toucher (p_id_dossier IN NUMBER) IS
    BEGIN
        UPDATE tb_bp_dossier d SET d.date_modification = SYSDATE WHERE d.id_dossier = p_id_dossier;
    END toucher;

    PROCEDURE journaliser (
        p_id_dossier IN NUMBER, p_action IN VARCHAR2, p_ancien IN VARCHAR2, p_nouveau IN VARCHAR2,
        p_commentaire IN VARCHAR2, p_acteur_id IN VARCHAR2, p_acteur_nom IN VARCHAR2)
    IS
    BEGIN
        INSERT INTO tb_bp_historique
        VALUES (t_bp_historique(seq_bp_historique.NEXTVAL, p_id_dossier, p_action, p_ancien, p_nouveau,
                                SUBSTR(p_commentaire, 1, 4000), p_acteur_id, p_acteur_nom, SYSDATE));
    END journaliser;

    -- Valeur d'une liste fermée (p_liste = 'A,B,C') ; NULL accepté
    PROCEDURE verifier_valeur (p_valeur IN VARCHAR2, p_liste IN VARCHAR2, p_champ IN VARCHAR2) IS
    BEGIN
        IF p_valeur IS NOT NULL AND INSTR(',' || p_liste || ',', ',' || p_valeur || ',') = 0 THEN
            RAISE_APPLICATION_ERROR(-20017, 'Valeur non valide pour « ' || p_champ || ' » : ' || p_valeur || '.');
        END IF;
    END verifier_valeur;

    -- Élément actif d'un référentiel, du bon niveau et rattaché au bon parent
    PROCEDURE verifier_ref (
        p_id IN NUMBER, p_domaine IN VARCHAR2, p_niveau IN VARCHAR2, p_parent IN NUMBER, p_champ IN VARCHAR2)
    IS
        v_nb PLS_INTEGER;
    BEGIN
        IF p_id IS NULL THEN
            RETURN;
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_bp_referentiel r
         WHERE r.id_referentiel = p_id AND r.domaine = p_domaine AND r.niveau = p_niveau
           AND (p_parent IS NULL OR r.id_parent = p_parent);
        IF v_nb = 0 THEN
            RAISE_APPLICATION_ERROR(-20018, '« ' || p_champ || ' » : choix non valide. Vérifiez le niveau supérieur.');
        END IF;
    END verifier_ref;

    -- Lieu d'un site : du bon niveau, rattaché au niveau supérieur et actif. Un lieu archivé
    -- (référentiel Administration > Localisation) n'est accepté que s'il figurait déjà, avec le
    -- même niveau supérieur, dans un site enregistré du dossier (p_id_dossier).
    PROCEDURE verifier_lieu (p_id IN NUMBER, p_niveau IN VARCHAR2, p_parent IN NUMBER,
                             p_id_dossier IN NUMBER DEFAULT NULL) IS
        v_actif tb_ip_lieu.actif%TYPE;
        v_nb    PLS_INTEGER;
    BEGIN
        IF p_id IS NULL THEN
            RETURN;
        END IF;
        IF p_id_dossier IS NOT NULL THEN
            SELECT COUNT(*) INTO v_nb
              FROM tb_bp_dossier d, TABLE(d.sites) s
             WHERE d.id_dossier = p_id_dossier
               AND CASE p_niveau
                       WHEN 'DEPARTEMENT'    THEN CASE WHEN s.id_departement = p_id THEN 1 END
                       WHEN 'ARRONDISSEMENT' THEN CASE WHEN s.id_arrondissement = p_id AND s.id_departement = p_parent THEN 1 END
                       WHEN 'COMMUNE'        THEN CASE WHEN s.id_commune = p_id AND s.id_arrondissement = p_parent THEN 1 END
                       WHEN 'SECTION'        THEN CASE WHEN s.id_section = p_id AND s.id_commune = p_parent THEN 1 END
                   END = 1;
            IF v_nb > 0 THEN
                RETURN;   -- valeur déjà enregistrée : conservée même si le lieu a été archivé ou déplacé
            END IF;
        END IF;
        SELECT NVL(l.actif, 1) INTO v_actif FROM tb_ip_lieu l
         WHERE l.id_lieu = p_id AND l.niveau = p_niveau AND (p_parent IS NULL OR l.id_parent = p_parent);
        IF v_actif = 0 THEN
            RAISE_APPLICATION_ERROR(-20017, 'Localisation : un lieu choisi est archivé et ne peut plus être sélectionné. Choisissez un lieu actif.');
        END IF;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20017, 'Localisation non valide : vérifiez le département, l''arrondissement, la commune et la section.');
    END verifier_lieu;


    -- =========================================================================
    -- Création
    -- =========================================================================
    PROCEDURE creer_dossier (
        p_id_fiche      IN  NUMBER,
        p_promoteur_id  IN  VARCHAR2,
        p_promoteur_nom IN  VARCHAR2,
        p_ministere     IN  VARCHAR2,
        p_id_dossier    OUT NUMBER)
    IS
        v_fiche t_ip_fiche;
        v_nb    PLS_INTEGER;
        v_sites t_bp_site_tab := t_bp_site_tab();
        v_code  VARCHAR2(20);
        v_loc   VARCHAR2(10);
    BEGIN
        BEGIN
            SELECT VALUE(f) INTO v_fiche FROM tb_ip_fiche f WHERE f.id_fiche = p_id_fiche;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                RAISE_APPLICATION_ERROR(-20016, 'Projet introuvable.');
        END;
        IF v_fiche.promoteur_id <> p_promoteur_id THEN
            RAISE_APPLICATION_ERROR(-20016, 'Seul le promoteur du projet peut ouvrir son dossier.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_ip_etude e
         WHERE e.id_fiche = p_id_fiche AND e.phase = 'ETUDES_PROJET' AND e.statut = 'APPROUVEE_DIP';
        IF v_nb = 0 THEN
            RAISE_APPLICATION_ERROR(-20016, 'Les études de projet de ce projet ne sont pas encore validées par le MPCE.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_bp_dossier d WHERE d.id_fiche = p_id_fiche;
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20016, 'Un dossier existe déjà pour ce projet.');
        END IF;

        -- Site repris de la fiche d'identification
        IF v_fiche.localisation IS NOT NULL AND v_fiche.localisation.id_departement IS NOT NULL THEN
            v_sites.EXTEND;
            v_sites(1) := t_bp_site(1, v_fiche.localisation.id_departement, v_fiche.localisation.id_arrondissement,
                                    v_fiche.localisation.id_commune, v_fiche.localisation.id_section,
                                    v_fiche.localisation.localite);
        END IF;

        v_loc := CASE WHEN v_sites.COUNT > 0 THEN 'GEO' END;
        p_id_dossier := seq_bp_dossier.NEXTVAL;
        v_code := 'DP-' || TO_CHAR(SYSDATE, 'YYYY') || '-' || LPAD(p_id_dossier, 4, '0');

        INSERT INTO tb_bp_dossier VALUES (t_bp_dossier(
            p_id_dossier, v_code, p_id_fiche, 'BROUILLON',
            p_promoteur_id, p_promoteur_nom, NVL(p_ministere, v_fiche.ministere),
            NULL, NULL, NULL, NULL, NULL, NULL,               -- PSDH, cible, budget
            NULL, NULL, v_fiche.objectif_general,             -- historique, justification, objectif
            t_bp_objectif_tab(), t_bp_effet_tab(), t_bp_extrant_tab(),
            t_bp_population(0, 0, 0, 0, 0, 0, 0, 0), NULL, NULL,
            NULL, v_loc, NULL, v_sites, NULL,
            t_bp_emploi_tab(), NULL, NULL, NULL,
            t_bp_activite_tab(), t_bp_cout_tab(), t_bp_recurrent_tab(), 0, t_bp_phase_tab(), t_bp_source_tab(),
            t_bp_partie_tab(), NULL, NULL,
            t_bp_cadre_tab(t_bp_cadre('OG', NULL, NULL, NULL), t_bp_cadre('OS', NULL, NULL, NULL),
                           t_bp_cadre('EX', NULL, NULL, NULL), t_bp_cadre('IN', NULL, NULL, NULL)),
            NULL, NULL, NULL, t_bp_marche_tab(), 0, NULL, NULL,
            SYSDATE, SYSDATE, NULL, NULL));

        journaliser(p_id_dossier, 'CREATION', NULL, 'BROUILLON',
                    'Dossier ouvert pour le projet ' || v_fiche.code_fiche || '.', p_promoteur_id, p_promoteur_nom);
    END creer_dossier;

    -- =========================================================================
    -- Enregistrement
    -- =========================================================================
    PROCEDURE maj_dossier (
        p_id_dossier             IN NUMBER,
        p_id_grand_chantier      IN NUMBER,
        p_id_programme_psdh      IN NUMBER,
        p_id_sous_programme_psdh IN NUMBER,
        p_cible_prioritaire      IN VARCHAR2,
        p_id_programme_budg      IN NUMBER,
        p_id_sous_programme_budg IN NUMBER,
        p_historique             IN CLOB,
        p_justification          IN CLOB,
        p_objectif_general       IN CLOB,
        p_population_description IN CLOB,
        p_groupes_vulnerables    IN CLOB,
        p_echelon                IN VARCHAR2,
        p_type_localisation      IN VARCHAR2,
        p_gps                    IN VARCHAR2,
        p_duree_mois             IN NUMBER,
        p_biens_services_locaux  IN CLOB,
        p_benefices_indirects    IN CLOB,
        p_genre                  IN CLOB,
        p_aucun_recurrent        IN NUMBER,
        p_structure_execution    IN CLOB,
        p_structure_post_projet  IN CLOB,
        p_accords_prealables     IN VARCHAR2,
        p_lois_decrets           IN CLOB,
        p_aspects_juridiques     IN CLOB,
        p_aucun_marche           IN NUMBER,
        p_conclusion_rappel      IN CLOB,
        p_conclusion_motifs      IN CLOB,
        p_collections            IN CLOB)
    IS
        v_json       CLOB := NVL(p_collections, '{}');
        v_objectifs  t_bp_objectif_tab;
        v_effets     t_bp_effet_tab;
        v_extrants   t_bp_extrant_tab;
        v_population t_bp_population;
        v_sites      t_bp_site_tab;
        v_emplois    t_bp_emploi_tab;
        v_activites  t_bp_activite_tab;
        v_couts      t_bp_cout_tab;
        v_recurrents t_bp_recurrent_tab;
        v_phases     t_bp_phase_tab;
        v_sources    t_bp_source_tab;
        v_parties    t_bp_partie_tab;
        v_cadre      t_bp_cadre_tab;
        v_marches    t_bp_marche_tab;
        v_ministere  VARCHAR2(200);
        v_nb         PLS_INTEGER;
    BEGIN
        verifier_modifiable(p_id_dossier);
        SELECT d.ministere INTO v_ministere FROM tb_bp_dossier d WHERE d.id_dossier = p_id_dossier;

        -- Valeurs simples
        verifier_valeur(p_cible_prioritaire, 'OUI,NON', 'Cible prioritaire');
        verifier_valeur(p_accords_prealables, 'OUI,NON', 'Accords légaux préalables');
        verifier_valeur(p_type_localisation, 'GEO,INTANGIBLE', 'Type de localisation');
        verifier_valeur(p_echelon, 'NATIONAL,INTER_DEPARTEMENTAL,DEPARTEMENTAL,ARRONDISSEMENT,INTER_COMMUNAL,COMMUNAL,SECTION_COMMUNALE',
                        'Échelon territorial');
        IF p_duree_mois IS NOT NULL AND (p_duree_mois < 1 OR p_duree_mois > 120 OR p_duree_mois <> TRUNC(p_duree_mois)) THEN
            RAISE_APPLICATION_ERROR(-20017, 'La durée doit être un nombre entier de mois entre 1 et 120 (10 ans).');
        END IF;

        -- Référentiels : chaque niveau doit être rattaché au niveau supérieur choisi
        IF (p_id_programme_psdh IS NOT NULL AND p_id_grand_chantier IS NULL)
           OR (p_id_sous_programme_psdh IS NOT NULL AND p_id_programme_psdh IS NULL)
           OR (p_id_sous_programme_budg IS NOT NULL AND p_id_programme_budg IS NULL) THEN
            RAISE_APPLICATION_ERROR(-20018, 'Choisissez d''abord le niveau supérieur (PSDH ou programme budgétaire).');
        END IF;
        verifier_ref(p_id_grand_chantier, 'PSDH', 'GRAND_CHANTIER', NULL, 'Grand chantier');
        verifier_ref(p_id_programme_psdh, 'PSDH', 'PROGRAMME', p_id_grand_chantier, 'Programme du PSDH');
        verifier_ref(p_id_sous_programme_psdh, 'PSDH', 'SOUS_PROGRAMME', p_id_programme_psdh, 'Sous-programme du PSDH');
        verifier_ref(p_id_programme_budg, 'BUDGET', 'PROGRAMME', NULL, 'Programme budgétaire');
        verifier_ref(p_id_sous_programme_budg, 'BUDGET', 'SOUS_PROGRAMME', p_id_programme_budg, 'Sous-programme budgétaire');

        -- Parties répétables (JSON)
        BEGIN
            SELECT t_bp_objectif(j.rn, j.texte) BULK COLLECT INTO v_objectifs
              FROM JSON_TABLE(v_json, '$.objectifs[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, texte VARCHAR2(4000) PATH '$.texte')) j;

            SELECT t_bp_effet(j.rn, j.effet, j.indicateur) BULK COLLECT INTO v_effets
              FROM JSON_TABLE(v_json, '$.effets[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, effet VARCHAR2(4000) PATH '$.effet', indicateur VARCHAR2(4000) PATH '$.indicateur')) j;

            SELECT t_bp_extrant(j.rn, j.extrant, j.indicateur, j.unite, j.cible) BULK COLLECT INTO v_extrants
              FROM JSON_TABLE(v_json, '$.extrants[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, extrant VARCHAR2(1000) PATH '$.extrant', indicateur VARCHAR2(1000) PATH '$.indicateur',
                       unite VARCHAR2(100) PATH '$.unite', cible VARCHAR2(100) PATH '$.cible')) j;

            BEGIN
                SELECT t_bp_population(NVL(j.gd, 0), NVL(j.gi, 0), NVL(j.fd, 0), NVL(j.fi, 0),
                                       NVL(j.hd, 0), NVL(j.hi, 0), NVL(j.femd, 0), NVL(j.femi, 0))
                  INTO v_population
                  FROM JSON_TABLE(v_json, '$.population' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                           gd NUMBER(10) PATH '$.garconsDirects', gi NUMBER(10) PATH '$.garconsIndirects',
                           fd NUMBER(10) PATH '$.fillesDirects',  fi NUMBER(10) PATH '$.fillesIndirects',
                           hd NUMBER(10) PATH '$.hommesDirects',  hi NUMBER(10) PATH '$.hommesIndirects',
                           femd NUMBER(10) PATH '$.femmesDirects', femi NUMBER(10) PATH '$.femmesIndirects')) j;
            EXCEPTION
                WHEN NO_DATA_FOUND THEN   -- "population" absente
                    v_population := t_bp_population(0, 0, 0, 0, 0, 0, 0, 0);
            END;

            SELECT t_bp_site(j.rn, j.dep, j.arr, j.com, j.sec, j.loc) BULK COLLECT INTO v_sites
              FROM JSON_TABLE(v_json, '$.sites[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, dep NUMBER(6) PATH '$.idDepartement', arr NUMBER(6) PATH '$.idArrondissement',
                       com NUMBER(6) PATH '$.idCommune', sec NUMBER(6) PATH '$.idSection', loc VARCHAR2(200) PATH '$.localite')) j;

            SELECT t_bp_emploi(j.rn, j.t, j.d, j.p, j.h, j.f, j.l) BULK COLLECT INTO v_emplois
              FROM JSON_TABLE(v_json, '$.emplois[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, t VARCHAR2(200) PATH '$.typeEmploi', d VARCHAR2(1000) PATH '$.description',
                       p VARCHAR2(12) PATH '$.periode', h NUMBER(8) PATH '$.hommes', f NUMBER(8) PATH '$.femmes',
                       l VARCHAR2(200) PATH '$.localisation')) j;

            SELECT t_bp_activite(j.rn, j.titre, j.description, j.resultats, j.unite, j.quantite, j.cu, j.annees)
              BULK COLLECT INTO v_activites
              FROM JSON_TABLE(v_json, '$.activites[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, titre VARCHAR2(500) PATH '$.titre', description VARCHAR2(4000) PATH '$.description',
                       resultats VARCHAR2(4000) PATH '$.resultats', unite VARCHAR2(100) PATH '$.unite',
                       quantite NUMBER(15,2) PATH '$.quantite', cu NUMBER(15,2) PATH '$.coutUnitaire',
                       annees VARCHAR2(100) FORMAT JSON PATH '$.annees')) j;

            SELECT t_bp_cout(j.na, j.rn, j.rubrique, t_bp_montants(j.a1, j.a2, j.a3, j.a4, j.a5, j.a6, j.a7, j.a8, j.a9, j.a10))
              BULK COLLECT INTO v_couts
              FROM JSON_TABLE(v_json, '$.activites[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       na FOR ORDINALITY,
                       NESTED PATH '$.couts[*]' COLUMNS (
                           rn FOR ORDINALITY, rubrique VARCHAR2(10) PATH '$.rubrique',
                           a1 NUMBER(15,2) PATH '$.montants[0]', a2 NUMBER(15,2) PATH '$.montants[1]',
                           a3 NUMBER(15,2) PATH '$.montants[2]', a4 NUMBER(15,2) PATH '$.montants[3]',
                           a5 NUMBER(15,2) PATH '$.montants[4]', a6 NUMBER(15,2) PATH '$.montants[5]',
                           a7 NUMBER(15,2) PATH '$.montants[6]', a8 NUMBER(15,2) PATH '$.montants[7]',
                           a9 NUMBER(15,2) PATH '$.montants[8]', a10 NUMBER(15,2) PATH '$.montants[9]'))) j
             WHERE j.rn IS NOT NULL;

            SELECT t_bp_recurrent(j.groupe, t_bp_montants(j.a1, j.a2, j.a3, j.a4, j.a5, j.a6, j.a7, j.a8, j.a9, j.a10))
              BULK COLLECT INTO v_recurrents
              FROM JSON_TABLE(v_json, '$.recurrents[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       groupe VARCHAR2(10) PATH '$.groupe',
                       a1 NUMBER(15,2) PATH '$.montants[0]', a2 NUMBER(15,2) PATH '$.montants[1]',
                       a3 NUMBER(15,2) PATH '$.montants[2]', a4 NUMBER(15,2) PATH '$.montants[3]',
                       a5 NUMBER(15,2) PATH '$.montants[4]', a6 NUMBER(15,2) PATH '$.montants[5]',
                       a7 NUMBER(15,2) PATH '$.montants[6]', a8 NUMBER(15,2) PATH '$.montants[7]',
                       a9 NUMBER(15,2) PATH '$.montants[8]', a10 NUMBER(15,2) PATH '$.montants[9]')) j;

            SELECT t_bp_phase(j.groupe, j.elab, j.plan, j.eval) BULK COLLECT INTO v_phases
              FROM JSON_TABLE(v_json, '$.phases[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       groupe VARCHAR2(10) PATH '$.groupe', elab NUMBER(15,2) PATH '$.elaboration',
                       plan NUMBER(15,2) PATH '$.planification', eval NUMBER(15,2) PATH '$.evaluation')) j;

            SELECT t_bp_source(j.rn, j.cat, j.src, j.bailleur, j.typ,
                               t_bp_montants(j.a1, j.a2, j.a3, j.a4, j.a5, j.a6, j.a7, j.a8, j.a9, j.a10))
              BULK COLLECT INTO v_sources
              FROM JSON_TABLE(v_json, '$.sources[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, cat VARCHAR2(2) PATH '$.categorie', src VARCHAR2(50) PATH '$.source',
                       bailleur VARCHAR2(300) PATH '$.bailleur', typ VARCHAR2(20) PATH '$.typeFinancement',
                       a1 NUMBER(15,2) PATH '$.montants[0]', a2 NUMBER(15,2) PATH '$.montants[1]',
                       a3 NUMBER(15,2) PATH '$.montants[2]', a4 NUMBER(15,2) PATH '$.montants[3]',
                       a5 NUMBER(15,2) PATH '$.montants[4]', a6 NUMBER(15,2) PATH '$.montants[5]',
                       a7 NUMBER(15,2) PATH '$.montants[6]', a8 NUMBER(15,2) PATH '$.montants[7]',
                       a9 NUMBER(15,2) PATH '$.montants[8]', a10 NUMBER(15,2) PATH '$.montants[9]')) j;

            SELECT t_bp_partie(j.rn, j.role_partie, j.nom, j.descr, j.typ, j.portee, j.cn, j.ct, j.adr, j.tel, j.web, j.mel)
              BULK COLLECT INTO v_parties
              FROM JSON_TABLE(v_json, '$.parties[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, role_partie VARCHAR2(30) PATH '$.role', nom VARCHAR2(300) PATH '$.nom',
                       descr VARCHAR2(1000) PATH '$.descriptionRole', typ VARCHAR2(20) PATH '$.typeOrganisation',
                       portee VARCHAR2(15) PATH '$.portee', cn VARCHAR2(200) PATH '$.contactNom',
                       ct VARCHAR2(200) PATH '$.contactTitre', adr VARCHAR2(300) PATH '$.adresse',
                       tel VARCHAR2(50) PATH '$.telephone', web VARCHAR2(200) PATH '$.siteWeb',
                       mel VARCHAR2(150) PATH '$.courriel')) j;

            SELECT t_bp_cadre(j.niveau, j.ind, j.mv, j.hyp) BULK COLLECT INTO v_cadre
              FROM JSON_TABLE(v_json, '$.cadre[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       niveau VARCHAR2(2) PATH '$.niveau', ind VARCHAR2(4000) PATH '$.indicateurs',
                       mv VARCHAR2(4000) PATH '$.moyensVerification', hyp VARCHAR2(4000) PATH '$.hypotheses')) j;

            SELECT t_bp_marche(j.rn, j.objet, j.nature, j.mode_p, j.montant, j.na,
                               TO_DATE(j.dl, 'YYYY-MM-DD'), TO_DATE(j.da, 'YYYY-MM-DD'))
              BULK COLLECT INTO v_marches
              FROM JSON_TABLE(v_json, '$.marches[*]' ERROR ON ERROR NULL ON EMPTY COLUMNS (
                       rn FOR ORDINALITY, objet VARCHAR2(500) PATH '$.objet', nature VARCHAR2(20) PATH '$.nature',
                       mode_p VARCHAR2(30) PATH '$.modePassation', montant NUMBER(15,2) PATH '$.montant',
                       na NUMBER(3) PATH '$.noActivite', dl VARCHAR2(10) PATH '$.dateLancement',
                       da VARCHAR2(10) PATH '$.dateAttribution')) j;
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE BETWEEN -20999 AND -20000 THEN RAISE; END IF;
                RAISE_APPLICATION_ERROR(-20017,
                    'Données du dossier invalides (texte trop long ou nombre mal formé) : '
                    || SUBSTR(SQLERRM, 1, 200));
        END;

        -- Contrôle des listes fermées et des codes
        FOR i IN 1 .. v_emplois.COUNT LOOP
            verifier_valeur(v_emplois(i).periode, 'EXECUTION,POST_PROJET', 'Période d''emploi');
        END LOOP;
        FOR i IN 1 .. v_sites.COUNT LOOP
            verifier_lieu(v_sites(i).id_departement, 'DEPARTEMENT', NULL, p_id_dossier);
            verifier_lieu(v_sites(i).id_arrondissement, 'ARRONDISSEMENT', v_sites(i).id_departement, p_id_dossier);
            verifier_lieu(v_sites(i).id_commune, 'COMMUNE', v_sites(i).id_arrondissement, p_id_dossier);
            verifier_lieu(v_sites(i).id_section, 'SECTION', v_sites(i).id_commune, p_id_dossier);
        END LOOP;
        FOR i IN 1 .. v_activites.COUNT LOOP
            IF v_activites(i).annees IS NOT NULL
               AND NOT REGEXP_LIKE(v_activites(i).annees, '^\[\s*((10|[1-9])\s*(,\s*(10|[1-9])\s*)*)?\]$') THEN
                RAISE_APPLICATION_ERROR(-20017, 'Chronogramme de l''activité ' || i || ' non valide (années 1 à 10).');
            END IF;
        END LOOP;
        FOR i IN 1 .. v_couts.COUNT LOOP
            IF v_couts(i).rubrique IS NOT NULL THEN
                SELECT COUNT(*) INTO v_nb FROM tb_bp_rubrique r WHERE r.code = v_couts(i).rubrique AND r.groupe IS NOT NULL;
                IF v_nb = 0 THEN
                    RAISE_APPLICATION_ERROR(-20017, 'Rubrique budgétaire inconnue : ' || v_couts(i).rubrique || '.');
                END IF;
            END IF;
        END LOOP;
        FOR i IN 1 .. v_recurrents.COUNT LOOP
            SELECT COUNT(*) INTO v_nb FROM tb_bp_rubrique r WHERE r.code = v_recurrents(i).groupe AND r.groupe IS NULL;
            IF v_nb = 0 THEN RAISE_APPLICATION_ERROR(-20017, 'Grande rubrique inconnue : ' || v_recurrents(i).groupe || '.'); END IF;
        END LOOP;
        FOR i IN 1 .. v_phases.COUNT LOOP
            SELECT COUNT(*) INTO v_nb FROM tb_bp_rubrique r WHERE r.code = v_phases(i).groupe AND r.groupe IS NULL;
            IF v_nb = 0 THEN RAISE_APPLICATION_ERROR(-20017, 'Grande rubrique inconnue : ' || v_phases(i).groupe || '.'); END IF;
        END LOOP;
        FOR i IN 1 .. v_sources.COUNT LOOP
            verifier_valeur(v_sources(i).categorie, 'RN,RE', 'Catégorie de ressources');
            verifier_valeur(v_sources(i).type_financement, 'PUBLIC,DON,PRET,ONG_PRIVE', 'Type de financement');
            verifier_valeur(v_sources(i).source_fin,
                CASE v_sources(i).categorie WHEN 'RN' THEN 'TRESOR_PUBLIC,AFC,FONDS_PROPRES'
                                            ELSE 'PETROCARIBE,BILATERAL,MULTILATERAL,PRIVE_ONG' END, 'Source de financement');
        END LOOP;
        FOR i IN 1 .. v_parties.COUNT LOOP
            verifier_valeur(v_parties(i).role_partie, 'TUTELLE,SUPERVISION,EXECUTION,BAILLEUR,AGENCE,AUTRE', 'Rôle de la partie prenante');
            verifier_valeur(v_parties(i).type_organisation, 'ENTITE_PUBLIQUE,ONG,FIRME,AUTRES', 'Type d''organisation');
            verifier_valeur(v_parties(i).portee, 'LOCALE,INTERNATIONALE', 'Portée');
        END LOOP;
        FOR i IN 1 .. v_cadre.COUNT LOOP
            verifier_valeur(v_cadre(i).niveau, 'OG,OS,EX,IN', 'Niveau du cadre logique');
        END LOOP;
        FOR i IN 1 .. v_marches.COUNT LOOP
            verifier_valeur(v_marches(i).nature, 'TRAVAUX,BIENS,SERVICES,CONSULTANTS', 'Nature du marché');
            verifier_valeur(v_marches(i).mode_passation, 'AO_NATIONAL,AO_INTERNATIONAL,AO_RESTREINT,CONSULTATION,GRE_A_GRE',
                            'Mode de passation');
            IF v_marches(i).no_activite IS NOT NULL AND v_marches(i).no_activite > v_activites.COUNT THEN
                RAISE_APPLICATION_ERROR(-20017, 'Le marché ' || i || ' est lié à une activité inexistante.');
            END IF;
        END LOOP;

        UPDATE tb_bp_dossier d
           SET d.id_grand_chantier      = p_id_grand_chantier,
               d.id_programme_psdh      = p_id_programme_psdh,
               d.id_sous_programme_psdh = p_id_sous_programme_psdh,
               d.cible_prioritaire      = p_cible_prioritaire,
               d.id_programme_budg      = p_id_programme_budg,
               d.id_sous_programme_budg = p_id_sous_programme_budg,
               d.historique             = p_historique,
               d.justification          = p_justification,
               d.objectif_general       = p_objectif_general,
               d.objectifs              = v_objectifs,
               d.effets                 = v_effets,
               d.extrants               = v_extrants,
               d.population             = v_population,
               d.population_description = p_population_description,
               d.groupes_vulnerables    = p_groupes_vulnerables,
               d.echelon                = p_echelon,
               d.type_localisation      = p_type_localisation,
               d.gps                    = p_gps,
               d.sites                  = CASE WHEN p_type_localisation = 'INTANGIBLE' THEN t_bp_site_tab() ELSE v_sites END,
               d.duree_mois             = p_duree_mois,
               d.emplois                = v_emplois,
               d.biens_services_locaux  = p_biens_services_locaux,
               d.benefices_indirects    = p_benefices_indirects,
               d.genre                  = p_genre,
               d.activites              = v_activites,
               d.couts                  = v_couts,
               d.recurrents             = v_recurrents,
               d.aucun_recurrent        = NVL(p_aucun_recurrent, 0),
               d.phases                 = v_phases,
               d.sources                = v_sources,
               d.parties                = v_parties,
               d.structure_execution    = p_structure_execution,
               d.structure_post_projet  = p_structure_post_projet,
               d.cadre                  = v_cadre,
               d.accords_prealables     = p_accords_prealables,
               d.lois_decrets           = p_lois_decrets,
               d.aspects_juridiques     = p_aspects_juridiques,
               d.marches                = v_marches,
               d.aucun_marche           = NVL(p_aucun_marche, 0),
               d.conclusion_rappel      = p_conclusion_rappel,
               d.conclusion_motifs      = p_conclusion_motifs,
               d.date_modification      = SYSDATE
         WHERE d.id_dossier = p_id_dossier;
    END maj_dossier;

    -- =========================================================================
    -- Annexes
    -- =========================================================================
    PROCEDURE ajouter_annexe (
        p_id_dossier  IN  NUMBER,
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
        verifier_modifiable(p_id_dossier);   -- verrouille le dossier
        verifier_valeur(NVL(p_categorie, 'AUTRE'),
                        'ETUDE,PLAN_DEVIS,CARTE,PHOTO,GRAPHIQUE,ORGANIGRAMME,CONVENTION,ENGAGEMENT_BAILLEUR,REMBOURSEMENT,BIBLIOGRAPHIE,DOCUMENT_BASE,AUTRE',
                        'Catégorie de pièce jointe');
        SELECT COUNT(*) INTO v_nb FROM tb_bp_annexe a WHERE a.id_dossier = p_id_dossier;
        IF v_nb >= c_max_annexes THEN
            RAISE_APPLICATION_ERROR(-20006, 'Un dossier ne peut pas avoir plus de ' || c_max_annexes || ' pièces jointes.');
        END IF;
        IF v_taille = 0 THEN
            RAISE_APPLICATION_ERROR(-20010, 'Le fichier est vide.');
        END IF;
        IF v_taille > c_taille_max_octs THEN
            RAISE_APPLICATION_ERROR(-20010, 'Le fichier dépasse la taille maximale de 20 Mo.');
        END IF;
        p_id_annexe := seq_bp_annexe.NEXTVAL;
        INSERT INTO tb_bp_annexe
        VALUES (t_bp_annexe(p_id_annexe, p_id_dossier, NVL(p_categorie, 'AUTRE'), p_nom_fichier, p_type_mime,
                            v_taille, p_contenu, p_description, SYSDATE, p_ajoute_par));
        toucher(p_id_dossier);
    END ajouter_annexe;

    PROCEDURE supprimer_annexe (p_id_dossier IN NUMBER, p_id_annexe IN NUMBER) IS
    BEGIN
        verifier_modifiable(p_id_dossier);
        DELETE FROM tb_bp_annexe a WHERE a.id_annexe = p_id_annexe AND a.id_dossier = p_id_dossier;
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20007, 'Annexe introuvable pour ce dossier.');
        END IF;
        toucher(p_id_dossier);
    END supprimer_annexe;

    -- =========================================================================
    -- Grille d'analyse : générée à chaque arrivée du dossier au MPCE
    -- =========================================================================
    PROCEDURE generer_grille (p_id_dossier IN NUMBER) IS
        v_en_cours PLS_INTEGER;
        v_numero   NUMBER;
        v_date_uep DATE;
        v_reponses t_bp_reponse_tab;
        v          t_bp_dossier;
        v_fiche    t_ip_fiche;
        v_deps     VARCHAR2(1000);
        v_dep      VARCHAR2(150); v_arr VARCHAR2(150); v_com VARCHAR2(150); v_sec VARCHAR2(150); v_loc VARCHAR2(200);
        v_objs     CLOB; v_acts CLOB; v_srcs CLOB; v_res CLOB; v_real CLOB;
        v_localisation VARCHAR2(20);

        FUNCTION lieu (p_id NUMBER) RETURN VARCHAR2 IS
            r VARCHAR2(150);
        BEGIN
            IF p_id IS NULL THEN RETURN NULL; END IF;
            SELECT l.libelle INTO r FROM tb_ip_lieu l WHERE l.id_lieu = p_id;
            RETURN r;
        EXCEPTION WHEN NO_DATA_FOUND THEN RETURN NULL;
        END;
        FUNCTION mt (p NUMBER) RETURN VARCHAR2 IS
        BEGIN
            RETURN TRIM(TO_CHAR(NVL(p, 0), 'FM999G999G999G990', 'NLS_NUMERIC_CHARACTERS='', ''')) || ' HTG';
        END;
        PROCEDURE ligne (p_clob IN OUT NOCOPY CLOB, p_texte IN VARCHAR2) IS
        BEGIN
            IF p_texte IS NULL THEN RETURN; END IF;
            p_clob := p_clob || CASE WHEN p_clob IS NOT NULL THEN CHR(10) END || p_texte;
        END;
    BEGIN
        SELECT COUNT(*) INTO v_en_cours FROM tb_bp_grille g
         WHERE g.id_dossier = p_id_dossier AND g.statut <> 'APPROUVEE';
        IF v_en_cours > 0 THEN
            RETURN;
        END IF;
        SELECT NVL(MAX(g.numero), 0) + 1 INTO v_numero FROM tb_bp_grille g WHERE g.id_dossier = p_id_dossier;
        SELECT MAX(h.date_action) INTO v_date_uep FROM tb_bp_historique h
         WHERE h.id_dossier = p_id_dossier AND h.action = 'UEP_APPROUVER';
        SELECT t_bp_reponse(q.numero, q.partie, q.libelle, NULL, NULL)
          BULK COLLECT INTO v_reponses
          FROM tb_bp_question q WHERE q.actif = 1 ORDER BY q.numero;

        -- Brève description : copie du dossier tel que soumis
        SELECT VALUE(d) INTO v FROM tb_bp_dossier d WHERE d.id_dossier = p_id_dossier;
        SELECT VALUE(f) INTO v_fiche FROM tb_ip_fiche f WHERE f.id_fiche = v.id_fiche;

        IF v.sites IS NOT NULL AND v.sites.COUNT > 0 THEN
            v_dep := lieu(v.sites(1).id_departement);    v_arr := lieu(v.sites(1).id_arrondissement);
            v_com := lieu(v.sites(1).id_commune);        v_sec := lieu(v.sites(1).id_section);
            v_loc := v.sites(1).localite;
            FOR i IN 1 .. v.sites.COUNT LOOP
                IF lieu(v.sites(i).id_departement) IS NOT NULL
                   AND INSTR(', ' || v_deps || ',', ', ' || lieu(v.sites(i).id_departement) || ',') = 0 THEN
                    v_deps := SUBSTR(v_deps || CASE WHEN v_deps IS NOT NULL THEN ', ' END || lieu(v.sites(i).id_departement), 1, 1000);
                END IF;
            END LOOP;
        END IF;
        v_localisation := CASE WHEN v.type_localisation = 'INTANGIBLE' THEN 'INTANGIBLE'
                               WHEN v.echelon = 'NATIONAL' THEN 'NATIONALE' ELSE 'DEPARTEMENTALE' END;

        IF v.objectifs IS NOT NULL THEN
            FOR i IN 1 .. v.objectifs.COUNT LOOP ligne(v_objs, '- ' || v.objectifs(i).texte); END LOOP;
        END IF;
        IF v.activites IS NOT NULL THEN
            FOR i IN 1 .. v.activites.COUNT LOOP
                ligne(v_acts, LPAD(v.activites(i).ordre, 2, '0') || '. ' || v.activites(i).titre
                    || ' (années ' || REPLACE(TRANSLATE(v.activites(i).annees, 'x[] ', 'x'), ',', ', ') || ') : '
                    || mt(v.cout_activite(v.activites(i).ordre)));
            END LOOP;
        END IF;
        IF v.sources IS NOT NULL THEN
            FOR i IN 1 .. v.sources.COUNT LOOP
                ligne(v_srcs, CASE v.sources(i).source_fin
                                  WHEN 'TRESOR_PUBLIC' THEN 'Trésor public' WHEN 'AFC' THEN 'AFC' WHEN 'FONDS_PROPRES' THEN 'Fonds propres'
                                  WHEN 'PETROCARIBE' THEN 'PetroCaribe' WHEN 'BILATERAL' THEN 'Bilatéral'
                                  WHEN 'MULTILATERAL' THEN 'Multilatéral' WHEN 'PRIVE_ONG' THEN 'Privé / ONG' ELSE v.sources(i).source_fin END
                    || ' (' || v.sources(i).categorie || ', '
                    || CASE v.sources(i).type_financement WHEN 'PUBLIC' THEN 'public' WHEN 'DON' THEN 'don' WHEN 'PRET' THEN 'prêt'
                                                          WHEN 'ONG_PRIVE' THEN 'ONG / privé' END || ')'
                    || CASE WHEN v.sources(i).bailleur IS NOT NULL THEN ' — ' || v.sources(i).bailleur END
                    || ' : ' || mt(v.sources(i).montants.total()));
            END LOOP;
        END IF;
        IF v.effets IS NOT NULL THEN
            FOR i IN 1 .. v.effets.COUNT LOOP
                ligne(v_res, '- ' || v.effets(i).effet || CASE WHEN v.effets(i).indicateur IS NOT NULL THEN ' (indicateur : ' || v.effets(i).indicateur || ')' END);
            END LOOP;
        END IF;
        IF v.extrants IS NOT NULL THEN
            FOR i IN 1 .. v.extrants.COUNT LOOP
                ligne(v_real, '- ' || v.extrants(i).extrant
                    || CASE WHEN v.extrants(i).cible IS NOT NULL THEN ' : ' || v.extrants(i).cible || ' ' || v.extrants(i).unite END
                    || CASE WHEN v.extrants(i).indicateur IS NOT NULL THEN ' (indicateur : ' || v.extrants(i).indicateur || ')' END);
            END LOOP;
        END IF;

        INSERT INTO tb_bp_grille VALUES (t_bp_grille(
            seq_bp_grille.NEXTVAL, p_id_dossier, v_numero, 'EN_ANALYSE', v_date_uep, SYSDATE,
            v_reponses, NULL, NULL, NULL,
            NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL,
            SYSDATE, SYSDATE,
            NVL(v_fiche.contact.nom_organisation, v.ministere), v_fiche.titre_projet,
            v.code_dossier || ' (projet ' || v_fiche.code_fiche || ')',
            v_localisation, v_deps, v_dep, v_arr, v_com, v_sec, v_loc,
            CASE WHEN v_fiche.localisation IS NOT NULL THEN v_fiche.localisation.milieu END,
            v.echelon, v.objectif_general, v_objs, v_acts,
            CASE WHEN v.duree_mois IS NOT NULL THEN v.duree_mois || ' mois'
                 || CASE WHEN v.duree_mois >= 12 THEN ' (' || TRIM(TO_CHAR(v.duree_mois / 12, 'FM990D99', 'NLS_NUMERIC_CHARACTERS='', ''')) || ' an(s))' END END,
            v.cout_total(), v_srcs, v_res, v_real, NULL));
        journaliser(p_id_dossier, 'GRILLE_GENEREE', NULL, 'EN_ANALYSE',
                    'Grille d''analyse n° ' || v_numero || ' générée.', NULL, 'Système');
    END generer_grille;

    -- =========================================================================
    -- Transitions du dossier
    -- =========================================================================
    PROCEDURE appliquer_transition (
        p_id_dossier  IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v         t_bp_dossier := charger(p_id_dossier);
        v_attendu VARCHAR2(20);
        v_nouveau VARCHAR2(20);
        v_manques VARCHAR2(4000);

        PROCEDURE exiger_commentaire IS
        BEGIN
            IF TRIM(p_commentaire) IS NULL THEN
                RAISE_APPLICATION_ERROR(-20005,
                    'Un commentaire est obligatoire pour demander un complément ou rejeter le dossier.');
            END IF;
        END;
    BEGIN
        CASE p_action
            WHEN 'SOUMETTRE' THEN
                IF v.est_modifiable() = 0 THEN
                    RAISE_APPLICATION_ERROR(-20004, 'Le dossier ne peut pas être soumis dans son statut actuel.');
                END IF;
                v_manques := v.manques();
                IF v_manques IS NOT NULL THEN
                    RAISE_APPLICATION_ERROR(-20003, 'Le dossier est incomplet ('
                        || v.progression() || ' %). À compléter : '
                        || REGEXP_REPLACE(REPLACE(REGEXP_SUBSTR(v_manques, '[^|]+'), '|', ''), '^[0-9]:', '') || '…');
                END IF;
                v_attendu := v.statut;
                v_nouveau := CASE v.statut WHEN 'COMPLEMENT_DIP' THEN 'TRANSMISE_DIP' ELSE 'SOUMISE_UEP' END;
            WHEN 'UEP_APPROUVER'  THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'TRANSMISE_DIP';
            WHEN 'UEP_COMPLEMENT' THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'COMPLEMENT_UEP'; exiger_commentaire;
            WHEN 'UEP_REJETER'    THEN v_attendu := 'SOUMISE_UEP';   v_nouveau := 'REJETEE_UEP';    exiger_commentaire;
            WHEN 'DIP_APPROUVER'  THEN v_attendu := 'TRANSMISE_DIP'; v_nouveau := 'APPROUVEE_DIP';
            WHEN 'DIP_COMPLEMENT' THEN v_attendu := 'TRANSMISE_DIP'; v_nouveau := 'COMPLEMENT_DIP'; exiger_commentaire;
            WHEN 'DIP_REJETER'    THEN v_attendu := 'TRANSMISE_DIP'; v_nouveau := 'REJETEE_DIP';    exiger_commentaire;
            ELSE
                RAISE_APPLICATION_ERROR(-20009, 'Action inconnue : ' || p_action);
        END CASE;

        IF v.statut <> v_attendu THEN
            RAISE_APPLICATION_ERROR(-20004, 'Action impossible : le dossier est au statut ' || v.statut || '.');
        END IF;

        UPDATE tb_bp_dossier d
           SET d.statut            = v_nouveau,
               d.date_soumission   = CASE WHEN p_action = 'SOUMETTRE' THEN SYSDATE ELSE d.date_soumission END,
               d.date_inscription  = CASE WHEN v_nouveau = 'APPROUVEE_DIP' THEN SYSDATE ELSE d.date_inscription END,
               d.date_modification = SYSDATE
         WHERE d.id_dossier = p_id_dossier;

        journaliser(p_id_dossier, p_action, v.statut, v_nouveau, p_commentaire, p_acteur_id, p_acteur_nom);

        IF v_nouveau = 'TRANSMISE_DIP' THEN
            generer_grille(p_id_dossier);
        ELSIF v_nouveau = 'APPROUVEE_DIP' THEN
            journaliser(p_id_dossier, 'INSCRIPTION', NULL, NULL,
                        'Projet inscrit à la Banque de projets.', p_acteur_id, p_acteur_nom);
        END IF;
    END appliquer_transition;

    PROCEDURE changer_statut (
        p_id_dossier  IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
    BEGIN
        IF p_action LIKE 'DIP\_%' ESCAPE '\' THEN
            RAISE_APPLICATION_ERROR(-20004, 'La décision du MPCE est prise par l''approbation de la grille d''analyse.');
        END IF;
        appliquer_transition(p_id_dossier, p_action, p_commentaire, p_acteur_id, p_acteur_nom);
    END changer_statut;

    PROCEDURE supprimer_dossier (p_id_dossier IN NUMBER) IS
        v t_bp_dossier := charger(p_id_dossier);
    BEGIN
        IF v.statut <> 'BROUILLON' THEN
            RAISE_APPLICATION_ERROR(-20008, 'Seul un dossier en brouillon peut être supprimé.');
        END IF;
        DELETE FROM tb_bp_dossier d WHERE d.id_dossier = p_id_dossier;
    END supprimer_dossier;

    -- =========================================================================
    -- Grille : saisie et circuit Analyste -> Chef de Service -> Directeur
    -- =========================================================================
    PROCEDURE verifier_grille_en_analyse (p_id_grille IN NUMBER) IS
        v t_bp_grille := charger_grille(p_id_grille);
    BEGIN
        IF v.statut <> 'EN_ANALYSE' THEN
            RAISE_APPLICATION_ERROR(-20013, 'La grille n''est plus modifiable : elle a été transmise pour validation.');
        END IF;
    END verifier_grille_en_analyse;

    PROCEDURE maj_grille (
        p_id_grille                IN NUMBER,
        p_commentaires_description IN CLOB,
        p_commentaires_generaux    IN CLOB,
        p_decision              IN VARCHAR2,
        p_recommandations       IN CLOB)
    IS
    BEGIN
        verifier_grille_en_analyse(p_id_grille);
        verifier_valeur(p_decision, 'ACCEPTE,A_REVISER,REJETE', 'Résultat de l''analyse');
        UPDATE tb_bp_grille g
           SET g.commentaires_description = p_commentaires_description,
               g.commentaires_generaux = p_commentaires_generaux,
               g.decision              = p_decision,
               g.recommandations       = p_recommandations,
               g.date_modification     = SYSDATE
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
        UPDATE TABLE (SELECT g.reponses FROM tb_bp_grille g WHERE g.id_grille = p_id_grille) r
           SET r.reponse     = p_reponse,
               r.commentaire = CASE WHEN p_reponse = 'NON' THEN SUBSTR(p_commentaire, 1, 2000) END
         WHERE r.numero = p_numero;
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20014, 'Question ' || p_numero || ' introuvable dans la grille.');
        END IF;
        UPDATE tb_bp_grille g SET g.date_modification = SYSDATE WHERE g.id_grille = p_id_grille;
    END repondre;

    PROCEDURE action_grille (
        p_id_grille   IN NUMBER,
        p_action      IN VARCHAR2,
        p_commentaire IN VARCHAR2,
        p_acteur_id   IN VARCHAR2,
        p_acteur_nom  IN VARCHAR2)
    IS
        v          t_bp_grille := charger_grille(p_id_grille);
        v_attendu  VARCHAR2(20);
        v_nouveau  VARCHAR2(20);
        v_anomalie VARCHAR2(400);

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

        UPDATE tb_bp_grille g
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

        journaliser(v.id_dossier, 'GRILLE_' || p_action, v.statut, v_nouveau, p_commentaire, p_acteur_id, p_acteur_nom);

        -- L'approbation du Directeur applique le résultat au dossier
        IF p_action = 'DIRECTEUR_APPROUVER' THEN
            appliquer_transition(v.id_dossier,
                CASE v.decision WHEN 'ACCEPTE' THEN 'DIP_APPROUVER'
                                WHEN 'A_REVISER' THEN 'DIP_COMPLEMENT'
                                ELSE 'DIP_REJETER' END,
                NVL(DBMS_LOB.SUBSTR(v.recommandations, 4000, 1),
                    CASE WHEN v.decision = 'ACCEPTE' THEN 'Le dossier de projet est accepté.' END),
                p_acteur_id, p_acteur_nom);
        END IF;
    END action_grille;

END pkg_bp_dossier;
/
