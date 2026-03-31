using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TaskManager.App.Db.Migrations
{
    /// <inheritdoc />
    public partial class AddMemberTaskPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000080"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000081"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000082"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000083"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000084"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000085"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000086"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000007"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000087"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000008"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000088"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000089"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000090"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000091"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000003"));

            migrationBuilder.InsertData(
                table: "RolePermissions",
                columns: new[] { "Id", "PermissionId", "RoleId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000092"), new Guid("00000000-0000-0000-0004-000000000004"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000093"), new Guid("00000000-0000-0000-0005-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000094"), new Guid("00000000-0000-0000-0005-000000000002"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000095"), new Guid("00000000-0000-0000-0005-000000000005"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000096"), new Guid("00000000-0000-0000-0006-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000097"), new Guid("00000000-0000-0000-0006-000000000002"), new Guid("00000000-0000-0000-0000-000000000003") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000092"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000093"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000094"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000095"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000096"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000097"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000080"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000081"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000082"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000083"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000084"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000085"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000086"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000087"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000088"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000089"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000090"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0006-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000091"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0006-000000000002"));
        }
    }
}
