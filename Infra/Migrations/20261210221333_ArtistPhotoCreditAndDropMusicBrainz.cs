using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyVocaList.Infra.Migrations
{
    /// <inheritdoc />
    public partial class ArtistPhotoCreditAndDropMusicBrainz : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoCredit",
                table: "Artists",
                type: "TEXT",
                nullable: true,
                collation: "NOCASE_NOACCENT");

            migrationBuilder.AddColumn<bool>(
                name: "PhotoDeclined",
                table: "Artists",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PhotoLicenseUrl",
                table: "Artists",
                type: "TEXT",
                maxLength: 500,
                nullable: true,
                collation: "NOCASE_NOACCENT");

            // Native DROP COLUMN, not EF's DropColumn: EF rebuilds the table on SQLite, which breaks the FTS triggers
            // that reference Songs (same approach as RemoveSongVersionAndFeaturedArtists).
            migrationBuilder.Sql("ALTER TABLE \"Songs\" DROP COLUMN \"ReleaseMbid\";");

            // REQ-WIKI-03: rows are edited in place. UPDATE of these columns fires no search trigger.
            migrationBuilder.Sql(
                "UPDATE \"Songs\" SET \"ExternalProvider\" = NULL, \"ExternalId\" = NULL WHERE lower(\"ExternalProvider\") = 'musicbrainz';");
            migrationBuilder.Sql(
                "UPDATE \"Artists\" SET \"ExternalProvider\" = NULL, \"ExternalId\" = NULL WHERE lower(\"ExternalProvider\") = 'musicbrainz';");

            // REQ-WIKI-16: web song pictures are cleared; uploads are stored as 'local:...' and do not match.
            migrationBuilder.Sql("UPDATE \"Songs\" SET \"ImageUrl\" = NULL WHERE lower(\"ImageUrl\") LIKE 'http%';");
        }

        /// <inheritdoc />
        /// <remarks>Lossy: cleared identities, pictures and release ids are not restored.</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Native DROP COLUMN: a rebuild of Artists would break the search triggers.
            migrationBuilder.Sql("ALTER TABLE \"Artists\" DROP COLUMN \"PhotoCredit\";");
            migrationBuilder.Sql("ALTER TABLE \"Artists\" DROP COLUMN \"PhotoDeclined\";");
            migrationBuilder.Sql("ALTER TABLE \"Artists\" DROP COLUMN \"PhotoLicenseUrl\";");

            migrationBuilder.AddColumn<string>(
                name: "ReleaseMbid",
                table: "Songs",
                type: "TEXT",
                maxLength: 36,
                nullable: true,
                collation: "NOCASE_NOACCENT");
        }
    }
}
