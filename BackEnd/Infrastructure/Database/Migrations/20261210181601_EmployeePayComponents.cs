using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class EmployeePayComponents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PayComponentTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Latin1_General_100_CI_AS"),
                    Kind = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedById = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayComponentTypes", x => x.Id);
                    table.CheckConstraint("CK_PayComponentTypes_Fixed", "LOWER(TRIM([Name])) NOT IN ('income tax', 'social insurance')");
                    table.CheckConstraint("CK_PayComponentTypes_Kind", "[Kind] IN ('Allowance', 'Deduction')");
                });

            migrationBuilder.CreateTable(
                name: "EmployeePayComponents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayComponentTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedById = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeePayComponents", x => x.Id);
                    table.CheckConstraint("CK_EmployeePayComponents_Amount", "[Amount] >= 0");
                    table.ForeignKey(
                        name: "FK_EmployeePayComponents_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeePayComponents_PayComponentTypes_PayComponentTypeId",
                        column: x => x.PayComponentTypeId,
                        principalTable: "PayComponentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "PayComponentTypes",
                columns: new[] { "Id", "CreatedById", "CreatedOn", "DeletedAt", "DeletedBy", "IsDeleted", "Kind", "Name", "UpdatedById", "UpdatedOn" },
                values: new object[,]
                {
                    { new Guid("40000000-0000-0000-0000-000000000001"), "", new DateTime(2026, 12, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, false, "Allowance", "Transport", null, null },
                    { new Guid("40000000-0000-0000-0000-000000000002"), "", new DateTime(2026, 12, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, false, "Allowance", "Housing", null, null },
                    { new Guid("40000000-0000-0000-0000-000000000003"), "", new DateTime(2026, 12, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, false, "Deduction", "Loan repayment", null, null },
                    { new Guid("40000000-0000-0000-0000-000000000004"), "", new DateTime(2026, 12, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, null, false, "Deduction", "Other deduction", null, null }
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Employees_Salary",
                table: "Employees",
                sql: "[BaseMonthlySalary] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Employees_Status",
                table: "Employees",
                sql: "[Status] IN ('Active', 'Inactive')");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePayComponents_EmployeeId_PayComponentTypeId",
                table: "EmployeePayComponents",
                columns: new[] { "EmployeeId", "PayComponentTypeId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePayComponents_PayComponentTypeId",
                table: "EmployeePayComponents",
                column: "PayComponentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_PayComponentTypes_Kind_Name",
                table: "PayComponentTypes",
                columns: new[] { "Kind", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeePayComponents");

            migrationBuilder.DropTable(
                name: "PayComponentTypes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Employees_Salary",
                table: "Employees");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Employees_Status",
                table: "Employees");
        }
    }
}
