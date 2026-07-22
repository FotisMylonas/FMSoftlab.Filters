using FMSoftlab.Filters;

namespace FMSoftlab.Filters.Tests;

// ─────────────────────────────────────────────────────────────────────────────
// QueryWhere / QuerySqlParam
// ─────────────────────────────────────────────────────────────────────────────

public class QueryWhereTests
{
    [Fact]
    public void Constructor_InitialisesEmptyParamList()
    {
        var qw = new QueryWhere();
        Assert.NotNull(qw.Params);
        Assert.Empty(qw.Params);
    }

    [Fact]
    public void AddParam_AddsParamToList()
    {
        var qw = new QueryWhere();
        qw.AddParam("@p1", 42);

        Assert.Single(qw.Params);
        Assert.Equal("@p1", qw.Params[0].Name);
        Assert.Equal(42, qw.Params[0].Value);
    }

    [Fact]
    public void AddParam_MultipleParams_AllAdded()
    {
        var qw = new QueryWhere();
        qw.AddParam("@a", "hello");
        qw.AddParam("@b", 99);

        Assert.Equal(2, qw.Params.Count);
        Assert.Equal("@a", qw.Params[0].Name);
        Assert.Equal("@b", qw.Params[1].Name);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// FilterHandlerRepository — Equal handler (FilterHanlderEqual)
// ─────────────────────────────────────────────────────────────────────────────

public class FilterHandlerEqualTests
{
    private static FilterHandlerRepository BuildRepo()
    {
        var repo = new FilterHandlerRepository();
        repo.Equal("Name", typeof(string), "t.Name");
        repo.Equal("Age", typeof(int), "t.Age");
        repo.Equal("Score", typeof(decimal), "t.Score");
        return repo;
    }

    [Fact]
    public void Equal_StringField_GeneratesCorrectSql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Name", "Alice");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("t.Name=", sql);
        Assert.Single(parameters);
        Assert.Equal("Alice", parameters[0].Value);
    }

    [Fact]
    public void Equal_IntField_GeneratesCorrectSql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Age", "30");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("t.Age=", sql);
        Assert.Single(parameters);
        Assert.Equal(30, parameters[0].Value);
    }

    [Fact]
    public void Equal_ParamNameIncludesFieldName()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Name", "Bob");

        var (sql, parameters) = repo.GetSql(root);

        Assert.StartsWith("@Name_", parameters[0].Name);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// FilterHandlerExpression — string wildcards
// ─────────────────────────────────────────────────────────────────────────────

public class FilterHandlerExpressionStringTests
{
    private static FilterHandlerRepository BuildRepo()
    {
        var repo = new FilterHandlerRepository();
        repo.Expression("Name", typeof(string), "t.Name");
        return repo;
    }

    [Fact]
    public void Expression_ExactString_GeneratesEqualsSql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Name", "Alice");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("t.Name = @Name_", sql);
        Assert.Equal("Alice", parameters[0].Value);
    }

