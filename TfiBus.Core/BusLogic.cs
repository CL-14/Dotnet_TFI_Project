using System.Globalization;
using CsvHelper;
using TransitRealtime;
//removed unused imports


namespace TfiBus.Core;

public static class BusLogic
{
    public static double HaversineFormula(double lat1, double lon1, double lat2, double lon2)
    {

        double lat1Rad = lat1 * (Math.PI / 180);
        double lon1Rad = lon1 * (Math.PI / 180);
        double lat2Rad = lat2 * (Math.PI / 180);
        double lon2Rad = lon2 * (Math.PI / 180);

        //calculate the difference, that is, subtracting the two latitudes and longitudes from each other.

        double dlon = lon2Rad - lon1Rad;
        double dlat = lat2Rad - lat1Rad;

        //calculate the harvesine formula
        double HFormula = Math.Pow(Math.Sin(dlat / 2), 2) + Math.Cos(lat1Rad) * Math.Cos(lat2Rad) * Math.Pow(Math.Sin(dlon / 2), 2);

        //calculate the great circle distance in radians
        double GCircleDistance = 2 * Math.Atan2(Math.Sqrt(HFormula), Math.Sqrt(1 - HFormula));

        //set the earth radius in kms
        const double radius = 6371.0; //radious of eath in KMs

        //calculate the distance
        double distance = radius * GCircleDistance;

        return distance;
    }

    // Same method as before, now returning Stop objects keyed by stop_code.
    public static Dictionary<string, Stop> BuildStopLookup(string filePath)
    {
        // This initializes an empty dictionary
        Dictionary<string, Stop> stops = new Dictionary<string, Stop>();

        //removed try catch and writeline

        //this is a declaration to cleanup after the file had been read, similar to fclose in python. Basically closes when the block ends.
        using StreamReader reader = new StreamReader(filePath);
        using CsvReader csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        csv.Read();//move to the first line of the file being read


        csv.ReadHeader();
        //read the first line as the column names
        //for example, ours looks like this:
        //stop_id,stop_code,stop_name,stop_desc, etc.

        while (csv.Read()) //this will be advandcing the rows in the stops.txt from TFI
        {
            // Build one Stop per row. This is the "store the entire row" part
            Stop stop = new Stop();
            stop.StopId = csv.GetField<string>("stop_id") ?? "";
            stop.StopCode = csv.GetField<string>("stop_code") ?? "";
            stop.StopName = csv.GetField<string>("stop_name") ?? "";
            stop.Lat = csv.GetField<double>("stop_lat");
            stop.Lon = csv.GetField<double>("stop_lon");

            if (stop.StopCode == "") { continue; } // skip rows with no code
            stops[stop.StopCode] = stop; // store the Stop object keyed by stop_code
        }


        return stops;
    }

    // Loads routes.txt into a dictionary keyed by route id.
    public static Dictionary<string, RouteInfo> LoadRoutes(string filePath)
    {
        Dictionary<string, RouteInfo> routes = new Dictionary<string, RouteInfo>();

        using StreamReader reader = new StreamReader(filePath);
        using CsvReader csv = new CsvReader(reader, CultureInfo.InvariantCulture);
        csv.Read();
        csv.ReadHeader();

        while (csv.Read())
        {
            RouteInfo route = new RouteInfo();
            route.RouteId = csv.GetField<string>("route_id") ?? "";
            route.ShortName = csv.GetField<string>("route_short_name") ?? "";
            route.LongName = csv.GetField<string>("route_long_name") ?? "";
            route.RouteType = csv.GetField<int>("route_type");
            if (route.RouteId != "") { routes[route.RouteId] = route; }
        }

        return routes;
    }

    // Turns the latest vehicle positions into what the live map draws.
    // Lives here (not in the page) so the rules can be unit tested and the page stays thin
    // Rules
    //  - a position of 0,0 or outside valid latitude/longitude is a feed error, so it is skipped
    //  - a vehicle on a route that routes.txt says is not a bus (route type 3) is skipped;
    //  - a vehicle whose route is not in routes.txt is kept, labelled with its raw route id,
    //    so nothing silently disappears from the map
    public static List<MapVehicle> BuildMapVehicles(List<VehicleSnapshot> vehicles,
                                                    Dictionary<string, RouteInfo> routesById)
    {
        List<MapVehicle> result = new List<MapVehicle>();

        foreach (VehicleSnapshot vehicle in vehicles)
        {
            bool zeroPosition = vehicle.Latitude == 0 && vehicle.Longitude == 0;
            bool outOfRange = Math.Abs(vehicle.Latitude) > 90 || Math.Abs(vehicle.Longitude) > 180;
            if (zeroPosition || outOfRange) { continue; }   // continue skips to the next vehicle

            MapVehicle mapVehicle = new MapVehicle();
            mapVehicle.VehicleId = vehicle.VehicleId;
            mapVehicle.Latitude = vehicle.Latitude;
            mapVehicle.Longitude = vehicle.Longitude;
            mapVehicle.PositionTime = vehicle.PositionTime;

            // TryGetValue looks the route up once and reports whether it was found.
            if (routesById.TryGetValue(vehicle.RouteId, out RouteInfo? route))
            {
                if (route.RouteType != 3) { continue; }   // rail or tram, not a bus
                mapVehicle.RouteName = route.ShortName != "" ? route.ShortName : route.RouteId;
                mapVehicle.RouteLongName = route.LongName;
            }
            else
            {
                mapVehicle.RouteName = vehicle.RouteId != "" ? vehicle.RouteId : "Unknown route";
            }

            result.Add(mapVehicle);
        }

        return result;
    }

