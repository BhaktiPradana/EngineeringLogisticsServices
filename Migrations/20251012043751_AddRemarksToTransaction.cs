using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineeringLogisticService.Migrations
{

    public partial class AddRemarksToTransaction : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Remarks",
                table: "InventoryTransactions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Remarks",
                table: "InventoryTransactions");
        }
    }
}
