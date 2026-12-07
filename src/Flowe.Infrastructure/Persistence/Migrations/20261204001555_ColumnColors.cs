// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flowe.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ColumnColors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "color",
                table: "columns",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "slate");

            // The done column is always green (requirements §8.2); other existing columns start slate.
            migrationBuilder.Sql("UPDATE columns SET color = 'green' WHERE is_done;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "color",
                table: "columns");
        }
    }
}
