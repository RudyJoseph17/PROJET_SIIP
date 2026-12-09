using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Infrastructure.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Référentiel des ministères / institutions et de leurs entités (listes de l'enregistrement des
    /// utilisateurs) et historique de leurs modifications. Les données initiales (fichier
    /// LISTES_ORGANISMES.xlsx) sont chargées au démarrage par IdentitySeeder si la table est vide.
    /// N.B. : les écarts BOOLEAN / NUMBER(1) des colonnes d'AspNetUsers entre IdentityInit1 et le modèle
    /// actuel (convertisseur booléen) ne sont volontairement PAS traités ici.
    /// </summary>
    public partial class ReferentielOrganismes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {





            migrationBuilder.CreateTable(
                name: "HistoriqueOrganismes",
                columns: table => new
                {
                    IdHistorique = table.Column<long>(type: "NUMBER(19)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TypeElement = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    IdElement = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Action = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    AncienneValeur = table.Column<string>(type: "NVARCHAR2(400)", maxLength: 400, nullable: true),
                    NouvelleValeur = table.Column<string>(type: "NVARCHAR2(400)", maxLength: 400, nullable: true),
                    ActeurId = table.Column<string>(type: "NVARCHAR2(450)", maxLength: 450, nullable: true),
                    ActeurNom = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    DateAction = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoriqueOrganismes", x => x.IdHistorique);
                });

            migrationBuilder.CreateTable(
                name: "Ministeres",
                columns: table => new
                {
                    IdMinistere = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    Nom = table.Column<string>(type: "NVARCHAR2(250)", maxLength: 250, nullable: false),
                    Sigle = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Ordre = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Actif = table.Column<short>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ministeres", x => x.IdMinistere);
                });

            migrationBuilder.CreateTable(
                name: "Entites",
                columns: table => new
                {
                    IdEntite = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    IdMinistere = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Nom = table.Column<string>(type: "NVARCHAR2(250)", maxLength: 250, nullable: false),
                    Sigle = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Ordre = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Actif = table.Column<short>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entites", x => x.IdEntite);
                    table.ForeignKey(
                        name: "FK_Entites_Ministeres_IdMinistere",
                        column: x => x.IdMinistere,
                        principalTable: "Ministeres",
                        principalColumn: "IdMinistere",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Entites_IdMinistere_Nom",
                table: "Entites",
                columns: new[] { "IdMinistere", "Nom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HistoriqueOrganismes_TypeElement_IdElement",
                table: "HistoriqueOrganismes",
                columns: new[] { "TypeElement", "IdElement" });

            migrationBuilder.CreateIndex(
                name: "IX_Ministeres_Nom",
                table: "Ministeres",
                column: "Nom",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Entites");

            migrationBuilder.DropTable(
                name: "HistoriqueOrganismes");

            migrationBuilder.DropTable(
                name: "Ministeres");





        }
    }
}
