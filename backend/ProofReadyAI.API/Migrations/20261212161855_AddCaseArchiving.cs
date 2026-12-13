using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProofReadyAI.API.Migrations
{
    /// <inheritdoc />
    public partial class AddCaseArchiving : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "TransactionCases",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "TransactionCases");
        }
    }
}
