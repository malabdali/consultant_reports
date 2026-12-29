using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReportsPortal.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTitleBanner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BannerFileName",
                table: "rp_titles",
                type: "varchar(300)",
                maxLength: 300,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BannerFileName",
                table: "rp_titles");
        }
    }
}
