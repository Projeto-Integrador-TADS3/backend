using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProposalSnapshotsRevisionsAndVersioning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proposals_Code",
                table: "Proposals");

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Services",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "DeadlineDays",
                table: "ProposalServices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "ProposalServices",
                type: "varchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "LineTotal",
                table: "ProposalServices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "ProposalItemId",
                table: "ProposalServices",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "ProposalServices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RoleHoursJson",
                table: "ProposalServices",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "ServiceVersion",
                table: "ProposalServices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "ProposalServices",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientCity",
                table: "Proposals",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientCnpj",
                table: "Proposals",
                type: "varchar(18)",
                maxLength: 18,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientEmail",
                table: "Proposals",
                type: "varchar(180)",
                maxLength: 180,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientFullAddress",
                table: "Proposals",
                type: "varchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientMunicipalRegistration",
                table: "Proposals",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientName",
                table: "Proposals",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientPhone",
                table: "Proposals",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientState",
                table: "Proposals",
                type: "varchar(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientStateRegistration",
                table: "Proposals",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ClientTradeName",
                table: "Proposals",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "ClientVersion",
                table: "Proposals",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                table: "Proposals",
                type: "varchar(180)",
                maxLength: 180,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<Guid>(
                name: "ContactId",
                table: "Proposals",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<string>(
                name: "ContactName",
                table: "Proposals",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                table: "Proposals",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ContactRole",
                table: "Proposals",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Proposals",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<Guid>(
                name: "PreviousRevisionId",
                table: "Proposals",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                table: "Proposals",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RevisionReason",
                table: "Proposals",
                type: "varchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<DateTime>(
                name: "SupersededAt",
                table: "Proposals",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SupersededByProposalId",
                table: "Proposals",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<int>(
                name: "TotalEquipmentQuantity",
                table: "Proposals",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TotalSampleQuantity",
                table: "Proposals",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Manufacturers",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Equipments",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "EngineerHours",
                table: "CriticalAnalyses",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TechnicianHours",
                table: "CriticalAnalyses",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "CriticalAnalyses",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "Companies",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Complement",
                table: "Companies",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "District",
                table: "Companies",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Companies",
                type: "varchar(180)",
                maxLength: 180,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "MunicipalRegistration",
                table: "Companies",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Companies",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Number",
                table: "Companies",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Companies",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Segment",
                table: "Companies",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "Companies",
                type: "varchar(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "StateRegistration",
                table: "Companies",
                type: "varchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Street",
                table: "Companies",
                type: "varchar(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TradeName",
                table: "Companies",
                type: "varchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Companies",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                table: "Companies",
                type: "varchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ZipCode",
                table: "Companies",
                type: "varchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "EntityVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    EntityName = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    EntityId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Version = table.Column<int>(type: "int", nullable: false),
                    SnapshotJson = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ChangedByUserId = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    ChangedByUserName = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ChangedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntityVersions", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "EquipmentTechnologies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    EquipmentId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Description = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentTechnologies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EquipmentTechnologies_Equipments_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "Equipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ProposalEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ProposalId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Type = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    FromValue = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ToValue = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    UserName = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProposalEvents_Proposals_ProposalId",
                        column: x => x.ProposalId,
                        principalTable: "Proposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ProposalItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ProposalId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    Order = table.Column<int>(type: "int", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    EquipmentVersion = table.Column<int>(type: "int", nullable: false),
                    EquipmentName = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    EquipmentModelName = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ManufacturerId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ManufacturerName = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Requirement = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Scope = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    TechnologyId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    TechnologyName = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    TechnologyDescription = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CriticalAnalysisId = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    CriticalAnalysisVersion = table.Column<int>(type: "int", nullable: false),
                    CriticalAnalysisTitle = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CriticalAnalysisContent = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    EngineerHours = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    TechnicianHours = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    EquipmentQuantity = table.Column<int>(type: "int", nullable: false),
                    SampleQuantity = table.Column<int>(type: "int", nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProposalItems_Equipments_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "Equipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProposalItems_Proposals_ProposalId",
                        column: x => x.ProposalId,
                        principalTable: "Proposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalServices_ProposalItemId",
                table: "ProposalServices",
                column: "ProposalItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_Code",
                table: "Proposals",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_Code_Revision",
                table: "Proposals",
                columns: new[] { "Code", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntityVersions_EntityName_EntityId_Version",
                table: "EntityVersions",
                columns: new[] { "EntityName", "EntityId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentTechnologies_EquipmentId_Name",
                table: "EquipmentTechnologies",
                columns: new[] { "EquipmentId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProposalEvents_ProposalId",
                table: "ProposalEvents",
                column: "ProposalId");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalItems_EquipmentId",
                table: "ProposalItems",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalItems_ProposalId",
                table: "ProposalItems",
                column: "ProposalId");

            // ---- Migração de dados: nada do que já existe pode se perder ----

            // 1. A tecnologia antiga (texto rico) vira a tecnologia "Principal" de cada equipamento.
            migrationBuilder.Sql(@"
                INSERT INTO EquipmentTechnologies (Id, EquipmentId, Name, Description, CreatedAt, UpdatedAt)
                SELECT UUID(), e.Id, 'Principal', COALESCE(e.Technology, ''), UTC_TIMESTAMP(6), NULL
                FROM Equipments e;");

            // 2. Snapshot do cliente e do contato principal nas propostas existentes.
            migrationBuilder.Sql(@"
                UPDATE Proposals p
                JOIN Companies c ON c.Id = p.CompanyId
                SET p.ClientName = c.Name,
                    p.ClientCnpj = c.Cnpj,
                    p.ClientFullAddress = LEFT(c.Address, 500),
                    p.ClientVersion = 1;");

            migrationBuilder.Sql(@"
                UPDATE Proposals p
                JOIN (
                    SELECT ct.CompanyId, ct.Id, ct.Name, ct.Email, ct.Phone, ct.Role,
                           ROW_NUMBER() OVER (PARTITION BY ct.CompanyId ORDER BY ct.CreatedAt) AS rn
                    FROM Contacts ct
                ) x ON x.CompanyId = p.CompanyId AND x.rn = 1
                SET p.ContactId = x.Id,
                    p.ContactName = x.Name,
                    p.ContactEmail = x.Email,
                    p.ContactPhone = x.Phone,
                    p.ContactRole = LEFT(x.Role, 120),
                    p.ClientEmail = x.Email,
                    p.ClientPhone = x.Phone;");

            // 3. Um item por (proposta, equipamento): quantidade 1, 0 amostras, tecnologia "Principal".
            migrationBuilder.Sql(@"
                INSERT INTO ProposalItems (
                    Id, ProposalId, `Order`, EquipmentId, EquipmentVersion, EquipmentName, EquipmentModelName,
                    ManufacturerId, ManufacturerName, Requirement, Scope,
                    TechnologyId, TechnologyName, TechnologyDescription,
                    CriticalAnalysisId, CriticalAnalysisVersion, CriticalAnalysisTitle, CriticalAnalysisContent,
                    EngineerHours, TechnicianHours, EquipmentQuantity, SampleQuantity, Subtotal, CreatedAt, UpdatedAt)
                SELECT UUID(), g.ProposalId,
                       ROW_NUMBER() OVER (PARTITION BY g.ProposalId ORDER BY e.Name) - 1,
                       e.Id, 1, e.Name, e.Model,
                       m.Id, m.Name, e.Requirement, COALESCE(e.Scope, ''),
                       t.Id, t.Name, t.Description,
                       ca.Id, 1, ca.Title, ca.Content,
                       0, 0, 1, 0, g.Subtotal, g.CreatedAt, NULL
                FROM (
                    SELECT ps.ProposalId, s.EquipmentId,
                           SUM(ps.PriceAtTime) AS Subtotal, MIN(ps.CreatedAt) AS CreatedAt
                    FROM ProposalServices ps
                    JOIN Services s ON s.Id = ps.ServiceId
                    GROUP BY ps.ProposalId, s.EquipmentId
                ) g
                JOIN Equipments e ON e.Id = g.EquipmentId
                JOIN Manufacturers m ON m.Id = e.ManufacturerId
                JOIN CriticalAnalyses ca ON ca.Id = e.CriticalAnalysisId
                JOIN EquipmentTechnologies t ON t.EquipmentId = e.Id AND t.Name = 'Principal';");

            // 4. Serviços das propostas: liga ao item e congela descrição, tipo, prazo e horas.
            //    RoleHoursJson usa as chaves em PascalCase de ProposalRoleHourSnapshot.
            migrationBuilder.Sql(@"
                UPDATE ProposalServices ps
                JOIN Services s ON s.Id = ps.ServiceId
                JOIN ProposalItems pi ON pi.ProposalId = ps.ProposalId AND pi.EquipmentId = s.EquipmentId
                SET ps.ProposalItemId = pi.Id,
                    ps.ServiceVersion = 1,
                    ps.Description = s.Description,
                    ps.Type = s.Type,
                    ps.DeadlineDays = s.DeadlineDays,
                    ps.Quantity = 1,
                    ps.LineTotal = ps.PriceAtTime,
                    ps.RoleHoursJson = COALESCE((
                        SELECT JSON_ARRAYAGG(JSON_OBJECT(
                            'Role', r.Role,
                            'Hours', r.Hours,
                            'HourlyRate', r.HourlyRate,
                            'BasePrice', ROUND(r.Hours * r.HourlyRate, 2)))
                        FROM ServiceRoleHours r
                        WHERE r.ServiceId = s.Id), JSON_ARRAY());");

            // 5. Totais de quantidade.
            migrationBuilder.Sql(@"
                UPDATE Proposals p
                SET p.TotalEquipmentQuantity = (
                        SELECT COALESCE(SUM(i.EquipmentQuantity), 0) FROM ProposalItems i WHERE i.ProposalId = p.Id),
                    p.TotalSampleQuantity = 0;");

            // 6. Linha do tempo: evento de criação para as propostas existentes.
            migrationBuilder.Sql(@"
                INSERT INTO ProposalEvents (Id, ProposalId, Type, FromValue, ToValue, UserId, UserName, CreatedAt, UpdatedAt)
                SELECT UUID(), p.Id, 'Created', NULL, CONCAT(p.Code, ' Rev.00'), p.UserId, COALESCE(u.Name, 'Sistema'), p.CreatedAt, NULL
                FROM Proposals p
                LEFT JOIN Users u ON u.Id = p.UserId;");

            // A coluna antiga só sai depois de copiada.
            migrationBuilder.DropColumn(
                name: "Technology",
                table: "Equipments");

            migrationBuilder.AddForeignKey(
                name: "FK_ProposalServices_ProposalItems_ProposalItemId",
                table: "ProposalServices",
                column: "ProposalItemId",
                principalTable: "ProposalItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Technology",
                table: "Equipments",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            // Devolve a descrição da primeira tecnologia para a coluna antiga.
            migrationBuilder.Sql(@"
                UPDATE Equipments e
                JOIN (
                    SELECT t.EquipmentId, t.Description,
                           ROW_NUMBER() OVER (PARTITION BY t.EquipmentId ORDER BY t.CreatedAt) AS rn
                    FROM EquipmentTechnologies t
                ) x ON x.EquipmentId = e.Id AND x.rn = 1
                SET e.Technology = x.Description;");

            migrationBuilder.DropForeignKey(
                name: "FK_ProposalServices_ProposalItems_ProposalItemId",
                table: "ProposalServices");

            migrationBuilder.DropTable(
                name: "EntityVersions");

            migrationBuilder.DropTable(
                name: "EquipmentTechnologies");

            migrationBuilder.DropTable(
                name: "ProposalEvents");

            migrationBuilder.DropTable(
                name: "ProposalItems");

            migrationBuilder.DropIndex(
                name: "IX_ProposalServices_ProposalItemId",
                table: "ProposalServices");

            migrationBuilder.DropIndex(
                name: "IX_Proposals_Code",
                table: "Proposals");

            migrationBuilder.DropIndex(
                name: "IX_Proposals_Code_Revision",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "DeadlineDays",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "LineTotal",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "ProposalItemId",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "RoleHoursJson",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "ServiceVersion",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ProposalServices");

            migrationBuilder.DropColumn(
                name: "ClientCity",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientCnpj",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientEmail",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientFullAddress",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientMunicipalRegistration",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientName",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientPhone",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientState",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientStateRegistration",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientTradeName",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ClientVersion",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ContactEmail",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ContactId",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ContactName",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "ContactRole",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "PreviousRevisionId",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "RevisionReason",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "SupersededAt",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "SupersededByProposalId",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "TotalEquipmentQuantity",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "TotalSampleQuantity",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Manufacturers");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Equipments");

            migrationBuilder.DropColumn(
                name: "EngineerHours",
                table: "CriticalAnalyses");

            migrationBuilder.DropColumn(
                name: "TechnicianHours",
                table: "CriticalAnalyses");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "CriticalAnalyses");

            migrationBuilder.DropColumn(
                name: "City",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Complement",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "District",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "MunicipalRegistration",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Number",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Segment",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "State",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "StateRegistration",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Street",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "TradeName",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Website",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "ZipCode",
                table: "Companies");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_Code",
                table: "Proposals",
                column: "Code",
                unique: true);
        }
    }
}