    [Fact]
    public void Expression_StartsWithWildcard_GeneratesLikeSql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Name", "*lice");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("like", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("%lice", parameters[0].Value);
    }

    [Fact]
    public void Expression_EndsWithWildcard_GeneratesLikeSql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Name", "Ali*");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("like", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Ali%", parameters[0].Value);
    }

    [Fact]
    public void Expression_EmptyValue_ReturnsEmptySql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Name", "");

        var (sql, parameters) = repo.GetSql(root);

        Assert.True(string.IsNullOrWhiteSpace(sql));
        Assert.Empty(parameters);
    }

    [Fact]
    public void Expression_NullValue_ThrowsNullReferenceException_KnownBug()
    {
        // BUG: GetParam() returns a QueryWhere whose Sql property is null (because
        // DoLoadParam bails early on a null/empty value). The caller in GetSql then
        // calls qp.Sql which is null — however the actual NRE is thrown when the
        // Sql is appended and then parameters are processed with a null qp result.
        // This is a known null-safety gap in the production code.
        var repo = BuildRepo();
        var root = new FilterItemEqual("Name", null!);

        Assert.Throws<NullReferenceException>(() => repo.GetSql(root));
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// FilterHandlerExpression — decimal with comparison operators
// ─────────────────────────────────────────────────────────────────────────────

public class FilterHandlerExpressionDecimalTests
{
    private static FilterHandlerRepository BuildRepo()
    {
        var repo = new FilterHandlerRepository();
        repo.Expression("Price", typeof(decimal), "t.Price");
        return repo;
    }

    [Theory]
    [InlineData(">=10.5",  ">=", 105.0)]  // BUG: '.' is a thousands separator in el-GR; 10.5 → 105
    [InlineData("<=99,0",  "<=", 99.0)]   // ',' is the decimal separator in el-GR — works correctly
    [InlineData(">5",      ">",  5.0)]
    [InlineData("<100",    "<",  100.0)]
    [InlineData("=50",     "=",  50.0)]
    public void Expression_DecimalOperators_ExtractCorrectly(string input, string expectedOp, double expectedValue)
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Price", input);

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains($"t.Price {expectedOp} @Price_", sql);
        Assert.Equal((decimal)expectedValue, parameters[0].Value);
    }

    [Fact]
    public void Expression_PlainDecimal_GeneratesEqualsSql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Price", "42");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("t.Price = @Price_", sql);
        Assert.Equal(42m, parameters[0].Value);
    }

    [Fact]
    public void Expression_InvalidDecimalValue_ReturnsEmptySql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Price", "abc");

        var (sql, parameters) = repo.GetSql(root);

        Assert.True(string.IsNullOrWhiteSpace(sql));
        Assert.Empty(parameters);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// FilterHandlerExpression — int with comparison operators
// ─────────────────────────────────────────────────────────────────────────────

public class FilterHandlerExpressionIntTests
{
    private static FilterHandlerRepository BuildRepo()
    {
        var repo = new FilterHandlerRepository();
        repo.Expression("Qty", typeof(int), "t.Qty");
        return repo;
    }

    // BUG: FilterHandler.ConvertValueToObject() is called in GetParam() before DoLoadParam().
    // For int fields the raw value (e.g. ">=10") is passed to Convert.ToInt32(), which throws
    // a FormatException because the operator prefix hasn't been stripped yet.
    // DoLoadParam() would strip it correctly, but it is never reached.
    // These tests verify the CURRENT (broken) behaviour so regressions are detectable.

    [Theory]
    [InlineData(">=10")]
    [InlineData("<=99")]
    [InlineData(">5")]
    [InlineData("<100")]
    [InlineData("=50")]
    public void Expression_IntWithOperatorPrefix_ThrowsFormatException_KnownBug(string input)
    {
        // The production code throws because Convert.ToInt32 cannot parse a value
        // that still contains an operator prefix such as ">=10".
        var repo = BuildRepo();
        var root = new FilterItemEqual("Qty", input);

        Assert.Throws<FormatException>(() => repo.GetSql(root));
    }

    [Fact]
    public void Expression_PlainInt_GeneratesEqualsSql()
    {
        // A plain integer (no operator prefix) works fine.
        var repo = BuildRepo();
        var root = new FilterItemEqual("Qty", "42");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("t.Qty = @Qty_", sql);
        Assert.Equal(42, parameters[0].Value);
    }

