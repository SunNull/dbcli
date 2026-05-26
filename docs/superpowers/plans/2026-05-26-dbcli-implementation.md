# dbcli 多数据库 CLI 实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 将 damengcli 扩展为 dbcli，支持 Dameng、MySQL、SQL Server、PostgreSQL、SQLite 五种数据库，新增 JSON 输出格式。

**Architecture:** 用 SqlSugar `SqlSugarClient` 替换 `DmConnection`/`DmCommand`。多连接 config.json。Text/JSON 双格式输出。新增 `--conn`、`--type`、`--database`、`--format` CLI 参数。命名空间从 `damengcli` 改为 `dbcli`。

**Tech Stack:** .NET 11, SqlSugarCore + SqlSugarCore.Dm, System.Text.Json, MSTest

---

## File Structure

| File | Action | Responsibility |
|------|--------|---------------|
| `damengcli.csproj` | Modify | AssemblyName 改 dbcli，更新 NuGet 包 |
| `ConnectionConfig.cs` | Rewrite | AppConfig + ConnectionEntry，连接串构建 |
| `OutputFormatter.cs` | Rewrite | Text + JSON 双格式输出 |
| `Executor.cs` | Rewrite | 基于 SqlSugar 的执行引擎 |
| `Program.cs` | Rewrite | CLI 参数解析，连接解析 |
| `config.json` | Modify | 新的多连接格式 |
| `SqlSplitter.cs` | Modify | 仅命名空间变更 |
| `SqlClassifier.cs` | Modify | 仅命名空间变更 |
| `Tests/ConnectionConfigTests.cs` | Create | 连接配置单元测试 |
| `Tests/OutputFormatterTests.cs` | Create | JSON 输出单元测试 |
| `Tests/SqlClassifierTests.cs` | Modify | 命名空间 + using 变更 |
| `Tests/SqlSplitterTests.cs` | Modify | 命名空间 + using 变更 |
| `Tests/IntegrationTests.cs` | Modify | 适配新 CLI 接口 |
| `Tests/damengcli.Tests.csproj` | No change | 项目引用不变（csproj 文件名不改） |

---

### Task 1: Update project file

**Files:**
- Modify: `damengcli.csproj`

- [ ] **Step 1: Update csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <PublishSingleFile>true</PublishSingleFile>
    <SelfContained>true</SelfContained>
    <AssemblyName>dbcli</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="SqlSugarCore" Version="*" />
    <PackageReference Include="SqlSugarCore.Dm" Version="*" />
  </ItemGroup>

  <ItemGroup>
    <None Update="config.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
  </ItemGroup>

  <ItemGroup>
    <Compile Remove="Tests/**/*.cs" />
  </ItemGroup>

</Project>
```

- [ ] **Step 2: Commit**

```bash
git add damengcli.csproj
git commit -m "chore: rename assembly to dbcli, add SqlSugarCore for multi-db support"
```

---

### Task 2: Rewrite ConnectionConfig.cs (TDD)

**Files:**
- Create: `Tests/ConnectionConfigTests.cs`
- Rewrite: `ConnectionConfig.cs`

- [ ] **Step 1: Write tests for ConnectionEntry**

```csharp
using System.Text.Json;
using dbcli;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace dbcli.Tests;

[TestClass]
public class ConnectionConfigTests
{
    [TestMethod]
    public void ToDbType_Dameng()
    {
        var entry = new ConnectionEntry { Type = "Dameng" };
        Assert.AreEqual(SqlSugar.DbType.Dm, entry.ToDbType());
    }

    [TestMethod]
    public void ToDbType_MySql()
    {
        var entry = new ConnectionEntry { Type = "MySql" };
        Assert.AreEqual(SqlSugar.DbType.MySql, entry.ToDbType());
    }

    [TestMethod]
    public void ToDbType_PostgreSQL()
    {
        var entry = new ConnectionEntry { Type = "PostgreSQL" };
        Assert.AreEqual(SqlSugar.DbType.PostgreSQL, entry.ToDbType());
    }

    [TestMethod]
    public void ToDbType_SqlServer()
    {
        var entry = new ConnectionEntry { Type = "SqlServer" };
        Assert.AreEqual(SqlSugar.DbType.SqlServer, entry.ToDbType());
    }

    [TestMethod]
    public void ToDbType_Sqlite()
    {
        var entry = new ConnectionEntry { Type = "Sqlite" };
        Assert.AreEqual(SqlSugar.DbType.Sqlite, entry.ToDbType());
    }

    [TestMethod]
    public void ToDbType_Unsupported_Throws()
    {
        var entry = new ConnectionEntry { Type = "Oracle" };
        Assert.ThrowsException<ArgumentException>(() => entry.ToDbType());
    }

    [TestMethod]
    public void ToConnectionString_Dameng()
    {
        var entry = new ConnectionEntry
        {
            Type = "Dameng",
            Server = "127.0.0.1",
            Port = 5234,
            User = "SYSDBA",
            Password = "pass",
            Database = "MYSCHEMA"
        };
        var cs = entry.ToConnectionString();
        Assert.AreEqual("Server=127.0.0.1;Port=5234;User Id=SYSDBA;PWD=pass;Schema=MYSCHEMA", cs);
    }

    [TestMethod]
    public void ToConnectionString_MySql()
    {
        var entry = new ConnectionEntry
        {
            Type = "MySql",
            Server = "127.0.0.1",
            Port = 3306,
            User = "root",
            Password = "pwd",
            Database = "testdb"
        };
        var cs = entry.ToConnectionString();
        Assert.AreEqual("Server=127.0.0.1;Port=3306;Uid=root;Pwd=pwd;Database=testdb", cs);
    }

    [TestMethod]
    public void ToConnectionString_PostgreSQL()
    {
        var entry = new ConnectionEntry
        {
            Type = "PostgreSQL",
            Server = "localhost",
            Port = 5432,
            User = "postgres",
            Password = "pwd",
            Database = "mydb"
        };
        var cs = entry.ToConnectionString();
        Assert.AreEqual("Host=localhost;Port=5432;Username=postgres;Password=pwd;Database=mydb", cs);
    }

