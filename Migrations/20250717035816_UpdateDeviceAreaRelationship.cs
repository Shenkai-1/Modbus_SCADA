using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PM5320Manager.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDeviceAreaRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Devices_Areas_AreaId",
                table: "Devices");

            migrationBuilder.AddForeignKey(
                name: "FK_Devices_Areas_AreaId",
                table: "Devices",
                column: "AreaId",
                principalTable: "Areas",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Devices_Areas_AreaId",
                table: "Devices");

            migrationBuilder.AddForeignKey(
                name: "FK_Devices_Areas_AreaId",
                table: "Devices",
                column: "AreaId",
                principalTable: "Areas",
                principalColumn: "Id");
        }
    }
}
