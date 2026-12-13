using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Asisteer.Data.Migrations
{
    /// <inheritdoc />
    public partial class EgitimDeneyim : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EducationJson",
                table: "MentorProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "ExperienceJson",
                table: "MentorProfiles",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EducationJson",
                table: "MentorProfiles");

            migrationBuilder.DropColumn(
                name: "ExperienceJson",
                table: "MentorProfiles");
        }
    }
}
