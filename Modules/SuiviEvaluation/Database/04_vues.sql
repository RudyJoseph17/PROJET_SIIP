-- =============================================================================
-- SIIP - Module "Suivi-évaluation"
-- 04_vues.sql : vues relationnelles lues par EF Core (lecture seule)
-- Les données de la Banque de projets et de la Programmation sont lues ici ; les montants agrégés
-- (situation financière, tableaux FIOP, bilans) sont calculés en .NET à partir des lignes de ces vues.
-- Les vues V_PR_ACTIVITE, V_PR_MOYEN et V_PR_CALENDRIER du module Programmation sont lues telles quelles.
-- =============================================================================

-- Projets ayant au moins une programmation validée
CREATE OR REPLACE VIEW v_se_projet AS
SELECT CAST(d.id_dossier AS NUMBER(10))               AS id_dossier,
       d.code_dossier,
       f.titre_projet,
       f.contact.nom_organisation                      AS ministere_institution,
       d.ministere,
       d.promoteur_id,
       d.promoteur_nom,
       CAST(d.duree_mois AS NUMBER(4))                 AS duree_mois,
       CAST(d.cout_total() AS NUMBER(17,2))            AS cout_total,
       CAST(f_se_prevision(d.id_dossier, NULL, 'RN') AS NUMBER(17,2)) AS cout_rn,
       CAST(f_se_prevision(d.id_dossier, NULL, 'RE') AS NUMBER(17,2)) AS cout_re,
       d.date_inscription,
       d.historique,
       d.justification,
       d.objectif_general,
       d.population_description,
       (SELECT MAX(v.code_pip) KEEP (DENSE_RANK LAST ORDER BY v.date_approbation)
          FROM tb_pr_vote v
         WHERE v.id_dossier = d.id_dossier AND v.statut IN ('APPROUVE', 'ARCHIVE') AND v.code_pip IS NOT NULL) AS code_pip,
       -- Date de démarrage effective
       s.date_demarrage,
       s.type_investissement,
       s.statut                                        AS statut_demarrage,
       s.saisi_par                                     AS demarrage_saisi_par,
       s.date_saisie                                   AS demarrage_date_saisie,
       s.valide_par                                    AS demarrage_valide_par,
       s.date_validation                               AS demarrage_date_validation,
       CASE WHEN s.date_demarrage IS NOT NULL THEN ADD_MONTHS(s.date_demarrage, d.duree_mois) END AS date_fin_prevue,
       -- Cumuls (autorisations validées = décaissements ; dépenses validées)
       CAST(f_se_decaisse(d.id_dossier, NULL, NULL) AS NUMBER(17,2)) AS decaisse_total,
       CAST((SELECT NVL(SUM(x.montant), 0) FROM tb_se_depense x
              WHERE x.id_dossier = d.id_dossier AND x.statut = 'VALIDE') AS NUMBER(17,2)) AS depense_total,
       (SELECT MIN(p.exercice) FROM tb_pr_programmation p
         WHERE p.id_dossier = d.id_dossier AND p.statut IN ('APPROUVEE_DIP', 'ARCHIVEE')) AS premier_exercice
  FROM tb_bp_dossier d
  JOIN tb_ip_fiche f ON f.id_fiche = d.id_fiche
  LEFT JOIN tb_se_demarrage s ON s.id_dossier = d.id_dossier
 WHERE d.statut = 'APPROUVEE_DIP'
   AND EXISTS (SELECT 1 FROM tb_pr_programmation p WHERE p.id_dossier = d.id_dossier AND p.statut = 'APPROUVEE_DIP');

-- Prévisions du dossier par source de financement (Banque de projets 4.4)
CREATE OR REPLACE VIEW v_se_projet_source AS
SELECT CAST(d.id_dossier AS NUMBER(10))      AS id_dossier,
       f_se_source_bp(s.source_fin)           AS source,
       MAX(s.categorie)                       AS categorie,
       MAX(s.type_financement)                AS type_financement,
       LISTAGG(s.bailleur, ', ') WITHIN GROUP (ORDER BY s.ordre) AS bailleurs,
       CAST(SUM(s.montants.total()) AS NUMBER(17,2)) AS prevision
  FROM tb_bp_dossier d, TABLE(d.sources) s
 GROUP BY d.id_dossier, f_se_source_bp(s.source_fin);

-- Activités du dossier : quantité et coût sur la durée totale
CREATE OR REPLACE VIEW v_se_projet_activite AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier,
       CAST(a.ordre AS NUMBER(3))       AS ordre,
       a.titre, a.description, a.resultats, a.unite,
       CAST(a.quantite AS NUMBER(15,2)) AS quantite,
       CAST(d.cout_activite(a.ordre) AS NUMBER(17,2)) AS cout
  FROM tb_bp_dossier d, TABLE(d.activites) a;

