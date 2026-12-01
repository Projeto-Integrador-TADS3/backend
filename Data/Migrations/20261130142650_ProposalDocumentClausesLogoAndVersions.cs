using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProposalDocumentClausesLogoAndVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DocumentOverrideJson",
                table: "Proposals",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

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

            migrationBuilder.AddColumn<string>(
                name: "LogoSha256",
                table: "ProposalDocumentSettings",
                type: "varchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "ProposalDocumentSettings",
                type: "int",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DocumentOverrideJson",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "LogoContentType",
                table: "ProposalDocumentSettings");

            migrationBuilder.DropColumn(
                name: "LogoData",
                table: "ProposalDocumentSettings");

            migrationBuilder.DropColumn(
                name: "LogoSha256",
                table: "ProposalDocumentSettings");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "ProposalDocumentSettings");
        }
    }
}
