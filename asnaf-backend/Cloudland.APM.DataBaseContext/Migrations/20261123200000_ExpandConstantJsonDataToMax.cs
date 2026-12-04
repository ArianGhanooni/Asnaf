using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cloudland.APM.DataBaseContext.Migrations
{
    /// <summary>
    /// tblConstant.JsonData was nvarchar(4000); custom zones GeoJSON exceeds that limit
    /// (StoreJsonData returned HTTP 500 on truncation). Widen to nvarchar(max).
    /// </summary>
    [DbContext(typeof(APMDBContext))]
    [Migration("20261123200000_ExpandConstantJsonDataToMax")]
    public partial class ExpandConstantJsonDataToMax : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "JsonData",
                table: "tblConstant",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "JsonData",
                table: "tblConstant",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);
        }
    }
}
