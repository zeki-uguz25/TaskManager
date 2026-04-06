using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManager.App.Db.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTeamPerformance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserTeamPerformances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompletedTaskCount = table.Column<int>(type: "integer", nullable: false),
                    CompletedOnTimeCount = table.Column<int>(type: "integer", nullable: false),
                    RejectedTaskCount = table.Column<int>(type: "integer", nullable: false),
                    ParticipatedTaskCount = table.Column<int>(type: "integer", nullable: false),
                    HighOrCriticalTaskCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserTeamPerformances", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserTeamPerformances");
        }
    }
}
