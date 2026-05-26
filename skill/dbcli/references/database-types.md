# Supported Database Types

| Type | Connection String Format |
|------|--------------------------|
| Dameng | `Server={Server};Port={Port};User Id={User};PWD={Password};Schema={Database}` |
| MySql | `Server={Server};Port={Port};Uid={User};Pwd={Password};Database={Database}` |
| PostgreSQL | `Host={Server};Port={Port};Username={User};Password={Password};Database={Database}` |
| SqlServer | `Server={Server},{Port};User Id={User};Password={Password};Encrypt=True;TrustServerCertificate=True;Database={Database}` |
| Sqlite | `Data Source={Database}` (Database = file path, other fields ignored) |

## Type-Specific Notes

### Dameng (达梦)
- `Database` field maps to `Schema` in connection string
- Use `ALL_TAB_COLUMNS` for schema inspection
- `TOP N` syntax for limiting rows

### SQL Server
- Always includes `Encrypt=True;TrustServerCertificate=True`
- Use `N'...'` prefix for Unicode/Chinese string literals
- `TOP N` syntax for limiting rows

### MySQL
- Standard connection string
- `LIMIT N` syntax for limiting rows
- Backtick (`` ` ``) for identifier quoting

### PostgreSQL
- `LIMIT N` syntax for limiting rows
- Double-quote (`"`) for identifier quoting

### SQLite
- Only `Database` field matters (file path)
- Auto-creates database file if not exists
- No server required, pure file-based
