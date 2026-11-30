namespace Backend;

public sealed record CityMap(Graph<string> Graph, int StreetCount, int OneWayStreetCount);