    [TestMethod]
    public void ToConnectionString_SqlServer()
    {
        var entry = new ConnectionEntry
        {
            Type = "SqlServer",
            Server = "localhost",
            Port = 1433,
            User = "sa",
            Password = "pwd",
            Database = "master"
        };
        var cs = entry.ToConnectionString();
        Assert.AreEqual("Server=localhost,1433;User Id=sa;Password=pwd;Database=master", cs);
    }

    [TestMethod]
    public void ToConnectionString_Sqlite()
    {
        var entry = new ConnectionEntry
        {
            Type = "Sqlite",
            Database = "C:/data/test.db"
        };
        var cs = entry.ToConnectionString();
        Assert.AreEqual("Data Source=C:/data/test.db", cs);
    }

    [TestMethod]
    public void ToConnectionString_Dameng_NoDatabase()
    {
        var entry = new ConnectionEntry
        {
            Type = "Dameng",
            Server = "127.0.0.1",
            Port = 5236,
            User = "SYSDBA",
            Password = "pwd"
        };
        var cs = entry.ToConnectionString();
        Assert.AreEqual("Server=127.0.0.1;Port=5236;User Id=SYSDBA;PWD=pwd", cs);
        Assert.IsFalse(cs.Contains("Schema="));
    }

    [TestMethod]
    public void LoadConfig_ValidJson()
    {
        var json = @"{
            ""Default"": ""dameng"",
            ""Connections"": {
                ""dameng"": {
                    ""Type"": ""Dameng"",
                    ""Server"": ""127.0.0.1"",
                    ""Port"": 5234,
                    ""User"": ""SYSDBA"",
                    ""Password"": ""pass"",
                    ""Database"": ""MYSCHEMA""
                }
            }
        }";
        var config = JsonSerializer.Deserialize<AppConfig>(json)!;
        Assert.AreEqual("dameng", config.Default);
        Assert.AreEqual(1, config.Connections.Count);
        Assert.AreEqual("Dameng", config.Connections["dameng"].Type);
        Assert.AreEqual("127.0.0.1", config.Connections["dameng"].Server);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test Tests/damengcli.Tests.csproj --filter "ConnectionConfigTests" -v q`
Expected: FAIL (types not defined yet)

- [ ] **Step 3: Implement ConnectionConfig.cs**

```csharp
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
        var cs = $"Server={Server},{Port};User Id={User};Password={Password}";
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
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test Tests/damengcli.Tests.csproj --filter "ConnectionConfigTests" -v q`
Expected: All PASS

- [ ] **Step 5: Commit**

```bash
git add ConnectionConfig.cs Tests/ConnectionConfigTests.cs
git commit -m "feat: rewrite ConnectionConfig for multi-database named connections"
```

---

### Task 3: Rewrite OutputFormatter.cs (TDD)

**Files:**
- Create: `Tests/OutputFormatterTests.cs`
- Rewrite: `OutputFormatter.cs`

- [ ] **Step 1: Write tests for JSON output**

```csharp
using System.Data;
using System.Text.Json;
using dbcli;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace dbcli.Tests;

[TestClass]
public class OutputFormatterTests
{
    private static DataTable MakeTable(string[] columns, object?[][] rows)
    {
        var dt = new DataTable();
        foreach (var col in columns)
            dt.Columns.Add(col);
        foreach (var row in rows)
            dt.Rows.Add(row);
        return dt;
    }

    // --- Text format ---

    [TestMethod]
    public void FormatQuery_Text_SingleRow()
    {
        var dt = MakeTable(["Id", "Name"], [[1, "Alice"]]);
        var result = OutputFormatter.FormatQuery(dt);
        StringAssert.Contains(result, "Id");
        StringAssert.Contains(result, "Name");
        StringAssert.Contains(result, "Alice");
        StringAssert.Contains(result, "1 rows selected");
    }

    [TestMethod]
    public void FormatQuery_Text_EmptyTable()
    {
        var dt = MakeTable(["Id"], Array.Empty<object?[]>());
        var result = OutputFormatter.FormatQuery(dt);
        StringAssert.Contains(result, "0 rows selected");
    }

    [TestMethod]
    public void FormatQuery_Text_NullValue()
    {
        var dt = MakeTable(["Id", "Val"], [[1, DBNull.Value]]);
        var result = OutputFormatter.FormatQuery(dt);
        StringAssert.Contains(result, "1 rows selected");
        // DBNull cells should produce empty string (two adjacent tabs)
    }

    // --- JSON format ---

    [TestMethod]
    public void FormatQueryJson_SingleRow()
    {
        var dt = MakeTable(["Id", "Name"], [[1, "Alice"]]);
        var json = OutputFormatter.FormatQueryJson(dt);
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.AreEqual("query", root.GetProperty("type").GetString());
        Assert.AreEqual(1, root.GetProperty("rowCount").GetInt32());

        var columns = root.GetProperty("columns");
        Assert.AreEqual(2, columns.GetArrayLength());
        Assert.AreEqual("Id", columns[0].GetString());
        Assert.AreEqual("Name", columns[1].GetString());

        var rows = root.GetProperty("rows");
        Assert.AreEqual(1, rows.GetArrayLength());
    }

    [TestMethod]
    public void FormatQueryJson_EmptyTable()
    {
        var dt = MakeTable(["Id"], Array.Empty<object?[]>());
        var json = OutputFormatter.FormatQueryJson(dt);
        var doc = JsonDocument.Parse(json);

        Assert.AreEqual("query", doc.RootElement.GetProperty("type").GetString());
        Assert.AreEqual(0, doc.RootElement.GetProperty("rowCount").GetInt32());
    }

    [TestMethod]
    public void FormatDmlJson_Insert()
    {
        var json = OutputFormatter.FormatDmlJson("INSERT", 3);
        var doc = JsonDocument.Parse(json);

        Assert.AreEqual("dml", doc.RootElement.GetProperty("type").GetString());
        Assert.AreEqual("INSERT", doc.RootElement.GetProperty("action").GetString());
        Assert.AreEqual(3, doc.RootElement.GetProperty("rowsAffected").GetInt32());
    }

