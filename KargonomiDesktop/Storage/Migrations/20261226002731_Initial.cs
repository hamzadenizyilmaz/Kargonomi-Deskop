using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KargonomiDesktop.Storage.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "draft",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    ProtectedContent = table.Column<byte[]>(type: "BLOB", nullable: false),
                    SavedAtMs = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_draft", x => x.Id);
                    table.CheckConstraint("ck_draft_single", "Id = 1");
                });

            migrationBuilder.CreateTable(
                name: "journal",
                columns: table => new
                {
                    ClientKey = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                    ProtectedBuyerName = table.Column<byte[]>(type: "BLOB", nullable: false),
                    Fingerprint = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    MatchKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    State = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    StartedAtMs = table.Column<long>(type: "INTEGER", nullable: false),
                    ShipmentId = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal", x => x.ClientKey);
                });

            migrationBuilder.CreateTable(
                name: "location_cache",
                columns: table => new
                {
                    Key = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Json = table.Column<string>(type: "TEXT", nullable: false),
                    StoredAtMs = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_location_cache", x => x.Key);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journal_Fingerprint",
                table: "journal",
                column: "Fingerprint");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "draft");

            migrationBuilder.DropTable(
                name: "journal");

            migrationBuilder.DropTable(
                name: "location_cache");
        }
    }
}
