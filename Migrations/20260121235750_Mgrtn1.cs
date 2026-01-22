using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TgChannelLib.Migrations
{
    /// <inheritdoc />
    public partial class Mgrtn1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Item_TelegramId",
                table: "Item",
                column: "TelegramId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Item_TelegramId",
                table: "Item");
        }
    }
}
