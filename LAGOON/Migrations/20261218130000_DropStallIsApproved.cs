using LAGOON.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LAGOON.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261218130000_DropStallIsApproved")]
    public partial class DropStallIsApproved : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "Stalls");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "Stalls",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
