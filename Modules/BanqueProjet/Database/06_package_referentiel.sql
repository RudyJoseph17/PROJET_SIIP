-- =============================================================================
-- SIIP - Module "Banque de projets"
-- 06_package_referentiel.sql : PKG_BP_REFERENTIEL (administration)
--   - référentiels PSDH (grand chantier > programme > sous-programme)
--     et budgétisation programmatique (programme > sous-programme) ;
--   - questions de la grille d'analyse.
-- Un élément utilisé par un dossier ou ayant des sous-éléments ne peut pas être
-- supprimé : il se désactive (il n'est alors plus proposé dans les listes).
-- =============================================================================

CREATE OR REPLACE PACKAGE pkg_bp_referentiel AS

    -- p_id_referentiel NULL : création (l'identifiant est renvoyé)
    PROCEDURE enregistrer (
        p_id_referentiel IN OUT NUMBER,
        p_domaine        IN VARCHAR2,
        p_niveau         IN VARCHAR2,
        p_code           IN VARCHAR2,
        p_libelle        IN VARCHAR2,
        p_id_parent      IN NUMBER,
        p_ministere      IN VARCHAR2,
        p_ordre          IN NUMBER,
        p_actif          IN NUMBER);

    PROCEDURE supprimer (p_id_referentiel IN NUMBER);

    -- p_numero NULL : nouvelle question (numéro suivant renvoyé)
    PROCEDURE enregistrer_question (
        p_numero  IN OUT NUMBER,
        p_partie  IN VARCHAR2,
        p_libelle IN VARCHAR2,
        p_actif   IN NUMBER);

END pkg_bp_referentiel;
/

CREATE OR REPLACE PACKAGE BODY pkg_bp_referentiel AS

    FUNCTION niveau_parent (p_domaine IN VARCHAR2, p_niveau IN VARCHAR2) RETURN VARCHAR2 IS
    BEGIN
        RETURN CASE
                   WHEN p_domaine = 'PSDH' AND p_niveau = 'PROGRAMME'      THEN 'GRAND_CHANTIER'
                   WHEN p_niveau = 'SOUS_PROGRAMME'                         THEN 'PROGRAMME'
               END;
    END niveau_parent;

    PROCEDURE enregistrer (
        p_id_referentiel IN OUT NUMBER,
        p_domaine        IN VARCHAR2,
        p_niveau         IN VARCHAR2,
        p_code           IN VARCHAR2,
        p_libelle        IN VARCHAR2,
        p_id_parent      IN NUMBER,
        p_ministere      IN VARCHAR2,
        p_ordre          IN NUMBER,
        p_actif          IN NUMBER)
    IS
        v_parent  VARCHAR2(20) := niveau_parent(p_domaine, p_niveau);
        v_nb      PLS_INTEGER;
        v_domaine VARCHAR2(10);
        v_niveau  VARCHAR2(20);
    BEGIN
        IF TRIM(p_libelle) IS NULL THEN
            RAISE_APPLICATION_ERROR(-20018, 'Le libellé est obligatoire.');
        END IF;
        IF p_domaine NOT IN ('PSDH', 'BUDGET')
           OR (p_domaine = 'PSDH' AND p_niveau NOT IN ('GRAND_CHANTIER', 'PROGRAMME', 'SOUS_PROGRAMME'))
           OR (p_domaine = 'BUDGET' AND p_niveau NOT IN ('PROGRAMME', 'SOUS_PROGRAMME')) THEN
            RAISE_APPLICATION_ERROR(-20018, 'Domaine ou niveau inconnu.');
        END IF;
        IF v_parent IS NULL AND p_id_parent IS NOT NULL THEN
            RAISE_APPLICATION_ERROR(-20018, 'Cet élément n''a pas de niveau supérieur.');
        END IF;
        IF v_parent IS NOT NULL THEN
            SELECT COUNT(*) INTO v_nb FROM tb_bp_referentiel r
             WHERE r.id_referentiel = p_id_parent AND r.domaine = p_domaine AND r.niveau = v_parent;
            IF v_nb = 0 THEN
                RAISE_APPLICATION_ERROR(-20018, 'Choisissez l''élément de niveau supérieur.');
            END IF;
        END IF;

        IF p_id_referentiel IS NULL THEN
            p_id_referentiel := seq_bp_referentiel.NEXTVAL;
            INSERT INTO tb_bp_referentiel
            VALUES (t_bp_referentiel(p_id_referentiel, p_domaine, p_niveau, TRIM(p_code), TRIM(p_libelle),
                                     p_id_parent, TRIM(p_ministere), NVL(p_ordre, 0), NVL(p_actif, 1)));
        ELSE
            BEGIN
                SELECT r.domaine, r.niveau INTO v_domaine, v_niveau
                  FROM tb_bp_referentiel r WHERE r.id_referentiel = p_id_referentiel FOR UPDATE;
            EXCEPTION
                WHEN NO_DATA_FOUND THEN
                    RAISE_APPLICATION_ERROR(-20007, 'Élément du référentiel introuvable.');
            END;
            IF v_domaine <> p_domaine OR v_niveau <> p_niveau THEN
                RAISE_APPLICATION_ERROR(-20018, 'Le domaine et le niveau d''un élément ne peuvent pas être modifiés.');
            END IF;
            UPDATE tb_bp_referentiel r
               SET r.code = TRIM(p_code), r.libelle = TRIM(p_libelle), r.id_parent = p_id_parent,
                   r.ministere = TRIM(p_ministere), r.ordre = NVL(p_ordre, 0), r.actif = NVL(p_actif, 1)
             WHERE r.id_referentiel = p_id_referentiel;
        END IF;
    END enregistrer;

    PROCEDURE supprimer (p_id_referentiel IN NUMBER) IS
        v_nb PLS_INTEGER;
    BEGIN
        SELECT COUNT(*) INTO v_nb FROM tb_bp_referentiel r WHERE r.id_parent = p_id_referentiel;
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20008, 'Cet élément a des sous-éléments : supprimez-les ou désactivez-le.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_bp_dossier d
         WHERE p_id_referentiel IN (d.id_grand_chantier, d.id_programme_psdh, d.id_sous_programme_psdh,
                                    d.id_programme_budg, d.id_sous_programme_budg);
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20008, 'Cet élément est utilisé par ' || v_nb || ' dossier(s) : désactivez-le plutôt.');
        END IF;
        DELETE FROM tb_bp_referentiel r WHERE r.id_referentiel = p_id_referentiel;
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20007, 'Élément du référentiel introuvable.');
        END IF;
    END supprimer;

    PROCEDURE enregistrer_question (
        p_numero  IN OUT NUMBER,
        p_partie  IN VARCHAR2,
        p_libelle IN VARCHAR2,
        p_actif   IN NUMBER)
    IS
    BEGIN
        IF TRIM(p_libelle) IS NULL THEN
            RAISE_APPLICATION_ERROR(-20018, 'Le libellé de la question est obligatoire.');
        END IF;
        IF p_numero IS NULL THEN
            SELECT NVL(MAX(q.numero), 0) + 1 INTO p_numero FROM tb_bp_question q;
            INSERT INTO tb_bp_question VALUES (t_bp_question(p_numero, TRIM(p_partie), TRIM(p_libelle), NVL(p_actif, 1)));
        ELSE
            -- Les grilles déjà générées gardent le libellé d'origine (copie)
            UPDATE tb_bp_question q
               SET q.partie = TRIM(p_partie), q.libelle = TRIM(p_libelle), q.actif = NVL(p_actif, 1)
             WHERE q.numero = p_numero;
            IF SQL%ROWCOUNT = 0 THEN
                RAISE_APPLICATION_ERROR(-20007, 'Question introuvable.');
            END IF;
        END IF;
    END enregistrer_question;

END pkg_bp_referentiel;
/
