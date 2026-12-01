using Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <summary>
    /// Só dados, sem mudança de esquema. Desfaz <c>RenameAnatelToInmetro</c>: o selo e o certificado são mesmo da
    /// Anatel (a tela do sistema legado diz "Selo Anatel"; a troca para Inmetro foi um engano). Devolve a chave
    /// <c>inmetroNotice</c> para <c>anatelNotice</c> nos JSON já gravados (modelo, versões e documento congelado) e
    /// o termo nos textos, inclusive a frase padrão "Homologação Anatel". Sem isso, o aviso salvo deixaria de ser lido.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261201170000_RevertInmetroToAnatel")]
    public partial class RevertInmetroToAnatel : Migration
    {
        // O JSON é gravado com acentos escapados (ç). Frases específicas antes das trocas genéricas.
        private static readonly (string From, string To)[] Replacements =
        {
            (@"Avalia\\u00E7\\u00E3o da conformidade (Inmetro)", @"Homologa\\u00E7\\u00E3o Anatel"),
            ("Inmetro conformity assessment", "Anatel homologation"),
            ("inmetroNotice", "anatelNotice"),
            ("Inmetro", "Anatel"),
            ("inmetro", "anatel"),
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
            foreach (var (table, column) in Targets)
            {
                var expression = $"`{column}`";
                foreach (var (from, to) in Replacements)
                {
                    expression = $"REPLACE({expression}, '{from}', '{to}')";
                }

                migrationBuilder.Sql(
                    $"UPDATE `{table}` SET `{column}` = {expression} WHERE `{column}` LIKE '%inmetro%';");
            }
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Sem volta: o nome Inmetro era um engano.
        }
    }
}
