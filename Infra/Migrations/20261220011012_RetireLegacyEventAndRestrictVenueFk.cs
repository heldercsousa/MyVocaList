using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyVocaList.Infra.Migrations
{
    /// <inheritdoc />
    public partial class RetireLegacyEventAndRestrictVenueFk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Queue data is disposable pre-release; old Mode strings and minute durations cannot convert.
            migrationBuilder.Sql("DELETE FROM QueueEntries;");
            migrationBuilder.Sql("DELETE FROM QueueManagementEvents;");

            migrationBuilder.DropForeignKey(
                name: "FK_QueueEntries_QueueManagementEvents_EventId",
                table: "QueueEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_QueueManagementEvents_Venues_VenueId",
                table: "QueueManagementEvents");

            migrationBuilder.DropTable(
                name: "EventParticipations");

            migrationBuilder.DropTable(
                name: "Events");

            migrationBuilder.DropIndex(
                name: "IX_QueueEntries_EventPosition",
                table: "QueueEntries");

            migrationBuilder.DropIndex(
                name: "IX_QueueEntries_EventStatus",
                table: "QueueEntries");

            migrationBuilder.DropIndex(
                name: "IX_QueueEntries_UniquePersonPerEvent",
                table: "QueueEntries");

            migrationBuilder.RenameColumn(
                name: "PerformanceDurationMinutes",
                table: "QueueEntries",
                newName: "PerformanceDurationSeconds");

            migrationBuilder.AlterColumn<int>(
                name: "Mode",
                table: "QueueManagementEvents",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 50,
                oldDefaultValue: "VideoKaraoke",
                oldCollation: "NOCASE_NOACCENT");

            migrationBuilder.AddColumn<int>(
                name: "AccumulatedPausedSeconds",
                table: "QueueManagementEvents",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "PausedAt",
                table: "QueueManagementEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsReady",
                table: "QueueEntries",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PerformancePausedSeconds",
                table: "QueueEntries",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Round",
                table: "QueueEntries",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_EventStatusPosition",
                table: "QueueEntries",
                columns: new[] { "EventId", "Status", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_UniquePersonPerEvent",
                table: "QueueEntries",
                columns: new[] { "EventId", "PersonId" },
                unique: true,
                filter: "[Status] IN (0, 1)");

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_UniquePersonRound",
                table: "QueueEntries",
                columns: new[] { "EventId", "PersonId", "Round" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_QueueEntries_QueueManagementEvents_EventId",
                table: "QueueEntries",
                column: "EventId",
                principalTable: "QueueManagementEvents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_QueueManagementEvents_Venues_VenueId",
                table: "QueueManagementEvents",
                column: "VenueId",
                principalTable: "Venues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_QueueEntries_QueueManagementEvents_EventId",
                table: "QueueEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_QueueManagementEvents_Venues_VenueId",
                table: "QueueManagementEvents");

            migrationBuilder.DropIndex(
                name: "IX_QueueEntries_EventStatusPosition",
                table: "QueueEntries");

            migrationBuilder.DropIndex(
                name: "IX_QueueEntries_UniquePersonPerEvent",
                table: "QueueEntries");

            migrationBuilder.DropIndex(
                name: "IX_QueueEntries_UniquePersonRound",
                table: "QueueEntries");

            migrationBuilder.DropColumn(
                name: "AccumulatedPausedSeconds",
                table: "QueueManagementEvents");

            migrationBuilder.DropColumn(
                name: "PausedAt",
                table: "QueueManagementEvents");

            migrationBuilder.DropColumn(
                name: "IsReady",
                table: "QueueEntries");

            migrationBuilder.DropColumn(
                name: "PerformancePausedSeconds",
                table: "QueueEntries");

            migrationBuilder.DropColumn(
                name: "Round",
                table: "QueueEntries");

            migrationBuilder.RenameColumn(
                name: "PerformanceDurationSeconds",
                table: "QueueEntries",
                newName: "PerformanceDurationMinutes");

            migrationBuilder.AlterColumn<string>(
                name: "Mode",
                table: "QueueManagementEvents",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "VideoKaraoke",
                collation: "NOCASE_NOACCENT",
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldDefaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Events",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VenueId = table.Column<int>(type: "INTEGER", nullable: false),
                    EventDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EventName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, collation: "NOCASE_NOACCENT"),
                    QueueActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Events_Venues_VenueId",
                        column: x => x.VenueId,
                        principalTable: "Venues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventParticipations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EventId = table.Column<int>(type: "INTEGER", nullable: false),
                    PersonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventParticipations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EventParticipations_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EventParticipations_People_PersonId",
                        column: x => x.PersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_EventPosition",
                table: "QueueEntries",
                columns: new[] { "EventId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_EventStatus",
                table: "QueueEntries",
                columns: new[] { "EventId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_UniquePersonPerEvent",
                table: "QueueEntries",
                columns: new[] { "EventId", "PersonId" },
                unique: true,
                filter: "[Status] <> 4");

            migrationBuilder.CreateIndex(
                name: "IX_EventParticipations_EventId",
                table: "EventParticipations",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_EventParticipations_PersonId",
                table: "EventParticipations",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Events_VenueId",
                table: "Events",
                column: "VenueId");

            migrationBuilder.AddForeignKey(
                name: "FK_QueueEntries_QueueManagementEvents_EventId",
                table: "QueueEntries",
                column: "EventId",
                principalTable: "QueueManagementEvents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_QueueManagementEvents_Venues_VenueId",
                table: "QueueManagementEvents",
                column: "VenueId",
                principalTable: "Venues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
