using System.ComponentModel.DataAnnotations;
using Tevling.Strava;
using Tevling.Utils;

namespace Tevling.Model;

public class ChallengeFormModel
{
    [Required] [MinLength(3)] public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public string TimeZoneId { get; set; } = ChallengePeriod.DefaultTimeZoneId;
    public ChallengeMeasurement Measurement { get; set; }
    [Range(0, double.MaxValue)] public float? IndividualGoal { get; set; }
    public ICollection<ActivityType> ActivityTypes { get; set; } = [];
    public bool IsPrivate { get; set; }
    public ICollection<Athlete> InvitedAthletes { get; set; } = [];
    public int CreatedBy { get; set; }
}
