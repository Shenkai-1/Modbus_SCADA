using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PM5320Manager.Migrations
{
    /// <inheritdoc />
    public partial class AddProtocolToDevice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Protocol",
                table: "Devices",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Protocol",
                table: "Devices");
        }
    }
}
