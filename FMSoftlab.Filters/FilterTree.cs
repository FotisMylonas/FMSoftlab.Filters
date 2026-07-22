using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace FMSoftlab.Filters
{

    public enum FilterItemType { None, And, Or, Equal, NotEqual, GreaterThan, LessThan, GreaterThanOrEqual, LessThanOrEqual, BeginsWith, Contains, IsNull, IsNotNull, In, NotIn };
    public class FilterItem
    {
        public FilterItemType Type { get; set; }
        public string Field { get; set; }
        public string Value { get; set; }
        public List<FilterItem> Items { get; }

        public FilterItem(
            FilterItemType type,
            string field,
            string value)
        {
            Items = new List<FilterItem>();
            Type=type;
            Field=field;
            Value=value;
        }

        public FilterItem And()
        {
            var fi = new FilterGroupAnd();
            Items.Add(fi);
            return fi;
        }
        public FilterItem Or()
        {
            var fi = new FilterGroupOr();
            Items.Add(fi);
            return fi;
        }
        public FilterItem Equal(string field, string value)
        {
            var fi = new FilterItemEqual(field, value);
            Items.Add(fi);
            return this;
        }
        public static FilterItem FromJson(string json)
        {
            FilterItem res = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return res;
            }
            res = JsonConvert.DeserializeObject<FilterItem>(json);
            return res;
        }
    }

    public class FilterGroupAnd : FilterItem
    {
        public FilterGroupAnd() : base(FilterItemType.And, "And", "And")
        {

        }
    }
    public class FilterGroupOr : FilterItem
    {
        public FilterGroupOr() : base(FilterItemType.Or, "Or", "Or")
        {

        }
    }
    public class FilterItemEqual : FilterItem
    {
        public FilterItemEqual(string field, string value) : base(FilterItemType.Equal, field, value)
        {

        }
    }
}