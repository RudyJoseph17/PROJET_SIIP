-- =============================================================================
-- SIIP - Module "Identification projet" — VERSION 4
-- 21_v4_vues.sql : vues du référentiel de localisation (lecture EF Core)
-- =============================================================================

-- Référentiel pour les listes de saisie (fiches, Banque de projets) : ACTIF = 0 -> archivé
CREATE OR REPLACE VIEW v_ip_lieu AS
SELECT CAST(l.id_lieu AS NUMBER(6))      AS id_lieu,
       l.niveau,
       l.libelle,
       CAST(l.id_parent AS NUMBER(6))    AS id_parent,
       CAST(l.ordre AS NUMBER(5))        AS ordre,
       CAST(NVL(l.actif, 1) AS NUMBER(1)) AS actif
  FROM tb_ip_lieu l;

-- Écran d'administration : nombre de sous-niveaux et de fiches localisées dans chaque lieu
CREATE OR REPLACE VIEW v_ip_lieu_admin AS
SELECT CAST(l.id_lieu AS NUMBER(6))       AS id_lieu,
       l.niveau,
       l.libelle,
       CAST(l.id_parent AS NUMBER(6))     AS id_parent,
       CAST(l.ordre AS NUMBER(5))         AS ordre,
       CAST(NVL(l.actif, 1) AS NUMBER(1)) AS actif,
       CAST((SELECT COUNT(*) FROM tb_ip_lieu e WHERE e.id_parent = l.id_lieu) AS NUMBER(6)) AS nb_enfants,
       CAST(NVL(u.nb_fiches, 0) AS NUMBER(8)) AS nb_fiches
  FROM tb_ip_lieu l
  LEFT JOIN (SELECT id_lieu, COUNT(DISTINCT id_fiche) AS nb_fiches
               FROM (SELECT f.id_fiche, f.localisation.id_departement    AS id_lieu FROM tb_ip_fiche f
                     UNION ALL
                     SELECT f.id_fiche, f.localisation.id_arrondissement AS id_lieu FROM tb_ip_fiche f
                     UNION ALL
                     SELECT f.id_fiche, f.localisation.id_commune        AS id_lieu FROM tb_ip_fiche f
                     UNION ALL
                     SELECT f.id_fiche, f.localisation.id_section        AS id_lieu FROM tb_ip_fiche f)
              WHERE id_lieu IS NOT NULL
              GROUP BY id_lieu) u
    ON u.id_lieu = l.id_lieu;

-- Historique des modifications du référentiel
CREATE OR REPLACE VIEW v_ip_lieu_historique AS
SELECT CAST(h.id_historique AS NUMBER(10)) AS id_historique,
       CAST(h.id_lieu AS NUMBER(6))        AS id_lieu,
       h.action,
       h.ancienne_valeur,
       h.nouvelle_valeur,
       h.acteur_id,
       h.acteur_nom,
       h.date_action
  FROM tb_ip_lieu_historique h;
