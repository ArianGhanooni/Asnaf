using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cloudland.APM.DataBaseContext.Migrations
{
    /// <inheritdoc />
    public partial class AddParentMissionHierarchy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ParentMissionId",
                table: "tblMission",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblMission_ParentMissionId",
                table: "tblMission",
                column: "ParentMissionId");

            migrationBuilder.AddForeignKey(
                name: "FK_tblMission_tblMission_ParentMissionId",
                table: "tblMission",
                column: "ParentMissionId",
                principalTable: "tblMission",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tblMission_tblMission_ParentMissionId",
                table: "tblMission");

            migrationBuilder.DropIndex(
                name: "IX_tblMission_ParentMissionId",
                table: "tblMission");

            migrationBuilder.DropColumn(
                name: "ParentMissionId",
                table: "tblMission");
        }
    }
}
