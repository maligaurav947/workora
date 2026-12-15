using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WorkforcePreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "Publications",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PartialAllowed",
                table: "LeaveTypes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SharedBirthday",
                table: "Employees",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Publications_TenantId_CompanyId_DepartmentId",
                table: "Publications",
                columns: new[] { "TenantId", "CompanyId", "DepartmentId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Publications_OrganizationItems_TenantId_CompanyId_Departmen~",
                table: "Publications",
                columns: new[] { "TenantId", "CompanyId", "DepartmentId" },
                principalTable: "OrganizationItems",
                principalColumns: new[] { "TenantId", "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Publications_OrganizationItems_TenantId_CompanyId_Departmen~",
                table: "Publications");

            migrationBuilder.DropIndex(
                name: "IX_Publications_TenantId_CompanyId_DepartmentId",
                table: "Publications");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "Publications");

            migrationBuilder.DropColumn(
                name: "PartialAllowed",
                table: "LeaveTypes");

            migrationBuilder.DropColumn(
                name: "SharedBirthday",
                table: "Employees");
        }
    }
}
