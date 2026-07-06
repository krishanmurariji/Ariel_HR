using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ariel.HR.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeDocumentFileContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "HR_EmployeeDocuments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "FileContent",
                table: "HR_EmployeeDocuments",
                type: "varbinary(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "HR_EmployeeDocuments");

            migrationBuilder.DropColumn(
                name: "FileContent",
                table: "HR_EmployeeDocuments");
        }
    }
}
