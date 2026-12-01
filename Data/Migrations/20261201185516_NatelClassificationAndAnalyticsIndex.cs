using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class NatelClassificationAndAnalyticsIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Classification",
                table: "Services",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Classification",
                table: "ProposalServices",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "NatelClassification",
                table: "Proposals",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_SupersededByProposalId_Status_ApprovedAt",
                table: "Proposals",
                columns: new[] { "SupersededByProposalId", "Status", "ApprovedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proposals_SupersededByProposalId_Status_ApprovedAt",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Classification",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Classification",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "NatelClassification",
                table: "Proposals");
        }
    }
}
