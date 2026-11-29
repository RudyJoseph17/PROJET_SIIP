-- =============================================================================
-- SIIP - Module "Banque de projets"
-- 07_donnees.sql : données initiales (rejouable : MERGE)
--   - nomenclature budgétaire (FIOP 34, plus deux postes du Guide DIP) ;
--   - questions proposées pour la grille d'analyse (modifiables par l'administrateur) ;
--   - grands chantiers du PSDH et l'exemple du Guide DIP.
-- Le référentiel de la budgétisation programmatique est saisi par l'administrateur.
-- =============================================================================
SET DEFINE OFF

-- Nomenclature budgétaire : groupes (GROUPE NULL) puis rubriques de détail
MERGE INTO tb_bp_rubrique r
USING (
    SELECT '1' code, 'Dépenses de personnel' libelle, NULL groupe, 100 ordre, 'FIOP' src FROM dual UNION ALL
    SELECT '2', 'Services et charges diverses', NULL, 200, 'FIOP' FROM dual UNION ALL
    SELECT '3', 'Achats de biens de consommation et petit matériel', NULL, 300, 'FIOP' FROM dual UNION ALL
    SELECT '4', 'Immobilisations corporelles', NULL, 400, 'FIOP' FROM dual UNION ALL
    SELECT '5', 'Immobilisations incorporelles', NULL, 500, 'FIOP' FROM dual UNION ALL
    SELECT '7', 'Subventions, quotes-parts, contributions, allocations et indemnités', NULL, 700, 'FIOP' FROM dual
) s ON (r.code = s.code)
WHEN MATCHED THEN UPDATE SET r.libelle = s.libelle, r.ordre = s.ordre
WHEN NOT MATCHED THEN INSERT VALUES (t_bp_rubrique(s.code, s.libelle, s.groupe, s.ordre, s.src, 1));

MERGE INTO tb_bp_rubrique r
USING (
    SELECT '11' code, 'Rémunérations principales' libelle, '1' groupe, 110 ordre, 'FIOP' src FROM dual UNION ALL
    SELECT '13', 'Rémunérations pour heures supplémentaires', '1', 130, 'FIOP' FROM dual UNION ALL
    SELECT 'DIP-1', 'Indemnités et primes diverses', '1', 190, 'DIP' FROM dual UNION ALL
    SELECT '20', 'Services de base', '2', 200, 'FIOP' FROM dual UNION ALL
    SELECT '21', 'Publicité, impression, reproduction, reliure', '2', 210, 'FIOP' FROM dual UNION ALL
    SELECT '22', 'Transport et déplacements', '2', 220, 'FIOP' FROM dual UNION ALL
    SELECT '23', 'Formation', '2', 230, 'FIOP' FROM dual UNION ALL
    SELECT '24', 'Locations immobilières et mobilières', '2', 240, 'FIOP' FROM dual UNION ALL
    SELECT '25', 'Entretien des biens mobiliers et immobiliers', '2', 250, 'FIOP' FROM dual UNION ALL
    SELECT '26', 'Charges financières', '2', 260, 'FIOP' FROM dual UNION ALL
    SELECT '27', 'Fêtes et cérémonies', '2', 270, 'FIOP' FROM dual UNION ALL
    SELECT '29', 'Services et charges divers', '2', 290, 'FIOP' FROM dual UNION ALL
    SELECT '30', 'Fournitures et petit matériel', '3', 300, 'FIOP' FROM dual UNION ALL
    SELECT '31', 'Produits chimiques et fournitures énergétiques', '3', 310, 'FIOP' FROM dual UNION ALL
    SELECT '32', 'Produits de subsistance', '3', 320, 'FIOP' FROM dual UNION ALL
    SELECT '33', 'Textiles et habillement', '3', 330, 'FIOP' FROM dual UNION ALL
    SELECT '39', 'Autres biens de consommation et petit matériel', '3', 390, 'FIOP' FROM dual UNION ALL
    SELECT '40', 'Mobilier, matériel et outillage', '4', 400, 'FIOP' FROM dual UNION ALL
    SELECT '41', 'Matériel de transport', '4', 410, 'FIOP' FROM dual UNION ALL
    SELECT '43', 'Terrains', '4', 430, 'FIOP' FROM dual UNION ALL
    SELECT '44', 'Bois, forêts, plantations', '4', 440, 'FIOP' FROM dual UNION ALL
    SELECT '45', 'Littoral, étangs et lacs', '4', 450, 'FIOP' FROM dual UNION ALL
    SELECT '46', 'Bâtiments', '4', 460, 'FIOP' FROM dual UNION ALL
    SELECT '47', 'Voies, réseaux et ouvrages', '4', 470, 'FIOP' FROM dual UNION ALL
    SELECT '50', 'Immobilisations incorporelles', '5', 500, 'FIOP' FROM dual UNION ALL
    SELECT '70', 'Subventions d''exploitation', '7', 700, 'FIOP' FROM dual UNION ALL
    SELECT '71', 'Subventions en capital', '7', 710, 'FIOP' FROM dual UNION ALL
    SELECT 'DIP-7', 'Indemnisation pour dommages et préjudices', '7', 790, 'DIP' FROM dual
) s ON (r.code = s.code)
WHEN MATCHED THEN UPDATE SET r.libelle = s.libelle, r.groupe = s.groupe, r.ordre = s.ordre
WHEN NOT MATCHED THEN INSERT VALUES (t_bp_rubrique(s.code, s.libelle, s.groupe, s.ordre, s.src, 1));

