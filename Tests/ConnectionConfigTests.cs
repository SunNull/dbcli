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
        Assert.ThrowsExactly<ArgumentException>(() => entry.ToDbType());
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
        Assert.AreEqual("Server=localhost,1433;User Id=sa;Password=pwd;Encrypt=True;TrustServerCertificate=True;Database=master", cs);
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