-- Coût prévu par article budgétaire (Banque de projets 4.1)
CREATE OR REPLACE VIEW v_se_projet_rubrique AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier,
       c.rubrique,
       CAST(SUM(c.montants.total()) AS NUMBER(17,2)) AS montant
  FROM tb_bp_dossier d, TABLE(d.couts) c
 GROUP BY d.id_dossier, c.rubrique;

-- Coût prévu par année du projet (FIOP 38, colonne « Prévisionnel »)
CREATE OR REPLACE VIEW v_se_projet_annee AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier,
       CAST(n.annee AS NUMBER(2))       AS annee,
       CAST(SUM(NVL(c.montants.annee(n.annee), 0)) AS NUMBER(17,2)) AS montant
  FROM tb_bp_dossier d, TABLE(d.couts) c, (SELECT LEVEL AS annee FROM dual CONNECT BY LEVEL <= 10) n
 GROUP BY d.id_dossier, n.annee;

-- Exercices aux montants votés approuvés (référence de la loi de finances publiée au Moniteur)
CREATE OR REPLACE VIEW v_se_exercice AS
SELECT CAST(v.id_vote AS NUMBER(10))    AS id_vote,
       CAST(v.id_dossier AS NUMBER(10)) AS id_dossier,
       v.exercice,
       v.type_loi,
       v.reference_loi,
       v.code_pip,
       v.date_approbation,
       CAST(v.montants.tp  AS NUMBER(17,2)) AS tp,
       CAST(v.montants.afc AS NUMBER(17,2)) AS afc,
       CAST(v.montants.fp  AS NUMBER(17,2)) AS fp,
       CAST(v.montants.pc  AS NUMBER(17,2)) AS pc,
       CAST(v.montants.bi  AS NUMBER(17,2)) AS bi,
       CAST(v.montants.mu  AS NUMBER(17,2)) AS mu,
       CAST(v.montants.pr  AS NUMBER(17,2)) AS pr,
       CAST(v.montants.total() AS NUMBER(17,2)) AS total,
       CAST(f_se_programmation(v.id_dossier, v.exercice) AS NUMBER(10)) AS id_programmation
  FROM tb_pr_vote v
 WHERE v.statut = 'APPROUVE';

CREATE OR REPLACE VIEW v_se_autorisation AS
SELECT CAST(a.id_autorisation AS NUMBER(10)) AS id_autorisation,
       CAST(a.id_dossier AS NUMBER(10))      AS id_dossier,
       a.exercice, a.date_autorisation, a.reference, a.source,
       f_se_categorie(a.source)              AS categorie,
       CAST(a.montant AS NUMBER(17,2))       AS montant,
       a.objet, a.statut, a.promoteur_id, a.promoteur_nom, a.ministere,
       a.date_creation, a.date_modification, a.date_soumission, a.date_validation,
       CAST(f_se_trimestre(a.date_autorisation) AS NUMBER(1)) AS trimestre,
       CAST(f_se_mois(a.date_autorisation) AS NUMBER(2))      AS mois,
       a.manques()                           AS manques,
       CAST(a.est_modifiable() AS NUMBER(1)) AS est_modifiable
  FROM tb_se_autorisation a;

CREATE OR REPLACE VIEW v_se_depense AS
SELECT CAST(x.id_depense AS NUMBER(10))  AS id_depense,
       CAST(x.id_dossier AS NUMBER(10))  AS id_dossier,
       x.exercice, x.date_depense, x.reference, x.description, x.beneficiaire,
       CAST(x.no_activite AS NUMBER(3))  AS no_activite,
       x.rubrique,
       (SELECT r.groupe FROM tb_bp_rubrique r WHERE r.code = x.rubrique) AS groupe,
       x.source,
       f_se_categorie(x.source)          AS categorie,
       CAST(x.montant AS NUMBER(17,2))   AS montant,
       x.statut, x.promoteur_id, x.promoteur_nom, x.ministere,
       x.date_creation, x.date_modification, x.date_soumission, x.date_validation,
       CAST(f_se_trimestre(x.date_depense) AS NUMBER(1)) AS trimestre,
       CAST(f_se_mois(x.date_depense) AS NUMBER(2))      AS mois,
       x.manques()                           AS manques,
       CAST(x.est_modifiable() AS NUMBER(1)) AS est_modifiable
  FROM tb_se_depense x;

CREATE OR REPLACE VIEW v_se_cheque AS
SELECT CAST(c.id_dossier AS NUMBER(10)) AS id_dossier, c.exercice, c.source,
       CAST(c.montant AS NUMBER(17,2))  AS montant, c.saisi_par, c.date_saisie
  FROM tb_se_cheque c;

