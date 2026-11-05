using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProposalDecisionDeliveryAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DecidedAt",
                table: "Proposals",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpectedDeliveryAt",
                table: "Proposals",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxDeadlineDays",
                table: "Proposals",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Preenche as propostas existentes.
            // Maior prazo: dos serviços congelados na proposta.
            migrationBuilder.Sql(@"
                UPDATE Proposals p
                SET p.MaxDeadlineDays = COALESCE(
                    (SELECT MAX(ps.DeadlineDays) FROM ProposalServices ps WHERE ps.ProposalId = p.Id), 0);");

            // Data da decisão: aprovação; para reprovadas, o último evento de mudança para Reprovada
            // (ou, sem evento, a última atualização).
            migrationBuilder.Sql(@"
                UPDATE Proposals p
                SET p.DecidedAt = p.ApprovedAt
                WHERE p.Status = 'Aprovada';");
            migrationBuilder.Sql(@"
                UPDATE Proposals p
                SET p.DecidedAt = COALESCE(
                    (SELECT MAX(e.CreatedAt) FROM ProposalEvents e
                     WHERE e.ProposalId = p.Id AND e.Type = 'StatusChanged' AND e.ToValue = '3'),
                    p.UpdatedAt,
                    p.CreatedAt)
                WHERE p.Status = 'Reprovada';");

            // Entrega prevista = aprovação + maior prazo (dias corridos).
            migrationBuilder.Sql(@"
                UPDATE Proposals p
                SET p.ExpectedDeliveryAt = DATE_ADD(p.ApprovedAt, INTERVAL p.MaxDeadlineDays DAY)
                WHERE p.ApprovedAt IS NOT NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_ExpectedDeliveryAt",
                table: "Proposals",
                column: "ExpectedDeliveryAt");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_Stage",
                table: "Proposals",
                column: "Stage");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_Status_ApprovedAt",
                table: "Proposals",
                columns: new[] { "Status", "ApprovedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_SupersededByProposalId_CreatedAt",
                table: "Proposals",
                columns: new[] { "SupersededByProposalId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proposals_ExpectedDeliveryAt",
                table: "Proposals");

            migrationBuilder.DropIndex(
                name: "IX_Proposals_Stage",
                table: "Proposals");

            migrationBuilder.DropIndex(
                name: "IX_Proposals_Status_ApprovedAt",
                table: "Proposals");

            migrationBuilder.DropIndex(
                name: "IX_Proposals_SupersededByProposalId_CreatedAt",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "DecidedAt",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ExpectedDeliveryAt",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "MaxDeadlineDays",
                table: "Proposals");
        }
    }
}
