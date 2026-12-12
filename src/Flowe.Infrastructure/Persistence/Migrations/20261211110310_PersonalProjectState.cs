using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flowe.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonalProjectState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "column_sort_modes",
                columns: table => new
                {
                    column_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    mode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_column_sort_modes", x => new { x.column_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_column_sort_modes_columns_column_id",
                        column: x => x.column_id,
                        principalTable: "columns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_column_sort_modes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "project_user_states",
                columns: table => new
                {
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    favorite = table.Column<bool>(type: "boolean", nullable: false),
                    last_opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_user_states", x => new { x.project_id, x.user_id });
                });

            // A member's own state of a project belongs to the membership: it exists only for
            // members and goes with the membership, so leaving a project, or being removed from
            // it, removes it from the favorites (requirements §13.8). EF Core can't map a key to
            // project_members, whose rows the project owns.
            migrationBuilder.Sql("""
                ALTER TABLE project_user_states
                    ADD CONSTRAINT fk_project_user_states_project_members
                    FOREIGN KEY (project_id, user_id) REFERENCES project_members (project_id, user_id)
                    ON DELETE CASCADE;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_column_sort_modes_user_id",
                table: "column_sort_modes",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_project_user_states_user_id",
                table: "project_user_states",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "column_sort_modes");

            migrationBuilder.DropTable(
                name: "project_user_states");
        }
    }
}
