using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProposalRequestDeliveryAndCommercialTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CertificationBodyContactEmail",
                table: "Proposals",
                type: "varchar(180)",
                maxLength: 180,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "CertificationBodyContactName",
                table: "Proposals",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "CertificationBodyContactPhone",
                table: "Proposals",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<Guid>(
                name: "CertificationBodyId",
                table: "Proposals",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<string>(
                name: "CertificationBodyKind",
                table: "Proposals",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "CertificationBodyName",
                table: "Proposals",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "CertificationBodyReference",
                table: "Proposals",
                type: "varchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "DeliverableCodes",
                table: "Proposals",
                type: "varchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "Proposals",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "DiscountType",
                table: "Proposals",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Percentual")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountValue",
                table: "Proposals",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FinalPrice",
                table: "Proposals",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Installments",
                table: "Proposals",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InternalValue",
                table: "Proposals",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "LaboratoryId",
                table: "Proposals",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<string>(
                name: "LaboratoryName",
                table: "Proposals",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Language",
                table: "Proposals",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Portugues")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<DateTime>(
                name: "OriginalIssuedAt",
                table: "Proposals",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "PaymentMethod",
                table: "Proposals",
                type: "varchar(30)",
                maxLength: 30,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "PaymentNotes",
                table: "Proposals",
                type: "varchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "PaymentTermsText",
                table: "Proposals",
                type: "varchar(700)",
                maxLength: 700,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<DateOnly>(
                name: "RequestedAt",
                table: "Proposals",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultLanguage",
                table: "Proposals",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Portugues")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "SubcontractedValue",
                table: "Proposals",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "DefaultPaymentTerms",
                table: "Companies",
                type: "varchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "CertificationBodies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Type = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Email = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Phone = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificationBodies", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Laboratories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Laboratories", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_CertificationBodyId",
                table: "Proposals",
                column: "CertificationBodyId");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_LaboratoryId",
                table: "Proposals",
                column: "LaboratoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CertificationBodies_Name",
                table: "CertificationBodies",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Laboratories_Name",
                table: "Laboratories",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Proposals_CertificationBodies_CertificationBodyId",
                table: "Proposals",
                column: "CertificationBodyId",
                principalTable: "CertificationBodies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Proposals_Laboratories_LaboratoryId",
                table: "Proposals",
                column: "LaboratoryId",
                principalTable: "Laboratories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Propostas existentes: sem desconto, valor final = total; interno/subcontratado a partir dos serviços congelados.
            migrationBuilder.Sql(@"
                UPDATE Proposals p
                SET p.FinalPrice = p.TotalPrice,
                    p.InternalValue = COALESCE((SELECT SUM(ps.LineTotal) FROM ProposalServices ps
                                                WHERE ps.ProposalId = p.Id AND ps.Type = 'Interno'), 0),
                    p.SubcontractedValue = COALESCE((SELECT SUM(ps.LineTotal) FROM ProposalServices ps
                                                     WHERE ps.ProposalId = p.Id AND ps.Type = 'Externo'), 0);");

            // Emissão original: a da Rev.00 (a mais antiga do mesmo código), herdada pelas revisões.
            migrationBuilder.Sql(@"
                UPDATE Proposals p
                JOIN (SELECT Code, MIN(CreatedAt) AS FirstIssuedAt FROM Proposals GROUP BY Code) f ON f.Code = p.Code
                SET p.OriginalIssuedAt = f.FirstIssuedAt;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Proposals_CertificationBodies_CertificationBodyId",
                table: "Proposals");

            migrationBuilder.DropForeignKey(
                name: "FK_Proposals_Laboratories_LaboratoryId",
                table: "Proposals");

            migrationBuilder.DropTable(
                name: "CertificationBodies");

            migrationBuilder.DropTable(
                name: "Laboratories");

            migrationBuilder.DropIndex(
                name: "IX_Proposals_CertificationBodyId",
                table: "Proposals");

            migrationBuilder.DropIndex(
                name: "IX_Proposals_LaboratoryId",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "CertificationBodyContactEmail",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "CertificationBodyContactName",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "CertificationBodyContactPhone",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "CertificationBodyId",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "CertificationBodyKind",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "CertificationBodyName",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "CertificationBodyReference",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "DeliverableCodes",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "DiscountType",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "DiscountValue",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "FinalPrice",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Installments",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "InternalValue",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "LaboratoryId",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "LaboratoryName",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Language",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "OriginalIssuedAt",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "PaymentNotes",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "PaymentTermsText",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "RequestedAt",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ResultLanguage",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "SubcontractedValue",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "DefaultPaymentTerms",
                table: "Companies");
        }
    }
}
