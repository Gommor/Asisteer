using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Asisteer.Data.Migrations
{
    /// <inheritdoc />
    public partial class EslestirmeGeriBildirimVeIsimsizInceleme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "FitDigest",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FitDigestSentAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "SavedSearches",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Band",
                table: "MatchEvents",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "BlindReview",
                table: "Listings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeclinedAt",
                table: "Applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectReason",
                table: "Applications",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RevealedAt",
                table: "Applications",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FitDigest",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "FitDigestSentAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "SavedSearches");

            migrationBuilder.DropColumn(
                name: "Band",
                table: "MatchEvents");

            migrationBuilder.DropColumn(
                name: "BlindReview",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "DeclinedAt",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "RejectReason",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "RevealedAt",
                table: "Applications");
        }
    }
}
