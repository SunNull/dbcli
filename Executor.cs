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