    [TestMethod]
    public void FormatDdlJson()
    {
        var json = OutputFormatter.FormatDdlJson("CREATE TABLE t (id INT)");
        var doc = JsonDocument.Parse(json);

        Assert.AreEqual("ddl", doc.RootElement.GetProperty("type").GetString());
        Assert.AreEqual("CREATE TABLE t (id INT)", doc.RootElement.GetProperty("statement").GetString());
    }

    [TestMethod]
    public void FormatErrorJson()
    {
        var json = OutputFormatter.FormatErrorJson("违反唯一约束");
        var doc = JsonDocument.Parse(json);

        Assert.AreEqual("error", doc.RootElement.GetProperty("type").GetString());
        Assert.AreEqual("违反唯一约束", doc.RootElement.GetProperty("message").GetString());
    }

    // --- Existing text methods ---

    [TestMethod]
    public void FormatDml_Text()
    {
        Assert.AreEqual("INSERT 3 rows affected", OutputFormatter.FormatDml("INSERT", 3));
    }

    [TestMethod]
    public void FormatDdl_Text()
    {
        Assert.AreEqual("CREATE TABLE t OK", OutputFormatter.FormatDdl("CREATE TABLE t;"));
    }

    [TestMethod]
    public void FormatSummary_Text()
    {
        var result = OutputFormatter.FormatSummary(5, 3);
        StringAssert.Contains(result, "5 statements executed");
        StringAssert.Contains(result, "3 succeeded");
    }

