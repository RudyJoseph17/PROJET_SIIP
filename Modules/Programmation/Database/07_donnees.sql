-- =============================================================================
-- SIIP - Module "Programmation"
-- 07_donnees.sql : données initiales (rejouable : MERGE)
--   - grille d'analyse de la programmation : fusion de la grille PO V2.0 (16 critères)
--     et de la grille FIOP 3e partie (12 critères), doublons regroupés : 25 critères ;
--   - grille d'analyse de la demande de décaissement (8 critères proposés, modifiables).
-- La nomenclature budgétaire est celle du module Banque de projets (TB_BP_RUBRIQUE).
-- =============================================================================
SET DEFINE OFF

MERGE INTO tb_pr_question q
USING (
    SELECT 'PROGRAMMATION' dom, 1 numero, 'A. Description du projet' partie, 'Le titre du projet est formulé suivant le principe AOL (Action-Objet-Localisation) et de la même manière que dans le document définitif du projet.' libelle, 'PO' origine FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 2, 'A. Description du projet', 'L''historique du projet est décrit, incluant les progrès à date et les obstacles rencontrés durant l''exécution du projet.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 3, 'A. Description du projet', 'Le projet a un objectif pour l''exercice en cours clairement défini qui s''harmonise avec celui du document définitif de projet.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 4, 'A. Description du projet', 'Les activités et les résultats attendus pour l''exercice fiscal en question sont définis et cohérents avec les objectifs du projet.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 5, 'B. Activités et résultats', 'Toutes les activités exigées pour la poursuite de l''exécution du projet ont été identifiées, et aucune des activités prévues n''est en dehors de la portée du projet.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 6, 'B. Activités et résultats', 'Les activités du projet sont bien formulées.', 'FIOP 3' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 7, 'B. Activités et résultats', 'Pour chaque activité, les coûts associés et une brève description des résultats sont fournis.', 'FIOP 4' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 8, 'B. Activités et résultats', 'Les résultats sont identifiés avec des indicateurs objectivement vérifiables (IOV) et quantifiables.', 'FIOP 5' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 9, 'B. Activités et résultats', 'Le chronogramme d''exécution des activités prévues inclut les codes d''activités.', 'FIOP 2' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 10, 'B. Activités et résultats', 'Toutes les activités prévues sont incluses dans le diagramme de Gantt, sont logiquement séquencées, prennent en compte leur interdépendance et s''harmonisent avec celles du document définitif.', 'PO + FIOP 6' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 11, 'B. Activités et résultats', 'La durée de chaque activité est définie pour l''exercice en cours.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 12, 'C. Calendriers et finances', 'Le coût prévisionnel du projet par activité est défini.', 'FIOP 1' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 13, 'C. Calendriers et finances', 'Le calendrier financier de l''exécution de chaque activité prévue correspond bien avec le diagramme de Gantt.', 'PO + FIOP 7 + FIOP autres 1' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 14, 'C. Calendriers et finances', 'Toutes les dépenses pour l''exercice fiscal en question ont été incluses dans les calendriers financiers et s''harmonisent avec les dépenses prévues dans le document définitif.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 15, 'C. Calendriers et finances', 'Pour chaque rubrique de dépenses, le coût unitaire par source de financement est fourni.', 'FIOP 8' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 16, 'C. Calendriers et finances', 'Les dépenses programmées permettent d''atteindre les résultats escomptés des activités.', 'FIOP 9' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 17, 'C. Calendriers et finances', 'Les salaires représentent au plus 20 % du montant du projet pour l''exercice.', 'FIOP 10' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 18, 'C. Calendriers et finances', 'Les calculs des dépenses prévues sont exacts.', 'PO + FIOP 11' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 19, 'D. Stratégie de gestion et de suivi', 'Toutes les entités impliquées dans le projet ont des rôles clairement définis qui s''harmonisent bien avec les compétences individuelles de chaque entité.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 20, 'D. Stratégie de gestion et de suivi', 'La structure organisationnelle inclut toutes les entités impliquées dans la gestion des activités de mise en œuvre du projet et de mise en œuvre post-projet.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 21, 'D. Stratégie de gestion et de suivi', 'Les mécanismes de suivi et de contrôle sont décrits.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 22, 'D. Stratégie de gestion et de suivi', 'Les risques et les hypothèses affectant la viabilité du projet pour l''exercice en cours sont pris en compte.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 23, 'E. Autres considérations', 'Les écarts entre les dépenses prévues dans le document définitif pour l''exercice fiscal en question et celles définies dans le plan d''opération sont justifiés.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 24, 'E. Autres considérations', 'Le plan d''opération représente la tranche annuelle en question et est en adéquation avec le document définitif du projet.', 'PO' FROM dual UNION ALL
    SELECT 'PROGRAMMATION', 25, 'E. Autres considérations', 'Les justificatifs d''un éventuel changement dans le coût total du projet sont convaincants.', 'PO' FROM dual UNION ALL
    -- Demande de décaissement (critères proposés, modifiables dans les Référentiels)
    SELECT 'DECAISSEMENT', 1, 'Conformité budgétaire', 'Le montant demandé est égal au montant voté et au montant de la programmation validée, source par source.', 'SIIP' FROM dual UNION ALL
    SELECT 'DECAISSEMENT', 2, 'Conformité budgétaire', 'Le code PIP et l''exercice fiscal de la demande sont corrects.', 'SIIP' FROM dual UNION ALL
    SELECT 'DECAISSEMENT', 3, 'Pièces justificatives', 'La lettre de demande est signée par le responsable du projet ou l''ordonnateur.', 'SIIP' FROM dual UNION ALL
    SELECT 'DECAISSEMENT', 4, 'Pièces justificatives', 'Les pièces justificatives jointes sont complètes et lisibles.', 'SIIP' FROM dual UNION ALL
    SELECT 'DECAISSEMENT', 5, 'Exécution', 'Le plan de passation de marchés de l''exercice est à jour.', 'Décret 2016' FROM dual UNION ALL
    SELECT 'DECAISSEMENT', 6, 'Exécution', 'Le bilan d''exécution de l''exercice précédent a été fourni (projet en cours).', 'FIOP 2e partie' FROM dual UNION ALL
    SELECT 'DECAISSEMENT', 7, 'Exécution', 'Le calendrier trimestriel d''utilisation des ressources est cohérent avec le calendrier des activités.', 'FIOP 48-50' FROM dual UNION ALL
    SELECT 'DECAISSEMENT', 8, 'Exécution', 'La structure d''exécution du projet est en place et aucune réserve du bailleur ne fait obstacle au décaissement.', 'SIIP' FROM dual
) s ON (q.domaine = s.dom AND q.numero = s.numero)
WHEN MATCHED THEN UPDATE SET q.partie = s.partie, q.libelle = s.libelle, q.origine = s.origine
WHEN NOT MATCHED THEN INSERT VALUES (t_pr_question(s.dom, s.numero, s.partie, s.libelle, s.origine, 1));

COMMIT;
