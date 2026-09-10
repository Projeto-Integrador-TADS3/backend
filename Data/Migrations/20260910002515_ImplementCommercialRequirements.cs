using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class ImplementCommercialRequirements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Proposals_Clients_ClientId",
                table: "Proposals");

            migrationBuilder.RenameTable(
                name: "Clients",
                newName: "Companies");

            migrationBuilder.RenameIndex(
                name: "IX_Clients_Cnpj",
                table: "Companies",
                newName: "IX_Companies_Cnpj");

            migrationBuilder.RenameColumn(
                name: "ClientId",
                table: "Proposals",
                newName: "CompanyId");

            migrationBuilder.RenameIndex(
                name: "IX_Proposals_ClientId",
                table: "Proposals",
                newName: "IX_Proposals_CompanyId");

            migrationBuilder.AddColumn<decimal>(
                name: "BasePrice",
                table: "Services",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CommercialPrice",
                table: "Services",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CommercialWeight",
                table: "Services",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FinancialPrice",
                table: "Services",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // The Pomelo idempotent script generator trims a trailing semicolon from
            // single-line SQL operations. Keep the terminator before a comment so the
            // statement remains valid inside its generated MySQL procedure.
            migrationBuilder.Sql("UPDATE Services SET BasePrice = Price, FinancialPrice = Price, CommercialPrice = Price, CommercialWeight = 100; /* keep terminator */");

            migrationBuilder.AddColumn<decimal>(
                name: "BasePriceAtTime",
                table: "ProposalServices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CommercialPriceAtTime",
                table: "ProposalServices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CommercialWeightAtTime",
                table: "ProposalServices",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FinancialPriceAtTime",
                table: "ProposalServices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "Proposals",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.Sql("UPDATE Proposals SET ApprovedAt = UpdatedAt WHERE Status = 'Aprovada' AND UpdatedAt IS NOT NULL; /* keep terminator */");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Proposals",
                type: "varchar(40)",
                maxLength: 40,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(@"
                CREATE TEMPORARY TABLE ProposalCodeNumbers AS
                SELECT Id,
                       YEAR(CreatedAt) AS ProposalYear,
                       ROW_NUMBER() OVER (PARTITION BY YEAR(CreatedAt) ORDER BY CreatedAt, Id) AS SequenceNumber
                FROM Proposals;

                UPDATE Proposals p
                INNER JOIN ProposalCodeNumbers numbered ON numbered.Id = p.Id
                SET p.Code = CONCAT('v', numbered.ProposalYear, '-', LPAD(numbered.SequenceNumber, 4, '0'), '-serv-crv');

                DROP TEMPORARY TABLE ProposalCodeNumbers; /* keep terminator */");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Proposals",
                type: "varchar(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(40)",
                oldMaxLength: 40,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ProposalSequences",
                columns: table => new
                {
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastSequence = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalSequences", x => x.Year);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ServiceRoleHours",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ServiceId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Role = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Hours = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    HourlyRate = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceRoleHours", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceRoleHours_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Contacts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    CompanyId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Email = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Phone = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Role = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Contacts_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(@"
                INSERT INTO Contacts (Id, CompanyId, Name, Email, Phone, Role, CreatedAt, UpdatedAt)
                SELECT UUID(), Id, Name, Email, Phone, 'Principal', CreatedAt, UpdatedAt
                FROM Companies;");

            migrationBuilder.DropColumn(name: "Email", table: "Companies");
            migrationBuilder.DropColumn(name: "Phone", table: "Companies");

            migrationBuilder.Sql(@"
                UPDATE ProposalServices ps
                INNER JOIN Services s ON s.Id = ps.ServiceId
                SET ps.BasePriceAtTime = s.BasePrice,
                    ps.FinancialPriceAtTime = s.FinancialPrice,
                    ps.CommercialPriceAtTime = s.CommercialPrice,
                    ps.CommercialWeightAtTime = s.CommercialWeight;");

            migrationBuilder.Sql(@"
                INSERT INTO ProposalSequences (Year, LastSequence, Version)
                SELECT YEAR(CreatedAt), COUNT(*), 0
                FROM Proposals
                GROUP BY YEAR(CreatedAt);");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_Code",
                table: "Proposals",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_CompanyId",
                table: "Contacts",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRoleHours_ServiceId_Role",
                table: "ServiceRoleHours",
                columns: new[] { "ServiceId", "Role" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Proposals_Companies_CompanyId",
                table: "Proposals",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Proposals_Companies_CompanyId",
                table: "Proposals");

            migrationBuilder.DropTable(
                name: "Contacts");

            migrationBuilder.DropTable(
                name: "ProposalSequences");

            migrationBuilder.DropTable(
                name: "ServiceRoleHours");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Companies",
                type: "varchar(180)",
                maxLength: 180,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Companies",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.RenameTable(
                name: "Companies",
                newName: "Clients");

            migrationBuilder.RenameIndex(
                name: "IX_Companies_Cnpj",
                table: "Clients",
                newName: "IX_Clients_Cnpj");

            migrationBuilder.DropIndex(
                name: "IX_Proposals_Code",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "BasePrice",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "CommercialPrice",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "CommercialWeight",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "FinancialPrice",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "BasePriceAtTime",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "CommercialPriceAtTime",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "CommercialWeightAtTime",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "FinancialPriceAtTime",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Proposals");

            migrationBuilder.RenameColumn(
                name: "CompanyId",
                table: "Proposals",
                newName: "ClientId");

            migrationBuilder.RenameIndex(
                name: "IX_Proposals_CompanyId",
                table: "Proposals",
                newName: "IX_Proposals_ClientId");

            migrationBuilder.AddForeignKey(
                name: "FK_Proposals_Clients_ClientId",
                table: "Proposals",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
