using System;
using System.Collections.Concurrent;
using System.Text;
using mooSQL.data;

namespace mooSQL.data.Mapping
{
    /// <summary>
    /// 实体表名/列名风格转换（Pascal / camel / snake）与 FmtKey 注册表。
    /// </summary>
    public static class EntityNameConvert
    {
        static readonly ConcurrentDictionary<string, Func<string, string>> _fmtKeys =
            new ConcurrentDictionary<string, Func<string, string>>(StringComparer.OrdinalIgnoreCase);

        static EntityNameConvert()
        {
            _fmtKeys["PascalCase"] = ToPascalCase;
            _fmtKeys["CamelCase"] = ToCamelCase;
            _fmtKeys["SnakeCase"] = ToSnakeCase;
            _fmtKeys["snake"] = ToSnakeCase;
            _fmtKeys["snake_case"] = ToSnakeCase;
        }

        /// <summary>
        /// 注册或覆盖 FmtKey 转换器（进程级；转换应为无状态纯函数）。
        /// </summary>
        public static void Register(string key, Func<string, string> convert)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("key is required.", nameof(key));
            if (convert == null)
                throw new ArgumentNullException(nameof(convert));
            _fmtKeys[key.Trim()] = convert;
        }

        /// <summary>
        /// 按枚举解析内置转换；<see cref="EntityNameFmt.None"/> 返回 null。
        /// </summary>
        public static Func<string, string> Resolve(EntityNameFmt fmt)
        {
            switch (fmt)
            {
                case EntityNameFmt.PascalCase:
                    return ToPascalCase;
                case EntityNameFmt.CamelCase:
                    return ToCamelCase;
                case EntityNameFmt.SnakeCase:
                    return ToSnakeCase;
                default:
                    return null;
            }
        }

        /// <summary>
        /// 按 FmtKey 查找转换器；未注册返回 false。
        /// </summary>
        public static bool TryResolve(string fmtKey, out Func<string, string> convert)
        {
            convert = null;
            if (string.IsNullOrWhiteSpace(fmtKey))
                return false;
            return _fmtKeys.TryGetValue(fmtKey.Trim(), out convert);
        }

        /// <summary>
        /// 按 FmtKey 解析转换器；未注册抛错。
        /// </summary>
        public static Func<string, string> Resolve(string fmtKey)
        {
            if (string.IsNullOrWhiteSpace(fmtKey))
                throw new ArgumentException("fmtKey is required.", nameof(fmtKey));
            var key = fmtKey.Trim();
            if (_fmtKeys.TryGetValue(key, out var convert))
                return convert;
            throw new InvalidOperationException(
                "Name format '" + key + "' is not registered. Call RegisterNameFmt(\"" + key + "\", ...) or EntityNameConvert.Register.");
        }

        /// <summary>
        /// 从表特性解析命名风格：FmtKey 优先于 Fmt；均未启用返回 null。
        /// </summary>
        public static Func<string, string> ResolveFromTable(SooTableAttribute attr)
        {
            if (attr == null)
                return null;
            if (!string.IsNullOrWhiteSpace(attr.FmtKey))
                return Resolve(attr.FmtKey);
            return Resolve(attr.Fmt);
        }

        /// <summary>
        /// 转为下划线小写：CreatedAt / createdAt → created_at。
        /// </summary>
        public static string ToSnakeCase(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name;

            var sb = new StringBuilder(name.Length + 8);
            for (int i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (c == '_')
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != '_')
                        sb.Append('_');
                    continue;
                }

                if (char.IsUpper(c))
                {
                    if (i > 0)
                    {
                        var prev = name[i - 1];
                        var nextIsLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
                        if (char.IsLower(prev) || (char.IsDigit(prev)) || (char.IsUpper(prev) && nextIsLower))
                        {
                            if (sb.Length > 0 && sb[sb.Length - 1] != '_')
                                sb.Append('_');
                        }
                    }
                    sb.Append(char.ToLowerInvariant(c));
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// 转为大驼峰：created_at / createdAt → CreatedAt。
        /// </summary>
        public static string ToPascalCase(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name;

            var parts = SplitNameParts(name);
            if (parts.Count == 0)
                return name;

            var sb = new StringBuilder(name.Length);
            foreach (var part in parts)
            {
                if (part.Length == 0)
                    continue;
                sb.Append(char.ToUpperInvariant(part[0]));
                if (part.Length > 1)
                    sb.Append(part.Substring(1).ToLowerInvariant());
            }
            return sb.ToString();
        }

        /// <summary>
        /// 转为小驼峰：CreatedAt / created_at → createdAt。
        /// </summary>
        public static string ToCamelCase(string name)
        {
            var pascal = ToPascalCase(name);
            if (string.IsNullOrEmpty(pascal))
                return pascal;
            if (pascal.Length == 1)
                return pascal.ToLowerInvariant();
            return char.ToLowerInvariant(pascal[0]) + pascal.Substring(1);
        }

        static System.Collections.Generic.List<string> SplitNameParts(string name)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (name.IndexOf('_') >= 0)
            {
                foreach (var p in name.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries))
                    parts.Add(p);
                return parts;
            }

            var sb = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (i > 0 && char.IsUpper(c))
                {
                    var prevUpper = char.IsUpper(name[i - 1]);
                    var nextLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
                    if (!prevUpper || nextLower)
                    {
                        parts.Add(sb.ToString());
                        sb.Clear();
                    }
                }
                sb.Append(c);
            }
            if (sb.Length > 0)
                parts.Add(sb.ToString());
            return parts;
        }
    }
}
