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
