using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flowe.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Trash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_tasks_deleted_at",
                table: "tasks",
                column: "deleted_at",
                filter: "deleted_at IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_deleted_by",
                table: "tasks",
                column: "deleted_by");

            migrationBuilder.CreateIndex(
                name: "ix_tags_deleted_at",
                table: "tags",
                column: "deleted_at",
                filter: "deleted_at IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_tags_deleted_by",
                table: "tags",
                column: "deleted_by");

            migrationBuilder.CreateIndex(
                name: "ix_columns_deleted_at",
                table: "columns",
                column: "deleted_at",
                filter: "deleted_at IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_columns_deleted_by",
                table: "columns",
                column: "deleted_by");

            migrationBuilder.AddForeignKey(
                name: "fk_columns_users_deleted_by",
                table: "columns",
                column: "deleted_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_tags_users_deleted_by",
                table: "tags",
                column: "deleted_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_tasks_users_deleted_by",
                table: "tasks",
                column: "deleted_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_columns_users_deleted_by",
                table: "columns");

            migrationBuilder.DropForeignKey(
                name: "fk_tags_users_deleted_by",
                table: "tags");

            migrationBuilder.DropForeignKey(
                name: "fk_tasks_users_deleted_by",
                table: "tasks");

            migrationBuilder.DropIndex(
                name: "ix_tasks_deleted_at",
                table: "tasks");

            migrationBuilder.DropIndex(
                name: "ix_tasks_deleted_by",
                table: "tasks");

            migrationBuilder.DropIndex(
                name: "ix_tags_deleted_at",
                table: "tags");

            migrationBuilder.DropIndex(
                name: "ix_tags_deleted_by",
                table: "tags");

            migrationBuilder.DropIndex(
                name: "ix_columns_deleted_at",
                table: "columns");

            migrationBuilder.DropIndex(
                name: "ix_columns_deleted_by",
                table: "columns");
        }
    }
}
