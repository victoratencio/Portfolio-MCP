namespace Portfolio.Contracts;

/// <summary>Resultado de comprobar la conexión entre la API y SQL Server.</summary>
public sealed record DatabaseStatus(bool Available, DateTimeOffset CheckedAt);
