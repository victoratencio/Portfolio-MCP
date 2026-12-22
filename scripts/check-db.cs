// Prueba la conexión a SQL Server sin modificar nada.
// Uso: definir DB_CONNECTION_STRING y ejecutar: dotnet run scripts/check-db.cs
#:package Microsoft.Bcl.Cryptography
#:package Microsoft.Data.SqlClient

using Microsoft.Data.SqlClient;

var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Falta la variable DB_CONNECTION_STRING.");
    return 1;
}

try
{
    // Un solo intento: MonsterASP.NET bloquea la IP 24 h tras varios logins fallidos.
    var settings = new SqlConnectionStringBuilder(connectionString) { ConnectRetryCount = 0, ConnectTimeout = 30 };
    await using var connection = new SqlConnection(settings.ConnectionString);
    await connection.OpenAsync();
    await using var command = new SqlCommand(
        "SELECT CONCAT('SQL Server ', CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(50)))", connection);
    Console.WriteLine($"Conexión correcta: {await command.ExecuteScalarAsync()}");
    return 0;
}
catch (SqlException ex)
{
    // Solo el número: el mensaje puede incluir el servidor o el usuario.
    Console.Error.WriteLine($"No se pudo conectar. Error SQL {ex.Number}.");
    Console.Error.WriteLine(ex.Number == 18456
        ? "Usuario o contraseña incorrectos. No repitas la prueba sin corregirlos."
        : "Revisá que el acceso remoto esté activado y la dirección del servidor.");
    return 1;
}
catch (ArgumentException)
{
    Console.Error.WriteLine("La connection string tiene un formato inválido.");
    return 1;
}
