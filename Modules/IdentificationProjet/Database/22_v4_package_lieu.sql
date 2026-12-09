-- =============================================================================
-- SIIP - Module "Identification projet" — VERSION 4
-- 22_v4_package_lieu.sql : PKG_IP_LIEU, écritures du référentiel de localisation
--
-- Règles :
--   - Hiérarchie : DEPARTEMENT > ARRONDISSEMENT > COMMUNE > SECTION ; le niveau supérieur
--     d'un lieu est du niveau immédiatement au-dessus (aucun pour un département).
--   - Libellé obligatoire, unique parmi les lieux de même niveau supérieur (casse ignorée).
--   - Pas de suppression : un lieu est archivé (ACTIF = 0) ou réactivé. Les fiches et dossiers
--     déjà localisés le conservent ; il n'est plus proposé à la saisie.
--   - On ne crée ni ne rattache un lieu sous un niveau supérieur archivé.
--   - Chaque modification est inscrite dans TB_IP_LIEU_HISTORIQUE.
-- Identifiants : départements 1-99, arrondissements 101-999, communes 1001-9999,
-- sections 10001-999999 (suite de la numérotation de 11_donnees_localisation.sql).
-- Erreurs : ORA-20030 à ORA-20035.
-- =============================================================================

CREATE OR REPLACE PACKAGE pkg_ip_lieu AS

    PROCEDURE creer (
        p_niveau     IN  VARCHAR2,
        p_libelle    IN  VARCHAR2,
        p_id_parent  IN  NUMBER,
        p_ordre      IN  NUMBER,
        p_acteur_id  IN  VARCHAR2,
        p_acteur_nom IN  VARCHAR2,
        p_id_lieu    OUT NUMBER);

    PROCEDURE modifier (
        p_id_lieu    IN NUMBER,
        p_libelle    IN VARCHAR2,
        p_id_parent  IN NUMBER,
        p_ordre      IN NUMBER,
        p_acteur_id  IN VARCHAR2,
        p_acteur_nom IN VARCHAR2);

    -- p_actif : 1 = réactiver, 0 = archiver
    PROCEDURE changer_statut (
        p_id_lieu    IN NUMBER,
        p_actif      IN NUMBER,
        p_acteur_id  IN VARCHAR2,
        p_acteur_nom IN VARCHAR2);

END pkg_ip_lieu;
/

