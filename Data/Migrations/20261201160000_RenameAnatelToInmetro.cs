using Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <summary>
    /// Só dados, sem mudança de esquema. O selo e o certificado são do Inmetro (a primeira versão usava o nome
    /// "Anatel" por engano): renomeia a chave <c>anatelNotice</c> para <c>inmetroNotice</c> nos JSON já gravados
    /// (modelo, histórico de versões e documento congelado das propostas) e troca o termo nos textos. Sem isso,
    /// o aviso salvo deixaria de ser lido e cairia no texto padrão. Também apaga do histórico de auditoria as
    /// linhas das colunas técnicas *Json, que guardavam blobs ilegíveis.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261201160000_RenameAnatelToInmetro")]
    public partial class RenameAnatelToInmetro : Migration
    {
        // O JSON é gravado com acentos escapados (ç), por isso as frases aparecem escapadas aqui.
        // Ordem importa: frases específicas antes das trocas genéricas. REPLACE do MySQL diferencia maiúsculas.
        private static readonly (string From, string To)[] Replacements =
        {
            (@"Homologa\\u00E7\\u00E3o Anatel", @"Avalia\\u00E7\\u00E3o da conformidade (Inmetro)"),
            ("Anatel homologation", "Inmetro conformity assessment"),
            ("anatelNotice", "inmetroNotice"),
            ("Anatel", "Inmetro"),
            ("anatel", "inmetro"),
        };

        private static readonly (string Table, string Column)[] Targets =
        {
            ("ProposalDocumentSettings", "TextsJson"),
            ("Proposals", "DocumentSnapshotJson"),
            ("Proposals", "DocumentOverrideJson"),
            ("EntityVersions", "SnapshotJson"),
            ("AuditLogs", "OldValue"),
            ("AuditLogs", "NewValue"),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM `AuditLogs` WHERE `PropertyName` LIKE '%Json';");

            foreach (var (table, column) in Targets)
            {
                var expression = $"`{column}`";
                foreach (var (from, to) in Replacements)
                {
                    expression = $"REPLACE({expression}, '{from}', '{to}')";
                }

                migrationBuilder.Sql(
                    $"UPDATE `{table}` SET `{column}` = {expression} WHERE `{column}` LIKE '%anatel%' OR `{column}` LIKE '%Anatel%';");
            }
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Renomeação de dados sem volta: o nome antigo era um engano e as linhas de auditoria apagadas eram blobs.
        }
    }
}
