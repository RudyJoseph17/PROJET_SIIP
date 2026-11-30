-- =============================================================================
-- SIIP - Module "Banque de projets"
-- 04_vues.sql : vues relationnelles lues par EF Core (lecture seule)
-- Les tables imbriquées du dossier sont dépliées par une vue chacune ; les méthodes
-- des types (progression, manques, coûts…) sont exposées en colonnes.
-- =============================================================================

-- Projets dont les études de projet sont validées (module Identification projet)
CREATE OR REPLACE VIEW v_bp_projet_eligible AS
SELECT CAST(f.id_fiche AS NUMBER(10))     AS id_fiche,
       f.code_fiche,
       f.titre_projet,
       f.contact.nom_organisation          AS ministere_institution,
       f.ministere,
       f.promoteur_id,
       f.promoteur_nom,
       ep.date_validation                  AS date_validation_projet,
       CAST(d.id_dossier AS NUMBER(10))    AS id_dossier
  FROM tb_ip_fiche f
  JOIN tb_ip_etude ep ON ep.id_fiche = f.id_fiche AND ep.phase = 'ETUDES_PROJET' AND ep.statut = 'APPROUVEE_DIP'
  LEFT JOIN tb_bp_dossier d ON d.id_fiche = f.id_fiche;

CREATE OR REPLACE VIEW v_bp_dossier AS
SELECT CAST(d.id_dossier AS NUMBER(10))  AS id_dossier,
       d.code_dossier,
       CAST(d.id_fiche AS NUMBER(10))    AS id_fiche,
       f.code_fiche,
       f.titre_projet,
       f.contact.nom_organisation         AS ministere_institution,
       d.statut,
       d.promoteur_id,
       d.promoteur_nom,
       d.ministere,
       -- 1.2 / 1.3 Référentiels
       CAST(d.id_grand_chantier      AS NUMBER(10)) AS id_grand_chantier,
       (SELECT r.libelle FROM tb_bp_referentiel r WHERE r.id_referentiel = d.id_grand_chantier)      AS grand_chantier,
       CAST(d.id_programme_psdh      AS NUMBER(10)) AS id_programme_psdh,
       (SELECT r.libelle FROM tb_bp_referentiel r WHERE r.id_referentiel = d.id_programme_psdh)      AS programme_psdh,
       CAST(d.id_sous_programme_psdh AS NUMBER(10)) AS id_sous_programme_psdh,
       (SELECT r.libelle FROM tb_bp_referentiel r WHERE r.id_referentiel = d.id_sous_programme_psdh) AS sous_programme_psdh,
       d.cible_prioritaire,
       CAST(d.id_programme_budg      AS NUMBER(10)) AS id_programme_budg,
       (SELECT NVL2(r.code, r.code || ' - ', '') || r.libelle FROM tb_bp_referentiel r WHERE r.id_referentiel = d.id_programme_budg)      AS programme_budg,
       CAST(d.id_sous_programme_budg AS NUMBER(10)) AS id_sous_programme_budg,
       (SELECT NVL2(r.code, r.code || ' - ', '') || r.libelle FROM tb_bp_referentiel r WHERE r.id_referentiel = d.id_sous_programme_budg) AS sous_programme_budg,
       d.historique,
       d.justification,
       d.objectif_general,
       CAST(d.population.garcons_directs   AS NUMBER(10)) AS garcons_directs,
       CAST(d.population.garcons_indirects AS NUMBER(10)) AS garcons_indirects,
       CAST(d.population.filles_directs    AS NUMBER(10)) AS filles_directs,
       CAST(d.population.filles_indirects  AS NUMBER(10)) AS filles_indirects,
       CAST(d.population.hommes_directs    AS NUMBER(10)) AS hommes_directs,
       CAST(d.population.hommes_indirects  AS NUMBER(10)) AS hommes_indirects,
       CAST(d.population.femmes_directs    AS NUMBER(10)) AS femmes_directs,
       CAST(d.population.femmes_indirects  AS NUMBER(10)) AS femmes_indirects,
       d.population_description,
       d.groupes_vulnerables,
       d.echelon,
       d.type_localisation,
       d.gps,
       CAST(d.duree_mois AS NUMBER(4))   AS duree_mois,
       d.biens_services_locaux,
       d.benefices_indirects,
       d.genre,
       CAST(NVL(d.aucun_recurrent, 0) AS NUMBER(1)) AS aucun_recurrent,
       d.structure_execution,
       d.structure_post_projet,
       d.accords_prealables,
       d.lois_decrets,
       d.aspects_juridiques,
       CAST(NVL(d.aucun_marche, 0) AS NUMBER(1)) AS aucun_marche,
       d.conclusion_rappel,
       d.conclusion_motifs,
       d.date_creation,
       d.date_modification,
       d.date_soumission,
       d.date_inscription,
       -- Partie 2 : description des études validées (module Identification projet)
       (SELECT e.description FROM tb_ip_etude e WHERE e.id_fiche = d.id_fiche AND e.phase = 'PREFAISABILITE') AS description_prefaisabilite,
       (SELECT e.date_validation FROM tb_ip_etude e WHERE e.id_fiche = d.id_fiche AND e.phase = 'PREFAISABILITE') AS date_validation_prefaisabilite,
       (SELECT e.description FROM tb_ip_etude e WHERE e.id_fiche = d.id_fiche AND e.phase = 'FAISABILITE')    AS description_faisabilite,
       (SELECT e.date_validation FROM tb_ip_etude e WHERE e.id_fiche = d.id_fiche AND e.phase = 'FAISABILITE')    AS date_validation_faisabilite,
       (SELECT e.date_validation FROM tb_ip_etude e WHERE e.id_fiche = d.id_fiche AND e.phase = 'ETUDES_PROJET')  AS date_validation_projet,
       -- Méthodes du type
       CAST(d.cout_total()        AS NUMBER(17,2)) AS cout_total,
       CAST(d.financement_total() AS NUMBER(17,2)) AS financement_total,
       CAST(d.recurrent_total()   AS NUMBER(17,2)) AS recurrent_total,
       d.manques()                                 AS manques,
       CAST(d.progression()       AS NUMBER(3))    AS progression,
       CAST(d.est_modifiable()    AS NUMBER(1))    AS est_modifiable,
       CAST((SELECT COUNT(*) FROM tb_bp_annexe a WHERE a.id_dossier = d.id_dossier) AS NUMBER(10)) AS nb_annexes,
       CAST((SELECT COUNT(*) FROM tb_bp_grille g WHERE g.id_dossier = d.id_dossier) AS NUMBER(10)) AS nb_grilles
  FROM tb_bp_dossier d
  JOIN tb_ip_fiche f ON f.id_fiche = d.id_fiche;

