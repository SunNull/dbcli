# dbcli 多数据库 CLI 设计

## 概述

将 damengcli（达梦专用）扩展为 dbcli，支持 Dameng、MySQL、SQL Server、PostgreSQL、SQLite 五种数据库，统一使用 SqlSugar 驱动。

## 配置文件

config.json 支持多个命名连接，所有连接字段统一：

```json
{
  "Default": "dameng",
  "Connections": {
    "dameng": {
      "Type": "Dameng",
      "Server": "127.0.0.1",
      "Port": 5234,
      "User": "SYSDBA",
      "Password": "xxx",
      "Database": "YOUR_SCHEMA"
    },
    "mysql_dev": {
      "Type": "MySql",
      "Server": "127.0.0.1",
      "Port": 3306,
      "User": "root",
      "Password": "xxx",
      "Database": "testdb"
    },
    "sqlite_local": {
      "Type": "Sqlite",
      "Server": "",
      "Port": 0,
      "User": "",
      "Password": "",
      "Database": "C:/data/local.db"
    }
  }
}
```

- `Default`：不传 `--conn` 时使用的默认连接名
- `Type` 枚举：`Dameng` / `MySql` / `PostgreSQL` / `SqlServer` / `Sqlite`（与 SqlSugar `DbType` 枚举一致）
- 所有连接结构完全一致，不用的字段留空
- Sqlite 的 `Database` 为文件路径

## 命令行接口

```
dbcli -e "SELECT 1"                                # 用 Default 连接
dbcli -e "SELECT 1" --conn mysql_dev               # 用命名连接
dbcli -e "SELECT 1" --type MySql --server 127.0.0.1 --port 3306 --user root --password xxx --database testdb
dbcli -f script.sql --conn dameng
echo "SELECT 1" | dbcli --conn mysql_dev
dbcli -e "SELECT 1" --conn mysql_dev --format json
```

| 参数 | 说明 |
|------|------|
| `-e`, `--execute` | 内联 SQL |
| `-f`, `--file` | SQL 文件 |
| `--conn` | 命名连接名 |
| `--type` | 数据库类型（`Dameng` / `MySql` / `PostgreSQL` / `SqlServer` / `Sqlite`） |
| `--server` | 服务器地址 |
| `--port` | 端口 |
| `--user` | 用户名 |
| `--password` | 密码 |
| `--database` | 数据库名 |
| `--format` | 输出格式：`text`（默认）或 `json` |
| `-h`, `--help` | 帮助 |

优先级：`--type`/`--server` 等命令行参数 > `--conn` 命名连接 > `Default` 默认连接

输入来源互斥：`-e` > `-f` > stdin

## 输出格式

### text 格式（默认）

与现有 damengcli 完全一致：

```
Id  Code  Name
p1      P01       示例
---
2 rows selected
```

### json 格式（--format json）

查询结果：
```json
{
  "type": "query",
  "columns": ["Id", "Code", "Name"],
  "rows": [
    {"Id": "p1", "Code": "P01", "Name": "示例"}
  ],
  "rowCount": 1
}
```

DML：
```json
{"type": "dml", "action": "INSERT", "rowsAffected": 3}
```

DDL：
```json
{"type": "ddl", "statement": "CREATE TABLE ..."}
```

错误：
```json
{"type": "error", "message": "违反唯一约束 [CONS134224209]"}
```

多语句时每条语句各输出一个 JSON 对象。

## 代码架构

使用 SqlSugar `ISqlSugarClient` 统一执行，根据 `DbType` 自动选择驱动。

| 文件 | 改动 |
|------|------|
| `Program.cs` | 入口重命名 dbcli，参数解析加 `--conn`、`--type`、`--database`、`--format` |
| `ConnectionConfig.cs` | 重写，支持多命名连接、`Type` 字段、统一字段结构，输出 SqlSugar 连接串 |
| `Executor.cs` | 用 `ISqlSugarClient` 替换 `DmConnection`/`DmCommand`，根据 `Type` 选 `DbType` |
| `OutputFormatter.cs` | 加 JSON 输出格式 |
| `damengcli.csproj` | 包名改 `dbcli`，SqlSugar 包替换 `SqlSugarCore.Dm` |
| `SqlSplitter.cs` | 不变 |
| `SqlClassifier.cs` | 不变 |
| `config.json` | 按新格式迁移 |

## 执行模型

保持现有事务模型不变：所有 SQL 在单个事务中执行，全部成功提交，任一失败回滚。

## 退出码

| 退出码 | 含义 |
|--------|------|
| 0 | 执行成功 |
| 1 | SQL 执行失败（已回滚） |
| 2 | 参数错误 |
| 3 | 连接失败 |
