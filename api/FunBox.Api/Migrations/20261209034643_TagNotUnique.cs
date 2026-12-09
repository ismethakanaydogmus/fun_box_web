using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FunBox.Api.Migrations
{
    /// <inheritdoc />
    public partial class TagNotUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Tag",
                table: "Users");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Tag",
                table: "Users",
                column: "Tag");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Tag",
                table: "Users");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Tag",
                table: "Users",
                column: "Tag",
                unique: true);
        }
    }
}