CREATE OR REPLACE VIEW v_bp_objectif AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(o.ordre AS NUMBER(3)) AS ordre, o.texte
  FROM tb_bp_dossier d, TABLE(d.objectifs) o;

CREATE OR REPLACE VIEW v_bp_effet AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(e.ordre AS NUMBER(3)) AS ordre, e.effet, e.indicateur
  FROM tb_bp_dossier d, TABLE(d.effets) e;

CREATE OR REPLACE VIEW v_bp_extrant AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(x.ordre AS NUMBER(3)) AS ordre,
       x.extrant, x.indicateur, x.unite, x.cible
  FROM tb_bp_dossier d, TABLE(d.extrants) x;

CREATE OR REPLACE VIEW v_bp_site AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(s.ordre AS NUMBER(3)) AS ordre,
       CAST(s.id_departement    AS NUMBER(6)) AS id_departement,
       CAST(s.id_arrondissement AS NUMBER(6)) AS id_arrondissement,
       CAST(s.id_commune        AS NUMBER(6)) AS id_commune,
       CAST(s.id_section        AS NUMBER(6)) AS id_section,
       (SELECT l.libelle FROM tb_ip_lieu l WHERE l.id_lieu = s.id_departement)    AS departement,
       (SELECT l.libelle FROM tb_ip_lieu l WHERE l.id_lieu = s.id_arrondissement) AS arrondissement,
       (SELECT l.libelle FROM tb_ip_lieu l WHERE l.id_lieu = s.id_commune)        AS commune,
       (SELECT l.libelle FROM tb_ip_lieu l WHERE l.id_lieu = s.id_section)        AS section_communale,
       s.localite
  FROM tb_bp_dossier d, TABLE(d.sites) s;

