using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinikSistemi.Data.Migrations
{
    /// <inheritdoc />
    public partial class RandevuUcretiVeUzmanlikUzunlugu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Specialization",
                table: "Veterinarians",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "Appointments",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Mevcut randevulara, bağlı oldukları hizmetin şu anki ücreti yazılır.
            // Bundan sonra oluşturulan randevularda ücret, oluşturma anında saklanır.
            migrationBuilder.Sql(
                "UPDATE a SET a.Price = s.Price FROM Appointments a INNER JOIN ServiceItems s ON s.Id = a.ServiceItemId;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Price",
                table: "Appointments");

            migrationBuilder.AlterColumn<string>(
                name: "Specialization",
                table: "Veterinarians",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300);
        }
    }
}
