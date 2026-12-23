using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClientManagement.API.Migrations;

/// <inheritdoc />
public partial class _20261221171438_AddClientContract : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ContractFileName",
            table: "Clients",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ContractOriginalName",
            table: "Clients",
            type: "nvarchar(max)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ContractFileName",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ContractOriginalName",
            table: "Clients");
    }
}