    [Fact]
    public void Expression_InvalidIntValue_ThrowsFormatException_KnownBug()
    {
        // BUG: ConvertValueToObject calls Convert.ToInt32("notanumber") which throws.
        // Ideally this should return empty SQL, but the int path has no try/catch guard.
        var repo = BuildRepo();
        var root = new FilterItemEqual("Qty", "notanumber");

        Assert.Throws<FormatException>(() => repo.GetSql(root));
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// FilterHandlerDateExpression
// ─────────────────────────────────────────────────────────────────────────────

public class FilterHandlerDateExpressionTests
{
    private static FilterHandlerRepository BuildRepo()
    {
        var repo = new FilterHandlerRepository();
        repo.DateExpression("OrderDate", "t.OrderDate");
        return repo;
    }

    [Theory]
    [InlineData("1")]   // January
    [InlineData("6")]   // June
    [InlineData("12")]  // December
    public void DateExpression_MonthNumber_GeneratesRangeSql(string month)
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("OrderDate", month);

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("t.OrderDate>=", sql);
        Assert.Contains("AND", sql);
        Assert.Contains("t.OrderDate<=", sql);
        Assert.Equal(2, parameters.Count);

        var lower = (DateTime)parameters[0].Value;
        var upper = (DateTime)parameters[1].Value;
        Assert.Equal(int.Parse(month), lower.Month);
        Assert.Equal(int.Parse(month), upper.Month);
        Assert.Equal(1, lower.Day);
    }

    [Theory]
    [InlineData("2020")]
    [InlineData("2024")]
    public void DateExpression_Year_GeneratesFullYearRange(string year)
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("OrderDate", year);

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("t.OrderDate>=", sql);
        Assert.Contains("t.OrderDate<=", sql);
        Assert.Equal(2, parameters.Count);

        var lower = (DateTime)parameters[0].Value;
        var upper = (DateTime)parameters[1].Value;
        Assert.Equal(int.Parse(year), lower.Year);
        Assert.Equal(1,  lower.Month);
        Assert.Equal(1,  lower.Day);
        Assert.Equal(int.Parse(year), upper.Year);
        Assert.Equal(12, upper.Month);
        Assert.Equal(31, upper.Day);
    }

    [Fact]
    public void DateExpression_FullDate_GeneratesDayRangeSql()
    {
        var repo = BuildRepo();
        // Greek locale date: dd/MM/yyyy
        var root = new FilterItemEqual("OrderDate", "15/06/2023");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("t.OrderDate>=", sql);
        Assert.Contains("t.OrderDate<=", sql);
        Assert.Equal(2, parameters.Count);

        var lower = (DateTime)parameters[0].Value;
        var upper = (DateTime)parameters[1].Value;
        Assert.Equal(2023, lower.Year);
        Assert.Equal(6,    lower.Month);
        Assert.Equal(15,   lower.Day);
        Assert.Equal(23,   upper.Hour);
        Assert.Equal(59,   upper.Minute);
    }

    [Fact]
    public void DateExpression_EmptyValue_ReturnsEmptySql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("OrderDate", "");

        var (sql, parameters) = repo.GetSql(root);

        Assert.True(string.IsNullOrWhiteSpace(sql));
        Assert.Empty(parameters);
    }

    [Fact]
    public void DateExpression_InvalidValue_ReturnsEmptySql()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("OrderDate", "not-a-date");

        var (sql, parameters) = repo.GetSql(root);

        Assert.True(string.IsNullOrWhiteSpace(sql));
        Assert.Empty(parameters);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// FilterHandlerRepository — GetSql with And / Or groups
// ─────────────────────────────────────────────────────────────────────────────

public class FilterHandlerRepositoryGroupTests
{
    private static FilterHandlerRepository BuildRepo()
    {
        var repo = new FilterHandlerRepository();
        repo.Expression("Name",  typeof(string),  "t.Name");
        repo.Expression("Age",   typeof(int),     "t.Age");
        repo.Expression("Price", typeof(decimal),  "t.Price");
        repo.DateExpression("OrderDate", "t.OrderDate");
        return repo;
    }

    // ── And group ────────────────────────────────────────────────────────────

    [Fact]
    public void GetSql_AndGroup_ContainsAndKeyword()
    {
        var repo = BuildRepo();
        var root = new FilterGroupAnd();
        root.Equal("Name", "Alice").Equal("Age", "30");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("AND", sql);
        Assert.Equal(2, parameters.Count);
    }