-- Questions de la grille d'analyse (proposition fondée sur le Guide DIP ; à ajuster par l'administrateur)
MERGE INTO tb_bp_question q
USING (
    SELECT  1 numero, 'Identification' partie, 'Le projet, son ministère de tutelle et son responsable sont identifiés' libelle FROM dual UNION ALL
    SELECT  2, 'Partie 1 - Résumé', 'Le titre respecte la formule action + objet + localisation' FROM dual UNION ALL
    SELECT  3, 'Partie 1 - Résumé', 'Le lien avec le PSDH (grand chantier, programme, sous-programme) est pertinent' FROM dual UNION ALL
    SELECT  4, 'Partie 1 - Résumé', 'Le rattachement au programme et au sous-programme budgétaires est cohérent' FROM dual UNION ALL
    SELECT  5, 'Partie 1 - Résumé', 'L''historique, la justification et le contexte démontrent la nécessité du projet (données quantitatives)' FROM dual UNION ALL
    SELECT  6, 'Partie 1 - Résumé', 'Les objectifs, les effets attendus (avec indicateurs) et les extrants sont cohérents et mesurables' FROM dual UNION ALL
    SELECT  7, 'Partie 1 - Résumé', 'La population visée et les groupes vulnérables sont décrits et quantifiés' FROM dual UNION ALL
    SELECT  8, 'Partie 1 - Résumé', 'La localisation, l''échelon territorial et la durée d''exécution sont précisés' FROM dual UNION ALL
    SELECT  9, 'Partie 1 - Résumé', 'Les bénéfices directs (emplois) et indirects ainsi que la prise en compte du genre sont présentés' FROM dual UNION ALL
    SELECT 10, 'Partie 2 - Études', 'Les études de préfaisabilité et de faisabilité justifient la réalisation du projet' FROM dual UNION ALL
    SELECT 11, 'Partie 3 - Calendrier d''exécution', 'Les activités, leurs résultats attendus et le chronogramme sont cohérents avec la durée' FROM dual UNION ALL
    SELECT 12, 'Partie 4 - Calendriers financiers', 'Les coûts par activité et par rubrique budgétaire sont réalistes et justifiés' FROM dual UNION ALL
    SELECT 13, 'Partie 4 - Calendriers financiers', 'Les sources de financement couvrent le coût total (calendrier de remboursement joint en cas de prêt)' FROM dual UNION ALL
    SELECT 14, 'Partie 4 - Calendriers financiers', 'Les coûts récurrents post-projet sont identifiés et soutenables' FROM dual UNION ALL
    SELECT 15, 'Partie 5 - Gestion et suivi', 'Les parties prenantes, leurs rôles et leurs contacts sont identifiés' FROM dual UNION ALL
    SELECT 16, 'Partie 5 - Gestion et suivi', 'Les structures organisationnelles d''exécution et post-projet sont décrites' FROM dual UNION ALL
    SELECT 17, 'Partie 5 - Gestion et suivi', 'Le cadre logique est complet (indicateurs, moyens de vérification, hypothèses)' FROM dual UNION ALL
    SELECT 18, 'Partie 6 - Aspects légaux', 'Les lois, décrets et aspects juridiques nécessaires sont identifiés' FROM dual UNION ALL
    SELECT 19, 'Partie 6 - Aspects légaux', 'Le plan d''appel d''offres est cohérent avec les activités et les montants' FROM dual UNION ALL
    SELECT 20, 'Conclusion', 'La conclusion justifie l''inscription du projet au PIP' FROM dual
) s ON (q.numero = s.numero)
WHEN NOT MATCHED THEN INSERT VALUES (t_bp_question(s.numero, s.partie, s.libelle, 1));

-- PSDH : les quatre grands chantiers et l'exemple du Guide DIP (à compléter par l'administrateur)
DECLARE
    PROCEDURE ajouter (p_niveau VARCHAR2, p_libelle VARCHAR2, p_parent VARCHAR2, p_ordre NUMBER) IS
        v_id     NUMBER;
        v_parent NUMBER;
    BEGIN
        SELECT MAX(r.id_referentiel) INTO v_id FROM tb_bp_referentiel r
         WHERE r.domaine = 'PSDH' AND r.niveau = p_niveau AND r.libelle = p_libelle;
        IF v_id IS NOT NULL THEN
            RETURN;
        END IF;
        IF p_parent IS NOT NULL THEN
            SELECT MAX(r.id_referentiel) INTO v_parent FROM tb_bp_referentiel r
             WHERE r.domaine = 'PSDH' AND r.libelle = p_parent;
        END IF;
        INSERT INTO tb_bp_referentiel
        VALUES (t_bp_referentiel(seq_bp_referentiel.NEXTVAL, 'PSDH', p_niveau, NULL, p_libelle, v_parent, NULL, p_ordre, 1));
    END;
BEGIN
    ajouter('GRAND_CHANTIER', 'Refondation territoriale', NULL, 1);
    ajouter('GRAND_CHANTIER', 'Refondation économique', NULL, 2);
    ajouter('GRAND_CHANTIER', 'Refondation sociale', NULL, 3);
    ajouter('GRAND_CHANTIER', 'Refondation institutionnelle', NULL, 4);
    ajouter('PROGRAMME', 'Renforcer l''enseignement supérieur et la formation professionnelle et technique', 'Refondation sociale', 1);
    ajouter('SOUS_PROGRAMME', 'Mettre en place des réseaux régionaux de centres de formation professionnelle et technique',
            'Renforcer l''enseignement supérieur et la formation professionnelle et technique', 1);
END;
/
COMMIT;
