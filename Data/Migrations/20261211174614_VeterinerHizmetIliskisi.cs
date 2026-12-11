using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinikSistemi.Data.Migrations
{
    /// <inheritdoc />
    public partial class VeterinerHizmetIliskisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VeterinarianServiceItems",
                columns: table => new
                {
                    ServiceItemsId = table.Column<int>(type: "int", nullable: false),
                    VeterinariansId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinarianServiceItems", x => new { x.ServiceItemsId, x.VeterinariansId });
                    table.ForeignKey(
                        name: "FK_VeterinarianServiceItems_ServiceItems_ServiceItemsId",
                        column: x => x.ServiceItemsId,
                        principalTable: "ServiceItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VeterinarianServiceItems_Veterinarians_VeterinariansId",
                        column: x => x.VeterinariansId,
                        principalTable: "Veterinarians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VeterinarianServiceItems_VeterinariansId",
                table: "VeterinarianServiceItems",
                column: "VeterinariansId");

            // Mevcut veritabanlarında randevu akışı bozulmasın diye: ilişki eklenmeden önceki
            // her veteriner, kendi kliniğindeki tüm hizmetleri verebilir kabul edilir.
            // Admin daha sonra panelden bu listeyi daraltabilir. (Boş veritabanında hiçbir şey eklemez.)
            migrationBuilder.Sql(@"
                INSERT INTO VeterinarianServiceItems (ServiceItemsId, VeterinariansId)
                SELECT s.Id, v.Id
                FROM Veterinarians v
                INNER JOIN ServiceItems s ON s.ClinicId = v.ClinicId;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VeterinarianServiceItems");
        }
    }
}
