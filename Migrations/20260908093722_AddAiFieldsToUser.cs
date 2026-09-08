using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutCalendar.Migrations
{
    /// <inheritdoc />
    public partial class AddAiFieldsToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AiHostIp",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiModel",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiHostIp",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "AiModel",
                table: "AspNetUsers");
        }
    }
}
