using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PM5320Manager.Migrations
{
    /// <inheritdoc />
    public partial class AddAlarmFieldsToDeviceParameter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Area",
                table: "Devices");

            migrationBuilder.AddColumn<string>(
                name: "AlarmMessage",
                table: "DeviceParameters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EnableAlarm",
                table: "DeviceParameters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "HighAlarm",
                table: "DeviceParameters",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LowAlarm",
                table: "DeviceParameters",
                type: "REAL",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AlarmMessage",
                table: "DeviceParameters");

            migrationBuilder.DropColumn(
                name: "EnableAlarm",
                table: "DeviceParameters");

            migrationBuilder.DropColumn(
                name: "HighAlarm",
                table: "DeviceParameters");

            migrationBuilder.DropColumn(
                name: "LowAlarm",
                table: "DeviceParameters");

            migrationBuilder.AddColumn<string>(
                name: "Area",
                table: "Devices",
                type: "TEXT",
                maxLength: 100,
                nullable: true);
        }
    }
}
