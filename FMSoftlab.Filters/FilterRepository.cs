using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace FMSoftlab.Filters
{
    public class QuerySqlParam
    {
        public string Name { get; set; }
        public object Value { get; set; }
    }
    public class QueryWhere
    {
        public string Sql { get; set; }
        public List<QuerySqlParam> Params { get; set; }

        public void AddParam(string name, object value)
        {
            Params.Add(new QuerySqlParam() { Name = name, Value = value });
        }
        public QueryWhere()
        {
            Params=new List<QuerySqlParam>();
        }
    }
    public abstract class FilterHandler
    {
        private readonly FilterHandlerRepository _repository;
        public string Name { get; set; }
        public Type DataType { get; set; }
        public string LeftExpression { get; set; }
        public FilterHandler(FilterHandlerRepository repository, string name, Type dataType, string leftExpression)
        {
            Name = name;
            DataType = dataType;
            LeftExpression = leftExpression;
            _repository=repository;
        }
        public QueryWhere GetSql(FilterItem filterItem)
        {
            QueryWhere res = GetParam(filterItem);
            return res;
        }
        protected string GetParamName()
        {
            int id = _repository.Inc();
            string s = $@"@{Name}_{id}";
            return s;
        }
        protected object ConvertValueToObject(FilterItem filterItem)
        {
            object res = null;
            switch (Type.GetTypeCode(DataType))
            {
                case TypeCode.String:
                    res=Convert.ToString(filterItem.Value);
                    break;
                case TypeCode.Int16:
                    res=Convert.ToInt16(filterItem.Value);
                    break;
                case TypeCode.UInt16:
                    res=Convert.ToUInt16(filterItem.Value);
                    break;
                case TypeCode.Int32:
                    res=Convert.ToInt32(filterItem.Value);
                    break;
                case TypeCode.UInt32:
                    res=Convert.ToUInt32(filterItem.Value);
                    break;
                case TypeCode.Int64:
                    res=Convert.ToInt32(filterItem.Value);
                    break;
                case TypeCode.UInt64:
                    res=Convert.ToUInt64(filterItem.Value);
                    break;
                default:
                    res=filterItem.Value;
                    break;
            };
            return res;
        }

        public QueryWhere GetParam(FilterItem filterItem)
        {
            QueryWhere res = null;
            object value = ConvertValueToObject(filterItem);
            if (value is null)
            {
                return null;
            }
            res=new QueryWhere();
            DoLoadParam(res, filterItem);
            return res;
        }
        protected abstract void DoLoadParam(QueryWhere where, FilterItem filterItem);
    }
    public class FilterHandlerExpression : FilterHandler
    {
        public FilterHandlerExpression(FilterHandlerRepository repository, string name, Type dataType, string leftExpression) : base(repository, name, dataType, leftExpression)
        {

        }
        private static string ExtractDigitsAndSpecialCharsUsingRegex(string input)
        {
            // Use a regular expression to find all digits and specified special characters
            var matches = Regex.Matches(input, @"[\d\.,\+\-]");

            string result = string.Join("", matches.Cast<Match>().Where(w => w.Success).Select(s => s.Value));

            return result;
        }

        private string GetOperator(string paramValue)
        {
            // Dictionary to map prefixes to their operators
            var operatorMap = new Dictionary<string, string>
            {
                { ">=", ">=" },
                { "<=", "<=" },
                { ">", ">" },
                { "<", "<" },
                { "=", "=" }
            };

            foreach (var entry in operatorMap)
            {
                if (paramValue.StartsWith(entry.Key))
                {
                    return entry.Value;
                }
            }
            return "="; // Or throw an exception or handle as needed
        }
        protected override void DoLoadParam(QueryWhere where, FilterItem filterItem)
        {
            if (string.IsNullOrWhiteSpace(filterItem.Value))
            {
                return;
            }
            string paramName = GetParamName();
            string op = @"=";
            string paramValue = filterItem.Value;
            if (DataType==typeof(string))
            {
                if (paramValue.StartsWith("*"))
                {
                    op = @"like";
                    char[] charArray = paramValue.ToCharArray();
                    charArray[0] = '%';
                    paramValue = new string(charArray);
                }
                if (paramValue.EndsWith("*"))
                {
                    op = @"like";
                    char[] charArray = paramValue.ToCharArray();
                    charArray[paramValue.Length-1] = '%';
                    paramValue = new string(charArray);
                }
                string sql = $"({LeftExpression} {op} {paramName})";
                where.Sql=sql;
                where.AddParam(paramName, paramValue);
            }
            if (DataType==typeof(decimal))
            {
                op=GetOperator(paramValue);
                paramValue=ExtractDigitsAndSpecialCharsUsingRegex(paramValue);
                CultureInfo greekCulture = new CultureInfo("el-GR");
                if (decimal.TryParse(paramValue, NumberStyles.Number, greekCulture, out decimal value))
                {
                    string sql = $"({LeftExpression} {op} {paramName})";
                    where.Sql=sql;
                    where.AddParam(paramName, value);
                }
            }
            if (DataType==typeof(int))
            {
                op=GetOperator(paramValue);
                paramValue=ExtractDigitsAndSpecialCharsUsingRegex(paramValue);
                CultureInfo greekCulture = new CultureInfo("el-GR");
                if (int.TryParse(paramValue, NumberStyles.Number, greekCulture, out int value))
                {
                    string sql = $"({LeftExpression} {op} {paramName})";
                    where.Sql=sql;
                    where.AddParam(paramName, value);
                }
            }
        }
    }

    public class FilterHandlerDateExpression : FilterHandler
    {
        public FilterHandlerDateExpression(FilterHandlerRepository repository, string name, string leftExpression) : base(repository, name, typeof(DateTime), leftExpression)
        {

        }
        protected override void DoLoadParam(QueryWhere where, FilterItem filterItem)
        {
            if (string.IsNullOrWhiteSpace(filterItem.Value))
            {
                return;
            }
            string paramValue = filterItem.Value;
            CultureInfo greekCulture = new CultureInfo("el-GR");
            if (int.TryParse(paramValue, out int datepart))
            {
                if (datepart>0 && datepart<=12)
                {
                    string paramName1 = GetParamName();
                    string paramName2 = GetParamName();
                    where.AddParam(paramName1, new DateTime(DateTime.Now.Year, datepart, 1));
                    where.AddParam(paramName2, new DateTime(DateTime.Now.Year, datepart, 28));
                    string sql = $"({LeftExpression}>={paramName1} AND {LeftExpression}<={paramName2})";
                    where.Sql=sql;
                }
                else if (datepart>=1950)
                {
                    string paramName1 = GetParamName();
                    string paramName2 = GetParamName();
                    where.AddParam(paramName1, new DateTime(datepart, 1, 1));
                    where.AddParam(paramName2, new DateTime(datepart, 12, 31));
                    string sql = $"({LeftExpression}>={paramName1} AND {LeftExpression}<={paramName2})";
                    where.Sql=sql;
                }
            }
            else if (DateTime.TryParse(paramValue, greekCulture, DateTimeStyles.None, out DateTime datetime))
            {
                string paramName1 = GetParamName();
                string paramName2 = GetParamName();
                where.AddParam(paramName1, datetime.Date);
                where.AddParam(paramName2, datetime.Date.AddHours(23).AddMinutes(59).AddSeconds(59));
                string sql = $"({LeftExpression}>={paramName1} AND {LeftExpression}<={paramName2})";
                where.Sql=sql;
            }
        }
    }

    public class FilterHanlderEqual : FilterHandler
    {
        public FilterHanlderEqual(FilterHandlerRepository repository, string name, Type dataType, string leftExpression) : base(repository, name, dataType, leftExpression)
        {

        }
        protected override void DoLoadParam(QueryWhere where, FilterItem filterItem)
        {
            string paramName = GetParamName();
            object paramValue = ConvertValueToObject(filterItem);
            string sql = $"({LeftExpression}={paramName})";
            where.Sql=sql;
            where.AddParam(paramName, paramValue);
        }
    }
    public class FilterHandlerRepository
    {
        private int _id = 0;
        private readonly List<FilterHandler> _filterHandlers;
        public FilterHandlerRepository()
        {
            _filterHandlers = new List<FilterHandler>();
        }

        public int Inc()
        {
            _id++;
            return _id;
        }
        public FilterHandlerRepository Equal(string name, Type dataType, string leftExpression)
        {
            FilterHanlderEqual eq = new FilterHanlderEqual(this, name, dataType, leftExpression);
            _filterHandlers.Add(eq);
            return this;
        }
        public FilterHandlerRepository Expression(string name, Type dataType, string leftExpression)
        {
            FilterHandlerExpression expr = new FilterHandlerExpression(this, name, dataType, leftExpression);
            _filterHandlers.Add(expr);
            return this;
        }
        public FilterHandlerRepository DateExpression(string name, string leftExpression)
        {
            FilterHandlerDateExpression expr = new FilterHandlerDateExpression(this, name, leftExpression);
            _filterHandlers.Add(expr);
            return this;
        }
        public FilterHandler GetFilterRepositoryItem(string name)
        {
            FilterHandler res = _filterHandlers.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            return res;
        }
        public (string sql, List<QuerySqlParam> parameters) GetSql(FilterItem root)
        {
            string sql = string.Empty;
            List<QuerySqlParam> parameters = new List<QuerySqlParam>();
            if (root is null)
                return (sql, parameters);
            StringBuilder sb = new StringBuilder();
            if (root.Type==FilterItemType.Or
                || root.Type==FilterItemType.And
                )
            {
                string logicalOp = root.Type.ToString().ToUpper();
                var items = root.Items;
                if (items?.Count()>0)
                {
                    sb.AppendLine("(");
                    foreach (FilterItem item in items)
                    {
                        if (item.Type==FilterItemType.Or
                            || item.Type==FilterItemType.And
                            )
                        {
                            var childs = GetSql(item);
                            sb.AppendLine(childs.sql);
                            parameters.AddRange(childs.parameters);
                        }
                        else
                        {
                            FilterHandler frep = GetFilterRepositoryItem(item.Field);
                            var qp = frep.GetSql(item);
                            sb.AppendLine(qp.Sql);
                            parameters.AddRange(qp.Params);
                            if (item!=items.Last())
                            {
                                sb.AppendLine($"{logicalOp}");
                            }
                        }
                    }
                    sb.AppendLine(")");
                }
            }
            else
            {
                FilterHandler frep = GetFilterRepositoryItem(root.Field);
                var qp = frep.GetSql(root);
                sb.AppendLine(qp.Sql);
                parameters.AddRange(qp.Params);
            }
            sql=sb.ToString();
            return (sql, parameters);
        }
    }
}