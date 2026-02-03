using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FormReportSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddFormReportHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FormReportHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FormReportId = table.Column<int>(type: "int", nullable: false),
                    ModifiedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ModifiedByUserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedByRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActionType = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OldValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChangedFields = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormReportHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FormReportHistories_FormReports_FormReportId",
                        column: x => x.FormReportId,
                        principalTable: "FormReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FormReportHistories_FormReportId",
                table: "FormReportHistories",
                column: "FormReportId");

            migrationBuilder.CreateIndex(
                name: "IX_FormReportHistories_ModifiedAt",
                table: "FormReportHistories",
                column: "ModifiedAt");

            migrationBuilder.CreateIndex(
                name: "IX_FormReportHistories_ModifiedByUserId",
                table: "FormReportHistories",
                column: "ModifiedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FormReportHistories");
        }
    }
}
