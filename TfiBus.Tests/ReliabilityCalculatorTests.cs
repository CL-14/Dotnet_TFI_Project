using TfiBus.Core;

namespace TfiBus.Tests;

public class ReliabilityCalculatorTests
{
    // The Daily and ByRoute methods ignore non-bus routes and routes not in the schedule. ByRoute also ignores routes with fewer than the minimum number of trips.
    [Fact]
    public void Daily_KeepsOnlyBusRoutes_AndByRoute_AppliesTheMinimumTripCount()
    {
        Dictionary<string, RouteInfo> routes = new Dictionary<string, RouteInfo>
        {
            ["B1"] = new RouteInfo { RouteId = "B1", ShortName = "1", LongName = "Town - Village", RouteType = 3 },
            ["B2"] = new RouteInfo { RouteId = "B2", ShortName = "2", RouteType = 3 },
            ["TRAIN"] = new RouteInfo { RouteId = "TRAIN", RouteType = 2 }
        };
        List<RouteDayReliability> rows = new List<RouteDayReliability>
        {
            new RouteDayReliability { StartDate = "20261118", RouteId = "B1", Predicted = 100, Cancelled = 5, NeverSeen = 15, Silent = 10 },
            new RouteDayReliability { StartDate = "20261118", RouteId = "B2", Predicted = 10, NeverSeen = 5, Silent = 5 },
            new RouteDayReliability { StartDate = "20261118", RouteId = "TRAIN", Predicted = 50, NeverSeen = 50, Silent = 50 },    // not a bus
            new RouteDayReliability { StartDate = "20261118", RouteId = "UNKNOWN", Predicted = 20, NeverSeen = 20, Silent = 20 }   // not in the schedule
        };

        List<DailyReliability> daily = ReliabilityCalculator.Daily(rows, routes);
        Assert.Single(daily);
        Assert.Equal(110, daily[0].Predicted);   // 100 + 10, no train and no unknown route
        Assert.Equal(15, daily[0].Silent);

        List<RouteReliability> byRoute = ReliabilityCalculator.ByRoute(rows, routes, 50);
        Assert.Single(byRoute);                  // B2 has only 10 trips
        Assert.Equal("1 Town - Village", byRoute[0].Name);
    }
    // The UntrackedRouteIds method uses the threshold inclusively: a route with exactly 80% silent trips is considered untracked.
    [Fact]
    public void UntrackedRouteIds_UsesTheThresholdInclusively()
    {
        List<RouteReliability> routes = new List<RouteReliability>
        {
            new RouteReliability { RouteId = "DARK", Predicted = 100, Silent = 95 },     // 95%: untracked
            new RouteReliability { RouteId = "EDGE", Predicted = 100, Silent = 80 },     // exactly 80%: untracked
            new RouteReliability { RouteId = "BAD", Predicted = 1000, Silent = 799 },    // 79.9%: just under, kept
            new RouteReliability { RouteId = "NORMAL", Predicted = 100, Silent = 4 }
        };

        HashSet<string> untracked = ReliabilityCalculator.UntrackedRouteIds(routes, ReliabilityCalculator.UntrackedThresholdPercent);

        Assert.Equal(2, untracked.Count);
        Assert.Contains("DARK", untracked);
        Assert.Contains("EDGE", untracked);
    }
    // The Daily method ignores excluded routes completely, so they do not inflate the silent figure.
    [Fact]
    public void Daily_LeavesOutExcludedRoutes()
    {
        Dictionary<string, RouteInfo> routes = new Dictionary<string, RouteInfo>
        {
            ["B1"] = new RouteInfo { RouteId = "B1", RouteType = 3 },
            ["DARK"] = new RouteInfo { RouteId = "DARK", RouteType = 3 }
        };
        List<RouteDayReliability> rows = new List<RouteDayReliability>
        {
            new RouteDayReliability { StartDate = "20261118", RouteId = "B1", Predicted = 100, Silent = 4 },
            new RouteDayReliability { StartDate = "20261118", RouteId = "DARK", Predicted = 50, Silent = 50 }
        };

        List<DailyReliability> withAll = ReliabilityCalculator.Daily(rows, routes);
        List<DailyReliability> withoutDark = ReliabilityCalculator.Daily(rows, routes, new HashSet<string> { "DARK" });

        Assert.Equal(150, withAll[0].Predicted);       // no exclusions: both routes count
        Assert.Equal(100, withoutDark[0].Predicted);   // the excluded route's trips are gone entirely,
        Assert.Equal(4, withoutDark[0].Silent);        // so 4% instead of 36%
    }
    // The LoadRoutes method reads the route type and names from a CSV file.
    // Builds a day with the given silent percentage out of 1,000 predicted trips.
    private static DailyReliability Day(string date, int silentPerThousand)
    {
        return new DailyReliability { StartDate = date, Predicted = 1000, Silent = silentPerThousand };
    }

