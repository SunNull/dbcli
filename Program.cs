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