CREATE OR REPLACE VIEW v_se_rapport AS
SELECT CAST(r.id_rapport AS NUMBER(10))  AS id_rapport,
       r.code_rapport,
       r.type_rapport,
       CAST(r.id_dossier AS NUMBER(10))  AS id_dossier,
       d.code_dossier,
       f.titre_projet,
       f.contact.nom_organisation         AS ministere_institution,
       r.exercice,
       CAST(r.trimestre AS NUMBER(1))    AS trimestre,
       r.statut, r.promoteur_id, r.promoteur_nom, r.ministere,
       r.date_creation, r.date_modification, r.date_soumission, r.date_validation,
       r.debut_periode()                 AS debut_periode,
       r.fin_periode()                   AS fin_periode,
       r.echeance()                      AS echeance,
       r.manques()                       AS manques,
       r.avertissements()                AS avertissements,
       CAST(r.progression() AS NUMBER(3))    AS progression,
       CAST(r.est_modifiable() AS NUMBER(1)) AS est_modifiable,
       CAST((SELECT COUNT(*) FROM tb_se_annexe a WHERE a.id_rapport = r.id_rapport) AS NUMBER(10)) AS nb_annexes,
       CAST((SELECT COUNT(*) FROM tb_se_grille g WHERE g.id_rapport = r.id_rapport) AS NUMBER(10)) AS nb_grilles,
       (SELECT MAX(g.statut) FROM tb_se_grille g WHERE g.id_rapport = r.id_rapport AND g.statut <> 'APPROUVEE') AS statut_grille
  FROM tb_se_rapport r
  JOIN tb_bp_dossier d ON d.id_dossier = r.id_dossier
  JOIN tb_ip_fiche f   ON f.id_fiche = d.id_fiche;

CREATE OR REPLACE VIEW v_se_rapport_texte AS
SELECT CAST(r.id_rapport AS NUMBER(10)) AS id_rapport, t.cle, t.texte
  FROM tb_se_rapport r, TABLE(r.textes) t;

CREATE OR REPLACE VIEW v_se_rapport_physique AS
SELECT CAST(r.id_rapport AS NUMBER(10)) AS id_rapport, CAST(p.no_activite AS NUMBER(3)) AS no_activite,
       CAST(p.quantite AS NUMBER(15,2)) AS quantite, p.resultats, p.ecarts, p.remarques
  FROM tb_se_rapport r, TABLE(r.physique) p;

CREATE OR REPLACE VIEW v_se_rapport_balance AS
SELECT CAST(r.id_rapport AS NUMBER(10)) AS id_rapport, b.source, b.exercice, CAST(b.montant AS NUMBER(17,2)) AS montant
  FROM tb_se_rapport r, TABLE(r.balance) b;

CREATE OR REPLACE VIEW v_se_annexe AS
SELECT CAST(a.id_annexe AS NUMBER(10))  AS id_annexe,
       CAST(a.id_rapport AS NUMBER(10)) AS id_rapport,
       a.categorie, a.nom_fichier, a.type_mime, CAST(a.taille AS NUMBER(12)) AS taille,
       a.description, a.date_ajout, a.ajoute_par
  FROM tb_se_annexe a;

CREATE OR REPLACE VIEW v_se_historique AS
SELECT CAST(h.id_historique AS NUMBER(10)) AS id_historique,
       h.objet,
       CAST(h.id_objet AS NUMBER(10))      AS id_objet,
       CAST(h.id_dossier AS NUMBER(10))    AS id_dossier,
       h.action, h.ancien_statut, h.nouveau_statut, h.commentaire, h.acteur_id, h.acteur_nom, h.date_action
  FROM tb_se_historique h;

CREATE OR REPLACE VIEW v_se_grille AS
SELECT CAST(g.id_grille AS NUMBER(10))  AS id_grille,
       CAST(g.id_rapport AS NUMBER(10)) AS id_rapport,
       CAST(g.numero AS NUMBER(3))      AS numero,
       g.statut,
       g.reference, g.historique,
       CAST(g.formule AS NUMBER(1))     AS formule,
       g.docs_admin, g.analyse_admin, g.docs_reporting, g.analyse_reporting,
       g.conclusion, g.recommandations, g.decision,
       g.analyste_id, g.analyste_nom, g.date_analyste,
       g.chef_id, g.chef_nom, g.date_chef,
       g.directeur_id, g.directeur_nom, g.date_directeur,
       g.date_creation, g.date_modification,
       g.ministere, g.titre_projet, g.code_projet, g.exercice, g.document,
       g.anomalie()                     AS anomalie,
       r.type_rapport,
       CAST(r.trimestre AS NUMBER(1))   AS trimestre,
       r.statut                         AS statut_rapport,
       r.code_rapport,
       CAST(r.id_dossier AS NUMBER(10)) AS id_dossier,
       r.promoteur_id
  FROM tb_se_grille g
  JOIN tb_se_rapport r ON r.id_rapport = g.id_rapport;