    [Fact]
    public void UnusualDays_FlagsDaysWellAboveTheMedian()
    {
        // Median of 3.8, 3.9, 4.0, 4.1 and 12.7 is 4.0, so the limit is 1.5 x 4.0 = 6.0%.
        List<DailyReliability> days = new List<DailyReliability>
        {
            Day("20261210", 40), Day("20261211", 41), Day("20261212", 39),
            Day("20261213", 38), Day("20261214", 127)
        };

        HashSet<string> unusual = ReliabilityCalculator.UnusualDays(days, ReliabilityCalculator.UnusualDayFactor,
                                                                    ReliabilityCalculator.MinDaysForUnusual);

        Assert.Single(unusual);
        Assert.Contains("20261214", unusual);
    }

    [Fact]
    public void UnusualDays_UsesTheAverageOfTheTwoMiddleDays_WhenTheCountIsEven()
    {
        // Sorted: 2, 4, 6, 8, 10, 20 -> median (6 + 8) / 2 = 7%, limit 10.5%: only the 20% day.
        // (Taking only the lower middle value, 6, would give a 9% limit and wrongly flag the 10% day.)
        List<DailyReliability> days = new List<DailyReliability>
        {
            Day("D1", 20), Day("D2", 40), Day("D3", 60), Day("D4", 80), Day("D5", 100), Day("D6", 200)
        };

        HashSet<string> unusual = ReliabilityCalculator.UnusualDays(days, 1.5, 5);

        Assert.Single(unusual);
        Assert.Contains("D6", unusual);
    }

    [Fact]
    public void UnusualDays_FlagsNothing_WithTooFewDaysOrNoSilentTrips()
    {
        List<DailyReliability> fewDays = new List<DailyReliability> { Day("D1", 40), Day("D2", 40), Day("D3", 200) };
        List<DailyReliability> allZero = new List<DailyReliability>
        {
            Day("D1", 0), Day("D2", 0), Day("D3", 0), Day("D4", 0), Day("D5", 0)
        };

        Assert.Empty(ReliabilityCalculator.UnusualDays(fewDays, 1.5, 5));
        Assert.Empty(ReliabilityCalculator.UnusualDays(allZero, 1.5, 5));
    }

    [Fact]
    public void LoadRoutes_ReadsRouteTypeAndNames()
    {
        string path = Path.Combine(Path.GetTempPath(), $"routes-{Guid.NewGuid()}.txt");
        File.WriteAllText(path, "route_id,agency_id,route_short_name,route_long_name,route_type\n03C_120_e_a,03C,120,Dublin - Edenderry,3\nLUAS_RED,LUAS,Red,Tallaght - Point,0\n");
        try
        {
            Dictionary<string, RouteInfo> routes = BusLogic.LoadRoutes(path);

            Assert.Equal(2, routes.Count);
            Assert.Equal(3, routes["03C_120_e_a"].RouteType);
            Assert.Equal("120", routes["03C_120_e_a"].ShortName);
            Assert.Equal(0, routes["LUAS_RED"].RouteType);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
