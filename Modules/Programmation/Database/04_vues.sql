-- =============================================================================
-- SIIP - Module "Programmation"
-- 04_vues.sql : vues relationnelles lues par EF Core (lecture seule)
-- Les tables imbriquées sont dépliées par une vue chacune ; les méthodes des types
-- (contrôles, totaux, année du projet, conformité au vote…) sont exposées en colonnes.
-- =============================================================================

-- Projets inscrits à la Banque de projets (programmables)
CREATE OR REPLACE VIEW v_pr_projet AS
SELECT CAST(d.id_dossier AS NUMBER(10))          AS id_dossier,
       d.code_dossier,
       f.titre_projet,
       f.contact.nom_organisation                 AS ministere_institution,
       d.ministere,
       d.promoteur_id,
       d.promoteur_nom,
       CAST(d.duree_mois AS NUMBER(4))            AS duree_mois,
       CAST(d.nb_annees() AS NUMBER(3))           AS nb_exercices,
       CAST(d.cout_total() AS NUMBER(17,2))       AS cout_total,
       d.date_inscription,
       d.objectif_general,
       (SELECT MIN(p.exercice) FROM tb_pr_programmation p
         WHERE p.id_dossier = d.id_dossier AND p.statut <> 'REJETEE_UEP') AS premier_exercice,
       CAST((SELECT NVL(SUM(ROUND(NVL(a.quantite, 0) * NVL(a.cout_unitaire, 0), 2)), 0)
               FROM tb_pr_programmation p, TABLE(p.activites) a
              WHERE p.id_dossier = d.id_dossier AND p.statut = 'APPROUVEE_DIP') AS NUMBER(17,2)) AS cumul_valide,
       (SELECT MAX(v.code_pip) KEEP (DENSE_RANK LAST ORDER BY v.date_approbation)
          FROM tb_pr_vote v
         WHERE v.id_dossier = d.id_dossier AND v.statut IN ('APPROUVE', 'ARCHIVE') AND v.code_pip IS NOT NULL) AS code_pip
  FROM tb_bp_dossier d
  JOIN tb_ip_fiche f ON f.id_fiche = d.id_fiche
 WHERE d.statut = 'APPROUVEE_DIP';

