using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PreserveVoidedDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payslips_TenantId_CompanyId_EmployeeId_Month",
                table: "Payslips");

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_TenantId_CompanyId_EmployeeId_Month",
                table: "Payslips",
                columns: new[] { "TenantId", "CompanyId", "EmployeeId", "Month" },
                unique: true,
                filter: "\"Status\" <> 'Voided'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payslips_TenantId_CompanyId_EmployeeId_Month",
                table: "Payslips");

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_TenantId_CompanyId_EmployeeId_Month",
                table: "Payslips",
                columns: new[] { "TenantId", "CompanyId", "EmployeeId", "Month" },
                unique: true);
        }
    }
}
