using System.Text.Json.Serialization;
using SqlSugar;

namespace dbcli;

public class ConnectionEntry
{
    [JsonPropertyName("Type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("Server")]
    public string Server { get; set; } = "";

    [JsonPropertyName("Port")]
    public int Port { get; set; }

    [JsonPropertyName("User")]
    public string User { get; set; } = "";

    [JsonPropertyName("Password")]
    public string Password { get; set; } = "";

    [JsonPropertyName("Database")]
    public string Database { get; set; } = "";

    public DbType ToDbType()
    {
        return Type switch
        {
            "Dameng" => DbType.Dm,
            "MySql" => DbType.MySql,
            "PostgreSQL" => DbType.PostgreSQL,
            "SqlServer" => DbType.SqlServer,
            "Sqlite" => DbType.Sqlite,
            _ => throw new ArgumentException($"Unsupported database type: {Type}")
        };
    }

    public string ToConnectionString()
    {
        return Type switch
        {
            "Dameng" => BuildDameng(),
            "MySql" => BuildMySql(),
            "PostgreSQL" => BuildPostgreSql(),
            "SqlServer" => BuildSqlServer(),
            "Sqlite" => BuildSqlite(),
            _ => throw new ArgumentException($"Unsupported database type: {Type}")
        };
    }

    private string BuildDameng()
    {
        var cs = $"Server={Server};Port={Port};User Id={User};PWD={Password}";
        if (!string.IsNullOrWhiteSpace(Database))
            cs += $";Schema={Database}";
        return cs;
    }

    private string BuildMySql()
    {
        var cs = $"Server={Server};Port={Port};Uid={User};Pwd={Password}";
        if (!string.IsNullOrWhiteSpace(Database))
            cs += $";Database={Database}";
        return cs;
    }

    private string BuildPostgreSql()
    {
        var cs = $"Host={Server};Port={Port};Username={User};Password={Password}";
        if (!string.IsNullOrWhiteSpace(Database))
            cs += $";Database={Database}";
        return cs;
    }

    private string BuildSqlServer()
    {
        var cs = $"Server={Server},{Port};User Id={User};Password={Password};Encrypt=True;TrustServerCertificate=True";
        if (!string.IsNullOrWhiteSpace(Database))
            cs += $";Database={Database}";
        return cs;
    }

    private string BuildSqlite()
    {
        return $"Data Source={Database}";
    }
}

public class AppConfig
{
    [JsonPropertyName("Default")]
    public string Default { get; set; } = "";

    [JsonPropertyName("Connections")]
    public Dictionary<string, ConnectionEntry> Connections { get; set; } = new();
}