CREATE OR REPLACE VIEW v_bp_emploi AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(e.ordre AS NUMBER(3)) AS ordre,
       e.type_emploi, e.description, e.periode,
       CAST(e.hommes AS NUMBER(8)) AS hommes, CAST(e.femmes AS NUMBER(8)) AS femmes, e.localisation
  FROM tb_bp_dossier d, TABLE(d.emplois) e;

CREATE OR REPLACE VIEW v_bp_activite AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(a.ordre AS NUMBER(3)) AS ordre,
       a.titre, a.description, a.resultats, a.unite,
       CAST(a.quantite AS NUMBER(15,2)) AS quantite, CAST(a.cout_unitaire AS NUMBER(15,2)) AS cout_unitaire,
       a.annees
  FROM tb_bp_dossier d, TABLE(d.activites) a;

CREATE OR REPLACE VIEW v_bp_cout AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier,
       CAST(c.no_activite AS NUMBER(3)) AS no_activite, CAST(c.ordre AS NUMBER(3)) AS ordre, c.rubrique,
       c.montants.a1 AS a1, c.montants.a2 AS a2, c.montants.a3 AS a3, c.montants.a4 AS a4, c.montants.a5 AS a5,
       c.montants.a6 AS a6, c.montants.a7 AS a7, c.montants.a8 AS a8, c.montants.a9 AS a9, c.montants.a10 AS a10
  FROM tb_bp_dossier d, TABLE(d.couts) c;

CREATE OR REPLACE VIEW v_bp_recurrent AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, r.groupe,
       r.montants.a1 AS a1, r.montants.a2 AS a2, r.montants.a3 AS a3, r.montants.a4 AS a4, r.montants.a5 AS a5,
       r.montants.a6 AS a6, r.montants.a7 AS a7, r.montants.a8 AS a8, r.montants.a9 AS a9, r.montants.a10 AS a10
  FROM tb_bp_dossier d, TABLE(d.recurrents) r;

CREATE OR REPLACE VIEW v_bp_phase AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, p.groupe,
       CAST(p.elaboration AS NUMBER(15,2)) AS elaboration, CAST(p.planification AS NUMBER(15,2)) AS planification,
       CAST(p.evaluation AS NUMBER(15,2)) AS evaluation
  FROM tb_bp_dossier d, TABLE(d.phases) p;

CREATE OR REPLACE VIEW v_bp_source AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(s.ordre AS NUMBER(3)) AS ordre,
       s.categorie, s.source_fin, s.bailleur, s.type_financement,
       s.montants.a1 AS a1, s.montants.a2 AS a2, s.montants.a3 AS a3, s.montants.a4 AS a4, s.montants.a5 AS a5,
       s.montants.a6 AS a6, s.montants.a7 AS a7, s.montants.a8 AS a8, s.montants.a9 AS a9, s.montants.a10 AS a10
  FROM tb_bp_dossier d, TABLE(d.sources) s;

CREATE OR REPLACE VIEW v_bp_partie AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(p.ordre AS NUMBER(3)) AS ordre,
       p.role_partie, p.nom, p.description_role, p.type_organisation, p.portee,
       p.contact_nom, p.contact_titre, p.adresse, p.telephone, p.site_web, p.courriel
  FROM tb_bp_dossier d, TABLE(d.parties) p;

CREATE OR REPLACE VIEW v_bp_cadre AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, c.niveau, c.indicateurs, c.moyens_verification, c.hypotheses
  FROM tb_bp_dossier d, TABLE(d.cadre) c;

CREATE OR REPLACE VIEW v_bp_marche AS
SELECT CAST(d.id_dossier AS NUMBER(10)) AS id_dossier, CAST(m.ordre AS NUMBER(3)) AS ordre,
       m.objet, m.nature, m.mode_passation, CAST(m.montant AS NUMBER(15,2)) AS montant,
       CAST(m.no_activite AS NUMBER(3)) AS no_activite, m.date_lancement, m.date_attribution
  FROM tb_bp_dossier d, TABLE(d.marches) m;

