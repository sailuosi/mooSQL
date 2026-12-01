using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using mooSQL.data.Mapping;
using mooSQL.utils;

namespace mooSQL.data
{
    /// <summary>
    /// 类映射策略
    /// </summary>
    public sealed class DefaultTypeMap : ITypeMap
    {
        private readonly List<FieldInfo> _fields;
        private readonly Type _type;
        private NameCaseMode? _resolvedNameCase;

        MooClient _client;
        /// <summary>
        /// 默认映射
        /// </summary>
        /// <param name="type">Entity type</param>
        public DefaultTypeMap(Type type, MooClient client)
            : this(type, client, matchUnderscores: true)
        {
        }

        /// <summary>
        /// 默认映射
        /// </summary>
        /// <param name="type">Entity type</param>
        /// <param name="client">持有 EntityCash 的客户端</param>
        /// <param name="matchUnderscores">本实例是否开启去下划线/跨风格匹配（不依赖全局静态开关）</param>
        public DefaultTypeMap(Type type, MooClient client, bool matchUnderscores)
        {
            this._client = client;
            if (type is null)
                throw new ArgumentNullException(nameof(type));

            MatchUnderscores = matchUnderscores;
            _fields = GetSettableFields(type);
            Properties = GetSettableProps(type);
            _type = type;
        }

        /// <summary>
        /// 本实例是否允许 User_Id 与 UserId 一类去下划线/跨风格匹配（与静态 <see cref="MatchNamesWithUnderscores"/> 任一为 true 即生效）。
        /// </summary>
        public bool MatchUnderscores { get; set; }

        private bool AllowSmartMatch => MatchNamesWithUnderscores || MatchUnderscores;

        private EntityContext entityContext {
            get {
                return _client.EntityCash;
            }
        }

        /// <summary>
        /// 解析生效的 NameCase：连接显式值 → 方言默认 → Keep（指纹匹配仍可用）。
        /// </summary>
        internal NameCaseMode ResolveNameCase()
        {
            if (_resolvedNameCase.HasValue)
                return _resolvedNameCase.Value;

            var mode = NameCaseMode.Keep;
            try
            {
                var db = _client?.loadDBConfig(0);
                if (db != null)
                {
                    if (db.NameCase != NameCaseMode.None)
                    {
                        mode = db.NameCase;
                    }
                    else if (db.getDialect != null)
                    {
                        var dialect = db.getDialect();
                        var d = dialect?.expression?.DefaultNameCase ?? NameCaseMode.None;
                        if (d != NameCaseMode.None)
                            mode = d;
                    }
                }
            }
            catch
            {
                // 无连接/方言时 Keep；指纹与风格互转仍生效
            }

            _resolvedNameCase = mode;
            return mode;
        }

        private bool NamesEqual(string left, string right)
        {
            if (!AllowSmartMatch)
                return string.Equals(left, right, StringComparison.Ordinal)
                    || string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

            return ColumnNameMatcher.Equals(left, right, ResolveNameCase());
        }

        internal static MethodInfo GetPropertySetterOrThrow(PropertyInfo propertyInfo, Type type)
        {
            return GetPropertySetter(propertyInfo, type) ?? Throw(propertyInfo);


        }
        static MethodInfo Throw(PropertyInfo propertyInfo) => throw new InvalidOperationException("Property setting not found for: " + propertyInfo?.Name);
        internal static MethodInfo GetPropertySetter(PropertyInfo propertyInfo, Type type)
        {
            if (propertyInfo.DeclaringType == type) return propertyInfo.GetSetMethod(true);

            return propertyInfo.DeclaringType.GetProperty(
                   propertyInfo.Name,
                   BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                   Type.DefaultBinder,
                   propertyInfo.PropertyType,
                   propertyInfo.GetIndexParameters().Select(p => p.ParameterType).ToArray(),
                   null).GetSetMethod(true);
        }

        internal static List<PropertyInfo> GetSettableProps(Type t)
        {
            return t
                  .GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                  .Where(p => GetPropertySetter(p, t) != null)
                  .ToList();
        }

        internal static List<FieldInfo> GetSettableFields(Type t)
        {
            return t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).ToList();
        }

