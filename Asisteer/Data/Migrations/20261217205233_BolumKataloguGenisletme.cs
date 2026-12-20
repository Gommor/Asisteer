using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Asisteer.Data.Migrations
{
    /// <inheritdoc />
    public partial class BolumKataloguGenisletme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Departments",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 82, "Elektrik Mühendisliği" },
                    { 83, "Elektronik ve Haberleşme Mühendisliği" },
                    { 84, "Kontrol ve Otomasyon Mühendisliği" },
                    { 85, "Enerji Sistemleri Mühendisliği" },
                    { 86, "Metalurji ve Malzeme Mühendisliği" },
                    { 87, "Maden Mühendisliği" },
                    { 88, "Petrol ve Doğal Gaz Mühendisliği" },
                    { 89, "Jeofizik Mühendisliği" },
                    { 90, "Fizik Mühendisliği" },
                    { 91, "Biyomühendislik" },
                    { 92, "Tekstil Mühendisliği" },
                    { 93, "Otomotiv Mühendisliği" },
                    { 94, "Gemi İnşaatı ve Gemi Makineleri Mühendisliği" },
                    { 95, "İmalat Mühendisliği" },
                    { 96, "Biyosistem Mühendisliği" },
                    { 97, "Bilgisayar ve Öğretim Teknolojileri Eğitimi" },
                    { 98, "İngilizce Öğretmenliği" },
                    { 99, "Türkçe Öğretmenliği" },
                    { 100, "Sosyal Bilgiler Öğretmenliği" },
                    { 101, "Özel Eğitim Öğretmenliği" },
                    { 102, "Ebelik" },
                    { 103, "Gastronomi ve Mutfak Sanatları" },
                    { 104, "Sanat Tarihi" },
                    { 105, "Çalışma Ekonomisi ve Endüstri İlişkileri" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 82);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 83);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 84);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 85);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 86);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 87);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 88);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 89);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 90);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 91);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 92);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 93);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 94);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 95);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 96);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 97);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 98);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 99);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 100);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 101);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 102);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 103);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 104);

            migrationBuilder.DeleteData(
                table: "Departments",
                keyColumn: "Id",
                keyValue: 105);
        }
    }
}
