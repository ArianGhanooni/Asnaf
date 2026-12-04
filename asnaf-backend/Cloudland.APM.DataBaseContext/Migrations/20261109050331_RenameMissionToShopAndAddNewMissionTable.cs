using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cloudland.APM.DataBaseContext.Migrations
{
    /// <inheritdoc />
    public partial class RenameMissionToShopAndAddNewMissionTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_tblMission_NeighborhoodConstantId] ON [dbo].[tblMission];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_tblMission_MunicipalDistrictConstantId] ON [dbo].[tblMission];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_tblMission_InspectionReasonConstantId] ON [dbo].[tblMission];");

            migrationBuilder.DropColumn(
                name: "BusinessUnitAddress",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "BusinessUnitName",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "CurrentStatus",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "OperatorBirthDate",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "OperatorFirstName",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "OperatorLastName",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "OperatorNationalCode",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "OperatorPhoneNumber",
                table: "tblMission");

            migrationBuilder.RenameColumn(
                name: "InspectionReasonConstantId",
                table: "tblMission",
                newName: "ShopId");

            migrationBuilder.AlterColumn<Guid>(
                name: "NeighborhoodConstantId",
                table: "tblMission",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "MunicipalDistrictConstantId",
                table: "tblMission",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PriorityConstantId",
                table: "tblMission",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "tblShop",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InspectionReasonConstantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UnionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessUnitName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OperatorFirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OperatorLastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OperatorNationalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    OperatorBirthDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OperatorPhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Latitude = table.Column<double>(type: "float(10)", precision: 10, scale: 7, nullable: false),
                    Longitude = table.Column<double>(type: "float(10)", precision: 10, scale: 7, nullable: false),
                    NeighborhoodConstantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MunicipalDistrictConstantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BusinessUnitAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CurrentStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreateAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserCreated = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastModifiedUser = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AllowDelete = table.Column<bool>(type: "bit", nullable: false),
                    AllowUpdate = table.Column<bool>(type: "bit", nullable: false),
                    Disabled = table.Column<bool>(type: "bit", nullable: false),
                    hidden = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    desc = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tblShop", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblShop_tblUnion_UnionId",
                        column: x => x.UnionId,
                        principalTable: "tblUnion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tblMission_ShopId",
                table: "tblMission",
                column: "ShopId");

            migrationBuilder.CreateIndex(
                name: "IX_tblShop_UnionId",
                table: "tblShop",
                column: "UnionId");

            migrationBuilder.AddForeignKey(
                name: "FK_tblMission_tblShop_ShopId",
                table: "tblMission",
                column: "ShopId",
                principalTable: "tblShop",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tblMission_tblShop_ShopId",
                table: "tblMission");

            migrationBuilder.DropTable(
                name: "tblShop");

            migrationBuilder.DropIndex(
                name: "IX_tblMission_ShopId",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "PriorityConstantId",
                table: "tblMission");

            migrationBuilder.RenameColumn(
                name: "ShopId",
                table: "tblMission",
                newName: "InspectionReasonConstantId");

            migrationBuilder.AlterColumn<Guid>(
                name: "NeighborhoodConstantId",
                table: "tblMission",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "MunicipalDistrictConstantId",
                table: "tblMission",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "BusinessUnitAddress",
                table: "tblMission",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessUnitName",
                table: "tblMission",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CurrentStatus",
                table: "tblMission",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "tblMission",
                type: "float(10)",
                precision: 10,
                scale: 7,
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "tblMission",
                type: "float(10)",
                precision: 10,
                scale: 7,
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<DateTime>(
                name: "OperatorBirthDate",
                table: "tblMission",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OperatorFirstName",
                table: "tblMission",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OperatorLastName",
                table: "tblMission",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OperatorNationalCode",
                table: "tblMission",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OperatorPhoneNumber",
                table: "tblMission",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }
    }
}
