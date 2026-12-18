namespace TfiBus.Core;

// Turns per-route, per-day rows into the totals the pages show, keeping buses only.
public static class ReliabilityCalculator
{
    // A route counts as "probably not tracked" when at least this share of its trips is silent.
    // Real ghost-bus rates are around 4% overall and rarely above 15% for a route, so 80% or more
    // almost always means the operator's buses do not send positions, not that the buses did not run. Many old buses run without trackers
    public const double UntrackedThresholdPercent = 80.0;

    // Per-day totals over bus routes. A route that is not in the schedule (or is not a bus) is ignored.
    // excludedRouteIds is optional: routes in it (for example probably-untracked ones) are left out
    // completely, so they do not inflate the silent figure. "= null" makes the parameter optional,
    // so existing calls with two arguments still work.
    public static List<DailyReliability> Daily(List<RouteDayReliability> rows, Dictionary<string, RouteInfo> routes,
                                               HashSet<string>? excludedRouteIds = null)
    {
        Dictionary<string, DailyReliability> byDay = new Dictionary<string, DailyReliability>();

        foreach (RouteDayReliability row in rows)
        {
            if (!routes.TryGetValue(row.RouteId, out RouteInfo? info) || info.RouteType != 3)
            {
                continue;
            }
            if (excludedRouteIds != null && excludedRouteIds.Contains(row.RouteId))
            {
                continue;
            }

            DailyReliability? day;
            if (!byDay.TryGetValue(row.StartDate, out day))
            {
                day = new DailyReliability { StartDate = row.StartDate };
                byDay[row.StartDate] = day;
            }
            day.Predicted += row.Predicted;
            day.Cancelled += row.Cancelled;
            day.NeverSeen += row.NeverSeen;
            day.Silent += row.Silent;
        }

        List<DailyReliability> result = new List<DailyReliability>(byDay.Values);
        // Newest day first: compares the two dates as text (YYYYMMDD sorts correctly).
        result.Sort((a, b) => string.Compare(b.StartDate, a.StartDate, StringComparison.Ordinal));
        return result;
    }

    // Per-route totals over bus routes, worst first, ignoring routes with fewer than minTrips trips
    // (a handful of trips would make the percentage meaningless).
    public static List<RouteReliability> ByRoute(List<RouteDayReliability> rows, Dictionary<string, RouteInfo> routes, int minTrips)
    {
        Dictionary<string, RouteReliability> byRoute = new Dictionary<string, RouteReliability>();

        foreach (RouteDayReliability row in rows)
        {
            if (!routes.TryGetValue(row.RouteId, out RouteInfo? info) || info.RouteType != 3)
            {
                continue;
            }

            RouteReliability? entry;
            if (!byRoute.TryGetValue(row.RouteId, out entry))
            {
                entry = new RouteReliability { RouteId = row.RouteId, Name = (info.ShortName + " " + info.LongName).Trim() };
                byRoute[row.RouteId] = entry;
            }
            entry.Predicted += row.Predicted;
            entry.Cancelled += row.Cancelled;
            entry.NeverSeen += row.NeverSeen;
            entry.Silent += row.Silent;
        }

        List<RouteReliability> result = new List<RouteReliability>();
        foreach (RouteReliability route in byRoute.Values)
        {
            if (route.Predicted >= minTrips) { result.Add(route); }
        }
        result.Sort((a, b) => b.SilentPercent.CompareTo(a.SilentPercent));
        return result;
    }

    // The ids of routes whose silent share is at or above thresholdPercent. Takes the output of
    // ByRoute, so the minimum trip count has already been applied: a route with only a few trips
    // is never labelled, because its percentage says too little.
    // A HashSet is used because the callers only ask "is this route in it?", which a HashSet
    // answers instantly however many routes it holds.
    public static HashSet<string> UntrackedRouteIds(List<RouteReliability> routes, double thresholdPercent)
    {
        HashSet<string> untracked = new HashSet<string>();
        foreach (RouteReliability route in routes)
        {
            if (route.SilentPercent >= thresholdPercent)
            {
                untracked.Add(route.RouteId);
            }
        }
        return untracked;
    }
}