        /// <summary>
        /// 寻找最优构造器
        /// </summary>
        /// <param name="names">DataReader列名</param>
        /// <param name="types">DataReader列类型</param>
        /// <returns>匹配的构造器</returns>
        public ConstructorInfo FindConstructor(string[] names, Type[] types, PackUp deserializer)
        {
            var constructors = _type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (ConstructorInfo ctor in constructors.OrderBy(c => c.IsPublic ? 0 : (c.IsPrivate ? 2 : 1)).ThenBy(c => c.GetParameters().Length))
            {
                ParameterInfo[] ctorParameters = ctor.GetParameters();
                if (ctorParameters.Length == 0)
                    return ctor;

                if (ctorParameters.Length != types.Length)
                    continue;
                //这里要注意处理匿名类，如果是匿名类，则所有值均通过构造函数传入
                if (_type.IsAnonymous())
                {
                    if (ctorParameters.Length == types.Length) {
                        return ctor;
                    }
                    
                }
                int i = 0;
                for (; i < ctorParameters.Length; i++)
                {
                    if (NamesEqual(ctorParameters[i].Name, names[i]))
                    {
                        // name match
                    }
                    else
                    {
                        break;
                    }

                    if (types[i] == typeof(byte[]) && ctorParameters[i].ParameterType.FullName == MapperUntils.LinqBinary)
                        continue;
                    var unboxedType = Nullable.GetUnderlyingType(ctorParameters[i].ParameterType) ?? ctorParameters[i].ParameterType;
                    if ((unboxedType != types[i] && !deserializer.HasTypeHandler(unboxedType))
                        && !(unboxedType.IsEnum && Enum.GetUnderlyingType(unboxedType) == types[i])
                        && !(unboxedType == typeof(char) && types[i] == typeof(string))
                        && !(unboxedType.IsEnum && types[i] == typeof(string)))
                    {
                        break;
                    }
                }

                if (i == ctorParameters.Length)
                    return ctor;
            }

            return null;
        }


        /// <summary>
        /// 获取构造函数参数的映射
        /// </summary>
        /// <param name="constructor">要解析的构造函数</param>
        /// <param name="columnName">DataReader 列名</param>
        /// <returns>映射实现</returns>
        public IPropertyMap GetConstructorParameter(ConstructorInfo constructor, string columnName)
        {
            var param = MatchFirstOrDefault(constructor.GetParameters(), columnName, p => p.Name) ?? Throw(columnName);
            return new SimpleMemberMap(columnName, param);


        }
        private static ParameterInfo Throw(string name) => throw new ArgumentException("Constructor parameter not found for " + name);

        private static string mapName(PropertyInfo p) { 
            return p.Name;
        }

        private PropertyInfo loadTypeProp(string columnName) {
            var entitiy = entityContext.getEntityInfo(_type);
            if (entitiy != null)
            {
                //如果能够依据反射特性得到，则使用它，否则，走默认映射。
                if (entitiy.Columns != null && entitiy.Columns.Count > 0)
                {
                    foreach (var col in entitiy.Columns)
                    {
                        if (NamesEqual(col.DbColumnName, columnName)
                            || (!string.IsNullOrEmpty(col.Alias) && NamesEqual(col.Alias, columnName)))
                        {
                            return col.PropertyInfo;
                        }
                    }
                }
            }
            return null;
        }
        /// <summary>
        /// 获取字段的属性映射
        /// </summary>
        /// <param name="columnName">reader字段名</param>
        /// <returns>Mapping implementation</returns>
        public IPropertyMap GetMember(string columnName)
        {
            var col= loadTypeProp(columnName);
            if (col != null) {
                return new SimpleMemberMap(columnName, col);
            }
            var property = MatchFirstOrDefault(Properties, columnName, mapName);

            if (property != null)
                return new SimpleMemberMap(columnName, property);

            // roslyn automatically implemented properties, in particular for get-only properties: <{Name}>k__BackingField;
            var backingFieldName = "<" + columnName + ">k__BackingField";

            FieldInfo field = null;
            foreach (var f in _fields)
            {
                if (NamesEqual(f.Name, columnName) || NamesEqual(f.Name, backingFieldName))
                {
                    field = f;
                    break;
                }
            }

            if (field is null && AllowSmartMatch)
            {
                var effectiveColumnName = columnName.Replace("_", "");
                backingFieldName = "<" + effectiveColumnName + ">k__BackingField";
                foreach (var f in _fields)
                {
                    if (NamesEqual(f.Name, effectiveColumnName) || NamesEqual(f.Name, backingFieldName)
                        || string.Equals(ColumnNameMatcher.Fingerprint(f.Name), ColumnNameMatcher.Fingerprint(columnName), StringComparison.Ordinal))
                    {
                        field = f;
                        break;
                    }
                }
            }

            if (field != null)
                return new SimpleMemberMap(columnName, field);

            return null;
        }
        /// <summary>
        /// 是否允许像 User_Id 这样的列名匹配像 UserId 这样的属性/字段？
        /// </summary>
        public static bool MatchNamesWithUnderscores { get; set; }

        T MatchFirstOrDefault<T>(IList<T> members, string name, Func<T, string> selector) where T : class
        {
            if (members !=null &&  members.Count > 0 )
            {
                foreach (var member in members)
                {
                    if (NamesEqual(name, selector(member)))
                    {
                        return member;
                    }
                }
            }
            return null;
        }

        internal static bool EqualsCI(string x, string y)
            => string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
        internal static bool EqualsCIU(string x, string y)
            => string.Equals(x?.Replace("_", ""), y?.Replace("_", ""), StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// 此类型映射的可设置属性
        /// </summary>
        public List<PropertyInfo> Properties { get; }
    }
}
