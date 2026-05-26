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
