using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCriticalAnalysisEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CriticalAnalyses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Content = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CriticalAnalyses", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            // One critical analysis per existing equipment, reusing the equipment's own Id
            // (different tables, no PK collision) so the follow-up UPDATE needs no join.
            migrationBuilder.Sql(
                """
                INSERT INTO CriticalAnalyses (Id, Title, Content, CreatedAt, UpdatedAt)
                SELECT Id, CONCAT('Análise – ', LEFT(Name, 100)), CriticalAnalysis, NOW(6), NULL
                FROM Equipments;
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "CriticalAnalysisId",
                table: "Equipments",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.Sql("UPDATE Equipments SET CriticalAnalysisId = Id;");

            migrationBuilder.AlterColumn<Guid>(
                name: "CriticalAnalysisId",
                table: "Equipments",
                type: "char(36)",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "char(36)",
                oldNullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.DropColumn(
                name: "CriticalAnalysis",
                table: "Equipments");

            migrationBuilder.CreateIndex(
                name: "IX_Equipments_CriticalAnalysisId",
                table: "Equipments",
                column: "CriticalAnalysisId");

            migrationBuilder.AddForeignKey(
                name: "FK_Equipments_CriticalAnalyses_CriticalAnalysisId",
                table: "Equipments",
                column: "CriticalAnalysisId",
                principalTable: "CriticalAnalyses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Equipments_CriticalAnalyses_CriticalAnalysisId",
                table: "Equipments");

            migrationBuilder.DropIndex(
                name: "IX_Equipments_CriticalAnalysisId",
                table: "Equipments");

            migrationBuilder.AddColumn<string>(
                name: "CriticalAnalysis",
                table: "Equipments",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(
                """
                UPDATE Equipments e
                INNER JOIN CriticalAnalyses ca ON ca.Id = e.CriticalAnalysisId
                SET e.CriticalAnalysis = ca.Content;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "CriticalAnalysis",
                table: "Equipments",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.DropColumn(
                name: "CriticalAnalysisId",
                table: "Equipments");

            migrationBuilder.DropTable(
                name: "CriticalAnalyses");
        }
    }
}
