using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConsultEase.Migrations
{
    /// <inheritdoc />
    public partial class UniqueSystemRating : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SystemRatings_AppointmentId",
                table: "SystemRatings");

            migrationBuilder.CreateIndex(
                name: "IX_SystemRatings_AppointmentId_StudentId",
                table: "SystemRatings",
                columns: new[] { "AppointmentId", "StudentId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SystemRatings_AppointmentId_StudentId",
                table: "SystemRatings");

            migrationBuilder.CreateIndex(
                name: "IX_SystemRatings_AppointmentId",
                table: "SystemRatings",
                column: "AppointmentId");
        }
    }
}
