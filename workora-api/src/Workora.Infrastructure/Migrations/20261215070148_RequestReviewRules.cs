using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RequestReviewRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DualReview",
                table: "ServiceRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "FirstReviewer",
                table: "ServiceRequests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RuleVersion",
                table: "ServiceRequests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ReviewRules",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    DualReview = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewRules", x => new { x.TenantId, x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ReviewRules_Companies_TenantId_CompanyId",
                        columns: x => new { x.TenantId, x.CompanyId },
                        principalTable: "Companies",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRequests_FirstReviewer",
                table: "ServiceRequests",
                column: "FirstReviewer");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRules_TenantId_CompanyId_Revision",
                table: "ReviewRules",
                columns: new[] { "TenantId", "CompanyId", "Revision" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceRequests_AspNetUsers_FirstReviewer",
                table: "ServiceRequests",
                column: "FirstReviewer",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceRequests_AspNetUsers_FirstReviewer",
                table: "ServiceRequests");

            migrationBuilder.DropTable(
                name: "ReviewRules");

            migrationBuilder.DropIndex(
                name: "IX_ServiceRequests_FirstReviewer",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "DualReview",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "FirstReviewer",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "RuleVersion",
                table: "ServiceRequests");
        }
    }
}
