namespace TfiBus.Core;

//An enum is a fixed list of named choices; a feed can only be one of these three
public enum FeedKind
{
    Vehicles,
    TripUpdates,
    Alerts
}

// One step of the schedule: which feed to fetch, and with which API key (0 = primary, 1 = secondary).
// A "record" is a class whose job is to hold values: C# writes the constructor, the read-only
// properties and value-based equality for us, so two PollSteps with the same values are Equal
// (which keeps the tests short).
public record PollStep(FeedKind Feed, int KeyIndex);

public static class PollSchedule
{
    //Decides which feed to fetch on poll number 0, 1, 2, ...
    //One request per poll, so that the NTA limit of one request per minute is respected:
    //vehicles and trip updates alternate, and every 30th poll fetches alerts instead
    //(replacing a trip-updates slot)
    public static FeedKind FeedFor(long pollNumber)
    {
        if (pollNumber % 30 == 29) //% is the remainder after division: 29, 59, 89, ...
        {
            return FeedKind.Alerts;
        }
        if (pollNumber % 2 == 0)
        {
            return FeedKind.Vehicles;
        }

        return FeedKind.TripUpdates;
    }

    // The schedule for poll number 0, 1, 2, ... given how many API keys there are.
    //
    // One key: the schedule above, always with key 0.
    //
    // Two keys: the NTA limit is one request per 60 seconds PER KEY (confirmed by NTA API Support,
    // December 2026), so the keys take turns and the collector polls twice as often.
    //   - even polls use the primary key and always fetch Vehicles (so the map updates every minute)
    //   - odd polls use the secondary key and fetch TripUpdates, with Alerts on every 30th of them
    //     (about every 30 minutes, the same as with one key)
    public static PollStep StepFor(long pollNumber, int keyCount)
    {
        if (keyCount < 2)
        {
            return new PollStep(FeedFor(pollNumber), 0);
        }

        if (pollNumber % 2 == 0)
        {
            return new PollStep(FeedKind.Vehicles, 0);
        }

        // Counts only the secondary key's polls: poll 1 is its 0th, poll 3 its 1st, poll 5 its 2nd...
        long secondaryPoll = pollNumber / 2;   // integer division: 5 / 2 is 2
        if (secondaryPoll % 30 == 29)
        {
            return new PollStep(FeedKind.Alerts, 1);
        }
        return new PollStep(FeedKind.TripUpdates, 1);
    }
}
