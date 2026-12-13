using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Asisteer.Data.Migrations
{
    /// <inheritdoc />
    public partial class OgrenciEgitimDeneyim : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EducationJson",
                table: "StudentProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "ExperienceJson",
                table: "StudentProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EducationJson",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "ExperienceJson",
                table: "StudentProfiles");
        }
    }
}
