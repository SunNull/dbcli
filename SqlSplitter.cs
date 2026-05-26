namespace dbcli;

public static class SqlSplitter
{
    public static List<string> Split(string sql)
    {
        var statements = new List<string>();
        if (sql is null) return statements;

        int start = 0;
        int depth = 0;
        State state = State.Normal;
        State returnState = State.Normal; // saved state to restore after substate exit
        char qDelimiter = '\0';
        bool qIsPair = false;

        for (int i = 0; i < sql.Length; i++)
        {
            char c = sql[i];
            char n = (i + 1 < sql.Length) ? sql[i + 1] : '\0';

            switch (state)
            {
                case State.Normal:
                    if (c == '\'')
                    {
                        returnState = State.Normal;
                        // Check for Q-quote: q'x...x' or q'(...)'
                        if (i > 0 && (sql[i - 1] == 'q' || sql[i - 1] == 'Q'))
                        {
                            state = State.InQQuote;
                            qDelimiter = n;
                            qIsPair = qDelimiter is '[' or '(' or '{' or '<';
                            i++; // skip the delimiter character
                        }
                        else
                        {
                            state = State.InSingleQuote;
                        }
                    }
                    else if (c == '"')
                    {
                        returnState = State.Normal;
                        state = State.InIdent;
                    }
                    else if (c == '-' && n == '-')
                    {
                        returnState = State.Normal;
                        state = State.InLineComment;
                        i++;
                    }
                    else if (c == '/' && n == '*')
                    {
                        returnState = State.Normal;
                        state = State.InBlockComment;
                        i++;
                    }
                    else if (c == ';' && depth == 0)
                    {
                        var stmt = sql[start..i].Trim();
                        if (!IsEmpty(stmt))
                            statements.Add(stmt);
                        start = i + 1;
                    }
                    else if (IsKeywordAt(sql, i, "CREATE"))
                    {
                        if (IsCreatePlBlock(sql, i))
                        {
                            state = State.InCreateBlock;
                        }
                    }
                    else if (IsKeywordAt(sql, i, "DECLARE") || IsKeywordAt(sql, i, "BEGIN"))
                    {
                        if (IsWordBoundary(sql, i - 1) && IsWordBoundary(sql, i + (sql[i] == 'D' ? 7 : 5)))
                        {
                            state = State.InPlBlock;
                            depth = 1;
                        }
                    }
                    break;

                case State.InSingleQuote:
                    if (c == '\'')
                    {
                        if (n == '\'')
                        {
                            i++; // escaped quote ''
                        }
                        else
                        {
                            state = returnState;
                        }
                    }
                    break;

                case State.InQQuote:
                    if (qIsPair)
                    {
                        char close = qDelimiter switch
                        {
                            '[' => ']',
                            '(' => ')',
                            '{' => '}',
                            '<' => '>',
                            _ => qDelimiter
                        };
                        if (c == close && n == '\'')
                        {
                            state = returnState;
                            i++; // skip closing '
                        }
                    }
                    else
                    {
                        if (c == qDelimiter && n == '\'')
                        {
                            state = returnState;
                            i++;
                        }
                    }
                    break;

                case State.InIdent:
                    if (c == '"')
                        state = returnState;
                    break;

                case State.InLineComment:
                    if (c == '\n' || c == '\r')
                        state = returnState;
                    break;

                case State.InBlockComment:
                    if (c == '*' && n == '/')
                    {
                        state = returnState;
                        i++;
                    }
                    break;

                case State.InCreateBlock:
                    HandlePlBlockStates(sql, i, ref state, ref depth, ref returnState);
                    break;

                case State.InPlBlock:
                    HandlePlBlockStates(sql, i, ref state, ref depth, ref returnState);
                    break;
            }
        }

        // Handle last statement
        if (start < sql.Length)
        {
            var stmt = sql[start..].Trim();
            if (!IsEmpty(stmt))
                statements.Add(stmt);
        }

        return statements;
    }

    private static void HandlePlBlockStates(string sql, int i, ref State state, ref int depth, ref State returnState)
    {
        char c = sql[i];
        char n = (i + 1 < sql.Length) ? sql[i + 1] : '\0';

        if (c == '\'')
        {
            returnState = state;
            state = State.InSingleQuote;
        }
        else if (c == '"')
        {
            returnState = state;
            state = State.InIdent;
        }
        else if (c == '-' && n == '-')
        {
            returnState = state;
            state = State.InLineComment;
        }
        else if (c == '/' && n == '*')
        {
            returnState = state;
            state = State.InBlockComment;
        }
        else if (IsKeywordAt(sql, i, "BEGIN"))
        {
            if (IsWordBoundary(sql, i - 1) && IsWordBoundary(sql, i + 5))
                depth++;
        }
        else if (IsKeywordAt(sql, i, "END"))
        {
            if (IsWordBoundary(sql, i - 1) && IsWordBoundary(sql, i + 3))
            {
                depth--;
                if (depth <= 0)
                {
                    state = State.Normal;
                    depth = 0;
                }
            }
        }
    }

    private static bool IsEmpty(string s)
    {
        return string.IsNullOrWhiteSpace(s);
    }

    private static bool IsKeywordAt(string sql, int i, string keyword)
    {
        if (i + keyword.Length > sql.Length) return false;
        if (string.Compare(sql, i, keyword, 0, keyword.Length, StringComparison.OrdinalIgnoreCase) != 0)
            return false;
        return IsWordBoundary(sql, i - 1) && IsWordBoundary(sql, i + keyword.Length);
    }

    private static bool IsWordBoundary(string sql, int p)
    {
        if (p < 0 || p >= sql.Length) return true;
        return !char.IsLetterOrDigit(sql[p]) && sql[p] != '_';
    }

    private static bool IsCreatePlBlock(string sql, int i)
    {
        if (!IsKeywordAt(sql, i, "CREATE")) return false;
        int pos = i + 6;
        pos = SkipWhitespace(sql, pos);
        if (pos + 2 < sql.Length
            && string.Compare(sql, pos, "OR", 0, 2, StringComparison.OrdinalIgnoreCase) == 0
            && IsWordBoundary(sql, pos - 1) && IsWordBoundary(sql, pos + 2))
        {
            pos += 2;
            pos = SkipWhitespace(sql, pos);
            if (pos + 7 < sql.Length
                && string.Compare(sql, pos, "REPLACE", 0, 7, StringComparison.OrdinalIgnoreCase) == 0
                && IsWordBoundary(sql, pos - 1) && IsWordBoundary(sql, pos + 7))
            {
                pos += 7;
            }
        }
        pos = SkipWhitespace(sql, pos);
        string[] blockKeywords = { "FUNCTION", "PROCEDURE", "PACKAGE", "TRIGGER", "TYPE" };
        foreach (var kw in blockKeywords)
        {
            if (IsKeywordAt(sql, pos, kw))
                return true;
        }
        return false;
    }

    private static int SkipWhitespace(string sql, int pos)
    {
        while (pos < sql.Length && char.IsWhiteSpace(sql[pos]))
            pos++;
        return pos;
    }

    private enum State
    {
        Normal,
        InSingleQuote,
        InQQuote,
        InIdent,
        InLineComment,
        InBlockComment,
        InCreateBlock,
        InPlBlock
    }
}
