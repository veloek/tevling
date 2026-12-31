using System;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Shouldly;
using Tevling.Data;
using Tevling.Model;
using Xunit;

namespace Tevling.Migrations;

public class ChallengeTimeZoneTests
{
    private const string PreviousMigration = "20260305065252_WelcomeMessage";

    [Theory]
    // Saved by a server running on UTC, Norwegian winter time and Norwegian summer time
    [InlineData("2026-10-01T00:00+00:00", "2026-12-31T00:00+00:00", "2026-09-30T22:00Z", "2026-12-31T23:00Z")]
    [InlineData("2026-10-01T00:00+02:00", "2026-12-31T00:00+01:00", "2026-09-30T22:00Z", "2026-12-31T23:00Z")]
    // Time of day was kept when the suggested dates were not changed
    [InlineData("2026-06-10T14:35+00:00", "2026-07-10T14:35+00:00", "2026-06-09T22:00Z", "2026-07-10T22:00Z")]
    // Days when daylight saving time starts and ends
    [InlineData("2026-03-29T00:00+00:00", "2026-03-29T00:00+00:00", "2026-03-28T23:00Z", "2026-03-29T22:00Z")]
    [InlineData("2026-10-25T00:00+00:00", "2026-10-25T00:00+00:00", "2026-10-24T22:00Z", "2026-10-25T23:00Z")]
    [InlineData("2026-03-28T00:00+00:00", "2026-10-24T00:00+00:00", "2026-03-27T23:00Z", "2026-10-24T22:00Z")]
    public async Task Existing_challenges_should_become_whole_norwegian_days(
        string oldStart, string oldEnd, string newStart, string newEnd)
    {
        await using SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        await using DataContext dataContext =
            new(new DbContextOptionsBuilder<DataContext>().UseSqlite(connection).Options);
        IMigrator migrator = dataContext.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, TestContext.Current.CancellationToken);

        DateTimeOffsetToBinaryConverter converter = new();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            PRAGMA foreign_keys = OFF;
            INSERT INTO Challenges (Title, Description, "Start", "End", Measurement, ActivityTypes, Created, IsPrivate, CreatedById)
            VALUES ('Old', '', $start, $end, 0, '[]', '2026-01-01 00:00:00+00:00', 0, 1);
            """;
        command.Parameters.AddWithValue("$start", converter.ConvertToProvider(DateTimeOffset.Parse(oldStart)));
        command.Parameters.AddWithValue("$end", converter.ConvertToProvider(DateTimeOffset.Parse(oldEnd)));
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);

        await dataContext.InitAsync();

        Challenge challenge = await dataContext.Challenges.SingleAsync(TestContext.Current.CancellationToken);
        challenge.TimeZoneId.ShouldBe("Europe/Oslo");
        challenge.Start.EqualsExact(DateTimeOffset.Parse(newStart).ToUniversalTime()).ShouldBeTrue();
        challenge.End.EqualsExact(DateTimeOffset.Parse(newEnd).ToUniversalTime()).ShouldBeTrue();

        await migrator.MigrateAsync(PreviousMigration, TestContext.Current.CancellationToken);
        command.CommandText = """SELECT "Start", "End" FROM Challenges""";
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        reader.Read().ShouldBeTrue();
        ((DateTimeOffset)converter.ConvertFromProvider(reader.GetInt64(0))!).Date
            .ShouldBe(DateTimeOffset.Parse(oldStart).Date);
        ((DateTimeOffset)converter.ConvertFromProvider(reader.GetInt64(1))!).Date
            .ShouldBe(DateTimeOffset.Parse(oldEnd).Date);
    }
}
