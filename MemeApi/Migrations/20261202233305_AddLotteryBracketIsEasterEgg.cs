using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MemeApi.Migrations
{
    /// <inheritdoc />
    public partial class AddLotteryBracketIsEasterEgg : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsEasterEgg",
                table: "LotteryBrackets",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsEasterEgg",
                table: "LotteryBrackets");
        }
    }
}