    [TestMethod]
    public void FormatError_Text()
    {
        var result = OutputFormatter.FormatError(new Exception("test error"));
        StringAssert.Contains(result, "Error: test error");
        StringAssert.Contains(result, "rolled back");
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test Tests/damengcli.Tests.csproj --filter "OutputFormatterTests" -v q`
Expected: FAIL (methods not defined yet, FormatQuery signature changed)

- [ ] **Step 3: Implement OutputFormatter.cs**

```csharp
using System.Data;
using System.Text;
using System.Text.Json;

namespace dbcli;

public static class OutputFormatter
{
    // --- Text format ---

    public static string FormatQuery(DataTable dt)
    {
        var sb = new StringBuilder();
        int colCount = dt.Columns.Count;

        for (int i = 0; i < colCount; i++)
        {
            if (i > 0) sb.Append('\t');
            sb.Append(dt.Columns[i].ColumnName);
        }
        sb.AppendLine();

        foreach (DataRow row in dt.Rows)
        {
            for (int i = 0; i < colCount; i++)
            {
                if (i > 0) sb.Append('\t');
                if (!row.IsNull(i))
                    sb.Append(row[i]);
            }
            sb.AppendLine();
        }

        sb.AppendLine("---");
        sb.AppendLine($"{dt.Rows.Count} rows selected");
        return sb.ToString();
    }

    public static string FormatDml(string dmlType, int rowsAffected)
    {
        return $"{dmlType} {rowsAffected} rows affected";
    }

    public static string FormatDdl(string sql)
    {
        return $"{sql.TrimEnd(';').Trim()} OK";
    }

    public static string FormatSummary(int total, int succeeded)
    {
        return $"---\n{total} statements executed, {succeeded} succeeded";
    }

    public static string FormatError(Exception ex)
    {
        return $"Error: {ex.Message}\nTransaction rolled back";
    }

    // --- JSON format ---

    public static string FormatQueryJson(DataTable dt)
    {
        var columns = new string[dt.Columns.Count];
        for (int i = 0; i < dt.Columns.Count; i++)
            columns[i] = dt.Columns[i].ColumnName;

        var rows = new List<Dictionary<string, object?>>(dt.Rows.Count);
        foreach (DataRow row in dt.Rows)
        {
            var dict = new Dictionary<string, object?>();
            for (int i = 0; i < dt.Columns.Count; i++)
                dict[columns[i]] = row.IsNull(i) ? null : row[i];
            rows.Add(dict);
        }

        return JsonSerializer.Serialize(new
        {
            type = "query",
            columns,
            rows,
            rowCount = dt.Rows.Count
        });
    }

    public static string FormatDmlJson(string action, int rowsAffected)
    {
        return JsonSerializer.Serialize(new
        {
            type = "dml",
            action,
            rowsAffected
        });
    }

    public static string FormatDdlJson(string statement)
    {
        return JsonSerializer.Serialize(new
        {
            type = "ddl",
            statement
        });
    }

    public static string FormatErrorJson(string message)
    {
        return JsonSerializer.Serialize(new
        {
            type = "error",
            message
        });
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test Tests/damengcli.Tests.csproj --filter "OutputFormatterTests" -v q`
Expected: All PASS

- [ ] **Step 5: Commit**

```bash
git add OutputFormatter.cs Tests/OutputFormatterTests.cs
git commit -m "feat: rewrite OutputFormatter with DataTable and JSON output"
```

---

### Task 4: Rewrite Executor.cs

**Files:**
- Rewrite: `Executor.cs`

- [ ] **Step 1: Implement Executor with SqlSugar**

```csharp
using System.Data;
using SqlSugar;

namespace dbcli;

public enum OutputFormat
{
    Text,
    Json
}

public static class Executor
{
    public static int Execute(List<string> statements, ConnectionEntry entry, OutputFormat format, TextWriter output, TextWriter error)
    {
        var db = new SqlSugarClient(new SqlSugar.ConnectionConfig()
        {
            DbType = entry.ToDbType(),
            ConnectionString = entry.ToConnectionString(),
            IsAutoCloseConnection = true
        });

        try
        {
            db.Ado.BeginTran();
        }
        catch (Exception ex)
        {
            WriteError(error, format, $"Connection failed: {ex.Message}");
            return 3;
        }

        int succeeded = 0;

        try
        {
            foreach (var sql in statements)
            {
                var type = SqlClassifier.Classify(sql);

                switch (type)
                {
                    case StatementType.Query:
                        using (var dt = db.Ado.GetDataTable(sql))
                        {
                            output.WriteLine(format == OutputFormat.Json
                                ? OutputFormatter.FormatQueryJson(dt)
                                : $"SELECT: {OutputFormatter.FormatQuery(dt)}");
                        }
                        succeeded++;
                        break;

                    case StatementType.Dml:
                        int rows = db.Ado.ExecuteCommand(sql);
                        var dmlType = SqlClassifier.GetFirstKeyword(sql).ToUpperInvariant();
                        output.WriteLine(format == OutputFormat.Json
                            ? OutputFormatter.FormatDmlJson(dmlType, rows)
                            : OutputFormatter.FormatDml(dmlType, rows));
                        succeeded++;
                        break;

                    case StatementType.Ddl:
                        db.Ado.ExecuteCommand(sql);
                        output.WriteLine(format == OutputFormat.Json
                            ? OutputFormatter.FormatDdlJson(sql.TrimEnd(';').Trim())
                            : OutputFormatter.FormatDdl(sql));
                        succeeded++;
                        break;

                    case StatementType.Tcl:
                        break;

                    case StatementType.Other:
                        int otherRows = db.Ado.ExecuteCommand(sql);
                        if (format == OutputFormat.Json)
                            output.WriteLine(OutputFormatter.FormatDmlJson("OTHER", otherRows));
                        else
                            output.WriteLine($"{otherRows} rows affected");
                        succeeded++;
                        break;
                }
            }

            db.Ado.CommitTran();
            if (format == OutputFormat.Text)
                output.WriteLine(OutputFormatter.FormatSummary(statements.Count, succeeded));
            return 0;
        }
        catch (Exception ex)
        {
            db.Ado.RollbackTran();
            WriteError(error, format, ex.Message);
            return 1;
        }
    }

    private static void WriteError(TextWriter error, OutputFormat format, string message)
    {
        error.WriteLine(format == OutputFormat.Json
            ? OutputFormatter.FormatErrorJson(message)
            : OutputFormatter.FormatError(new Exception(message)));
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add Executor.cs
git commit -m "feat: rewrite Executor with SqlSugar, add OutputFormat support"
```

---

### Task 5: Rewrite Program.cs

**Files:**
- Rewrite: `Program.cs`

- [ ] **Step 1: Implement new CLI interface**

```csharp
using System.Text;
using System.Text.Json;

namespace dbcli;

public class Program
{
    public static int Main(string[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try
        {
            var (sql, entry, format) = ParseArgs(args);
            if (entry == null) return 2;

            if (string.IsNullOrEmpty(sql))
            {
                using var reader = new StreamReader(Console.OpenStandardInput(), Console.InputEncoding);
                sql = reader.ReadToEnd();
            }

            if (string.IsNullOrWhiteSpace(sql))
                return 0;

            Console.OutputEncoding = Encoding.UTF8;

            var statements = SqlSplitter.Split(sql);
            if (statements.Count == 0)
                return 0;

            return Executor.Execute(statements, entry, format, Console.Out, Console.Error);
        }
        catch (Exception ex)
        {
            var current = ex;
            while (current != null)
            {
                Console.Error.WriteLine($"Fatal: {current.GetType().FullName}: {current.Message}");
                if (current.StackTrace != null)
                    Console.Error.WriteLine(current.StackTrace);
                current = current.InnerException;
                if (current != null) Console.Error.WriteLine("--- Inner ---");
            }
            return 3;
        }
    }

    internal static (string? sql, ConnectionEntry? entry, OutputFormat format) ParseArgs(string[] args)
    {
        string? sql = null;
        string? file = null;
        string? connName = null;
        string? type = null, server = null, port = null, user = null, password = null, database = null;
        OutputFormat format = OutputFormat.Text;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-e" or "--execute":
                    if (i + 1 >= args.Length) { PrintUsage(); return (null, null, format); }
                    sql = args[++i];
                    break;
                case "-f" or "--file":
                    if (i + 1 >= args.Length) { PrintUsage(); return (null, null, format); }
                    file = args[++i];
                    break;
                case "--conn":
                    if (++i >= args.Length) { Console.Error.WriteLine("Error: --conn requires a value"); return (null, null, format); }
                    connName = args[i];
                    break;
                case "--type":
                    if (++i >= args.Length) { Console.Error.WriteLine("Error: --type requires a value"); return (null, null, format); }
                    type = args[i];
                    break;
                case "--server":
                    if (++i >= args.Length) { Console.Error.WriteLine("Error: --server requires a value"); return (null, null, format); }
                    server = args[i];
                    break;
                case "--port":
                    if (++i >= args.Length) { Console.Error.WriteLine("Error: --port requires a value"); return (null, null, format); }
                    port = args[i];
                    break;
                case "--user":
                    if (++i >= args.Length) { Console.Error.WriteLine("Error: --user requires a value"); return (null, null, format); }
                    user = args[i];
                    break;
                case "--password":
                    if (++i >= args.Length) { Console.Error.WriteLine("Error: --password requires a value"); return (null, null, format); }
                    password = args[i];
                    break;
                case "--database":
                    if (++i >= args.Length) { Console.Error.WriteLine("Error: --database requires a value"); return (null, null, format); }
                    database = args[i];
                    break;
                case "--format":
                    if (++i >= args.Length) { Console.Error.WriteLine("Error: --format requires a value"); return (null, null, format); }
                    if (!Enum.TryParse<OutputFormat>(args[i], ignoreCase: true, out format))
                    {
                        Console.Error.WriteLine("Error: --format must be 'text' or 'json'");
                        return (null, null, format);
                    }
                    break;
                case "--help" or "-h":
                    PrintUsage();
                    return (null, null, format);
                default:
                    Console.Error.WriteLine($"Unknown argument: {args[i]}");
                    PrintUsage();
                    return (null, null, format);
            }
        }

        if (sql != null && file != null)
        {
            Console.Error.WriteLine("Error: -e and -f are mutually exclusive");
            return (null, null, format);
        }

        var config = LoadConfig();

        // Resolve base connection
        ConnectionEntry? entry;
        if (connName != null)
        {
            if (!config.Connections.TryGetValue(connName, out entry))
            {
                Console.Error.WriteLine($"Error: connection '{connName}' not found in config");
                return (null, null, format);
            }
        }
        else if (!string.IsNullOrEmpty(config.Default) && config.Connections.TryGetValue(config.Default, out var defaultEntry))
        {
            entry = defaultEntry;
        }
        else
        {
            entry = new ConnectionEntry();
        }

        // Override with CLI params
        if (type != null) entry.Type = type;
        if (server != null) entry.Server = server;
        if (port != null && int.TryParse(port, out var p)) entry.Port = p;
        if (user != null) entry.User = user;
        if (password != null) entry.Password = password;
        if (database != null) entry.Database = database;

        if (string.IsNullOrWhiteSpace(entry.Type))
        {
            Console.Error.WriteLine("Error: --type is required when no connection is configured");
            PrintUsage();
            return (null, null, format);
        }

        // Read file if specified
        if (file != null)
        {
            if (!File.Exists(file))
            {
                Console.Error.WriteLine($"Error: file not found: {file}");
                return (null, null, format);
            }
            sql = File.ReadAllText(file, Encoding.UTF8);
        }

        return (sql, entry, format);
    }

    private static AppConfig LoadConfig()
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "config.json");
        if (File.Exists(configPath))
        {
            var json = File.ReadAllText(configPath, Encoding.UTF8);
            return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
        }
        return new AppConfig();
    }

    private static void PrintUsage()
    {
        Console.WriteLine("dbcli - Execute SQL on multiple databases");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  echo \"SQL\" | dbcli");
        Console.WriteLine("  dbcli -e \"SQL statement\"");
        Console.WriteLine("  dbcli -f script.sql");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  -e, --execute   Inline SQL to execute");
        Console.WriteLine("  -f, --file      SQL file to execute");
        Console.WriteLine("  --conn          Named connection from config");
        Console.WriteLine("  --type          Database type (Dameng/MySql/PostgreSQL/SqlServer/Sqlite)");
        Console.WriteLine("  --server        Database server address");
        Console.WriteLine("  --port          Database port");
        Console.WriteLine("  --user          Database user");
        Console.WriteLine("  --password      Database password");
        Console.WriteLine("  --database      Database name or schema");
        Console.WriteLine("  --format        Output format: text (default) or json");
        Console.WriteLine("  -h, --help      Show this help");
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add Program.cs
git commit -m "feat: rewrite Program.cs with multi-db CLI interface"
```

---

### Task 6: Update SqlSplitter.cs and SqlClassifier.cs namespaces

**Files:**
- Modify: `SqlSplitter.cs`
- Modify: `SqlClassifier.cs`

- [ ] **Step 1: Change namespace in SqlSplitter.cs**

Change line `namespace damengcli;` to `namespace dbcli;`

- [ ] **Step 2: Change namespace in SqlClassifier.cs**

Change line `namespace damengcli;` to `namespace dbcli;`

- [ ] **Step 3: Commit**

```bash
git add SqlSplitter.cs SqlClassifier.cs
git commit -m "refactor: update namespaces from damengcli to dbcli"
```

---

### Task 7: Update config.json

**Files:**
- Modify: `config.json`

- [ ] **Step 1: Update to new multi-connection format**

```json
{
  "Default": "dameng",
  "Connections": {
    "dameng": {
      "Type": "Dameng",
      "Server": "127.0.0.1",
      "Port": 5234,
      "User": "SYSDBA",
      "Password": "your_password",
      "Database": "YOUR_SCHEMA"
    }
  }
}
```

- [ ] **Step 2: Commit**

```bash
git add config.json
git commit -m "chore: migrate config.json to new multi-connection format"
```

---

### Task 8: Update test files

**Files:**
- Modify: `Tests/SqlClassifierTests.cs`
- Modify: `Tests/SqlSplitterTests.cs`
- Modify: `Tests/IntegrationTests.cs`

- [ ] **Step 1: Update SqlClassifierTests.cs — change `using damengcli;` to `using dbcli;` and `namespace damengcli.Tests;` to `namespace dbcli.Tests;`**

- [ ] **Step 2: Update SqlSplitterTests.cs — change `using damengcli;` to `using dbcli;` and `namespace damengcli.Tests;` to `namespace dbcli.Tests;`**

- [ ] **Step 3: Rewrite IntegrationTests.cs**

Key changes:
- `using dbcli;` and `namespace dbcli.Tests;`
- `damengcli.exe` → `dbcli.exe` in publish path
- Help output check: `damengcli` → `dbcli`
- Add `--conn` and `--format json` test cases

```csharp
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using dbcli;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace dbcli.Tests;

/// <summary>
/// 集成测试：连接真实达梦数据库。
/// 安全策略：仅查询现有表 + 自建临时表测试后立即清理，不动原有数据。
/// </summary>
[TestClass]
public class IntegrationTests
{
    private const string TestTable = "dbcli_test_tmp";
    private static string _exePath = "";
    private static string _configPath = "";

    [ClassInitialize]
    public static void ClassInit(TestContext context)
    {
        var publishDir = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "..", "..", "..", "..",
            "bin", "Release", "net11.0", "win-x64", "publish", "dbcli.exe");
        publishDir = Path.GetFullPath(publishDir);

        if (!File.Exists(publishDir))
            Assert.Inconclusive("未找到已发布的 dbcli.exe，请先执行: dotnet publish -c Release");

        _exePath = publishDir;
        _configPath = Path.Combine(Path.GetDirectoryName(publishDir)!, "config.json");

        if (!File.Exists(_configPath))
            Assert.Inconclusive("publish 目录下缺少 config.json");

        // 准备：创建临时表
        RunCliStatic($"-e \"DROP TABLE IF EXISTS {TestTable};\"");
        RunCliStatic($"-e \"CREATE TABLE {TestTable} (id INT PRIMARY KEY, name VARCHAR(200), score DECIMAL(10,2), memo VARCHAR(500));\"");
    }

    private (string stdout, string stderr, int exitCode) RunCli(string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _exePath,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        using var process = Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (stdout, stderr, process.ExitCode);
    }

    private (string stdout, string stderr, int exitCode) RunCliWithStdin(string sql)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _exePath,
            Arguments = "",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        using var process = Process.Start(psi)!;
        process.StandardInput.Write(sql);
        process.StandardInput.Close();
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (stdout, stderr, process.ExitCode);
    }

    private static void RunCliStatic(string args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _exePath,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi)!;
            p.StandardOutput.ReadToEnd();
            p.StandardError.ReadToEnd();
            p.WaitForExit();
        }
        catch { }
    }