CREATE OR REPLACE VIEW v_bp_annexe AS
SELECT CAST(a.id_annexe AS NUMBER(10)) AS id_annexe, CAST(a.id_dossier AS NUMBER(10)) AS id_dossier,
       a.categorie, a.nom_fichier, a.type_mime, CAST(a.taille AS NUMBER(12)) AS taille,
       a.description, a.date_ajout, a.ajoute_par
  FROM tb_bp_annexe a;

CREATE OR REPLACE VIEW v_bp_historique AS
SELECT CAST(h.id_historique AS NUMBER(10)) AS id_historique, CAST(h.id_dossier AS NUMBER(10)) AS id_dossier,
       h.action, h.ancien_statut, h.nouveau_statut, h.commentaire, h.acteur_id, h.acteur_nom, h.date_action
  FROM tb_bp_historique h;

CREATE OR REPLACE VIEW v_bp_grille AS
SELECT CAST(g.id_grille AS NUMBER(10))  AS id_grille,
       CAST(g.id_dossier AS NUMBER(10)) AS id_dossier,
       CAST(g.numero AS NUMBER(3))      AS numero,
       d.code_dossier,
       f.code_fiche,
       f.titre_projet,
       f.contact.nom_organisation        AS ministere_institution,
       d.statut                          AS statut_dossier,
       d.promoteur_nom,
       g.statut,
       g.date_soumission_uep,
       g.date_reception_dip,
       g.commentaires_generaux,
       g.decision,
       g.recommandations,
       g.analyste_id, g.analyste_nom, g.date_analyste,
       g.chef_id, g.chef_nom, g.date_chef,
       g.directeur_id, g.directeur_nom, g.date_directeur,
       g.date_creation,
       g.date_modification,
       -- Brève description copiée du dossier (v2)
       g.ministere,
       g.titre_projet                    AS titre_copie,
       g.code_projet,
       g.localisation,
       g.departements,
       g.departement,
       g.arrondissement,
       g.commune,
       g.section_communale,
       g.localite,
       g.milieu,
       g.echelon,
       g.objectif_general,
       g.objectifs_specifiques,
       g.activites,
       g.duree,
       CAST(g.cout_total AS NUMBER(17,2)) AS cout_total,
       g.sources_financement,
       g.resultats_prevus,
       g.realisations,
       g.commentaires_description,
       g.anomalie()                      AS anomalie,
       CAST(g.nb_non() AS NUMBER(3))     AS nb_non
  FROM tb_bp_grille g
  JOIN tb_bp_dossier d ON d.id_dossier = g.id_dossier
  JOIN tb_ip_fiche f   ON f.id_fiche = d.id_fiche;

CREATE OR REPLACE VIEW v_bp_grille_reponse AS
SELECT CAST(g.id_grille AS NUMBER(10)) AS id_grille, CAST(r.numero AS NUMBER(3)) AS numero,
       r.partie, r.question, r.reponse, r.commentaire
  FROM tb_bp_grille g, TABLE(g.reponses) r;

CREATE OR REPLACE VIEW v_bp_referentiel AS
SELECT CAST(r.id_referentiel AS NUMBER(10)) AS id_referentiel, r.domaine, r.niveau, r.code, r.libelle,
       CAST(r.id_parent AS NUMBER(10)) AS id_parent, r.ministere,
       CAST(NVL(r.ordre, 0) AS NUMBER(5)) AS ordre, CAST(r.actif AS NUMBER(1)) AS actif,
       CAST((SELECT COUNT(*) FROM tb_bp_dossier d
              WHERE r.id_referentiel IN (d.id_grand_chantier, d.id_programme_psdh, d.id_sous_programme_psdh,
                                         d.id_programme_budg, d.id_sous_programme_budg)) AS NUMBER(10)) AS nb_utilisations
  FROM tb_bp_referentiel r;

CREATE OR REPLACE VIEW v_bp_rubrique AS
SELECT r.code, r.libelle, r.groupe, CAST(r.ordre AS NUMBER(5)) AS ordre, r.source_doc, CAST(r.actif AS NUMBER(1)) AS actif
  FROM tb_bp_rubrique r;

CREATE OR REPLACE VIEW v_bp_question AS
SELECT CAST(q.numero AS NUMBER(3)) AS numero, q.partie, q.libelle, CAST(q.actif AS NUMBER(1)) AS actif
  FROM tb_bp_question q;
