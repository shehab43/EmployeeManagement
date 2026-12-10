using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class EmployeeDepartments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "Employees",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Latin1_General_100_CI_AS"),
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
                    table.PrimaryKey("PK_Departments", x => x.Id);
                });

            // Map every retained row, including soft-deleted employees, before enforcing the FK.
            migrationBuilder.Sql("""
                INSERT INTO Departments (Id, Name, CreatedOn, CreatedById, IsDeleted)
                VALUES
                    ('20000000-0000-0000-0000-000000000001', N'Engineering', SYSUTCDATETIME(), N'', 0),
                    ('20000000-0000-0000-0000-000000000002', N'Finance', SYSUTCDATETIME(), N'', 0),
                    ('20000000-0000-0000-0000-000000000003', N'People', SYSUTCDATETIME(), N'', 0);

                INSERT INTO Departments (Id, Name, CreatedOn, CreatedById, IsDeleted)
                SELECT CONVERT(uniqueidentifier, CONVERT(binary(16), HASHBYTES('SHA2_256', legacy.Name))),
                    legacy.Name, SYSUTCDATETIME(), N'', 0
                FROM (
                    SELECT MIN(Department COLLATE Latin1_General_100_BIN2) AS Name
                    FROM Employees
                    GROUP BY Department COLLATE Latin1_General_100_CI_AS
                ) legacy
                WHERE NOT EXISTS (SELECT 1 FROM Departments d
                    WHERE d.Name = legacy.Name COLLATE Latin1_General_100_CI_AS);

                UPDATE e SET DepartmentId = d.Id
                FROM Employees e JOIN Departments d
                    ON d.Name = e.Department COLLATE Latin1_General_100_CI_AS;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "DepartmentId",
                table: "Employees",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.DropColumn(name: "Department", table: "Employees");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_DepartmentId",
                table: "Employees",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_Name",
                table: "Departments",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Employees_Departments_DepartmentId",
                table: "Employees",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Department",
                table: "Employees",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE e SET Department = d.Name
                FROM Employees e JOIN Departments d ON d.Id = e.DepartmentId;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Department",
                table: "Employees",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.DropForeignKey(name: "FK_Employees_Departments_DepartmentId", table: "Employees");
            migrationBuilder.DropIndex(name: "IX_Employees_DepartmentId", table: "Employees");
            migrationBuilder.DropColumn(name: "DepartmentId", table: "Employees");
            migrationBuilder.DropTable(name: "Departments");
        }
    }
}
