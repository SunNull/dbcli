namespace dbcli;

public enum StatementType
{
    Query,  // SELECT, WITH, EXPLAIN — 用 ExecuteReader
    Dml,    // INSERT, UPDATE, DELETE, MERGE, CALL — 用 ExecuteNonQuery 返回行数
    Ddl,    // CREATE, ALTER, DROP, TRUNCATE, COMMENT, RENAME, GRANT, REVOKE — 返回 OK
    Tcl,    // COMMIT, ROLLBACK, SAVEPOINT, SET — 跳过，事务由 CLI 管理
    Other   // 兜底，用 ExecuteNonQuery
}

public static class SqlClassifier
{
    public static StatementType Classify(string sql)
    {
        var keyword = GetFirstKeyword(sql).ToUpperInvariant();
        return keyword switch
        {
            "SELECT" or "WITH" or "EXPLAIN" => StatementType.Query,
            "INSERT" or "UPDATE" or "DELETE" or "MERGE" or "CALL" => StatementType.Dml,
            "CREATE" or "ALTER" or "DROP" or "TRUNCATE" or "COMMENT"
                or "RENAME" or "GRANT" or "REVOKE" => StatementType.Ddl,
            "COMMIT" or "ROLLBACK" or "SAVEPOINT" or "SET" => StatementType.Tcl,
            _ => StatementType.Other
        };
    }

    /// 跳过空白和注释（-- 和 /* */），提取第一个有效 token
    public static string GetFirstKeyword(string sql)
    {
        if (sql is null) return string.Empty;
        int i = 0;
        while (i < sql.Length)
        {
            // 跳过空白
            if (char.IsWhiteSpace(sql[i]))
            {
                i++;
                continue;
            }

            // 行注释 --
            if (i + 1 < sql.Length && sql[i] == '-' && sql[i + 1] == '-')
            {
                while (i < sql.Length && sql[i] != '\n' && sql[i] != '\r')
                    i++;
                continue;
            }

            // 块注释 /* */
            if (i + 1 < sql.Length && sql[i] == '/' && sql[i + 1] == '*')
            {
                i += 2;
                while (i + 1 < sql.Length && !(sql[i] == '*' && sql[i + 1] == '/'))
                    i++;
                i += 2; // 跳过 */
                continue;
            }

            // 找到非注释非空白的起始位置，提取 token
            int start = i;
            while (i < sql.Length && (char.IsLetterOrDigit(sql[i]) || sql[i] == '_'))
                i++;
            return sql[start..i];
        }

        return string.Empty;
    }
}
