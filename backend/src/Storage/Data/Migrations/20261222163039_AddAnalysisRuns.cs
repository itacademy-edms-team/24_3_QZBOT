using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Storage.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAnalysisRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AnalysisRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalysisRuns", x => x.Id);
                    table.CheckConstraint("CK_AnalysisRuns_Target", "([DocumentId] IS NULL AND [CaseId] IS NOT NULL) OR ([DocumentId] IS NOT NULL AND [CaseId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_AnalysisRuns_CourtCases_CaseId",
                        column: x => x.CaseId,
                        principalTable: "CourtCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AnalysisRuns_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnalysisRuns_CaseId_CreatedAt",
                table: "AnalysisRuns",
                columns: new[] { "CaseId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AnalysisRuns_DocumentId_CreatedAt",
                table: "AnalysisRuns",
                columns: new[] { "DocumentId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnalysisRuns");
        }
    }
}
