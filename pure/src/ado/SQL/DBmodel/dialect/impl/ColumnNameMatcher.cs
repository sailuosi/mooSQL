using System;

namespace mooSQL.data.Mapping
{
    /// <summary>
    /// reader 列名与实体 SooColumn / 属性名的智能匹配：
    /// 精确 → 忽略大小写 → NameCase 规范化 → Pascal/camel/snake 互转 → 去下划线指纹。
    /// </summary>
    public static class ColumnNameMatcher
    {
        /// <summary>
        /// 判断两个标识符在当前命名策略下是否视为同一列。
        /// </summary>
        /// <param name="left">一侧名称（如 reader 列名）。</param>
        /// <param name="right">另一侧名称（如 DbColumnName / Alias / 属性名）。</param>
        /// <param name="caseMode">连接/方言解析后的 <see cref="NameCaseMode"/>；None 时仅跳过第 3 步规范化比较。</param>
        public static bool Equals(string left, string right, NameCaseMode caseMode)
        {
            if (left is null || right is null)
                return false;
            if (string.Equals(left, right, StringComparison.Ordinal))
                return true;
            if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase))
                return true;

            if (caseMode == NameCaseMode.ToLower || caseMode == NameCaseMode.ToUpper)
            {
                var a = ApplyNameCase(left, caseMode);
                var b = ApplyNameCase(right, caseMode);
                if (string.Equals(a, b, StringComparison.Ordinal))
                    return true;
            }

            if (StyleEquals(left, right))
                return true;

            return string.Equals(Fingerprint(left), Fingerprint(right), StringComparison.Ordinal);
        }

        /// <summary>
        /// 与 <see cref="SQLExpression"/> 内部 ApplyNameCase 同语义（Keep/None 原样）。
        /// </summary>
        public static string ApplyNameCase(string ident, NameCaseMode caseMode)
        {
            if (string.IsNullOrEmpty(ident))
                return ident;
            switch (caseMode)
            {
                case NameCaseMode.ToUpper:
                    return ident.ToUpperInvariant();
                case NameCaseMode.ToLower:
                    return ident.ToLowerInvariant();
                default:
                    return ident;
            }
        }

        /// <summary>
        /// 去掉下划线后的小写指纹，用于 Kkb_Id ↔ kkb_id ↔ KkbId。
        /// </summary>
        public static string Fingerprint(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name ?? "";
            return name.Replace("_", "").ToLowerInvariant();
        }

        static bool StyleEquals(string left, string right)
        {
            // snake ↔ pascal ↔ camel（任一侧转成三种风格后忽略大小写比较）
            var leftSnake = EntityNameConvert.ToSnakeCase(left);
            var rightSnake = EntityNameConvert.ToSnakeCase(right);
            if (string.Equals(leftSnake, rightSnake, StringComparison.OrdinalIgnoreCase))
                return true;

            var leftPascal = EntityNameConvert.ToPascalCase(left);
            var rightPascal = EntityNameConvert.ToPascalCase(right);
            if (string.Equals(leftPascal, rightPascal, StringComparison.OrdinalIgnoreCase))
                return true;

            var leftCamel = EntityNameConvert.ToCamelCase(left);
            var rightCamel = EntityNameConvert.ToCamelCase(right);
            if (string.Equals(leftCamel, rightCamel, StringComparison.OrdinalIgnoreCase))
                return true;

            // 交叉：一侧 snake 对另一侧原名的 snake 等已覆盖；再比一侧转 snake 对另一侧原样（忽略大小写）
            if (string.Equals(leftSnake, right, StringComparison.OrdinalIgnoreCase)
                || string.Equals(rightSnake, left, StringComparison.OrdinalIgnoreCase)
                || string.Equals(leftPascal, right, StringComparison.OrdinalIgnoreCase)
                || string.Equals(rightPascal, left, StringComparison.OrdinalIgnoreCase)
                || string.Equals(leftCamel, right, StringComparison.OrdinalIgnoreCase)
                || string.Equals(rightCamel, left, StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }
    }
}
