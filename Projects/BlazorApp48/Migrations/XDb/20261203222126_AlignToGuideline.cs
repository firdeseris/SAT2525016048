using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlazorApp48.Migrations.XDb
{
    /// <inheritdoc />
    public partial class AlignToGuideline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Requests_ServiceUnits_ServiceUnitId",
                table: "Requests");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Requests",
                table: "Requests");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ServiceUnits",
                table: "ServiceUnits");

            migrationBuilder.EnsureSchema(
                name: "Municipality");

            migrationBuilder.RenameTable(
                name: "Requests",
                newName: "ServiceRequest",
                newSchema: "Municipality");

            migrationBuilder.RenameTable(
                name: "ServiceUnits",
                newName: "ServiceUnit",
                newSchema: "Municipality");

            migrationBuilder.RenameIndex(
                name: "IX_Requests_ServiceUnitId",
                schema: "Municipality",
                table: "ServiceRequest",
                newName: "IX_ServiceRequest_ServiceUnitId");

            migrationBuilder.AlterColumn<byte>(
                name: "Status",
                schema: "Municipality",
                table: "ServiceRequest",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "Municipality",
                table: "ServiceRequest",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "Municipality",
                table: "ServiceRequest",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImagePath",
                schema: "Municipality",
                table: "ServiceRequest",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "Municipality",
                table: "ServiceUnit",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_ServiceRequest",
                schema: "Municipality",
                table: "ServiceRequest",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ServiceUnit",
                schema: "Municipality",
                table: "ServiceUnit",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRequest_Title",
                schema: "Municipality",
                table: "ServiceRequest",
                column: "Title");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceRequest_ServiceUnit",
                schema: "Municipality",
                table: "ServiceRequest",
                column: "ServiceUnitId",
                principalSchema: "Municipality",
                principalTable: "ServiceUnit",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceRequest_ServiceUnit",
                schema: "Municipality",
                table: "ServiceRequest");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ServiceRequest",
                schema: "Municipality",
                table: "ServiceRequest");

            migrationBuilder.DropIndex(
                name: "IX_ServiceRequest_Title",
                schema: "Municipality",
                table: "ServiceRequest");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ServiceUnit",
                schema: "Municipality",
                table: "ServiceUnit");

            migrationBuilder.DropColumn(
                name: "ImagePath",
                schema: "Municipality",
                table: "ServiceRequest");

            migrationBuilder.RenameTable(
                name: "ServiceRequest",
                schema: "Municipality",
                newName: "Requests");

            migrationBuilder.RenameTable(
                name: "ServiceUnit",
                schema: "Municipality",
                newName: "ServiceUnits");

            migrationBuilder.RenameIndex(
                name: "IX_ServiceRequest_ServiceUnitId",
                table: "Requests",
                newName: "IX_Requests_ServiceUnitId");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                table: "Requests",
                type: "int",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint",
                oldDefaultValue: (byte)0);

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Requests",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Requests",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ServiceUnits",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Requests",
                table: "Requests",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ServiceUnits",
                table: "ServiceUnits",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Requests_ServiceUnits_ServiceUnitId",
                table: "Requests",
                column: "ServiceUnitId",
                principalTable: "ServiceUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
