namespace Backend;

public readonly record struct Edge<T>(T To, decimal Meters) where T : notnull;
