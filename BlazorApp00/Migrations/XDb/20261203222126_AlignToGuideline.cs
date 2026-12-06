using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlazorApp00.Migrations.XDb
{
    /// <inheritdoc />
    public partial class AlignToGuideline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Students_Departments_DepartmentId",
                table: "Students");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Students",
                table: "Students");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Departments",
                table: "Departments");

            migrationBuilder.EnsureSchema(
                name: "School");

            migrationBuilder.RenameTable(
                name: "Students",
                newName: "Student",
                newSchema: "School");

            migrationBuilder.RenameTable(
                name: "Departments",
                newName: "Department",
                newSchema: "School");

            migrationBuilder.RenameIndex(
                name: "IX_Students_DepartmentId",
                schema: "School",
                table: "Student",
                newName: "IX_Student_DepartmentId");

            migrationBuilder.AlterColumn<byte>(
                name: "Gender",
                schema: "School",
                table: "Student",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                schema: "School",
                table: "Student",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImagePath",
                schema: "School",
                table: "Student",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "School",
                table: "Department",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Student",
                schema: "School",
                table: "Student",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Department",
                schema: "School",
                table: "Department",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Student_FirstNameLastName",
                schema: "School",
                table: "Student",
                columns: new[] { "FirstName", "LastName" });

            migrationBuilder.AddForeignKey(
                name: "FK_Student_Department",
                schema: "School",
                table: "Student",
                column: "DepartmentId",
                principalSchema: "School",
                principalTable: "Department",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Student_Department",
                schema: "School",
                table: "Student");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Student",
                schema: "School",
                table: "Student");

            migrationBuilder.DropIndex(
                name: "IX_Student_FirstNameLastName",
                schema: "School",
                table: "Student");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Department",
                schema: "School",
                table: "Department");

            migrationBuilder.DropColumn(
                name: "ImagePath",
                schema: "School",
                table: "Student");

            migrationBuilder.RenameTable(
                name: "Student",
                schema: "School",
                newName: "Students");

            migrationBuilder.RenameTable(
                name: "Department",
                schema: "School",
                newName: "Departments");

            migrationBuilder.RenameIndex(
                name: "IX_Student_DepartmentId",
                table: "Students",
                newName: "IX_Students_DepartmentId");

            migrationBuilder.AlterColumn<int>(
                name: "Gender",
                table: "Students",
                type: "int",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint",
                oldDefaultValue: (byte)0);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "Students",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Departments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Students",
                table: "Students",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Departments",
                table: "Departments",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Students_Departments_DepartmentId",
                table: "Students",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
