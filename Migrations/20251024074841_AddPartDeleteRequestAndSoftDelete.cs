using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineeringLogisticService.Migrations
{

    public partial class AddPartDeleteRequestAndSoftDelete : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Parts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PartDeleteRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PartId = table.Column<int>(type: "int", nullable: false),
                    RequestingEmployeeId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovingManagerId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ApprovalDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartDeleteRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartDeleteRequests_AspNetUsers_ApprovingManagerId",
                        column: x => x.ApprovingManagerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartDeleteRequests_AspNetUsers_RequestingEmployeeId",
                        column: x => x.RequestingEmployeeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartDeleteRequests_Parts_PartId",
                        column: x => x.PartId,
                        principalTable: "Parts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PartDeleteRequests_ApprovingManagerId",
                table: "PartDeleteRequests",
                column: "ApprovingManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_PartDeleteRequests_PartId",
                table: "PartDeleteRequests",
                column: "PartId");

            migrationBuilder.CreateIndex(
                name: "IX_PartDeleteRequests_RequestingEmployeeId",
                table: "PartDeleteRequests",
                column: "RequestingEmployeeId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PartDeleteRequests");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Parts");
        }
    }
}
