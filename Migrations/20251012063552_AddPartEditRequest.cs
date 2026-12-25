using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EngineeringLogisticService.Migrations
{

    public partial class AddPartEditRequest : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PartEditRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PartId = table.Column<int>(type: "int", nullable: false),
                    RequestingEmployeeId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ApprovingManagerId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    OriginalPartNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OriginalMinQty = table.Column<int>(type: "int", nullable: false),
                    OriginalLocation = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OriginalSupplier = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RevisedPartNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RevisedMinQty = table.Column<int>(type: "int", nullable: true),
                    RevisedLocation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RevisedSupplier = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StockAdjustmentQty = table.Column<int>(type: "int", nullable: true),
                    RequestDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovalDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartEditRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartEditRequests_AspNetUsers_ApprovingManagerId",
                        column: x => x.ApprovingManagerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PartEditRequests_AspNetUsers_RequestingEmployeeId",
                        column: x => x.RequestingEmployeeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PartEditRequests_Parts_PartId",
                        column: x => x.PartId,
                        principalTable: "Parts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PartEditRequests_ApprovingManagerId",
                table: "PartEditRequests",
                column: "ApprovingManagerId");

            migrationBuilder.CreateIndex(
                name: "IX_PartEditRequests_PartId",
                table: "PartEditRequests",
                column: "PartId");

            migrationBuilder.CreateIndex(
                name: "IX_PartEditRequests_RequestingEmployeeId",
                table: "PartEditRequests",
                column: "RequestingEmployeeId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PartEditRequests");
        }
    }
}
