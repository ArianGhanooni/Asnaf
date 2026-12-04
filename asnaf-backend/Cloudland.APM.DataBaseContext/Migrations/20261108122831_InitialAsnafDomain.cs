using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cloudland.APM.DataBaseContext.Migrations
{
    /// <inheritdoc />
    public partial class InitialAsnafDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tblBaseProfile",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AvatarUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NationalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FusionUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_tblBaseProfile", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tblConstant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ValidStartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValidEndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValueType = table.Column<int>(type: "int", nullable: true),
                    ConstantType = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConstantValue = table.Column<string>(type: "nvarchar(max)", maxLength: 2147483647, nullable: true),
                    Icon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Color = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    JsonData = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ChildMustBeShow = table.Column<bool>(type: "bit", nullable: false),
                    NodeTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_tblConstant", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblConstant_tblConstant_ParentId",
                        column: x => x.ParentId,
                        principalTable: "tblConstant",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "tblUnion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OfficialName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UnionCategoryConstantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PresidentName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_tblUnion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tblUserAdmin",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_tblUserAdmin", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblUserAdmin_tblBaseProfile_BaseProfileId",
                        column: x => x.BaseProfileId,
                        principalTable: "tblBaseProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tblUserRoom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    BaseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_tblUserRoom", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblUserRoom_tblBaseProfile_BaseProfileId",
                        column: x => x.BaseProfileId,
                        principalTable: "tblBaseProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tblUserConstantPermission",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    HasPermission = table.Column<bool>(type: "bit", nullable: false),
                    ConstantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_tblUserConstantPermission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblUserConstantPermission_tblConstant_ConstantId",
                        column: x => x.ConstantId,
                        principalTable: "tblConstant",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "tblMission",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_tblMission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblMission_tblBaseProfile_BaseProfileId",
                        column: x => x.BaseProfileId,
                        principalTable: "tblBaseProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tblMission_tblUnion_UnionId",
                        column: x => x.UnionId,
                        principalTable: "tblUnion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tblUserInspector",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    UnionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_tblUserInspector", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblUserInspector_tblBaseProfile_BaseProfileId",
                        column: x => x.BaseProfileId,
                        principalTable: "tblBaseProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tblUserInspector_tblUnion_UnionId",
                        column: x => x.UnionId,
                        principalTable: "tblUnion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tblUserUnion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_tblUserUnion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblUserUnion_tblBaseProfile_BaseProfileId",
                        column: x => x.BaseProfileId,
                        principalTable: "tblBaseProfile",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tblUserUnion_tblUnion_UnionId",
                        column: x => x.UnionId,
                        principalTable: "tblUnion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tblTrace",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MissionStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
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
                    table.PrimaryKey("PK_tblTrace", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblTrace_tblMission_MissionId",
                        column: x => x.MissionId,
                        principalTable: "tblMission",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tblTransaction",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_tblTransaction", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tblTransaction_tblMission_MissionId",
                        column: x => x.MissionId,
                        principalTable: "tblMission",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tblBaseProfile_FusionUserId",
                table: "tblBaseProfile",
                column: "FusionUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblBaseProfile_NationalCode",
                table: "tblBaseProfile",
                column: "NationalCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblConstant_ParentId",
                table: "tblConstant",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_tblMission_BaseProfileId",
                table: "tblMission",
                column: "BaseProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_tblMission_UnionId",
                table: "tblMission",
                column: "UnionId");

            migrationBuilder.CreateIndex(
                name: "IX_tblTrace_MissionId",
                table: "tblTrace",
                column: "MissionId");

            migrationBuilder.CreateIndex(
                name: "IX_tblTransaction_MissionId",
                table: "tblTransaction",
                column: "MissionId");

            migrationBuilder.CreateIndex(
                name: "IX_tblUserAdmin_BaseProfileId",
                table: "tblUserAdmin",
                column: "BaseProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblUserConstantPermission_ConstantId",
                table: "tblUserConstantPermission",
                column: "ConstantId");

            migrationBuilder.CreateIndex(
                name: "IX_tblUserInspector_BaseProfileId",
                table: "tblUserInspector",
                column: "BaseProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblUserInspector_UnionId",
                table: "tblUserInspector",
                column: "UnionId");

            migrationBuilder.CreateIndex(
                name: "IX_tblUserRoom_BaseProfileId",
                table: "tblUserRoom",
                column: "BaseProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblUserUnion_BaseProfileId",
                table: "tblUserUnion",
                column: "BaseProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tblUserUnion_UnionId",
                table: "tblUserUnion",
                column: "UnionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tblTrace");

            migrationBuilder.DropTable(
                name: "tblTransaction");

            migrationBuilder.DropTable(
                name: "tblUserAdmin");

            migrationBuilder.DropTable(
                name: "tblUserConstantPermission");

            migrationBuilder.DropTable(
                name: "tblUserInspector");

            migrationBuilder.DropTable(
                name: "tblUserRoom");

            migrationBuilder.DropTable(
                name: "tblUserUnion");

            migrationBuilder.DropTable(
                name: "tblMission");

            migrationBuilder.DropTable(
                name: "tblConstant");

            migrationBuilder.DropTable(
                name: "tblBaseProfile");

            migrationBuilder.DropTable(
                name: "tblUnion");
        }
    }
}
