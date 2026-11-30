-- =============================================================================
-- SIIP - Module "Banque de projets"
-- 07_donnees.sql : données initiales (rejouable : MERGE)
--   - nomenclature budgétaire (FIOP 34, plus deux postes du Guide DIP) ;
--   - critères de la grille d'analyse du MPCE (modèle DIP / DDP), modifiables par l'administrateur ;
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

-- Questions de la grille d'analyse : 25 critères du modèle « GRILLE D'ANALYSE DE PROJET DIP / DDP »
-- (libellés identiques au modèle ; l'ordre des numéros donne la ligne de l'export Excel)
MERGE INTO tb_bp_question q
USING (
    SELECT  1 numero, 'Partie 1. Résumé du projet' partie, '1. Le titre du projet est formulé suivant le principe AOL (Action-Objet-Localisation).' libelle FROM dual UNION ALL
    SELECT  2, 'Partie 1. Résumé du projet', '2. Le projet démontre un lien étroit avec le Plan Stratégique de Développement d''Haïti, ainsi qu''avec tout autre plan pertinent au niveau sectoriel, local et régional.' FROM dual UNION ALL
    SELECT  3, 'Partie 1. Résumé du projet', '3. L''historique du projet est décrit, incluant des références de la documentation de projet antérieur et des autorisations reçus du MPCE.' FROM dual UNION ALL
    SELECT  4, 'Partie 1. Résumé du projet', '4. La justification du projet est démontrée à travers des données quantitatives/qualitatives fiables .' FROM dual UNION ALL
    SELECT  5, 'Partie 1. Résumé du projet', '5. Le projet a un objectif clairement défini qui s''harmonise avec le problème à résoudre ou le besoin à satisfaire.' FROM dual UNION ALL
    SELECT  6, 'Partie 1. Résumé du projet', '6. Les effets attendus sont définis et cohérents avec les objectifs du projet.' FROM dual UNION ALL
    SELECT  7, 'Partie 1. Résumé du projet', '7. La population visée a été rigoureusement décrite et quantifiée à la fois pour les bénéficiaires directs et indirects.' FROM dual UNION ALL
    SELECT  8, 'Partie 1. Résumé du projet', '8. La localisation et l''echelon territorial du projet ont été décrites avec précision.' FROM dual UNION ALL
    SELECT  9, 'Partie 1. Résumé du projet', '9. La durée total du projet est bien définie.' FROM dual UNION ALL
    SELECT 10, 'Partie 1. Résumé du projet', '10. Le coût total du projet est bien déterminé et justifié.' FROM dual UNION ALL
    SELECT 11, 'Partie 1. Résumé du projet', '11. Les emplois qui seront créés par le projet ont été identifiés et quantifiés pour la phase d''éxécution aussi bien en ce qui concerne la phase d''opération.' FROM dual UNION ALL
    SELECT 12, 'Partie 1. Résumé du projet', '12. Le facteur genre est pris en compte dans le montage du projet.' FROM dual UNION ALL
    SELECT 13, 'Partie 2. Études de préfaisabilité / faisabilité', '1. Les principaux résultats de l''Etude de Préfaisabilité (et de Faisabilité si nécessaire) se sont révélés satisfaisants sur le plan économique, technique, social et environnemental.' FROM dual UNION ALL
    SELECT 14, 'Partie 3. Calendrier d''exécution du projet', '1. Toutes les activités et les résultats sont décrits et ne sont en dehors de la porté du projet.' FROM dual UNION ALL
    SELECT 15, 'Partie 3. Calendrier d''exécution du projet', '2. La durée de chaque activité est définie et toutes les activités prévues sont incluses dans le Diagramme de Gantt.' FROM dual UNION ALL
    SELECT 16, 'Partie 4. Calendriers financiers du projet', '1. Le calendrier financier pour chaque activités prévues correspond bien avec le diagramme de Gantt.' FROM dual UNION ALL
    SELECT 17, 'Partie 4. Calendriers financiers du projet', '3. Les dépenses prévues permettent de réaliser les activités prévues.' FROM dual UNION ALL
    SELECT 18, 'Partie 4. Calendriers financiers du projet', '4. Toutes les dépenses de projet ont été incluses dans les calendriers financiers, y compris celles pour la phase d''opération (fonctionnement).' FROM dual UNION ALL
    SELECT 19, 'Partie 4. Calendriers financiers du projet', '5. Des sources de financement ont été identifiées pour toutes les dépenses prévues du projet.' FROM dual UNION ALL
    SELECT 20, 'Partie 5. Stratégie de gestion et de suivi du projet', '1. Toutes les entités impliquées dans le projet ont des rôles clairement définis qui s''harmonisent bien avec les compétences individuelles de chaque entité.' FROM dual UNION ALL
    SELECT 21, 'Partie 5. Stratégie de gestion et de suivi du projet', '2. La structure organisationnelle inclut toutes les entités impliquées dans la gestion des activités de mise en œuvre du projet et de mise en œuvre post-projet.' FROM dual UNION ALL
    SELECT 22, 'Partie 5. Stratégie de gestion et de suivi du projet', '3. L''objectif général, l''objectif spécifique, les extrants , les intrants, les indicateurs, les risques et les hypothèses ont tous été définis dans le cadre logique du projet en conformité avec les principes contenus dans le Guide d''Élaboration du Document Définitif de Projet du MPCE.' FROM dual UNION ALL
    SELECT 23, 'Partie 6. Aspects légaux et plan d''appel d''offres', '1. Des détails suffisants sont fournis pour caractériser les aspects juridiques et contractuels du projet, et des documents de support pertinents ont été annexés au Document Définitif.' FROM dual UNION ALL
    SELECT 24, 'Partie 6. Aspects légaux et plan d''appel d''offres', '2. Un processus rigoureux de passation des marchés a été développé pour le projet, et le temps nécessaire pour compléter ce processus a été pris en compte dans le calendrier d''exécution du projet.' FROM dual UNION ALL
    SELECT 25, 'Autres considérations', 'Le document met en évidence l''impact du projet sur les générations futures et sa contribution sur les plans social, économique, culturel et environnemental.' FROM dual
-- Insertion seulement : un critère modifié par l'administrateur n'est pas écrasé si le script est rejoué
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