-- Activités du document définitif et coût prévu par année du projet
CREATE OR REPLACE VIEW v_pr_projet_activite AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier,
       CAST(a.ordre AS NUMBER(3))       AS ordre,
       a.titre,
       a.unite,
       CAST((SELECT NVL(SUM(c.montants.a1), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a1,
       CAST((SELECT NVL(SUM(c.montants.a2), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a2,
       CAST((SELECT NVL(SUM(c.montants.a3), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a3,
       CAST((SELECT NVL(SUM(c.montants.a4), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a4,
       CAST((SELECT NVL(SUM(c.montants.a5), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a5,
       CAST((SELECT NVL(SUM(c.montants.a6), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a6,
       CAST((SELECT NVL(SUM(c.montants.a7), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a7,
       CAST((SELECT NVL(SUM(c.montants.a8), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a8,
       CAST((SELECT NVL(SUM(c.montants.a9), 0)  FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a9,
       CAST((SELECT NVL(SUM(c.montants.a10), 0) FROM TABLE(d.couts) c WHERE c.no_activite = a.ordre) AS NUMBER(17,2)) AS a10
  FROM tb_bp_dossier d, TABLE(d.activites) a
 WHERE d.statut = 'APPROUVEE_DIP';

-- Parties prenantes du document définitif
CREATE OR REPLACE VIEW v_pr_projet_partie AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(p.ordre AS NUMBER(3)) AS ordre, p.role_partie, p.nom
  FROM tb_bp_dossier d, TABLE(d.parties) p
 WHERE d.statut = 'APPROUVEE_DIP';

CREATE OR REPLACE VIEW v_pr_programmation AS
SELECT CAST(p.id_programmation AS NUMBER(10))      AS id_programmation,
       p.code_programmation,
       CAST(p.id_dossier AS NUMBER(10))            AS id_dossier,
       d.code_dossier,
       f.titre_projet,
       f.contact.nom_organisation                   AS ministere_institution,
       d.objectif_general                           AS objectif_general_projet,
       p.exercice,
       CAST(p.num_version AS NUMBER(3))            AS num_version,
       p.type_version,
       CAST(p.id_version_precedente AS NUMBER(10)) AS id_version_precedente,
       p.motif_version,
       p.statut,
       p.promoteur_id,
       p.promoteur_nom,
       p.ministere,
       p.code_externe,
       p.resp_nom, p.resp_prenom, p.resp_titre, p.resp_tel_bureau, p.resp_cellulaire, p.resp_courriel,
       p.contexte, p.progres, p.obstacles, p.objectif_exercice,
       p.comite, p.cadres_reference, p.methodes_suivi, p.justification_ecart,
       p.date_creation, p.date_modification, p.date_soumission, p.date_validation, p.date_archivage,
       -- Projet
       CAST(p.duree_projet() AS NUMBER(4))         AS duree_projet,
       CAST(p.cout_projet() AS NUMBER(17,2))       AS cout_projet,
       CAST(p.nb_exercices() AS NUMBER(3))         AS nb_exercices,
       p.premier_exercice()                        AS premier_exercice,
       CAST(p.annee_projet() AS NUMBER(3))         AS annee_projet,
       CAST(p.mois_disponibles() AS NUMBER(2))     AS mois_disponibles,
       CAST(p.prevu_annee() AS NUMBER(17,2))       AS prevu_annee,
       CAST(p.cumul_valide() AS NUMBER(17,2))      AS cumul_valide,
       -- Montants
       CAST(p.total() AS NUMBER(17,2))             AS total,
       CAST(p.total_rn() AS NUMBER(17,2))          AS total_rn,
       CAST(p.total_re() AS NUMBER(17,2))          AS total_re,
       CAST(p.total_salaires() AS NUMBER(17,2))    AS total_salaires,
       CAST(p.total_source('TP') AS NUMBER(17,2))  AS source_tp,
       CAST(p.total_source('AFC') AS NUMBER(17,2)) AS source_afc,
       CAST(p.total_source('FP') AS NUMBER(17,2))  AS source_fp,
       CAST(p.total_source('PC') AS NUMBER(17,2))  AS source_pc,
       CAST(p.total_source('BI') AS NUMBER(17,2))  AS source_bi,
       CAST(p.total_source('MU') AS NUMBER(17,2))  AS source_mu,
       CAST(p.total_source('PR') AS NUMBER(17,2))  AS source_pr,
       -- Contrôles
       p.manques()                                 AS manques,
       CAST(p.progression() AS NUMBER(3))          AS progression,
       CAST(p.est_modifiable() AS NUMBER(1))       AS est_modifiable,
       CAST((SELECT COUNT(*) FROM tb_pr_annexe a WHERE a.id_programmation = p.id_programmation) AS NUMBER(10)) AS nb_annexes,
       CAST((SELECT COUNT(*) FROM tb_pr_grille g WHERE g.id_programmation = p.id_programmation) AS NUMBER(10)) AS nb_grilles,
       CAST((SELECT COUNT(*) FROM tb_pr_programmation q
              WHERE q.id_dossier = p.id_dossier AND q.exercice = p.exercice AND q.id_programmation <> p.id_programmation
                AND q.statut NOT IN ('APPROUVEE_DIP', 'ARCHIVEE', 'REJETEE_UEP')) AS NUMBER(3)) AS nb_versions_en_cours,
       -- Vote en vigueur (visible de l'UEP et du promoteur une fois approuvé par le Directeur de la DIP)
       CAST(vv.id_vote AS NUMBER(10))              AS id_vote,
       CAST(vv.numero AS NUMBER(3))                AS vote_numero,
       vv.type_loi                                 AS vote_type_loi,
       vv.reference_loi                            AS vote_reference,
       vv.date_approbation                         AS vote_date,
       (SELECT MAX(v.code_pip) KEEP (DENSE_RANK LAST ORDER BY v.date_approbation)
          FROM tb_pr_vote v
         WHERE v.id_dossier = p.id_dossier AND v.statut IN ('APPROUVE', 'ARCHIVE') AND v.code_pip IS NOT NULL) AS code_pip,
       CAST(vv.montants.tp  AS NUMBER(17,2))       AS vote_tp,
       CAST(vv.montants.afc AS NUMBER(17,2))       AS vote_afc,
       CAST(vv.montants.fp  AS NUMBER(17,2))       AS vote_fp,
       CAST(vv.montants.pc  AS NUMBER(17,2))       AS vote_pc,
       CAST(vv.montants.bi  AS NUMBER(17,2))       AS vote_bi,
       CAST(vv.montants.mu  AS NUMBER(17,2))       AS vote_mu,
       CAST(vv.montants.pr  AS NUMBER(17,2))       AS vote_pr,
       CAST(f_pr_conforme(p.id_programmation) AS NUMBER(1)) AS conforme,
       -- Bilan annuel de l'exercice précédent validé dans le module Suivi-évaluation (0 si absent ou non installé)
       CAST(NVL(f_pr_bilan_suivi(p.id_dossier, f_pr_exercice_precedent(p.exercice)), 0) AS NUMBER(1)) AS bilan_suivi_valide,
       -- Demande de décaissement du projet pour l'exercice
       CAST((SELECT MAX(x.id_decaissement) FROM tb_pr_decaissement x
              WHERE x.id_dossier = p.id_dossier AND x.exercice = p.exercice AND x.statut <> 'REJETEE_UEP') AS NUMBER(10)) AS id_decaissement,
       (SELECT MAX(x.statut) FROM tb_pr_decaissement x
         WHERE x.id_dossier = p.id_dossier AND x.exercice = p.exercice AND x.statut <> 'REJETEE_UEP') AS statut_decaissement
  FROM tb_pr_programmation p
  JOIN tb_bp_dossier d ON d.id_dossier = p.id_dossier
  JOIN tb_ip_fiche f   ON f.id_fiche = d.id_fiche
  LEFT JOIN tb_pr_vote vv ON vv.id_dossier = p.id_dossier AND vv.exercice = p.exercice AND vv.statut = 'APPROUVE';

CREATE OR REPLACE VIEW v_pr_activite AS
SELECT CAST(p.id_programmation AS NUMBER(10)) AS id_programmation,
       CAST(a.no_activite AS NUMBER(3))       AS no_activite,
       (SELECT x.titre FROM TABLE(d.activites) x WHERE x.ordre = a.no_activite) AS titre,
       a.description, a.resultats, a.indicateur, a.unite,
       CAST(a.quantite AS NUMBER(15,2))       AS quantite,
       CAST(a.cout_unitaire AS NUMBER(15,2))  AS cout_unitaire,
       a.mois,
       CAST(a.trimestres.t1 AS NUMBER(15,2))  AS t1,
       CAST(a.trimestres.t2 AS NUMBER(15,2))  AS t2,
       CAST(a.trimestres.t3 AS NUMBER(15,2))  AS t3,
       CAST(a.trimestres.t4 AS NUMBER(15,2))  AS t4
  FROM tb_pr_programmation p, TABLE(p.activites) a, tb_bp_dossier d
 WHERE d.id_dossier = p.id_dossier;

CREATE OR REPLACE VIEW v_pr_moyen AS
SELECT CAST(p.id_programmation AS NUMBER(10)) AS id_programmation,
       CAST(m.ordre AS NUMBER(3))             AS ordre,
       m.rubrique, m.detail,
       CAST(m.no_activite AS NUMBER(3))       AS no_activite,
       m.unite,
       CAST(m.quantite AS NUMBER(15,2))       AS quantite,
       CAST(m.cout_unitaire AS NUMBER(15,2))  AS cout_unitaire,
       CAST(m.repartition.tp  AS NUMBER(15,2)) AS tp,
       CAST(m.repartition.afc AS NUMBER(15,2)) AS afc,
       CAST(m.repartition.fp  AS NUMBER(15,2)) AS fp,
       CAST(m.repartition.pc  AS NUMBER(15,2)) AS pc,
       CAST(m.repartition.bi  AS NUMBER(15,2)) AS bi,
       CAST(m.repartition.mu  AS NUMBER(15,2)) AS mu,
       CAST(m.repartition.pr  AS NUMBER(15,2)) AS pr
  FROM tb_pr_programmation p, TABLE(p.moyens) m;

CREATE OR REPLACE VIEW v_pr_calendrier AS
SELECT CAST(p.id_programmation AS NUMBER(10)) AS id_programmation, c.categorie, c.groupe,
       CAST(c.montants.t1 AS NUMBER(15,2)) AS t1, CAST(c.montants.t2 AS NUMBER(15,2)) AS t2,
       CAST(c.montants.t3 AS NUMBER(15,2)) AS t3, CAST(c.montants.t4 AS NUMBER(15,2)) AS t4
  FROM tb_pr_programmation p, TABLE(p.calendrier) c;

CREATE OR REPLACE VIEW v_pr_role AS
SELECT CAST(p.id_programmation AS NUMBER(10)) AS id_programmation, CAST(r.ordre AS NUMBER(3)) AS ordre, r.responsabilites
  FROM tb_pr_programmation p, TABLE(p.roles) r;

CREATE OR REPLACE VIEW v_pr_agent AS
SELECT CAST(p.id_programmation AS NUMBER(10)) AS id_programmation, CAST(a.ordre AS NUMBER(3)) AS ordre,
       a.nom, a.fonction, a.type_agent
  FROM tb_pr_programmation p, TABLE(p.agents) a;

CREATE OR REPLACE VIEW v_pr_risque AS
SELECT CAST(p.id_programmation AS NUMBER(10)) AS id_programmation, CAST(r.ordre AS NUMBER(3)) AS ordre,
       r.description, r.nature, r.strategie
  FROM tb_pr_programmation p, TABLE(p.risques) r;

CREATE OR REPLACE VIEW v_pr_annexe AS
SELECT CAST(a.id_annexe AS NUMBER(10)) AS id_annexe,
       CAST(a.id_programmation AS NUMBER(10)) AS id_programmation,
       CAST(a.id_decaissement AS NUMBER(10))  AS id_decaissement,
       a.categorie, a.nom_fichier, a.type_mime, CAST(a.taille AS NUMBER(12)) AS taille,
       a.description, a.date_ajout, a.ajoute_par
  FROM tb_pr_annexe a;

CREATE OR REPLACE VIEW v_pr_historique AS
SELECT CAST(h.id_historique AS NUMBER(10)) AS id_historique,
       CAST(h.id_programmation AS NUMBER(10)) AS id_programmation,
       CAST(h.id_decaissement AS NUMBER(10))  AS id_decaissement,
       h.action, h.ancien_statut, h.nouveau_statut, h.commentaire, h.acteur_id, h.acteur_nom, h.date_action
  FROM tb_pr_historique h;

CREATE OR REPLACE VIEW v_pr_campagne AS
SELECT CAST(c.id_campagne AS NUMBER(10)) AS id_campagne, c.exercice, c.type_campagne, CAST(c.numero AS NUMBER(3)) AS numero,
       c.libelle, c.date_ouverture, c.date_limite, c.statut, c.ouverte_par_id, c.ouverte_par, c.date_cloture,
       CAST(c.est_ouverte() AS NUMBER(1)) AS est_ouverte
  FROM tb_pr_campagne c;

CREATE OR REPLACE VIEW v_pr_vote AS
SELECT CAST(v.id_vote AS NUMBER(10))    AS id_vote,
       CAST(v.id_dossier AS NUMBER(10)) AS id_dossier,
       d.code_dossier,
       f.titre_projet,
       d.ministere,
       v.exercice,
       CAST(v.numero AS NUMBER(3))      AS numero,
       v.type_loi, v.reference_loi, v.code_pip,
       CAST(v.montants.tp  AS NUMBER(17,2)) AS tp,
       CAST(v.montants.afc AS NUMBER(17,2)) AS afc,
       CAST(v.montants.fp  AS NUMBER(17,2)) AS fp,
       CAST(v.montants.pc  AS NUMBER(17,2)) AS pc,
       CAST(v.montants.bi  AS NUMBER(17,2)) AS bi,
       CAST(v.montants.mu  AS NUMBER(17,2)) AS mu,
       CAST(v.montants.pr  AS NUMBER(17,2)) AS pr,
       CAST(v.montants.total() AS NUMBER(17,2)) AS total,
       v.statut, v.commentaire,
       v.saisi_par_id, v.saisi_par, v.date_saisie,
       v.approuve_par_id, v.approuve_par, v.date_approbation, v.date_archivage
  FROM tb_pr_vote v
  JOIN tb_bp_dossier d ON d.id_dossier = v.id_dossier
  JOIN tb_ip_fiche f   ON f.id_fiche = d.id_fiche;

CREATE OR REPLACE VIEW v_pr_decaissement AS
SELECT CAST(x.id_decaissement AS NUMBER(10))  AS id_decaissement,
       x.code_decaissement,
       CAST(x.id_programmation AS NUMBER(10)) AS id_programmation,
       p.code_programmation,
       CAST(x.id_vote AS NUMBER(10))          AS id_vote,
       CAST(x.id_dossier AS NUMBER(10))       AS id_dossier,
       d.code_dossier,
       f.titre_projet,
       f.contact.nom_organisation              AS ministere_institution,
       x.exercice,
       CAST(x.montants.tp  AS NUMBER(17,2)) AS tp,
       CAST(x.montants.afc AS NUMBER(17,2)) AS afc,
       CAST(x.montants.fp  AS NUMBER(17,2)) AS fp,
       CAST(x.montants.pc  AS NUMBER(17,2)) AS pc,
       CAST(x.montants.bi  AS NUMBER(17,2)) AS bi,
       CAST(x.montants.mu  AS NUMBER(17,2)) AS mu,
       CAST(x.montants.pr  AS NUMBER(17,2)) AS pr,
       CAST(x.montant() AS NUMBER(17,2))    AS montant,
       x.statut, x.promoteur_id, x.promoteur_nom, x.ministere,
       x.date_creation, x.date_modification, x.date_soumission, x.date_validation,
       x.manques()                            AS manques,
       CAST(x.est_modifiable() AS NUMBER(1))  AS est_modifiable,
       (SELECT MAX(v.code_pip) KEEP (DENSE_RANK LAST ORDER BY v.date_approbation)
          FROM tb_pr_vote v
         WHERE v.id_dossier = x.id_dossier AND v.statut IN ('APPROUVE', 'ARCHIVE') AND v.code_pip IS NOT NULL) AS code_pip,
       CAST((SELECT COUNT(*) FROM tb_pr_annexe a WHERE a.id_decaissement = x.id_decaissement) AS NUMBER(10)) AS nb_annexes,
       CAST((SELECT COUNT(*) FROM tb_pr_grille g WHERE g.id_decaissement = x.id_decaissement) AS NUMBER(10)) AS nb_grilles
  FROM tb_pr_decaissement x
  JOIN tb_pr_programmation p ON p.id_programmation = x.id_programmation
  JOIN tb_bp_dossier d       ON d.id_dossier = x.id_dossier
  JOIN tb_ip_fiche f         ON f.id_fiche = d.id_fiche;

CREATE OR REPLACE VIEW v_pr_grille AS
SELECT CAST(g.id_grille AS NUMBER(10))        AS id_grille,
       g.domaine,
       CAST(g.id_programmation AS NUMBER(10)) AS id_programmation,
       CAST(g.id_decaissement AS NUMBER(10))  AS id_decaissement,
       CAST(g.numero AS NUMBER(3))            AS numero,
       NVL(p.code_programmation, x.code_decaissement) AS code_objet,
       NVL(p.statut, x.statut)                AS statut_objet,
       NVL(p.promoteur_id, x.promoteur_id)    AS promoteur_id,
       NVL(p.promoteur_nom, x.promoteur_nom)  AS promoteur_nom,
       g.statut,
       g.date_soumission_uep,
       g.date_reception_dip,
       g.commentaires_description,
       g.commentaires_generaux,
       g.decision,
       g.recommandations,
       g.analyste_id, g.analyste_nom, g.date_analyste,
       g.chef_id, g.chef_nom, g.date_chef,
       g.directeur_id, g.directeur_nom, g.date_directeur,
       g.date_creation, g.date_modification,
       g.ministere, g.titre_projet, g.code_projet, g.exercice, g.annee_projet,
       g.objectif_general, g.objectif_exercice, g.activites, g.duree,
       CAST(g.cout_total AS NUMBER(17,2))       AS cout_total,
       g.sources_financement,
       CAST(g.montant_exercice AS NUMBER(17,2)) AS montant_exercice,
       CAST(g.montant_cumule AS NUMBER(17,2))   AS montant_cumule,
       g.resultats_prevus,
       g.documents_annexes,
       g.anomalie()                             AS anomalie,
       CAST(g.nb_non() AS NUMBER(3))            AS nb_non
  FROM tb_pr_grille g
  LEFT JOIN tb_pr_programmation p ON p.id_programmation = g.id_programmation
  LEFT JOIN tb_pr_decaissement x  ON x.id_decaissement = g.id_decaissement;

CREATE OR REPLACE VIEW v_pr_grille_reponse AS
SELECT CAST(g.id_grille AS NUMBER(10)) AS id_grille, CAST(r.numero AS NUMBER(3)) AS numero,
       r.partie, r.question, r.reponse, r.commentaire
  FROM tb_pr_grille g, TABLE(g.reponses) r;

CREATE OR REPLACE VIEW v_pr_question AS
SELECT q.domaine, CAST(q.numero AS NUMBER(3)) AS numero, q.partie, q.libelle, q.origine, CAST(q.actif AS NUMBER(1)) AS actif
  FROM tb_pr_question q;
