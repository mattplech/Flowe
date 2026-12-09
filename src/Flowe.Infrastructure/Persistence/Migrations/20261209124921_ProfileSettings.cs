using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flowe.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProfileSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "avatar_file_id",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "avatar_thumbnail_file_id",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "date_format",
                table: "users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                // Existing accounts get the defaults (requirements §13.3).
                defaultValue: "month_name_day_year");

            migrationBuilder.AddColumn<string>(
                name: "first_day_of_week",
                table: "users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                // Existing accounts get the defaults (requirements §13.3).
                defaultValue: "monday");

            migrationBuilder.AddColumn<string>(
                name: "time_format",
                table: "users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                // Existing accounts get the defaults (requirements §13.3).
                defaultValue: "twenty_four_hour");

            migrationBuilder.CreateTable(
                name: "files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    size = table.Column<long>(type: "bigint", nullable: false),
                    hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    uploaded_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_files", x => x.id);
                    table.ForeignKey(
                        name: "fk_files_users_uploaded_by",
                        column: x => x.uploaded_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_users_avatar_file_id",
                table: "users",
                column: "avatar_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_avatar_thumbnail_file_id",
                table: "users",
                column: "avatar_thumbnail_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_files_uploaded_by",
                table: "files",
                column: "uploaded_by");

            migrationBuilder.AddForeignKey(
                name: "fk_users_files_avatar_file_id",
                table: "users",
                column: "avatar_file_id",
                principalTable: "files",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_users_files_avatar_thumbnail_file_id",
                table: "users",
                column: "avatar_thumbnail_file_id",
                principalTable: "files",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_users_files_avatar_file_id",
                table: "users");

            migrationBuilder.DropForeignKey(
                name: "fk_users_files_avatar_thumbnail_file_id",
                table: "users");

            migrationBuilder.DropTable(
                name: "files");

            migrationBuilder.DropIndex(
                name: "ix_users_avatar_file_id",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_users_avatar_thumbnail_file_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "avatar_file_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "avatar_thumbnail_file_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "date_format",
                table: "users");

            migrationBuilder.DropColumn(
                name: "first_day_of_week",
                table: "users");

            migrationBuilder.DropColumn(
                name: "time_format",
                table: "users");
        }
    }
}
