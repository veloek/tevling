using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Tevling.Data;
using Tevling.Model;
using Tevling.Strava;
using Xunit;
using Athlete = Tevling.Model.Athlete;

namespace Tevling.Services;

public class ChallengeServiceTests
{
    [Fact]
    public async Task GetChallengesAsync_should_return_only_joined_challenges()
    {

    }

    [Fact]
    public async Task GetChallengesAsync_should_not_return_private_challenges()
    {

    }

    [Fact]
    public async Task GetChallengesAsync_should_return_private_challenges_if_invited()
    {

    }

    [Fact]
    public async Task GetChallengesAsync_should_return_authored_and_joined_challenges()
    {

    }

    [Fact]
    public async Task GetChallengesAsync_should_search_challenges_by_title()
    {

    }

    // Uses SQLite since the way dates are compared in the database matters here.
    [Theory]
    [InlineData("2026-09-30T21:59:59Z", false)]
    [InlineData("2026-09-30T22:00:00Z", true)]
    [InlineData("2026-12-31T22:59:59Z", true)]
    [InlineData("2026-12-31T23:00:00Z", false)]
    public async Task Challenge_should_only_count_activities_within_the_creators_days(string activityStart, bool counted)
    {
        await using SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        SqliteDataContextFactory factory = new(connection);
        ChallengeService service = new(
            NullLogger<ChallengeService>.Instance, factory, Substitute.For<INotificationService>());

        Athlete athlete;
        await using (DataContext dataContext = factory.CreateDbContext())
        {
            await dataContext.InitAsync();
            athlete = await dataContext.AddAthleteAsync(new Athlete { Name = "Athlete" });
            await dataContext.AddActivityAsync(new Activity
            {
                AthleteId = athlete.Id,
                Details = new ActivityDetails
                {
                    Name = "Run",
                    Type = ActivityType.Run,
                    StartDate = DateTimeOffset.Parse(activityStart),
                    DistanceInMeters = 5000,
                },
            });
        }

        Challenge challenge = await service.CreateChallengeAsync(new ChallengeFormModel
        {
            Title = "Q4",
            Start = new DateOnly(2026, 10, 1),
            End = new DateOnly(2026, 12, 31),
            TimeZoneId = "Europe/Oslo",
            Measurement = ChallengeMeasurement.Distance,
            CreatedBy = athlete.Id,
        });
        await service.JoinChallengeAsync(athlete.Id, challenge.Id);

        ScoreBoard scoreBoard = await service.GetScoreBoardAsync(challenge.Id);
        Athlete? winner = await service.DrawChallengeWinnerAsync(challenge.Id);

        (scoreBoard.Scores.Single().ScoreValue > 0).ShouldBe(counted);
        (winner is not null).ShouldBe(counted);
    }

    private class SqliteDataContextFactory(SqliteConnection connection) : IDbContextFactory<DataContext>
    {
        public DataContext CreateDbContext()
        {
            return new DataContext(new DbContextOptionsBuilder<DataContext>().UseSqlite(connection).Options);
        }
    }
}
