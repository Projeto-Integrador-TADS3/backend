using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend_tads3.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCpfToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                SET @column_exists = (
                    SELECT COUNT(*)
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_NAME = 'Users'
                      AND COLUMN_NAME = 'Cpf'
                );

                SET @sql = IF(
                    @column_exists = 0,
                    'ALTER TABLE `Users` ADD `Cpf` varchar(11) NOT NULL DEFAULT ''''',
                    'SELECT 1'
                );

                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
                """);

            migrationBuilder.Sql("""
                SET @index_exists = (
                    SELECT COUNT(*)
                    FROM INFORMATION_SCHEMA.STATISTICS
                    WHERE TABLE_SCHEMA = DATABASE()
                      AND TABLE_NAME = 'Users'
                      AND INDEX_NAME = 'IX_Users_Cpf'
                );

                SET @duplicate_count = (
                    SELECT COUNT(*)
                    FROM (
                        SELECT `Cpf`
                        FROM `Users`
                        GROUP BY `Cpf`
                        HAVING COUNT(*) > 1
                    ) duplicates
                );

                SET @sql = IF(
                    @index_exists = 0 AND @duplicate_count = 0,
                    'CREATE UNIQUE INDEX `IX_Users_Cpf` ON `Users` (`Cpf`)',
                    'SELECT 1'
                );

                PREPARE stmt FROM @sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Cpf",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Cpf",
                table: "Users");
        }
    }
}