    // ===== 1. 连接测试 =====

    [TestMethod]
    public void Connection_SelectFromExistingTable()
    {
        var (stdout, stderr, exitCode) = RunCli("-e \"SELECT COUNT(*) FROM users;\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "rows selected");
    }

    [TestMethod]
    public void Connection_SelectMultipleColumns()
    {
        var (stdout, stderr, exitCode) = RunCli("-e \"SELECT TOP 1 Id, Code, Name FROM users;\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "Id");
        StringAssert.Contains(stdout, "Code");
        StringAssert.Contains(stdout, "Name");
    }

    [TestMethod]
    public void Connection_WrongPassword_Returns3()
    {
        var (_, stderr, exitCode) = RunCli("-e \"SELECT 1;\" --password WRONG_PASSWORD");
        Assert.AreEqual(3, exitCode);
        StringAssert.Contains(stderr, "Fatal");
    }

    // ===== 2. SELECT 输出格式 =====

    [TestMethod]
    public void Select_TabSeparatedOutput()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (100, 'tabtest', 99.5, NULL);\"");
        try
        {
            var (stdout, _, exitCode) = RunCli($"-e \"SELECT id, name, score FROM {TestTable} WHERE id=100;\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "\t");
            StringAssert.Contains(stdout, "id");
            StringAssert.Contains(stdout, "name");
            StringAssert.Contains(stdout, "score");
            StringAssert.Contains(stdout, "100");
            StringAssert.Contains(stdout, "tabtest");
            StringAssert.Contains(stdout, "99.5");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=100;\"");
        }
    }

