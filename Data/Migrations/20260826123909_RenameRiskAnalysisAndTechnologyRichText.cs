using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameRiskAnalysisAndTechnologyRichText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "RiskAnalysis",
                table: "Equipments",
                newName: "CriticalAnalysis");

            migrationBuilder.AlterColumn<string>(
                name: "Technology",
                table: "Equipments",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(120)",
                oldMaxLength: 120)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CriticalAnalysis",
                table: "Equipments",
                newName: "RiskAnalysis");

            migrationBuilder.AlterColumn<string>(
                name: "Technology",
                table: "Equipments",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}
