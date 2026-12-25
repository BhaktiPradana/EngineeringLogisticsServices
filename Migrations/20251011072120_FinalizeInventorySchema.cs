using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineeringLogisticService.Migrations
{

    public partial class FinalizeInventorySchema : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Department",
                table: "Parts",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Department",
                table: "Parts");
        }
    }
}
