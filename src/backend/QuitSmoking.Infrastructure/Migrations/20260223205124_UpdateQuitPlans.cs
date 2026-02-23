using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuitSmoking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateQuitPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "quit_plans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcceptedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quit_plans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quit_plans_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "quit_plan_tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuitPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ScheduledDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DayNumber = table.Column<int>(type: "integer", nullable: false),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quit_plan_tasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quit_plan_tasks_quit_plans_QuitPlanId",
                        column: x => x.QuitPlanId,
                        principalTable: "quit_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_quit_plan_tasks_QuitPlanId",
                table: "quit_plan_tasks",
                column: "QuitPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_quit_plan_tasks_QuitPlanId_ScheduledDate",
                table: "quit_plan_tasks",
                columns: new[] { "QuitPlanId", "ScheduledDate" });

            migrationBuilder.CreateIndex(
                name: "IX_quit_plan_tasks_QuitPlanId_Status",
                table: "quit_plan_tasks",
                columns: new[] { "QuitPlanId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_quit_plans_UserId",
                table: "quit_plans",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_quit_plans_UserId_Status",
                table: "quit_plans",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_quit_plans_UserId_Version",
                table: "quit_plans",
                columns: new[] { "UserId", "Version" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "quit_plan_tasks");

            migrationBuilder.DropTable(
                name: "quit_plans");
        }
    }
}
