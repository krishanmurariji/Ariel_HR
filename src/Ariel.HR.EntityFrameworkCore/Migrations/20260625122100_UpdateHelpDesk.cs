using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ariel.HR.Migrations
{
    /// <inheritdoc />
    public partial class UpdateHelpDesk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Priority",
                table: "HR_HelpdeskTickets",
                newName: "RaisedByName");

            migrationBuilder.RenameColumn(
                name: "Category",
                table: "HR_HelpdeskTickets",
                newName: "DepartmentName");

            migrationBuilder.AddColumn<string>(
                name: "AssignedToName",
                table: "HR_HelpdeskTickets",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "HR_HelpdeskTickets",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AssignedToName",
                table: "HR_HelpdeskTickets");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "HR_HelpdeskTickets");

            migrationBuilder.RenameColumn(
                name: "RaisedByName",
                table: "HR_HelpdeskTickets",
                newName: "Priority");

            migrationBuilder.RenameColumn(
                name: "DepartmentName",
                table: "HR_HelpdeskTickets",
                newName: "Category");
        }
    }
}
