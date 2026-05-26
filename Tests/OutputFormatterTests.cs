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
