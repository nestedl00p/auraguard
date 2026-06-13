using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraGuard.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTrialAndImperialDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "TrialEndsAt",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TrialEndsAt",
                table: "subscriptions");
        }
    }
}
