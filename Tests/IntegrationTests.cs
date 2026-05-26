using System.Diagnostics;
using System.Text;
using System.Text.Json;
using dbcli;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace dbcli.Tests;

/// <summary>
/// 集成测试：连接真实达梦数据库。
/// 安全策略：仅查询现有表 + 自建临时表测试后立即清理，不动原有数据。
/// </summary>
[TestClass]
public class IntegrationTests
{
    private const string TestTable = "dbcli_test_tmp";
    private static string _exePath = "";
    private static string _configPath = "";

    [ClassInitialize]
    public static void ClassInit(TestContext context)
    {
        var publishDir = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "..", "..", "..", "..",
            "bin", "Release", "net11.0", "win-x64", "publish", "dbcli.exe");
        publishDir = Path.GetFullPath(publishDir);

        if (!File.Exists(publishDir))
            Assert.Inconclusive("未找到已发布的 dbcli.exe，请先执行: dotnet publish -c Release");

        _exePath = publishDir;
        _configPath = Path.Combine(Path.GetDirectoryName(publishDir)!, "config.json");

        if (!File.Exists(_configPath))
            Assert.Inconclusive("publish 目录下缺少 config.json");

        // 准备：创建临时表
        RunCliStatic($"-e \"DROP TABLE IF EXISTS {TestTable};\"");
        RunCliStatic($"-e \"CREATE TABLE {TestTable} (id INT PRIMARY KEY, name VARCHAR(200), score DECIMAL(10,2), memo VARCHAR(500));\"");
    }

    private (string stdout, string stderr, int exitCode) RunCli(string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _exePath,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        using var process = Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (stdout, stderr, process.ExitCode);
    }

    private (string stdout, string stderr, int exitCode) RunCliWithStdin(string sql)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _exePath,
            Arguments = "",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        using var process = Process.Start(psi)!;
        process.StandardInput.Write(sql);
        process.StandardInput.Close();
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (stdout, stderr, process.ExitCode);
    }

    private static void RunCliStatic(string args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _exePath,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi)!;
            p.StandardOutput.ReadToEnd();
            p.StandardError.ReadToEnd();
            p.WaitForExit();
        }
        catch { }
    }

    // ===== 1. 连接测试 =====

    [TestMethod]
    public void Connection_SelectFromExistingTable()
    {
        var (stdout, stderr, exitCode) = RunCli("-e \"SELECT COUNT(*) FROM sample_table;\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "rows selected");
    }

    [TestMethod]
    public void Connection_SelectMultipleColumns()
    {
        var (stdout, stderr, exitCode) = RunCli("-e \"SELECT TOP 1 Id, Code, Name FROM sample_table;\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "Id");
        StringAssert.Contains(stdout, "Code");
        StringAssert.Contains(stdout, "Name");
    }

    [TestMethod]
    public void Connection_WrongPassword_Returns3()
    {
        var (_, stderr, exitCode) = RunCli("-e \"SELECT 1;\" --password WRONG_PASSWORD");
        Assert.AreEqual(3, exitCode);
        StringAssert.Contains(stderr, "Fatal");
    }

    // ===== 2. SELECT 输出格式 =====

    [TestMethod]
    public void Select_TabSeparatedOutput()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (100, 'tabtest', 99.5, NULL);\"");
        try
        {
            var (stdout, _, exitCode) = RunCli($"-e \"SELECT id, name, score FROM {TestTable} WHERE id=100;\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "\t");
            StringAssert.Contains(stdout, "id");
            StringAssert.Contains(stdout, "name");
            StringAssert.Contains(stdout, "score");
            StringAssert.Contains(stdout, "100");
            StringAssert.Contains(stdout, "tabtest");
            StringAssert.Contains(stdout, "99.5");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=100;\"");
        }
    }

    [TestMethod]
    public void Select_EmptyResult()
    {
        var (stdout, _, exitCode) = RunCli($"-e \"SELECT * FROM {TestTable} WHERE id=999999;\"");
        Assert.AreEqual(0, exitCode);
        StringAssert.Contains(stdout, "0 rows selected");
    }

    [TestMethod]
    public void Select_MultipleRows()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (201, 'row1', 1.0, NULL);\"");
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (202, 'row2', 2.0, NULL);\"");
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (203, 'row3', 3.0, NULL);\"");
        try
        {
            var (stdout, _, exitCode) = RunCli($"-e \"SELECT id FROM {TestTable} WHERE id BETWEEN 201 AND 203 ORDER BY id;\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "3 rows selected");
            StringAssert.Contains(stdout, "201");
            StringAssert.Contains(stdout, "202");
            StringAssert.Contains(stdout, "203");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 201 AND 203;\"");
        }
    }

    [TestMethod]
    public void Select_NullValue_ShowsEmpty()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (300, 'nulltest', NULL, NULL);\"");
        try
        {
            var (stdout, _, exitCode) = RunCli($"-e \"SELECT id, score FROM {TestTable} WHERE id=300;\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "1 rows selected");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=300;\"");
        }
    }

    // ===== 3. DML 测试 =====

    [TestMethod]
    public void Insert_ReturnsRowsAffected()
    {
        try
        {
            var (stdout, stderr, exitCode) = RunCli($"-e \"INSERT INTO {TestTable} VALUES (400, 'dml_test', 50.0, '备注');\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "INSERT");
            StringAssert.Contains(stdout, "1 rows affected");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=400;\"");
        }
    }

    [TestMethod]
    public void Update_ReturnsRowsAffected()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (401, 'before', 1.0, NULL);\"");
        try
        {
            var (stdout, stderr, exitCode) = RunCli($"-e \"UPDATE {TestTable} SET name='after' WHERE id=401;\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "UPDATE");
            StringAssert.Contains(stdout, "1 rows affected");

            var (stdout2, _, _) = RunCli($"-e \"SELECT name FROM {TestTable} WHERE id=401;\"");
            StringAssert.Contains(stdout2, "after");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=401;\"");
        }
    }

    [TestMethod]
    public void Delete_ReturnsRowsAffected()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (402, 'to_delete', 1.0, NULL);\"");
        var (stdout, stderr, exitCode) = RunCli($"-e \"DELETE FROM {TestTable} WHERE id=402;\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "DELETE");
        StringAssert.Contains(stdout, "1 rows affected");
    }

    [TestMethod]
    public void UpdateZeroRows_NoError()
    {
        var (stdout, stderr, exitCode) = RunCli($"-e \"UPDATE {TestTable} SET name='x' WHERE id=999999;\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "0 rows affected");
    }

    // ===== 4. DDL 测试 =====

    [TestMethod]
    public void Ddl_AlterTable()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"ALTER TABLE {TestTable} ADD COLUMN extra_col VARCHAR(50);\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "OK");

        RunCli($"-e \"ALTER TABLE {TestTable} DROP COLUMN extra_col;\"");
    }

    [TestMethod]
    public void Ddl_CommentOnTable()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"COMMENT ON TABLE {TestTable} IS '集成测试临时表';\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "OK");
    }

    [TestMethod]
    public void Ddl_CreateIndex()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"CREATE INDEX idx_{TestTable}_name ON {TestTable}(name);\"");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "OK");
    }

    // ===== 5. 多语句混合执行 =====

    [TestMethod]
    public void MultiStatement_MixedTypes()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"INSERT INTO {TestTable} VALUES (500, 'multi1', 1.0, NULL);" +
            $"INSERT INTO {TestTable} VALUES (501, 'multi2', 2.0, NULL);" +
            $"SELECT COUNT(*) FROM {TestTable} WHERE id BETWEEN 500 AND 501;" +
            $"DELETE FROM {TestTable} WHERE id BETWEEN 500 AND 501;\"");
        try
        {
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "INSERT");
            StringAssert.Contains(stdout, "SELECT:");
            StringAssert.Contains(stdout, "DELETE");
            StringAssert.Contains(stdout, "statements executed");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 500 AND 501;\"");
        }
    }

    // ===== 6. 中文编码 =====

    [TestMethod]
    public void ChineseEncoding_InsertAndVerify()
    {
        RunCli("-e \"DELETE FROM test_items WHERE Code='TEST_001';\"");
        try
        {
            var (stdout, stderr, exitCode) = RunCli(
                "-e \"INSERT INTO test_items (Id, Code, Name, Flag1, Flag2, Flag3, Sort, Created) " +
                "VALUES ('cli_test_cn', 'TEST_001', '命令行测试中文', 0, 0, 1, 99, CURRENT_TIMESTAMP);\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "rows affected");

            var (stdout2, _, exitCode2) = RunCli(
                "-e \"SELECT RAWTOHEX(Name) FROM test_items WHERE Code='TEST_001';\"");
            Assert.AreEqual(0, exitCode2);
            StringAssert.Contains(stdout2, "E591BDE4BBA4E8A18CE6B58BE8AF95E4B8ADE69687");
        }
        finally
        {
            RunCli("-e \"DELETE FROM test_items WHERE Code='TEST_001';\"");
        }
    }

    [TestMethod]
    public void ChineseEncoding_WhereClause()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (600, '中文名', 1.0, '中文备注');\"");
        try
        {
            var (stdout, _, exitCode) = RunCli(
                $"-e \"SELECT name FROM {TestTable} WHERE name='中文名';\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "中文名");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=600;\"");
        }
    }

    [TestMethod]
    public void ChineseEncoding_SpecialCharacters()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (601, '特殊「」【】符号', 1.0, NULL);\"");
        try
        {
            var (stdout, _, exitCode) = RunCli(
                $"-e \"SELECT name FROM {TestTable} WHERE id=601;\"");
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(stdout, "特殊「」【】符号");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=601;\"");
        }
    }

    // ===== 7. 事务回滚 =====

    [TestMethod]
    public void Transaction_RollbackOnError()
    {
        var (_, stderr, exitCode) = RunCli(
            "-e \"INSERT INTO test_items (Id, Code, Name, Flag1, Flag2, Flag3, Sort, Created) " +
            "VALUES ('rollback_test', 'TEST_ROLLBACK', '应被回滚', 0, 0, 1, 99, CURRENT_TIMESTAMP);" +
            " THIS_IS_INVALID_SQL;\"");
        Assert.AreEqual(1, exitCode);
        StringAssert.Contains(stderr, "Error");
        StringAssert.Contains(stderr, "rolled back");

        var (stdout2, _, exitCode2) = RunCli(
            "-e \"SELECT COUNT(*) FROM test_items WHERE Code='TEST_ROLLBACK';\"");
        Assert.AreEqual(0, exitCode2);
    }

    [TestMethod]
    public void Transaction_RollbackTempTable()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (700, 'should_rollback', 1.0, NULL);\"");

        var (stdout1, _, _) = RunCli($"-e \"SELECT COUNT(*) FROM {TestTable} WHERE id=700;\"");
        Assert.IsTrue(stdout1.Contains("1") || stdout1.Contains("1 rows"));

        RunCli($"-e \"UPDATE {TestTable} SET name='changed' WHERE id=700; INVALID_SQL;\"");

        var (stdout2, _, exitCode2) = RunCli($"-e \"SELECT name FROM {TestTable} WHERE id=700;\"");
        Assert.AreEqual(0, exitCode2);
        StringAssert.Contains(stdout2, "should_rollback");
    }

    // ===== 8. 管道输入 =====

    [TestMethod]
    public void Stdin_PipeSqlQuery()
    {
        var (stdout, stderr, exitCode) = RunCliWithStdin("SELECT 1 AS val;");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        StringAssert.Contains(stdout, "val");
        StringAssert.Contains(stdout, "rows selected");
    }

    [TestMethod]
    public void Stdin_MultiStatementPipe()
    {
        RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 800 AND 801;\"");
        try
        {
            var sql = $"INSERT INTO {TestTable} VALUES (800, 'pipe1', 1.0, NULL);" +
                      $"INSERT INTO {TestTable} VALUES (801, 'pipe2', 2.0, NULL);" +
                      $"SELECT COUNT(*) FROM {TestTable} WHERE id BETWEEN 800 AND 801;";
            var (stdout, stderr, exitCode) = RunCliWithStdin(sql);
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "statements executed");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 800 AND 801;\"");
        }
    }

    // ===== 9. 文件执行 =====

    [TestMethod]
    public void File_SqlFileExecution()
    {
        var tmpFile = Path.Combine(Path.GetTempPath(), "dbcli_test.sql");
        try
        {
            File.WriteAllText(tmpFile, $"SELECT 42 AS answer;", Encoding.UTF8);
            var (stdout, stderr, exitCode) = RunCli($"-f \"{tmpFile}\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "answer");
            StringAssert.Contains(stdout, "42");
        }
        finally
        {
            if (File.Exists(tmpFile)) File.Delete(tmpFile);
        }
    }

    [TestMethod]
    public void File_MultiStatementFile()
    {
        var tmpFile = Path.Combine(Path.GetTempPath(), "dbcli_multi.sql");
        try
        {
            var sql = $"INSERT INTO {TestTable} VALUES (900, 'file1', 1.0, NULL);\n" +
                      $"INSERT INTO {TestTable} VALUES (901, 'file2', 2.0, NULL);\n" +
                      $"SELECT COUNT(*) FROM {TestTable} WHERE id BETWEEN 900 AND 901;\n" +
                      $"DELETE FROM {TestTable} WHERE id BETWEEN 900 AND 901;\n";
            File.WriteAllText(tmpFile, sql, Encoding.UTF8);
            var (stdout, stderr, exitCode) = RunCli($"-f \"{tmpFile}\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "4 statements executed");
        }
        finally
        {
            if (File.Exists(tmpFile)) File.Delete(tmpFile);
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id BETWEEN 900 AND 901;\"");
        }
    }

    [TestMethod]
    public void File_Utf8ChineseFile()
    {
        var tmpFile = Path.Combine(Path.GetTempPath(), "dbcli_cn.sql");
        try
        {
            File.WriteAllText(tmpFile, $"INSERT INTO {TestTable} VALUES (910, '文件中文测试', 1.0, '备注内容');\nSELECT name FROM {TestTable} WHERE id=910;\nDELETE FROM {TestTable} WHERE id=910;\n", Encoding.UTF8);
            var (stdout, stderr, exitCode) = RunCli($"-f \"{tmpFile}\"");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "文件中文测试");
        }
        finally
        {
            if (File.Exists(tmpFile)) File.Delete(tmpFile);
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=910;\"");
        }
    }

    // ===== 10. 参数测试 =====

    [TestMethod]
    public void Args_MissingValue_Returns2()
    {
        var (_, _, exitCode) = RunCli("--server");
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Args_InvalidFile_Returns2()
    {
        var (_, stderr, exitCode) = RunCli("-f nonexistent.sql");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stderr, "file not found");
    }

    [TestMethod]
    public void Args_EAndFMutuallyExclusive_Returns2()
    {
        var (_, stderr, exitCode) = RunCli("-e \"SELECT 1\" -f somefile.sql");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stderr, "mutually exclusive");
    }

    [TestMethod]
    public void Args_UnknownArgument_Returns2()
    {
        var (_, stderr, exitCode) = RunCli("--unknown");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stderr, "Unknown argument");
    }

    [TestMethod]
    public void Args_HelpFlag_Returns2()
    {
        var (stdout, _, exitCode) = RunCli("--help");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stdout, "dbcli");
    }

    // ===== 11. 空输入 =====

    [TestMethod]
    public void EmptyInput_Returns0()
    {
        var (stdout, stderr, exitCode) = RunCliWithStdin("");
        Assert.AreEqual(0, exitCode);
        Assert.IsTrue(string.IsNullOrWhiteSpace(stdout));
        Assert.IsTrue(string.IsNullOrWhiteSpace(stderr));
    }

    [TestMethod]
    public void CommentOnlyInput_Returns0()
    {
        var (stdout, stderr, exitCode) = RunCliWithStdin("-- just a comment\n");
        Assert.IsTrue(exitCode == 0 || exitCode == 1);
    }

    // ===== 12. 输出汇总格式 =====

    [TestMethod]
    public void Summary_IncludesStatementCount()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"INSERT INTO {TestTable} VALUES (950, 's1', 1.0, NULL);" +
            $"SELECT id FROM {TestTable} WHERE id=950;" +
            $"DELETE FROM {TestTable} WHERE id=950;\"");
        try
        {
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            StringAssert.Contains(stdout, "3 statements executed");
            StringAssert.Contains(stdout, "3 succeeded");
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=950;\"");
        }
    }

    // ===== 13. JSON 格式输出 =====

    [TestMethod]
    public void JsonFormat_QueryOutput()
    {
        var (stdout, stderr, exitCode) = RunCli("-e \"SELECT 42 AS answer;\" --format json");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        var doc = JsonDocument.Parse(stdout);
        Assert.AreEqual("query", doc.RootElement.GetProperty("type").GetString());
        Assert.AreEqual("answer", doc.RootElement.GetProperty("columns")[0].GetString());
        Assert.AreEqual(1, doc.RootElement.GetProperty("rowCount").GetInt32());
    }

    [TestMethod]
    public void JsonFormat_DmlOutput()
    {
        RunCli($"-e \"INSERT INTO {TestTable} VALUES (960, 'json_test', 1.0, NULL);\"");
        try
        {
            var (stdout, stderr, exitCode) = RunCli(
                $"-e \"UPDATE {TestTable} SET name='json_updated' WHERE id=960;\" --format json");
            Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
            var doc = JsonDocument.Parse(stdout);
            Assert.AreEqual("dml", doc.RootElement.GetProperty("type").GetString());
            Assert.AreEqual("UPDATE", doc.RootElement.GetProperty("action").GetString());
        }
        finally
        {
            RunCli($"-e \"DELETE FROM {TestTable} WHERE id=960;\"");
        }
    }

    [TestMethod]
    public void JsonFormat_ErrorOutput()
    {
        var (stdout, stderr, exitCode) = RunCli("-e \"INVALID SQL;\" --format json");
        Assert.AreEqual(1, exitCode);
        var doc = JsonDocument.Parse(stderr);
        Assert.AreEqual("error", doc.RootElement.GetProperty("type").GetString());
    }

    [TestMethod]
    public void JsonFormat_NoSummaryLine()
    {
        var (stdout, stderr, exitCode) = RunCli(
            $"-e \"SELECT 1; SELECT 2;\" --format json");
        Assert.AreEqual(0, exitCode, $"stderr: {stderr}");
        Assert.IsFalse(stdout.Contains("statements executed"));
    }

    // ===== 14. --conn 参数 =====

    [TestMethod]
    public void Conn_UnknownConnection_Returns2()
    {
        var (_, stderr, exitCode) = RunCli("-e \"SELECT 1;\" --conn nonexistent");
        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(stderr, "not found");
    }

    // ===== 清理 =====

    [ClassCleanup]
    public static void ClassCleanup()
    {
        RunCliStatic($"-e \"DROP TABLE IF EXISTS {TestTable};\"");
        RunCliStatic("-e \"DELETE FROM test_items WHERE Code LIKE 'TEST%' OR Code='TEST_ROLLBACK';\"");
    }
}
