using dbcli;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace dbcli.Tests;

[TestClass]
public class SqlSplitterTests
{
    [TestMethod]
    public void Split_SingleStatement_ReturnsOne()
    {
        var result = SqlSplitter.Split("SELECT * FROM t");
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("SELECT * FROM t", result[0]);
    }

    [TestMethod]
    public void Split_MultipleStatements_ReturnsAll()
    {
        var result = SqlSplitter.Split("SELECT 1; INSERT INTO t VALUES (1); UPDATE t SET x=2;");
        Assert.AreEqual(3, result.Count);
        Assert.AreEqual("SELECT 1", result[0]);
        Assert.AreEqual("INSERT INTO t VALUES (1)", result[1]);
        Assert.AreEqual("UPDATE t SET x=2", result[2]);
    }

    [TestMethod]
    public void Split_SemicolonInSingleQuotedString_NotSplit()
    {
        var result = SqlSplitter.Split("INSERT INTO t VALUES ('hello;world'); SELECT 1;");
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("INSERT INTO t VALUES ('hello;world')", result[0]);
        Assert.AreEqual("SELECT 1", result[1]);
    }

    [TestMethod]
    public void Split_EscapedSingleQuotes_HandledCorrectly()
    {
        var result = SqlSplitter.Split("INSERT INTO t VALUES ('don''t split'); SELECT 1;");
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("INSERT INTO t VALUES ('don''t split')", result[0]);
    }

    [TestMethod]
    public void Split_SemicolonInDoubleQuotedIdentifier_NotSplit()
    {
        var result = SqlSplitter.Split("SELECT \"my;col\" FROM t; SELECT 1;");
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("SELECT \"my;col\" FROM t", result[0]);
    }

    [TestMethod]
    public void Split_SemicolonInLineComment_NotSplit()
    {
        var result = SqlSplitter.Split("SELECT 1; -- this ; is a comment\nSELECT 2;");
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("SELECT 1", result[0]);
    }

    [TestMethod]
    public void Split_SemicolonInBlockComment_NotSplit()
    {
        var result = SqlSplitter.Split("SELECT 1; /* comment with ; inside */ SELECT 2;");
        Assert.AreEqual(2, result.Count);
    }

    [TestMethod]
    public void Split_EmptyStatements_Filtered()
    {
        var result = SqlSplitter.Split("SELECT 1;  ;  ; SELECT 2;");
        Assert.AreEqual(2, result.Count);
    }

    [TestMethod]
    public void Split_CommentOnlyStatements_NotFiltered()
    {
        // No newline in input, so "-- comment; SELECT 2" is all one line comment
        var result = SqlSplitter.Split("SELECT 1; -- comment; SELECT 2;");
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("SELECT 1", result[0]);
    }

    [TestMethod]
    public void Split_QQuoteWithPairedDelimiter_NotSplit()
    {
        var result = SqlSplitter.Split("INSERT INTO t VALUES (q'[it's a; test]'); SELECT 1;");
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("INSERT INTO t VALUES (q'[it's a; test]')", result[0]);
    }

    [TestMethod]
    public void Split_QQuoteWithSingleCharDelimiter_NotSplit()
    {
        var result = SqlSplitter.Split("INSERT INTO t VALUES (q'!semicolon;here!'); SELECT 1;");
        Assert.AreEqual(2, result.Count);
    }

    [TestMethod]
    public void Split_NullInput_ReturnsEmptyList()
    {
        var result = SqlSplitter.Split(null!);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void Split_EmptyInput_ReturnsEmptyList()
    {
        var result = SqlSplitter.Split("");
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void Split_NoSemicolons_ReturnsOneStatement()
    {
        var result = SqlSplitter.Split("CREATE TABLE t (id INT)");
        Assert.AreEqual(1, result.Count);
    }

    [TestMethod]
    public void Split_PlSqlBlock_NotSplitOnInternalSemicolons()
    {
        var sql = @"
BEGIN
    INSERT INTO t VALUES (1);
    UPDATE t SET x = 2;
    DELETE FROM t WHERE id = 3;
END;
SELECT 1;";
        var result = SqlSplitter.Split(sql);
        Assert.AreEqual(2, result.Count);
        StringAssert.Contains(result[0], "BEGIN");
        StringAssert.Contains(result[0], "INSERT");
        StringAssert.Contains(result[0], "UPDATE");
        StringAssert.Contains(result[0], "DELETE");
        StringAssert.Contains(result[0], "END");
        Assert.AreEqual("SELECT 1", result[1]);
    }

    [TestMethod]
    public void Split_CreateProcedure_NotSplitOnInternalSemicolons()
    {
        var sql = @"
CREATE OR REPLACE PROCEDURE my_proc AS
BEGIN
    INSERT INTO t VALUES (1);
    UPDATE t SET x = 2;
END;
SELECT 'done';";
        var result = SqlSplitter.Split(sql);
        Assert.AreEqual(2, result.Count);
        StringAssert.Contains(result[0], "CREATE");
        StringAssert.Contains(result[0], "PROCEDURE");
        StringAssert.Contains(result[0], "BEGIN");
        StringAssert.Contains(result[0], "END");
    }

    [TestMethod]
    public void Split_PlSqlBlockWithString_NotLoseContext()
    {
        var sql = @"
BEGIN
    INSERT INTO t VALUES ('hello');
    UPDATE t SET x = 2;
END;
SELECT 1;";
        var result = SqlSplitter.Split(sql);
        Assert.AreEqual(2, result.Count);
    }

    [TestMethod]
    public void Split_TrailingSemicolon_NoEmptyStatement()
    {
        var result = SqlSplitter.Split("SELECT 1;");
        Assert.AreEqual(1, result.Count);
    }

    [TestMethod]
    public void Split_PlSqlBlockWithBlockComment_NotLoseContext()
    {
        var sql = @"
BEGIN
    INSERT INTO t VALUES (1); /* comment ; here */
    UPDATE t SET x = 2;
END;
SELECT 1;";
        var result = SqlSplitter.Split(sql);
        Assert.AreEqual(2, result.Count);
    }
}
