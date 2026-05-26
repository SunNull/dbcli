---
name: dbcli
description: |-
  Use when needing to execute SQL queries on databases (Dameng, MySQL, PostgreSQL, SQL Server, SQLite).
  Triggers: user asks to query/insert/update/delete data, create tables, run SQL scripts, inspect database schema,
  or perform any database operation. Also use when AI itself needs to read or modify database content during development.
compatibility: Windows x64, .NET 11 runtime bundled (self-contained single file)
---

# dbcli — Multi-Database SQL CLI

Execute SQL on Dameng, MySQL, PostgreSQL, SQL Server, SQLite via command line. UTF-8 input/output. Designed for AI agent use.

## Setup

Before first use, create `config.json` in the same directory as `dbcli.exe`:

```bash
cp assets/config-template.json scripts/config.json
```

Then edit `scripts/config.json` with actual database connection info. See [database types reference](references/database-types.md) for connection string details.

## Usage

```bash
# Use Default connection from config
scripts/dbcli.exe -e "SELECT * FROM users WHERE id=1;"

# Use named connection
scripts/dbcli.exe -e "SELECT 1;" --conn sqlserver

# Execute SQL file
scripts/dbcli.exe -f script.sql --conn dameng

# Pipe SQL via stdin
echo "SELECT COUNT(*) FROM orders;" | scripts/dbcli.exe --conn sqlserver

# Full CLI connection (no config needed)
scripts/dbcli.exe -e "SELECT 1;" --type MySql --server 127.0.0.1 --port 3306 --user root --password pwd --database testdb

# JSON output for programmatic parsing
scripts/dbcli.exe -e "SELECT * FROM users LIMIT 10;" --format json
```

## CLI Parameters

| Parameter | Description |
|-----------|-------------|
| `-e`, `--execute` | Inline SQL statement |
| `-f`, `--file` | SQL file path |
| `--conn` | Named connection from config.json |
| `--type` | Database type override |
| `--server` | Server address override |
| `--port` | Port override |
| `--user` | Username override |
| `--password` | Password override |
| `--database` | Database/schema override |
| `--format` | `text` (default) or `json` |
| `-h`, `--help` | Show help |

Priority: CLI params > --conn named connection > Default connection.
Input sources (mutually exclusive): `-e` > `-f` > stdin.

## Output Formats

### Text (default)

```
SELECT: id    name    email
        1     Alice   alice@example.com
        2     Bob     bob@example.com
---
2 rows selected
```

DML: `INSERT 3 rows affected`
DDL: `CREATE TABLE users OK`
Summary: `3 statements executed, 3 succeeded`

### JSON (--format json)

Query: `{"type":"query","columns":["id","name"],"rows":[{"id":1,"name":"Alice"}],"rowCount":1}`
DML: `{"type":"dml","action":"INSERT","rowsAffected":3}`
DDL: `{"type":"ddl","statement":"CREATE TABLE users"}`
Error: `{"type":"error","message":"error details"}`

Each statement outputs one JSON object. No summary line in JSON mode.

## Execution Model

All SQL runs in a single transaction:
- All succeed → COMMIT, exit code 0
- Any failure → ROLLBACK everything, exit code 1

## Exit Codes

| Code | Meaning |
|------|---------|
| 0 | Success |
| 1 | SQL execution failed (rolled back) |
| 2 | Argument error |
| 3 | Connection failed |

## AI Best Practices

1. **Use --format json** when parsing results programmatically
2. **Test with SELECT first** before INSERT/UPDATE/DELETE
3. **Multi-statement in one call** — all wrapped in one transaction, auto-rollback on error
4. **Check exit code** — non-zero means failure
5. **For SQL Server**: use `N'...'` prefix for Chinese/Unicode string literals
6. **For SQLite**: only `Database` field (file path) matters, auto-creates if not exists
