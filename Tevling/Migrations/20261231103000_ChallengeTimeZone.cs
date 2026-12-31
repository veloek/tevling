using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tevling.Migrations
{
    /// <inheritdoc />
    public partial class ChallengeTimeZone : Migration
    {
        // Dates are stored by DateTimeOffsetToBinaryConverter as (clock time in 0.1 ms) << 11 | (offset in minutes).
        private const long UnitsPerDay = 864_000_000;
        private const long UnitsPerHour = 36_000_000;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "Challenges",
                type: "TEXT",
                nullable: false,
                defaultValue: "Europe/Oslo");

            // Start and end used to be the chosen dates with an arbitrary time of day and offset. Keep the dates, but
            // make them whole days in Norwegian time, with the end being the start of the following day.
            migrationBuilder.Sql(
                $"""
                UPDATE "Challenges"
                SET "Start" = {StartOfNorwegianDayInUtc("""("Start" >> 11) / 864000000""")},
                    "End" = {StartOfNorwegianDayInUtc("""(("End" >> 11) / 864000000 + 1)""")};
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Back to midnight UTC on the chosen dates. Adding 12 hours before rounding down gives the local date.
            migrationBuilder.Sql(
                $"""
                UPDATE "Challenges"
                SET "Start" = ((("Start" >> 11) + {12 * UnitsPerHour}) / {UnitsPerDay} * {UnitsPerDay}) << 11,
                    "End" = ((("End" >> 11) + {12 * UnitsPerHour}) / {UnitsPerDay} - 1) * {UnitsPerDay} << 11;
                """);

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "Challenges");
        }

        private static string StartOfNorwegianDayInUtc(string dayNumber)
        {
            // Midnight is in summer time from the day after the last Sunday of March through the last Sunday of October.
            string date = $"date('0001-01-01', '+' || ({dayNumber}) || ' days')";
            string year = $"strftime('%Y', {date})";
            string isSummerTime =
                $"{date} > date({year} || '-04-01', 'weekday 0', '-7 days') AND " +
                $"{date} <= date({year} || '-11-01', 'weekday 0', '-7 days')";

            return $"(({dayNumber}) * {UnitsPerDay} - " +
                $"CASE WHEN {isSummerTime} THEN 2 ELSE 1 END * {UnitsPerHour}) << 11";
        }
    }
}
