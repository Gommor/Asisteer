using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Asisteer.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlanSoruSecimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowEnquiries",
                table: "Listings",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowEnquiries",
                table: "Listings");
        }
    }
}