    // Returns the stops whose name contains the query, or whose stop code is exactly the query,
    // ignoring upper/lower case. A stop whose code matches exactly comes first, because someone who
    // types a code (the number on the stop's pole) already knows which stop they want.
    // List<Stop> is a resizable list of Stop objects.
    public static List<Stop> SearchStops(string query, Dictionary<string, Stop> stopDict)
    {
        List<Stop> results = new List<Stop>();

        // Guard clause: without this, an empty query would match EVERY stop,
        // because every string "contains" an empty string.
        if (string.IsNullOrWhiteSpace(query))
        {
            return results;
        }

        // Removes spaces from the beginning and the end: " 317 " becomes "317".
        string cleanQuery = query.Trim();

        foreach (Stop stop in stopDict.Values)
        {
            if (string.Equals(stop.StopCode, cleanQuery, StringComparison.OrdinalIgnoreCase))
            {
                results.Insert(0, stop);   // exact code match: put it at the top of the list
            }
            else if (stop.StopName.Contains(cleanQuery, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(stop);
            }
        }

        return results;
    }

    //this brings in the FeedMessage and FeedEntity, the classes the package generates from the feed definition
    public static List<NearbyVehicle> GetNearbyVehicles(
        string stopCode,
        double radiusKm,
        Dictionary<string, Stop> stopDict,
        FeedMessage feed)
    {
        //collects the vehicles that pass the distance check.
        List<NearbyVehicle> nearby = new List<NearbyVehicle>();

        //look up the stop by key, if found 'stop' holds it and the method can continue
        //if nothing is found, we return the empty list. This function translation does not print anything to the terminal anymore like my python equivalent.
        //whoever calls it, the CLI or web page, can manage how to show the user the results


        //visits each entity in the feed. Lie the vehicle position, stop, trip updates, etc
        if (!stopDict.TryGetValue(stopCode, out Stop? stop))
        {
            return nearby;
        }
        foreach (FeedEntity entity in feed.Entity)
        {
            //skip entities with no vehicles section or other possible null values
            if (entity.Vehicle == null || entity.Vehicle.Position == null)
            {
                continue; // skip to the next entity
            }

            //the feed stores coordinates as float; c# is smart so it converts them to double automatically
            double vehicleLat = entity.Vehicle.Position.Latitude;
            double vehicleLon = entity.Vehicle.Position.Longitude; //fixed double latitude conversion showing instead of longitude
            //distance in km between the stop and this vehicle, using the haversine formula
            double distanceKm = HaversineFormula(stop.Lat, stop.Lon, vehicleLat, vehicleLon);

            if (distanceKm <= radiusKm)
            {
                NearbyVehicle found = new NearbyVehicle();

                //entity.Vehicle is the position report, the inner .Vehicle is the descriptor that carries the vehicle's id. the ?s are stops the chain and gives null if the descriptor is missing

                //then ?? "" substitutes an empty string so vehicleId is never nukll.

                found.VehicleId = entity.Vehicle.Vehicle?.Id ?? "";
                found.DistanceKm = distanceKm;
                nearby.Add(found);
            }

        }
        return nearby;
    }

    // Like GetNearbyVehicles, but over database snapshots instead of a protobuf feed,
    // and sorted nearest first.
    public static List<NearbyVehicle> FindNearbyVehicles(string stopCode, double radiusKm,
        Dictionary<string, Stop> stopDict, List<VehicleSnapshot> vehicles)
    {
        List<NearbyVehicle> nearby = new List<NearbyVehicle>();
        if (!stopDict.TryGetValue(stopCode, out Stop? stop))
        {
            return nearby;
        }

        foreach (VehicleSnapshot vehicle in vehicles)
        {
            double distanceKm = HaversineFormula(stop.Lat, stop.Lon, vehicle.Latitude, vehicle.Longitude);
            if (distanceKm <= radiusKm)
            {
                NearbyVehicle found = new NearbyVehicle();
                found.VehicleId = vehicle.VehicleId;
                found.RouteId = vehicle.RouteId;
                found.DistanceKm = distanceKm;
                nearby.Add(found);
            }
        }

        // A lambda (a, b => ...) is a tiny unnamed function; Sort calls it to compare two items.
        nearby.Sort((a, b) => a.DistanceKm.CompareTo(b.DistanceKm));
        return nearby;
    }


}
