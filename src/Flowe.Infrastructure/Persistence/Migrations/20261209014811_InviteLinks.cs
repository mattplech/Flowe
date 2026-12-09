using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flowe.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InviteLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "changes",
                table: "audit_log",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "invite_links",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(43)", maxLength: 43, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    used_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invite_links", x => x.id);
                    table.ForeignKey(
                        name: "fk_invite_links_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invite_links_users_used_by_user_id",
                        column: x => x.used_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_invite_links_created_by_user_id",
                table: "invite_links",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_invite_links_expires_at",
                table: "invite_links",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_invite_links_token_hash",
                table: "invite_links",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invite_links_used_by_user_id",
                table: "invite_links",
                column: "used_by_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "invite_links");

            migrationBuilder.DropColumn(
                name: "changes",
                table: "audit_log");
        }
    }
}
