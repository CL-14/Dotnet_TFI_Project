using TfiBus.Core;

namespace TfiBus.Tests;

public class PollScheduleTests
{
    //PollSchedule.FeedFor is a static method, so i don't need to create an instance of PollSchedule to test it
    [Fact]
    public void FeedFor_AlternatesVehiclesAndTripUpdates()
    {
        Assert.Equal(FeedKind.Vehicles, PollSchedule.FeedFor(0));
        Assert.Equal(FeedKind.TripUpdates, PollSchedule.FeedFor(1));
        Assert.Equal(FeedKind.Vehicles, PollSchedule.FeedFor(2));
    }

    //PollSchedule.FeedFor returns Alerts for poll numbers 29 and 59, and Vehicles or TripUpdates for all other poll numbers
    [Fact]
    public void FeedFor_Over60Polls_UsesEachFeedTheExpectedNumberOfTimes()
    {
        int vehicles = 0, tripUpdates = 0, alerts = 0;

        for (long poll = 0; poll < 60; poll++)
        {
            FeedKind feed = PollSchedule.FeedFor(poll);
            if (feed == FeedKind.Vehicles) { vehicles++; }
            else if (feed == FeedKind.TripUpdates) { tripUpdates++; }
            else { alerts++; }
        }

        Assert.Equal(30, vehicles);
        Assert.Equal(28, tripUpdates);
        Assert.Equal(2, alerts);   // polls 29 and 59
        Assert.Equal(FeedKind.Alerts, PollSchedule.FeedFor(29));
    }

    // With one key, StepFor must behave exactly like the old schedule, always on key 0.
    [Fact]
    public void StepFor_WithOneKey_MatchesTheOldScheduleOnKey0()
    {
        for (long poll = 0; poll < 60; poll++)
        {
            Assert.Equal(new PollStep(PollSchedule.FeedFor(poll), 0), PollSchedule.StepFor(poll, 1));
        }
    }

    // With two keys: the keys take turns (so each one is used at most every other poll), the
    // primary key only ever fetches Vehicles, and the secondary key fetches Alerts once every 30 of its polls.
    [Fact]
    public void StepFor_WithTwoKeys_AlternatesKeys_AndKeepsEachFeedOnItsKey()
    {
        int vehicles = 0, tripUpdates = 0, alerts = 0;

        for (long poll = 0; poll < 60; poll++)
        {
            PollStep step = PollSchedule.StepFor(poll, 2);

            Assert.Equal((int)(poll % 2), step.KeyIndex);   // 0, 1, 0, 1, ...
            if (step.KeyIndex == 0) { Assert.Equal(FeedKind.Vehicles, step.Feed); }

            if (step.Feed == FeedKind.Vehicles) { vehicles++; }
            else if (step.Feed == FeedKind.TripUpdates) { tripUpdates++; }
            else { alerts++; }
        }

        Assert.Equal(30, vehicles);    // every even poll
        Assert.Equal(29, tripUpdates);
        Assert.Equal(1, alerts);       // the secondary key's 30th poll, which is poll 59
        Assert.Equal(new PollStep(FeedKind.Alerts, 1), PollSchedule.StepFor(59, 2));
    }
}
