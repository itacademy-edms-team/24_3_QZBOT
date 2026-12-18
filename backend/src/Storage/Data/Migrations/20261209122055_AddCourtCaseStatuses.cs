using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Storage.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCourtCaseStatuses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StatusId",
                table: "CourtCases",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CourtCaseStatuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourtCaseStatuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourtCaseStatuses_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CourtCaseStatuses",
                columns: new[] { "Id", "Name", "NormalizedName", "OwnerId" },
                values: new object[,]
                {
                    { new Guid("7a69dca8-426d-4c62-9aa4-a1b306577a3f"), "В процессе", "В ПРОЦЕССЕ", null },
                    { new Guid("f7fdf715-5690-4fc6-9bd3-d65b7fe23f66"), "Завершено", "ЗАВЕРШЕНО", null }
                });

            migrationBuilder.Sql(
                "EXEC(N'UPDATE [CourtCases] SET [StatusId] = ''7a69dca8-426d-4c62-9aa4-a1b306577a3f'' WHERE [StatusId] IS NULL;')");

            migrationBuilder.AlterColumn<Guid>(
                name: "StatusId",
                table: "CourtCases",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourtCases_StatusId",
                table: "CourtCases",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "IX_CourtCaseStatuses_OwnerId_NormalizedName",
                table: "CourtCaseStatuses",
                columns: new[] { "OwnerId", "NormalizedName" },
                unique: true,
                filter: "[OwnerId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_CourtCases_CourtCaseStatuses_StatusId",
                table: "CourtCases",
                column: "StatusId",
                principalTable: "CourtCaseStatuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CourtCases_CourtCaseStatuses_StatusId",
                table: "CourtCases");

            migrationBuilder.DropTable(
                name: "CourtCaseStatuses");

            migrationBuilder.DropIndex(
                name: "IX_CourtCases_StatusId",
                table: "CourtCases");

            migrationBuilder.DropColumn(
                name: "StatusId",
                table: "CourtCases");
        }
    }
}