CREATE OR REPLACE PACKAGE BODY pkg_ip_lieu AS

    FUNCTION niveau_parent (p_niveau IN VARCHAR2) RETURN VARCHAR2 IS
    BEGIN
        RETURN CASE p_niveau
                   WHEN 'ARRONDISSEMENT' THEN 'DEPARTEMENT'
                   WHEN 'COMMUNE'        THEN 'ARRONDISSEMENT'
                   WHEN 'SECTION'        THEN 'COMMUNE'
               END;
    END niveau_parent;

    FUNCTION libelle_lieu (p_id IN NUMBER) RETURN VARCHAR2 IS
        v_lib tb_ip_lieu.libelle%TYPE;
    BEGIN
        IF p_id IS NULL THEN RETURN NULL; END IF;
        SELECT l.libelle INTO v_lib FROM tb_ip_lieu l WHERE l.id_lieu = p_id;
        RETURN v_lib;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN RETURN NULL;
    END libelle_lieu;

    PROCEDURE journaliser (p_id_lieu IN NUMBER, p_action IN VARCHAR2,
                           p_ancien IN VARCHAR2, p_nouveau IN VARCHAR2,
                           p_acteur_id IN VARCHAR2, p_acteur_nom IN VARCHAR2) IS
    BEGIN
        INSERT INTO tb_ip_lieu_historique
               (id_historique, id_lieu, action, ancienne_valeur, nouvelle_valeur,
                acteur_id, acteur_nom, date_action)
        VALUES (seq_ip_lieu_historique.NEXTVAL, p_id_lieu, p_action,
                SUBSTR(p_ancien, 1, 400), SUBSTR(p_nouveau, 1, 400),
                p_acteur_id, SUBSTR(p_acteur_nom, 1, 200), SYSDATE);
    END journaliser;

    FUNCTION normaliser (p_libelle IN VARCHAR2) RETURN VARCHAR2 IS
    BEGIN
        RETURN TRIM(REGEXP_REPLACE(p_libelle, '\s+', ' '));
    END normaliser;

    -- Libellé obligatoire et unique parmi les lieux de même niveau supérieur
    PROCEDURE verifier_libelle (p_libelle IN VARCHAR2, p_niveau IN VARCHAR2,
                                p_id_parent IN NUMBER, p_id_lieu IN NUMBER) IS
        v_nb PLS_INTEGER;
    BEGIN
        IF p_libelle IS NULL THEN
            RAISE_APPLICATION_ERROR(-20030, 'Le libellé est obligatoire.');
        END IF;
        IF LENGTH(p_libelle) > 150 THEN
            RAISE_APPLICATION_ERROR(-20030, 'Le libellé ne doit pas dépasser 150 caractères.');
        END IF;
        SELECT COUNT(*) INTO v_nb FROM tb_ip_lieu l
         WHERE l.niveau = p_niveau
           AND NVL(l.id_parent, -1) = NVL(p_id_parent, -1)
           AND UPPER(l.libelle) = UPPER(p_libelle)
           AND l.id_lieu <> NVL(p_id_lieu, -1);
        IF v_nb > 0 THEN
            RAISE_APPLICATION_ERROR(-20031,
                'Un lieu « ' || p_libelle || ' » existe déjà à ce niveau (il est peut-être archivé).');
        END IF;
    END verifier_libelle;

    -- Le niveau supérieur doit exister, être du bon niveau et actif
    PROCEDURE verifier_parent (p_niveau IN VARCHAR2, p_id_parent IN NUMBER) IS
        v_niveau tb_ip_lieu.niveau%TYPE;
        v_actif  tb_ip_lieu.actif%TYPE;
    BEGIN
        IF p_niveau = 'DEPARTEMENT' THEN
            IF p_id_parent IS NOT NULL THEN
                RAISE_APPLICATION_ERROR(-20032, 'Un département n''a pas de niveau supérieur.');
            END IF;
            RETURN;
        END IF;
        IF p_id_parent IS NULL THEN
            RAISE_APPLICATION_ERROR(-20032, 'Le niveau supérieur est obligatoire.');
        END IF;
        SELECT l.niveau, NVL(l.actif, 1) INTO v_niveau, v_actif
          FROM tb_ip_lieu l WHERE l.id_lieu = p_id_parent;
        IF v_niveau <> niveau_parent(p_niveau) THEN
            RAISE_APPLICATION_ERROR(-20032, 'Niveau supérieur non valide pour ce type de lieu.');
        END IF;
        IF v_actif = 0 THEN
            RAISE_APPLICATION_ERROR(-20033,
                'Le niveau supérieur « ' || libelle_lieu(p_id_parent) || ' » est archivé : réactivez-le d''abord.');
        END IF;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20032, 'Niveau supérieur introuvable.');
    END verifier_parent;

    FUNCTION charger (p_id_lieu IN NUMBER) RETURN t_ip_lieu IS
        v t_ip_lieu;
    BEGIN
        SELECT VALUE(l) INTO v FROM tb_ip_lieu l WHERE l.id_lieu = p_id_lieu FOR UPDATE;
        RETURN v;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20034, 'Lieu introuvable (n° ' || p_id_lieu || ').');
    END charger;

    -- =========================================================================

    PROCEDURE creer (
        p_niveau     IN  VARCHAR2,
        p_libelle    IN  VARCHAR2,
        p_id_parent  IN  NUMBER,
        p_ordre      IN  NUMBER,
        p_acteur_id  IN  VARCHAR2,
        p_acteur_nom IN  VARCHAR2,
        p_id_lieu    OUT NUMBER)
    IS
        v_lib   VARCHAR2(4000) := normaliser(p_libelle);
        v_min   NUMBER;
        v_max   NUMBER;
        v_ordre NUMBER := p_ordre;
    BEGIN
        IF p_niveau NOT IN ('DEPARTEMENT', 'ARRONDISSEMENT', 'COMMUNE', 'SECTION') OR p_niveau IS NULL THEN
            RAISE_APPLICATION_ERROR(-20032, 'Type de lieu non valide.');
        END IF;
        verifier_parent(p_niveau, p_id_parent);
        verifier_libelle(v_lib, p_niveau, p_id_parent, NULL);

        CASE p_niveau
            WHEN 'DEPARTEMENT'    THEN v_min := 1;     v_max := 99;
            WHEN 'ARRONDISSEMENT' THEN v_min := 101;   v_max := 999;
            WHEN 'COMMUNE'        THEN v_min := 1001;  v_max := 9999;
            ELSE                       v_min := 10001; v_max := 999999;
        END CASE;
        LOCK TABLE tb_ip_lieu IN EXCLUSIVE MODE;
        SELECT GREATEST(NVL(MAX(l.id_lieu), v_min - 1), v_min - 1) + 1 INTO p_id_lieu
          FROM tb_ip_lieu l WHERE l.id_lieu BETWEEN v_min AND v_max;
        IF p_id_lieu > v_max THEN
            RAISE_APPLICATION_ERROR(-20035, 'Plus aucun identifiant disponible pour ce type de lieu.');
        END IF;

        IF v_ordre IS NULL THEN
            SELECT NVL(MAX(l.ordre), 0) + 1 INTO v_ordre FROM tb_ip_lieu l
             WHERE l.niveau = p_niveau AND NVL(l.id_parent, -1) = NVL(p_id_parent, -1);
        END IF;

        INSERT INTO tb_ip_lieu VALUES (t_ip_lieu(p_id_lieu, p_niveau, v_lib, p_id_parent, v_ordre, 1));
        journaliser(p_id_lieu, 'CREATION', NULL,
                    v_lib || CASE WHEN p_id_parent IS NOT NULL THEN ' (' || libelle_lieu(p_id_parent) || ')' END,
                    p_acteur_id, p_acteur_nom);
    END creer;

    PROCEDURE modifier (
        p_id_lieu    IN NUMBER,
        p_libelle    IN VARCHAR2,
        p_id_parent  IN NUMBER,
        p_ordre      IN NUMBER,
        p_acteur_id  IN VARCHAR2,
        p_acteur_nom IN VARCHAR2)
    IS
        v     t_ip_lieu := charger(p_id_lieu);
        v_lib VARCHAR2(4000) := normaliser(p_libelle);
    BEGIN
        IF NVL(p_id_parent, -1) <> NVL(v.id_parent, -1) THEN
            verifier_parent(v.niveau, p_id_parent);
        END IF;
        verifier_libelle(v_lib, v.niveau, p_id_parent, p_id_lieu);

        IF v_lib <> v.libelle THEN
            journaliser(p_id_lieu, 'RENOMMAGE', v.libelle, v_lib, p_acteur_id, p_acteur_nom);
        END IF;
        IF NVL(p_id_parent, -1) <> NVL(v.id_parent, -1) THEN
            journaliser(p_id_lieu, 'RATTACHEMENT', libelle_lieu(v.id_parent), libelle_lieu(p_id_parent),
                        p_acteur_id, p_acteur_nom);
        END IF;
        IF p_ordre IS NOT NULL AND p_ordre <> NVL(v.ordre, -1) THEN
            journaliser(p_id_lieu, 'ORDRE', TO_CHAR(v.ordre), TO_CHAR(p_ordre), p_acteur_id, p_acteur_nom);
        END IF;

        UPDATE tb_ip_lieu l
           SET l.libelle   = v_lib,
               l.id_parent = p_id_parent,
               l.ordre     = NVL(p_ordre, l.ordre)
         WHERE l.id_lieu = p_id_lieu;
    END modifier;

    PROCEDURE changer_statut (
        p_id_lieu    IN NUMBER,
        p_actif      IN NUMBER,
        p_acteur_id  IN VARCHAR2,
        p_acteur_nom IN VARCHAR2)
    IS
        v t_ip_lieu := charger(p_id_lieu);
    BEGIN
        IF p_actif NOT IN (0, 1) OR p_actif IS NULL THEN
            RAISE_APPLICATION_ERROR(-20032, 'Statut non valide.');
        END IF;
        IF NVL(v.actif, 1) = p_actif THEN
            RETURN;   -- déjà dans l'état demandé
        END IF;
        UPDATE tb_ip_lieu l SET l.actif = p_actif WHERE l.id_lieu = p_id_lieu;
        journaliser(p_id_lieu, CASE p_actif WHEN 0 THEN 'ARCHIVAGE' ELSE 'REACTIVATION' END,
                    NULL, NULL, p_acteur_id, p_acteur_nom);
    END changer_statut;

END pkg_ip_lieu;
/
