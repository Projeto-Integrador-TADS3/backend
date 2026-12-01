using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProposalDocumentLogosAndSharing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentLogos",
                columns: table => new
                {
                    Sha256 = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ContentType = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Data = table.Column<byte[]>(type: "longblob", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentLogos", x => x.Sha256);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            // As logos já enviadas passam para a tabela própria antes de as colunas antigas saírem.
            migrationBuilder.Sql(
                "INSERT INTO DocumentLogos (Sha256, ContentType, Data, CreatedAt) " +
                "SELECT LogoSha256, LogoContentType, LogoData, UTC_TIMESTAMP(6) FROM ProposalDocumentSettings " +
                "WHERE LogoData IS NOT NULL AND LogoSha256 <> ''");

            migrationBuilder.DropColumn(
                name: "LogoContentType",
                table: "ProposalDocumentSettings");

            migrationBuilder.DropColumn(
                name: "LogoData",
                table: "ProposalDocumentSettings");

            migrationBuilder.AddColumn<DateTime>(
                name: "SharedAt",
                table: "Proposals",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentLogos");

            migrationBuilder.DropColumn(
                name: "SharedAt",
                table: "Proposals");

            migrationBuilder.AddColumn<string>(
                name: "LogoContentType",
                table: "ProposalDocumentSettings",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<byte[]>(
                name: "LogoData",
                table: "ProposalDocumentSettings",
                type: "longblob",
                nullable: true);
        }
    }
}
