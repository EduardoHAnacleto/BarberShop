using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarberShop.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AppointmentPriceAndBookingUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_Appointments_AppointmentWorkerId",
                table: "Appointments",
                newName: "IX_Appointments_WorkerId");

            migrationBuilder.AddColumn<decimal>(
                name: "AppointmentServicePrice",
                table: "Appointments",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "UX_Appointments_Worker_ScheduledFor_Active",
                table: "Appointments",
                columns: new[] { "AppointmentWorkerId", "AppointmentScheduledFor" },
                unique: true,
                filter: "[AppointmentStatus] IN (0, 1)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Appointments_Worker_ScheduledFor_Active",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "AppointmentServicePrice",
                table: "Appointments");

            migrationBuilder.RenameIndex(
                name: "IX_Appointments_WorkerId",
                table: "Appointments",
                newName: "IX_Appointments_AppointmentWorkerId");
        }
    }
}
