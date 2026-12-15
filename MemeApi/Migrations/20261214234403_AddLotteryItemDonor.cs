using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MemeApi.Migrations
{
    /// <inheritdoc />
    public partial class AddLotteryItemDonor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DonorId",
                table: "LotteryItems",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LotteryItems_DonorId",
                table: "LotteryItems",
                column: "DonorId");

            migrationBuilder.AddForeignKey(
                name: "FK_LotteryItems_Users_DonorId",
                table: "LotteryItems",
                column: "DonorId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LotteryItems_Users_DonorId",
                table: "LotteryItems");

            migrationBuilder.DropIndex(
                name: "IX_LotteryItems_DonorId",
                table: "LotteryItems");

            migrationBuilder.DropColumn(
                name: "DonorId",
                table: "LotteryItems");
        }
    }
}