    [TestMethod]
    public void Select_EmptyResult()
    {
        var (stdout, _, exitCode) = RunCli($"-e \"SELECT * FROM {TestTable} WHERE id=999999;\"");
        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(stdout, "0 rows selected");
    }

    [TestMethod]
    public void Select_MultipleRows()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (201, 'row1', 1.0, NULL);\"");
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (202, 'row2', 2.0, NULL);\"");
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (203, 'row3', 3.0, NULL);\"");
        try
        {
            var (stdout, _, exitCode) = RunCli($"-e \"SELECT id FROM {TestTable} WHERE id BETWEEN 201 AND 203 ORDER BY id;\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "3 rows selected");
            StringAssert.Contains(stdout, "201");
            StringAssert.Contains(stdout, "202");
            StringAssert.Contains(stdout, "203");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 201 AND 203;\"");
        }
    }

    [TestMethod]
    public void Select_NullValue_ShowsEmpty()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (300, 'nulltest', NULL, NULL);\"");
        try
        {
            var (stdout, _, exitCode) = RunCli($"-e \"SELECT id, score FROM {TestTable} WHERE id=300;\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "1 rows selected");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=300;\"");
        }
    }

    // ===== 3. DML 测试 =====

    [TestMethod]
    public void Insert_ReturnsRowsAffected()
    {
        try
        {
            var (stdout, stderr, exitCode) = RunCli($"-e \"INSERT INTO {TestTable} VALUES (400, 'dml_test', 50.0, '备注');\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "INSERT");
            StringAssert.Contains(stdout, "1 rows affected");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=400;\"");
        }
    }

    [TestMethod]
    public void Update_ReturnsRowsAffected()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (401, 'before', 1.0, NULL);\"");
        try
        {
            var (stdout, stderr, exitCode) = RunCli($"-e \"UPDATE {TestTable} SET name='after' WHERE id=401;\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "UPDATE");
            StringAssert.Contains(stdout, "1 rows affected");

            var (stdout2, _, _) = RunCli($"-e \"SELECT name FROM {TestTable} WHERE id=401;\"");
            StringAssert.Contains(stdout2, "after");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=401;\"");
        }
    }

    [TestMethod]
    public void Delete_ReturnsRowsAffected()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (402, 'to_delete', 1.0, NULL);\"");
        var (stdout, stderr, exitCode) = RunCli($"-e \"DELETE FROM {TestTable} WHERE id=402;\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "DELETE");
        StringAssert.Contains(stdout, "1 rows affected");
    }

    [TestMethod]
    public void UpdateZeroRows_NoError()
    {
        var (stdout, stderr, exitCode) = RunCli($"-e \"UPDATE {TestTable} SET name='x' WHERE id=999999;\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "0 rows affected");
    }

    // ===== 4. DDL 测试 =====

    [TestMethod]
    public void Ddl_AlterTable()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"ALTER TABLE {TestTable} ADD COLUMN extra_col VARCHAR(50);\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "OK");

        RunCli($"-e \"ALTER TABLE {TestTable} DROP COLUMN extra_col;\"");
    }

    [TestMethod]
    public void Ddl_CommentOnTable()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"COMMENT ON TABLE {TestTable} IS '集成测试临时表';\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "OK");
    }

    [TestMethod]
    public void Ddl_CreateIndex()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"CREATE INDEX idx_{TestTable}_name ON {TestTable}(name);\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "OK");
    }

    // ===== 5. 多语句混合执行 =====

    [TestMethod]
    public void MultiStatement_MixedTypes()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"INSERT INTO {TestTable} VALUES (500, 'multi1', 1.0, NULL);" +
            $"INSERT INTO {TestTable} VALUES (501, 'multi2', 2.0, NULL);" +
            $"SELECT COUNT(*) FROM {TestTable} WHERE id BETWEEN 500 AND 501;" +
            $"DELETE FROM {TestTable} WHERE id BETWEEN 500 AND 501;\"");
        try
        {
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "INSERT");
            StringAssert.Contains(stdout, "SELECT:");
            StringAssert.Contains(stdout, "DELETE");
            StringAssert.Contains(stdout, "statements executed");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 500 AND 501;\"");
        }
    }

    // ===== 6. 中文编码 =====

    [TestMethod]
    public void ChineseEncoding_InsertAndVerify()
    {
        RunCli("-e \"DELETE FROM test_items WHERE F_ItemCode='CLI_TEST_CN';\"");
        try
        {
            var (stdout, stderr, exitCode) = RunCli(
                "-e \"INSERT INTO test_items (F_ItemId, F_ItemCode, F_ItemName, F_IsTree, F_DeleteMark, F_EnabledMark, F_SortCode, F_CreateDate) " +
                "VALUES ('cli_test_cn', 'CLI_TEST_CN', '命令行测试中文', 0, 0, 1, 99, CURRENT_TIMESTAMP);\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "rows affected");

            var (stdout2, _, exitCode2) = RunCli(
                "-e \"SELECT RAWTOHEX(F_ItemName) FROM test_items WHERE F_ItemCode='CLI_TEST_CN';\"");
            Assert.AreEqual(0, exitCode2);
            StringAssert.Contains(stdout2, "E591BDE4BBA4E8A18CE6B58BE8AF95E4B8ADE69687");
        }
        finally
        {
            RunCli("-e \"DELETE FROM test_items WHERE F_ItemCode='CLI_TEST_CN';\"");
        }
    }

    [TestMethod]
    public void ChineseEncoding_WhereClause()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (600, '中文名', 1.0, '中文备注');\"");
        try
        {
            var (stdout, _, exitCode) = RunCli(
                $"-e \"SELECT name FROM {TestTable} WHERE name='中文名';\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "中文名");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=600;\"");
        }
    }

    [TestMethod]
    public void ChineseEncoding_SpecialCharacters()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (601, '特殊「」【】符号', 1.0, NULL);\"");
        try
        {
            var (stdout, _, exitCode) = RunCli(
                $"-e \"SELECT name FROM {TestTable} WHERE id=601;\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "特殊「」【】符号");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=601;\"");
        }
    }

    // ===== 7. 事务回滚 =====

    [TestMethod]
    public void Transaction_RollbackOnError()
    {
        var (_, stderr, exitCode) = RunCli(
            "-e \"INSERT INTO test_items (F_ItemId, F_ItemCode, F_ItemName, F_IsTree, F_DeleteMark, F_EnabledMark, F_SortCode, F_CreateDate) " +
            "VALUES ('rollback_test', 'ROLLBACK_TEST', '应被回滚', 0, 0, 1, 99, CURRENT_TIMESTAMP);" +
            " THIS_IS_INVALID_SQL;\"");
        Assert.AreEqual(1, exitCode);
        StringAssert.Contains(stderr, "Error");
        StringAssert.Contains(stderr, "rolled back");

        var (stdout2, _, exitCode2) = RunCli(
            "-e \"SELECT COUNT(*) FROM test_items WHERE F_ItemCode='ROLLBACK_TEST';\"");
        Assert.AreEqual(0, exitCode2);
    }

    [TestMethod]
    public void Transaction_RollbackTempTable()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (700, 'should_rollback', 1.0, NULL);\"");

        var (stdout1, _, _) = RunCli($"-e \"SELECT COUNT(*) FROM {TestTable} WHERE id=700;\"");
        Assert.IsTrue(stdout1.Contains("1") || stdout1.Contains("1 rows"));

        RunCli($"-e \"UPDATE {TestTable} SET name='changed' WHERE id=700; INVALID_SQL;\"");

        var (stdout2, _, exitCode2) = RunCli($"-e \"SELECT name FROM {TestTable} WHERE id=700;\"");
        Assert.AreEqual(0, exitCode2);
        StringAssert.Contains(stdout2, "should_rollback");
    }

    // ===== 8. 管道输入 =====

    [TestMethod]
    public void Stdin_PipeSqlQuery()
    {
        var (stdout, stderr, exitCode) = RunCliWithStdin("SELECT 1 AS val;");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "val");
        StringAssert.Contains(stdout, "rows selected");
    }

    [TestMethod]
    public void Stdin_MultiStatementPipe()
    {
        RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 800 AND 801;\"");
        try
        {
            var sql = $"INSERT INTO {TestTable} VALUES (800, 'pipe1', 1.0, NULL);" +
                      $"INSERT INTO {TestTable} VALUES (801, 'pipe2', 2.0, NULL);" +
                      $"SELECT COUNT(*) FROM {TestTable} WHERE id BETWEEN 800 AND 801;";
            var (stdout, stderr, exitCode) = RunCliWithStdin(sql);
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "statements executed");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 800 AND 801;\"");
        }
    }

    // ===== 9. 文件执行 =====

    [TestMethod]
    public void File_SqlFileExecution()
    {
        var tmpFile = Path.Combine(Path.GetTempPath(), "dbcli_test.sql");
        try
        {
            File.WriteAllText(tmpFile, $"SELECT 42 AS answer;", Encoding.UTF8);
            var (stdout, stderr, exitCode) = RunCli($"-f \"{tmpFile}\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "answer");
            StringAssert.Contains(stdout, "42");
        }
        finally
        {
            if (File.Exists(tmpFile)) File.Delete(tmpFile);
        }
    }

    [TestMethod]
    public void File_MultiStatementFile()
    {
        var tmpFile = Path.Combine(Path.GetTempPath(), "dbcli_multi.sql");
        try
        {
            var sql = $"INSERT INTO {TestTable} VALUES (900, 'file1', 1.0, NULL);\n" +
                      $"INSERT INTO {TestTable} VALUES (901, 'file2', 2.0, NULL);\n" +
                      $"SELECT COUNT(*) FROM {TestTable} WHERE id BETWEEN 900 AND 901;\n" +
                      $"DELETE FROM {TestTable} WHERE id BETWEEN 900 AND 901;\n";
            File.WriteAllText(tmpFile, sql, Encoding.UTF8);
            var (stdout, stderr, exitCode) = RunCli($"-f \"{tmpFile}\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "4 statements executed");
        }
        finally
        {
            if (File.Exists(tmpFile)) File.Delete(tmpFile);
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 900 AND 901;\"");
        }
    }

    [TestMethod]
    public void File_Utf8ChineseFile()
    {
        var tmpFile = Path.Combine(Path.GetTempPath(), "dbcli_cn.sql");
        try
        {
            File.WriteAllText(tmpFile, $"INSERT INTO {TestTable} VALUES (910, '文件中文测试', 1.0, '备注内容');\nSELECT name FROM {TestTable} WHERE id=910;\nDELETE FROM {TestTable} WHERE id=910;\n", Encoding.UTF8);
            var (stdout, stderr, exitCode) = RunCli($"-f \"{tmpFile}\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "文件中文测试");
        }
        finally
        {
            if (File.Exists(tmpFile)) File.Delete(tmpFile);
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=910;\"");
        }
    }

    // ===== 10. 参数测试 =====

    [TestMethod]
    public void Args_MissingValue_Returns2()
    {
        var (_, _, exitCode) = RunCli("--server");
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Args_InvalidFile_Returns2()
    {
        var (_, stderr, exitCode) = RunCli("-f nonexistent.sql");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stderr, "file not found");
    }

    [TestMethod]
    public void Args_EAndFMutuallyExclusive_Returns2()
    {
        var (_, stderr, exitCode) = RunCli("-e \"SELECT 1\" -f somefile.sql");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stderr, "mutually exclusive");
    }

    [TestMethod]
    public void Args_UnknownArgument_Returns2()
    {
        var (_, stderr, exitCode) = RunCli("--unknown");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stderr, "Unknown argument");
    }

    [TestMethod]
    public void Args_HelpFlag_Returns2()
    {
        var (stdout, _, exitCode) = RunCli("--help");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stdout, "dbcli");
    }

    // ===== 11. 空输入 =====

    [TestMethod]
    public void EmptyInput_Returns0()
    {
        var (stdout, stderr, exitCode) = RunCliWithStdin("");
        Assert.AreEqual(0, exitCode);
        Assert.IsTrue(string.IsNullOrWhiteSpace(stdout));
        Assert.IsTrue(string.IsNullOrWhiteSpace(stderr));
    }

    [TestMethod]
    public void CommentOnlyInput_Returns0()
    {
        var (stdout, stderr, exitCode) = RunCliWithStdin("-- just a comment\n");
        Assert.IsTrue(exitCode == 0 || exitCode == 1);
    }

    // ===== 12. 输出汇总格式 =====

    [TestMethod]
    public void Summary_IncludesStatementCount()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"INSERT INTO {TestTable} VALUES (950, 's1', 1.0, NULL);" +
            $"SELECT id FROM {TestTable} WHERE id=950;" +
            $"DELETE FROM {TestTable} WHERE id=950;\"");
        try
        {
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "3 statements executed");
            StringAssert.Contains(stdout, "3 succeeded");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=950;\"");
        }
    }

    // ===== 13. JSON 格式输出 =====

    [TestMethod]
    public void JsonFormat_QueryOutput()
    {
        var (stdout, stderr, exitCode) = RunCli("-e \"SELECT 42 AS answer;\" --format json");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        var doc = JsonDocument.Parse(stdout);
        Assert.AreEqual("query", doc.RootElement.GetProperty("type").GetString());
        Assert.AreEqual("answer", doc.RootElement.GetProperty("columns")[0].GetString());
        Assert.AreEqual(1, doc.RootElement.GetProperty("rowCount").GetInt32());
    }

    [TestMethod]
    public void JsonFormat_DmlOutput()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (960, 'json_test', 1.0, NULL);\"");
        try
        {
            var (stdout, stderr, exitCode) = RunCli(
                $"-e \"UPDATE {TestTable} SET name='json_updated' WHERE id=960;\" --format json");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            var doc = JsonDocument.Parse(stdout);
            Assert.AreEqual("dml", doc.RootElement.GetProperty("type").GetString());
            Assert.AreEqual("UPDATE", doc.RootElement.GetProperty("action").GetString());
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=960;\"");
        }
    }

    [TestMethod]
    public void JsonFormat_ErrorOutput()
    {
        var (stdout, stderr, exitCode) = RunCli("-e \"INVALID SQL;\" --format json");
        Assert.AreEqual(1, exitCode);
        var doc = JsonDocument.Parse(stderr);
        Assert.AreEqual("error", doc.RootElement.GetProperty("type").GetString());
    }

    [TestMethod]
    public void JsonFormat_NoSummaryLine()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"SELECT 1; SELECT 2;\" --format json");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        Assert.IsFalse(stdout.Contains("statements executed"));
    }

    // ===== 14. --conn 参数 =====

    [TestMethod]
    public void Conn_UnknownConnection_Returns2()
    {
        var (_, stderr, exitCode) = RunCli("-e \"SELECT 1;\" --conn nonexistent");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stderr, "not found");
    }

    // ===== 清理 =====

    [ClassCleanup]
    public static void ClassCleanup()
    {
        RunCliStatic($"-e \"DROP TABLE IF EXISTS {TestTable};\"");
        RunCliStatic("-e \"DELETE FROM test_items WHERE F_ItemCode LIKE 'CLI_TEST%' OR F_ItemCode='ROLLBACK_TEST';\"");
    }
}
```

- [ ] **Step 4: Commit**

```bash
git add Tests/SqlClassifierTests.cs Tests/SqlSplitterTests.cs Tests/IntegrationTests.cs
git commit -m "test: update test namespaces and integration tests for dbcli"
```

---

### Task 9: Build and verify

- [ ] **Step 1: Run unit tests**

Run: `dotnet test Tests/damengcli.Tests.csproj --filter "ConnectionConfigTests|OutputFormatterTests|SqlClassifierTests|SqlSplitterTests" -v n`
Expected: All PASS

- [ ] **Step 2: Build Release**

Run: `dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true`
Expected: Build succeeds, output contains `dbcli.exe`

- [ ] **Step 3: Copy config.json to publish directory and run smoke test**

```bash
cp config.json bin/Release/net11.0/win-x64/publish/config.json
bin/Release/net11.0/win-x64/publish/dbcli.exe --help
```

Expected: Help text shows "dbcli"

- [ ] **Step 4: Commit any remaining changes**

```bash
git add -A
git commit -m "chore: final build verification"
```
