using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TaskManager.App.Db.Migrations
{
    /// <inheritdoc />
    public partial class AddMemberTeamPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000077"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000078"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000079"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000080"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000081"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000007"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000082"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000008"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000083"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000084"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000010"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000085"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000011"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000086"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000012"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000087"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000088"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000089"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000090"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000091"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000092"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000093"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000007"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000094"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000008"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000095"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000096"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000097"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000002"));

            migrationBuilder.InsertData(
                table: "RolePermissions",
                columns: new[] { "Id", "PermissionId", "RoleId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000098"), new Guid("00000000-0000-0000-0004-000000000003"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000099"), new Guid("00000000-0000-0000-0004-000000000004"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000100"), new Guid("00000000-0000-0000-0005-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000101"), new Guid("00000000-0000-0000-0005-000000000002"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000102"), new Guid("00000000-0000-0000-0005-000000000005"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000103"), new Guid("00000000-0000-0000-0006-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000104"), new Guid("00000000-0000-0000-0006-000000000002"), new Guid("00000000-0000-0000-0000-000000000003") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000098"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000099"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000100"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000101"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000102"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000103"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000104"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000077"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000078"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000079"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000012"));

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

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000092"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000093"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000094"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000095"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000096"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0006-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000097"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0006-000000000002"));
        }
    }
}
