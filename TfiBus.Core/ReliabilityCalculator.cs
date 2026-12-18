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

    // A day is "unusual" when its silent share is at least this many times the median day.
    // Known tracking outages stood out clearly (24 Nov: 6.3% against about 3.8%; 14 Dec: 12.7%
    // against about 3.9%), while normal days stay within about 1.3 times the median.
    public const double UnusualDayFactor = 1.5;

    // With fewer days than this the median says too little, so no day is flagged.
    public const int MinDaysForUnusual = 5;

    // The dates (StartDate) of days whose silent share is at least factor times the median day.
    // The median (the middle value once sorted) is used rather than the average, because one very
    // bad day would pull the average up and could hide itself; the median barely moves.
    // A flagged day is not removed from the figures: it is only marked, so the page can say it
    // may be a tracking outage rather than real ghost buses.
    public static HashSet<string> UnusualDays(List<DailyReliability> days, double factor, int minDays)
    {
        HashSet<string> unusual = new HashSet<string>();
        if (days.Count < minDays) { return unusual; }

        double median = Median(days);
        if (median == 0) { return unusual; }   // no silent trips at all: nothing to compare with

        foreach (DailyReliability day in days)
        {
            if (day.SilentPercent >= factor * median)
            {
                unusual.Add(day.StartDate);
            }
        }
        return unusual;
    }

    // The middle silent percentage once the days are sorted. With an even number of days there
    // are two middle values, so their average is used.
    private static double Median(List<DailyReliability> days)
    {
        List<double> values = new List<double>();
        foreach (DailyReliability day in days) { values.Add(day.SilentPercent); }
        values.Sort();

        int middle = values.Count / 2;   // integer division: 5 / 2 is 2
        if (values.Count % 2 == 1) { return values[middle]; }
        return (values[middle - 1] + values[middle]) / 2;
    }
}
