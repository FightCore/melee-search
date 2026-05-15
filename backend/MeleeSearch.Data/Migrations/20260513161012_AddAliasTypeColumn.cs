using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeleeSearch.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAliasTypeColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "alias_type",
                table: "aliases",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "query");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "alias_type",
                table: "aliases");
        }
    }
}
