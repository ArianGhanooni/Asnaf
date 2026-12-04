using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cloudland.APM.DataBaseContext.Migrations
{
    /// <inheritdoc />
    public partial class AddInspectorLocationTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "LastLatitude",
                table: "tblUserInspector",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLocationAt",
                table: "tblUserInspector",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LastLongitude",
                table: "tblUserInspector",
                type: "float",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastLatitude",
                table: "tblUserInspector");

            migrationBuilder.DropColumn(
                name: "LastLocationAt",
                table: "tblUserInspector");

            migrationBuilder.DropColumn(
                name: "LastLongitude",
                table: "tblUserInspector");
        }
    }
}
