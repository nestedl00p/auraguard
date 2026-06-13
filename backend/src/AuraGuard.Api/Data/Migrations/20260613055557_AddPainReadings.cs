using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuraGuard.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPainReadings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pain_readings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MigraineEventId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Entries = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pain_readings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pain_readings_migraine_events_MigraineEventId",
                        column: x => x.MigraineEventId,
                        principalTable: "migraine_events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pain_readings_MigraineEventId_RecordedAt",
                table: "pain_readings",
                columns: new[] { "MigraineEventId", "RecordedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pain_readings");
        }
    }
}
