using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class EngineerServiceFlowRestructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "EngineerHours",
                table: "Services",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TechnicianHours",
                table: "Services",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "TechnologyId",
                table: "Services",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<Guid>(
                name: "TechnologyId",
                table: "EquipmentTechnologies",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<bool>(
                name: "IsAccredited",
                table: "Equipments",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ManufacturerModelId",
                table: "Equipments",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<Guid>(
                name: "SourceEquipmentId",
                table: "Equipments",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Equipments",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Ensaio")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ManufacturerModels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ManufacturerId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturerModels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ManufacturerModels_Manufacturers_ManufacturerId",
                        column: x => x.ManufacturerId,
                        principalTable: "Manufacturers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Technologies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Technologies", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Services_TechnologyId",
                table: "Services",
                column: "TechnologyId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentTechnologies_TechnologyId",
                table: "EquipmentTechnologies",
                column: "TechnologyId");

            migrationBuilder.CreateIndex(
                name: "IX_Equipments_ManufacturerModelId",
                table: "Equipments",
                column: "ManufacturerModelId");

            migrationBuilder.CreateIndex(
                name: "IX_Equipments_SourceEquipmentId",
                table: "Equipments",
                column: "SourceEquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturerModels_ManufacturerId_Name",
                table: "ManufacturerModels",
                columns: new[] { "ManufacturerId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Technologies_Name",
                table: "Technologies",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Equipments_Equipments_SourceEquipmentId",
                table: "Equipments",
                column: "SourceEquipmentId",
                principalTable: "Equipments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Equipments_ManufacturerModels_ManufacturerModelId",
                table: "Equipments",
                column: "ManufacturerModelId",
                principalTable: "ManufacturerModels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentTechnologies_Technologies_TechnologyId",
                table: "EquipmentTechnologies",
                column: "TechnologyId",
                principalTable: "Technologies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Services_Technologies_TechnologyId",
                table: "Services",
                column: "TechnologyId",
                principalTable: "Technologies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // ---- Conversão dos dados existentes (antes de remover colunas e a análise crítica) ----

            // Catálogo de tecnologias: um registro por nome já usado nos equipamentos.
            migrationBuilder.Sql(@"
INSERT INTO Technologies (Id, Name, CreatedAt, UpdatedAt)
SELECT UUID(), MIN(TRIM(Name)), UTC_TIMESTAMP(6), NULL
FROM EquipmentTechnologies
WHERE TRIM(Name) <> ''
GROUP BY TRIM(Name);");

            migrationBuilder.Sql(@"
UPDATE EquipmentTechnologies et
JOIN Technologies t ON t.Name = TRIM(et.Name)
SET et.TechnologyId = t.Id;");

            // Modelos passam a pertencer ao fabricante.
            migrationBuilder.Sql(@"
INSERT INTO ManufacturerModels (Id, ManufacturerId, Name, CreatedAt, UpdatedAt)
SELECT UUID(), ManufacturerId, MIN(TRIM(Model)), UTC_TIMESTAMP(6), NULL
FROM Equipments
WHERE TRIM(Model) <> ''
GROUP BY ManufacturerId, TRIM(Model);");

            migrationBuilder.Sql(@"
UPDATE Equipments e
JOIN ManufacturerModels m ON m.ManufacturerId = e.ManufacturerId AND m.Name = TRIM(e.Model)
SET e.ManufacturerModelId = m.Id;");

            // Selo Anatel: equipamento com serviço classificado como Acreditado vira equipamento acreditado.
            migrationBuilder.Sql(@"
UPDATE Equipments e
SET e.IsAccredited = 1
WHERE EXISTS (SELECT 1 FROM Services s WHERE s.EquipmentId = e.Id AND s.Classification = 'Acreditado');");

            // Tipo do equipamento: calibração quando os serviços falam em calibração; senão ensaio.
            migrationBuilder.Sql(@"
UPDATE Equipments e
SET e.Type = 'Calibracao'
WHERE EXISTS (SELECT 1 FROM Services s WHERE s.EquipmentId = e.Id AND LOWER(s.Description) LIKE '%calibra%')
  AND NOT EXISTS (SELECT 1 FROM Services s WHERE s.EquipmentId = e.Id AND LOWER(s.Description) LIKE '%ensaio%');");

            // Campos operacionais da análise crítica vão para os serviços do equipamento.
            migrationBuilder.Sql(@"
UPDATE Services s
JOIN Equipments e ON e.Id = s.EquipmentId
JOIN CriticalAnalyses ca ON ca.Id = e.CriticalAnalysisId
SET s.EngineerHours = ca.EngineerHours,
    s.TechnicianHours = ca.TechnicianHours;");

            // Tecnologia do serviço: a do equipamento citada na descrição antiga; senão a primeira do equipamento.
            migrationBuilder.Sql(@"
UPDATE Services s
SET s.TechnologyId = (
    SELECT et.TechnologyId
    FROM EquipmentTechnologies et
    WHERE et.EquipmentId = s.EquipmentId AND et.TechnologyId IS NOT NULL
    ORDER BY (LOCATE(LOWER(et.Name), LOWER(s.Description)) > 0) DESC, et.CreatedAt, et.Name
    LIMIT 1);");

            // ---- Remoção da análise crítica, da descrição/classificação do serviço e do requisito/escopo geral ----
            migrationBuilder.DropForeignKey(
                name: "FK_Equipments_CriticalAnalyses_CriticalAnalysisId",
                table: "Equipments");

            migrationBuilder.DropTable(
                name: "CriticalAnalyses");

            migrationBuilder.DropIndex(
                name: "IX_Equipments_CriticalAnalysisId",
                table: "Equipments");

            migrationBuilder.DropColumn(
                name: "Classification",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "CriticalAnalysisId",
                table: "Equipments");

            migrationBuilder.DropColumn(
                name: "Requirement",
                table: "Equipments");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "Equipments");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Equipments_Equipments_SourceEquipmentId",
                table: "Equipments");

            migrationBuilder.DropForeignKey(
                name: "FK_Equipments_ManufacturerModels_ManufacturerModelId",
                table: "Equipments");

            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentTechnologies_Technologies_TechnologyId",
                table: "EquipmentTechnologies");

            migrationBuilder.DropForeignKey(
                name: "FK_Services_Technologies_TechnologyId",
                table: "Services");

            migrationBuilder.DropTable(
                name: "ManufacturerModels");

            migrationBuilder.DropTable(
                name: "Technologies");

            migrationBuilder.DropIndex(
                name: "IX_Services_TechnologyId",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentTechnologies_TechnologyId",
                table: "EquipmentTechnologies");

            migrationBuilder.DropIndex(
                name: "IX_Equipments_ManufacturerModelId",
                table: "Equipments");

            migrationBuilder.DropIndex(
                name: "IX_Equipments_SourceEquipmentId",
                table: "Equipments");

            migrationBuilder.DropColumn(
                name: "EngineerHours",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "TechnicianHours",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "TechnologyId",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "TechnologyId",
                table: "EquipmentTechnologies");

            migrationBuilder.DropColumn(
                name: "IsAccredited",
                table: "Equipments");

            migrationBuilder.DropColumn(
                name: "ManufacturerModelId",
                table: "Equipments");

            migrationBuilder.DropColumn(
                name: "SourceEquipmentId",
                table: "Equipments");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Equipments");

            migrationBuilder.AddColumn<string>(
                name: "Classification",
                table: "Services",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Services",
                type: "varchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<Guid>(
                name: "CriticalAnalysisId",
                table: "Equipments",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<string>(
                name: "Requirement",
                table: "Equipments",
                type: "varchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                table: "Equipments",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "CriticalAnalyses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Content = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    EngineerHours = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 0m),
                    TechnicianHours = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 0m),
                    Title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CriticalAnalyses", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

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
    }
}
