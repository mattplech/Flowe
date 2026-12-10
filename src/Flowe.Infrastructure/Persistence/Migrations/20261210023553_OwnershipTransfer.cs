using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flowe.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OwnershipTransfer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_project_members_one_owner",
                table: "project_members");

            // Exactly one Owner per project, checked at commit: an ownership transfer changes two
            // rows, in whatever order EF Core writes them. A partial unique index can't be deferred.
            migrationBuilder.Sql("""
                ALTER TABLE project_members
                    ADD CONSTRAINT ck_project_members_one_owner
                    EXCLUDE USING btree (project_id WITH =)
                    WHERE (role_id = '0193a0c0-0000-7000-8000-000000000004')
                    DEFERRABLE INITIALLY DEFERRED;
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "target_project_id",
                table: "audit_log",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "target_project_key",
                table: "audit_log",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "target_project_name",
                table: "audit_log",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE project_members DROP CONSTRAINT ck_project_members_one_owner;");

            migrationBuilder.DropColumn(
                name: "target_project_id",
                table: "audit_log");

            migrationBuilder.DropColumn(
                name: "target_project_key",
                table: "audit_log");

            migrationBuilder.DropColumn(
                name: "target_project_name",
                table: "audit_log");

            migrationBuilder.CreateIndex(
                name: "ix_project_members_one_owner",
                table: "project_members",
                column: "project_id",
                unique: true,
                filter: "role_id = '0193a0c0-0000-7000-8000-000000000004'");
        }
    }
}
