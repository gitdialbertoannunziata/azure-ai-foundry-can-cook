using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GlobalAzure.Migrations
{
    /// <inheritdoc />
    public partial class UserConversation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ConversationClosed",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ConversationId",
                table: "Users",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConversationClosed",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ConversationId",
                table: "Users");
        }
    }
}
