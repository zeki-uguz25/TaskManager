using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TaskManager.App.Db.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    IsRead = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "Code", "Description" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0006-000000000001"), "Notification.View", "Notification.View" },
                    { new Guid("00000000-0000-0000-0006-000000000002"), "Notification.MarkAsRead", "Notification.MarkAsRead" }
                });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000037"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0006-000000000001"), new Guid("00000000-0000-0000-0000-000000000001") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000038"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0006-000000000002"), new Guid("00000000-0000-0000-0000-000000000001") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000039"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000040"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000041"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000042"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000043"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000044"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000045"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000046"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000047"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000048"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000008"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000049"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000050"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000010"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000051"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000011"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000052"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000012"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000053"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000054"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000055"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000056"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000057"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000058"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000007"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000059"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000008"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000060"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000061"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000062"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000063"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000064"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000065"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000066"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000067"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000068"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0005-000000000004"), new Guid("00000000-0000-0000-0000-000000000002") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000069"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0005-000000000005"), new Guid("00000000-0000-0000-0000-000000000002") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000070"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0006-000000000001"), new Guid("00000000-0000-0000-0000-000000000002") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000071"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0006-000000000002"), new Guid("00000000-0000-0000-0000-000000000002") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000072"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000073"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000074"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000075"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000076"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000002"));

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

            migrationBuilder.InsertData(
                table: "RolePermissions",
                columns: new[] { "Id", "PermissionId", "RoleId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0003-000000000086"), new Guid("00000000-0000-0000-0004-000000000004"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000087"), new Guid("00000000-0000-0000-0005-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000088"), new Guid("00000000-0000-0000-0005-000000000002"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000089"), new Guid("00000000-0000-0000-0005-000000000005"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000090"), new Guid("00000000-0000-0000-0006-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") },
                    { new Guid("00000000-0000-0000-0003-000000000091"), new Guid("00000000-0000-0000-0006-000000000002"), new Guid("00000000-0000-0000-0000-000000000003") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000086"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000087"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000088"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000089"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000090"));

            migrationBuilder.DeleteData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000091"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0006-000000000001"));

            migrationBuilder.DeleteData(
                table: "Permissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0006-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000037"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0001-000000000001"), new Guid("00000000-0000-0000-0000-000000000002") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000038"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0001-000000000002"), new Guid("00000000-0000-0000-0000-000000000002") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000039"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000040"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0001-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000041"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000042"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000043"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000044"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000045"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000046"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000008"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000047"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000048"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000010"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000049"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000011"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000050"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000012"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000051"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000052"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000053"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000054"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000055"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000056"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000007"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000057"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000008"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000058"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000059"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000060"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000061"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000062"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000063"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000064"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000065"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000066"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000067"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000068"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0001-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000069"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0001-000000000003"), new Guid("00000000-0000-0000-0000-000000000003") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000070"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0001-000000000004"), new Guid("00000000-0000-0000-0000-000000000003") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000071"),
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[] { new Guid("00000000-0000-0000-0002-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") });

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000072"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000073"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000074"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000005"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000075"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0002-000000000012"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000076"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000077"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000006"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000078"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0003-000000000009"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000079"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000080"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000081"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000003"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000082"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0004-000000000004"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000083"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000001"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000084"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000002"));

            migrationBuilder.UpdateData(
                table: "RolePermissions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0003-000000000085"),
                column: "PermissionId",
                value: new Guid("00000000-0000-0000-0005-000000000005"));
        }
    }
}
