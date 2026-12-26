using TfiBus.Core;

namespace TfiBus.Tests;

public class SearchStopsTests
{
    // A small stand-in for stops.txt, keyed by stop code like the real lookup.
    private static Dictionary<string, Stop> SampleStops()
    {
        return new Dictionary<string, Stop>
        {
            ["317"] = new Stop { StopCode = "317", StopName = "Westmoreland Street" },
            ["318"] = new Stop { StopCode = "318", StopName = "Westmoreland Street" },
            ["1317"] = new Stop { StopCode = "1317", StopName = "Stop 317 Road" }   // name contains "317"
        };
    }

    [Fact]
    public void SearchStops_FindsByName_IgnoringCaseAndSpaces()
    {
        List<Stop> results = BusLogic.SearchStops("  westMORELAND ", SampleStops());

        Assert.Equal(2, results.Count);
    }

    [Fact]
    public void SearchStops_FindsByExactCode_AndPutsItFirst()
    {
        List<Stop> results = BusLogic.SearchStops("317", SampleStops());

        // "317" is the exact code of one stop and part of another stop's name.
        // Code "1317" only contains "317", so it does not count as a code match.
        Assert.Equal(2, results.Count);
        Assert.Equal("317", results[0].StopCode);
        Assert.Equal("1317", results[1].StopCode);   // found through its name, after the code match
    }

    [Fact]
    public void SearchStops_ReturnsNothing_ForAnEmptyQuery()
    {
        Assert.Empty(BusLogic.SearchStops("   ", SampleStops()));
    }
}