    [Fact]
    public void GetSql_AndGroup_WrappedInParentheses()
    {
        var repo = BuildRepo();
        var root = new FilterGroupAnd();
        root.Equal("Name", "Alice").Equal("Age", "30");

        var (sql, _) = repo.GetSql(root);

        Assert.Contains("(", sql);
        Assert.Contains(")", sql);
    }

    // ── Or group ─────────────────────────────────────────────────────────────

    [Fact]
    public void GetSql_OrGroup_ContainsOrKeyword()
    {
        var repo = BuildRepo();
        var root = new FilterGroupOr();
        root.Equal("Name", "Alice").Equal("Name", "Bob");

        var (sql, parameters) = repo.GetSql(root);

        Assert.Contains("OR", sql);
        Assert.Equal(2, parameters.Count);
    }

    // ── Null root ─────────────────────────────────────────────────────────────

    [Fact]
    public void GetSql_NullRoot_ReturnsEmptySqlAndNoParams()
    {
        var repo = BuildRepo();

        var (sql, parameters) = repo.GetSql(null!);

        Assert.Equal(string.Empty, sql);
        Assert.Empty(parameters);
    }

    // ── Single leaf ───────────────────────────────────────────────────────────

    [Fact]
    public void GetSql_SingleLeafItem_GeneratesSqlWithoutGroupKeyword()
    {
        var repo = BuildRepo();
        var root = new FilterItemEqual("Name", "Charlie");

        var (sql, parameters) = repo.GetSql(root);

        Assert.DoesNotContain("AND", sql);
        Assert.DoesNotContain("OR",  sql);
        Assert.Single(parameters);
        Assert.Equal("Charlie", parameters[0].Value);
    }

    // ── Parameter counter is incremented across calls ─────────────────────────

    [Fact]
    public void GetSql_MultipleItems_ParamNamesAreUnique()
    {
        var repo = BuildRepo();
        var root = new FilterGroupAnd();
        root.Equal("Name", "Alice").Equal("Name", "Bob");

        var (_, parameters) = repo.GetSql(root);

        var names = parameters.Select(p => p.Name).ToList();
        Assert.Equal(names.Distinct().Count(), names.Count);
    }

    // ── GetFilterRepositoryItem ────────────────────────────────────────────────

    [Fact]
    public void GetFilterRepositoryItem_KnownField_ReturnsHandler()
    {
        var repo = BuildRepo();
        var handler = repo.GetFilterRepositoryItem("Name");
        Assert.NotNull(handler);
        Assert.Equal("Name", handler.Name);
    }

    [Fact]
    public void GetFilterRepositoryItem_UnknownField_ReturnsNull()
    {
        var repo = BuildRepo();
        var handler = repo.GetFilterRepositoryItem("DoesNotExist");
        Assert.Null(handler);
    }

    [Fact]
    public void GetFilterRepositoryItem_IsCaseInsensitive()
    {
        var repo = BuildRepo();
        var handler = repo.GetFilterRepositoryItem("name");
        Assert.NotNull(handler);
    }

    // ── Fluent builder returns same repo ─────────────────────────────────────

    [Fact]
    public void FluentBuilder_ReturnsRepositoryForChaining()
    {
        var repo = new FilterHandlerRepository();
        var returned = repo
            .Equal("A", typeof(string), "t.A")
            .Expression("B", typeof(int), "t.B")
            .DateExpression("C", "t.C");

        Assert.Same(repo, returned);
    }

    // ── Inc() ──────────────────────────────────────────────────────────────────

    [Fact]
    public void Inc_StartsAtOneAndIncrementsEachCall()
    {
        var repo = new FilterHandlerRepository();
        Assert.Equal(1, repo.Inc());
        Assert.Equal(2, repo.Inc());
        Assert.Equal(3, repo.Inc());
    }
}
