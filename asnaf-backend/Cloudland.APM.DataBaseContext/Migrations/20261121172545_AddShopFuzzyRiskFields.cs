using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cloudland.APM.DataBaseContext.Migrations
{
    /// <inheritdoc />
    public partial class AddShopFuzzyRiskFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasLicense",
                table: "tblShop",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasNoSignboard",
                table: "tblShop",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasNonCooperation",
                table: "tblShop",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsWarningExpired",
                table: "tblShop",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RiskActionRecommendation",
                table: "tblShop",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RiskLevel",
                table: "tblShop",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "low");

            migrationBuilder.AddColumn<int>(
                name: "RiskScore",
                table: "tblShop",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SimbaComplaintsCount",
                table: "tblShop",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "SimbaTrackingCode",
                table: "tblShop",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasLicense",
                table: "tblShop");

            migrationBuilder.DropColumn(
                name: "HasNoSignboard",
                table: "tblShop");

            migrationBuilder.DropColumn(
                name: "HasNonCooperation",
                table: "tblShop");

            migrationBuilder.DropColumn(
                name: "IsWarningExpired",
                table: "tblShop");

            migrationBuilder.DropColumn(
                name: "RiskActionRecommendation",
                table: "tblShop");

            migrationBuilder.DropColumn(
                name: "RiskLevel",
                table: "tblShop");

            migrationBuilder.DropColumn(
                name: "RiskScore",
                table: "tblShop");

            migrationBuilder.DropColumn(
                name: "SimbaComplaintsCount",
                table: "tblShop");

            migrationBuilder.DropColumn(
                name: "SimbaTrackingCode",
                table: "tblShop");
        }
    }
}
