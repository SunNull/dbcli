using dbcli;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace dbcli.Tests;

[TestClass]
public class SqlClassifierTests
{
    [DataTestMethod]
    [DataRow("SELECT * FROM t", StatementType.Query)]
    [DataRow("select a from b", StatementType.Query)]
    [DataRow("WITH cte AS (SELECT 1) SELECT * FROM cte", StatementType.Query)]
    [DataRow("EXPLAIN SELECT * FROM t", StatementType.Query)]
    [DataRow("INSERT INTO t VALUES (1)", StatementType.Dml)]
    [DataRow("UPDATE t SET x=1", StatementType.Dml)]
    [DataRow("DELETE FROM t", StatementType.Dml)]
    [DataRow("MERGE INTO t USING s ON (t.id=s.id) WHEN MATCHED THEN UPDATE SET t.x=s.x", StatementType.Dml)]
    [DataRow("CALL my_proc(1, 2)", StatementType.Dml)]
    [DataRow("CREATE TABLE t (id INT)", StatementType.Ddl)]
    [DataRow("ALTER TABLE t ADD COLUMN x INT", StatementType.Ddl)]
    [DataRow("DROP TABLE t", StatementType.Ddl)]
    [DataRow("TRUNCATE TABLE t", StatementType.Ddl)]
    [DataRow("COMMENT ON TABLE t IS 'hello'", StatementType.Ddl)]
    [DataRow("RENAME t TO t2", StatementType.Ddl)]
    [DataRow("GRANT SELECT ON t TO u", StatementType.Ddl)]
    [DataRow("REVOKE SELECT ON t FROM u", StatementType.Ddl)]
    [DataRow("COMMIT", StatementType.Tcl)]
    [DataRow("ROLLBACK", StatementType.Tcl)]
    [DataRow("SAVEPOINT sp1", StatementType.Tcl)]
    [DataRow("SET TRANSACTION READ ONLY", StatementType.Tcl)]
    [DataRow("ANALYZE TABLE t", StatementType.Other)]
    [DataRow("LOCK TABLE t IN EXCLUSIVE MODE", StatementType.Other)]
    public void Classify_ReturnsCorrectType(string sql, StatementType expected)
    {
        Assert.AreEqual(expected, SqlClassifier.Classify(sql));
    }

    [TestMethod]
    public void Classify_WhitespaceBeforeKeyword()
    {
        Assert.AreEqual(StatementType.Query, SqlClassifier.Classify("   SELECT 1"));
        Assert.AreEqual(StatementType.Dml, SqlClassifier.Classify("\n\tINSERT INTO t VALUES (1)"));
    }

    [TestMethod]
    public void Classify_SkipsLineComment()
    {
        Assert.AreEqual(StatementType.Query, SqlClassifier.Classify("-- comment\nSELECT 1"));
        Assert.AreEqual(StatementType.Dml, SqlClassifier.Classify("--comment\r\nINSERT INTO t VALUES (1)"));
    }

    [TestMethod]
    public void Classify_SkipsBlockComment()
    {
        Assert.AreEqual(StatementType.Query, SqlClassifier.Classify("/* comment */ SELECT 1"));
        Assert.AreEqual(StatementType.Dml, SqlClassifier.Classify("/* multi\nline */ INSERT INTO t VALUES (1)"));
    }

    [TestMethod]
    public void Classify_EmptyInput()
    {
        Assert.AreEqual(StatementType.Other, SqlClassifier.Classify(""));
        Assert.AreEqual(StatementType.Other, SqlClassifier.Classify("   "));
    }

    [TestMethod]
    public void Classify_OnlyComment()
    {
        Assert.AreEqual(StatementType.Other, SqlClassifier.Classify("-- comment"));
        Assert.AreEqual(StatementType.Other, SqlClassifier.Classify("/* comment */"));
    }

    [TestMethod]
    public void GetFirstKeyword_NullInput()
    {
        Assert.AreEqual(string.Empty, SqlClassifier.GetFirstKeyword(null!));
    }
}
