using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Targets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TargetChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: true),
                    Quarter = table.Column<int>(type: "integer", nullable: true),
                    OldAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    NewAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ChangeSetId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TargetChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TargetChanges_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "Targets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: true),
                    Quarter = table.Column<int>(type: "integer", nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Targets", x => x.Id);
                    table.CheckConstraint(
                        "CK_Targets_Period",
                        "(\"Kind\" = 1 AND \"Month\" IS NOT NULL AND \"Quarter\" IS NULL) OR (\"Kind\" = 2 AND \"Month\" IS NULL AND \"Quarter\" BETWEEN 1 AND 4)"
                    );
                    table.ForeignKey(
                        name: "FK_Targets_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "TargetYears",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TargetYears", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TargetYears_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_TargetChanges_OrganizationId_FiscalYear_ChangedAt",
                table: "TargetChanges",
                columns: new[] { "OrganizationId", "FiscalYear", "ChangedAt" }
            );

            migrationBuilder
                .CreateIndex(
                    name: "IX_Targets_OrganizationId_FiscalYear_Kind_Month_Quarter",
                    table: "Targets",
                    columns: new[] { "OrganizationId", "FiscalYear", "Kind", "Month", "Quarter" },
                    unique: true
                )
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_TargetYears_OrganizationId_FiscalYear",
                table: "TargetYears",
                columns: new[] { "OrganizationId", "FiscalYear" },
                unique: true
            );

            // D9, D10 (spec 0002 R6): the target history is append-only. A second line of defense
            // under the application: no UPDATE, DELETE or TRUNCATE reaches a history record.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION target_changes_append_only() RETURNS trigger LANGUAGE plpgsql AS '
                BEGIN
                    RAISE EXCEPTION ''TargetChanges is append-only (D9, D10): % is not allowed'', TG_OP
                        USING ERRCODE = ''restrict_violation'';
                END;
                ';
                CREATE TRIGGER "TargetChanges_no_update_delete" BEFORE UPDATE OR DELETE ON "TargetChanges"
                    FOR EACH ROW EXECUTE FUNCTION target_changes_append_only();
                CREATE TRIGGER "TargetChanges_no_truncate" BEFORE TRUNCATE ON "TargetChanges"
                    FOR EACH STATEMENT EXECUTE FUNCTION target_changes_append_only();
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER IF EXISTS "TargetChanges_no_truncate" ON "TargetChanges";
                DROP TRIGGER IF EXISTS "TargetChanges_no_update_delete" ON "TargetChanges";
                DROP FUNCTION IF EXISTS target_changes_append_only();
                """
            );

            migrationBuilder.DropTable(name: "TargetChanges");

            migrationBuilder.DropTable(name: "Targets");

            migrationBuilder.DropTable(name: "TargetYears");
        }
    }
}
