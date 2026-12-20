using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Asisteer.Data.Migrations
{
    /// <inheritdoc />
    public partial class EslestirmeV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CertificationsJson",
                table: "StudentProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "LanguagesJson",
                table: "StudentProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "ProjectsJson",
                table: "StudentProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<int>(
                name: "Band",
                table: "MatchResults",
                type: "integer",
                nullable: false,
                defaultValue: 4);

            migrationBuilder.AddColumn<string>(
                name: "EngineVersion",
                table: "MatchResults",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ReportJson",
                table: "MatchResults",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "LocationsJson",
                table: "Listings",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "RequirementsJson",
                table: "Listings",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.CreateTable(
                name: "MatchEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Rank = table.Column<int>(type: "integer", nullable: true),
                    EngineVersion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MatchEvents_ListingId_Kind",
                table: "MatchEvents",
                columns: new[] { "ListingId", "Kind" });

            // Eski ilanlar: becerilerin hepsi Gerekli, şehir tek konum (uzaktan ilanlarda konum yok). Önem sayı olarak yazılır (0 = Gerekli).
            migrationBuilder.Sql("""
                UPDATE "Listings" SET "RequirementsJson" = COALESCE(
                    (SELECT jsonb_agg(jsonb_build_object('skill', s, 'importance', 0)) FROM unnest("Skills") AS s), '[]'::jsonb);
                UPDATE "Listings" SET "LocationsJson" = jsonb_build_array(jsonb_build_object('city', "City"))
                    WHERE "City" <> '' AND "WorkMode" <> 0;
                """);
            // Eski eşleşmeler yeni motorla yeniden hesaplanır (sürüm boş kalır, arka plan işi doldurur).
            migrationBuilder.Sql("DELETE FROM \"MatchResults\";");

            migrationBuilder.CreateIndex(
                name: "IX_MatchEvents_StudentId_At",
                table: "MatchEvents",
                columns: new[] { "StudentId", "At" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MatchEvents");

            migrationBuilder.DropColumn(
                name: "CertificationsJson",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "LanguagesJson",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "ProjectsJson",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "Band",
                table: "MatchResults");

            migrationBuilder.DropColumn(
                name: "EngineVersion",
                table: "MatchResults");

            migrationBuilder.DropColumn(
                name: "ReportJson",
                table: "MatchResults");

            migrationBuilder.DropColumn(
                name: "LocationsJson",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "RequirementsJson",
                table: "Listings");
        }
    }
}
