using System;

namespace mooSQL.data.translation
{
    /// <summary>
    /// 翻译阶段标志。
    /// </summary>
    [Flags]
    public enum TranslationFlags
    {
        /// <summary>无。</summary>
        None = 0,
        /// <summary>表达式翻译。</summary>
        Expression = 1,
        /// <summary>SQL 文本翻译。</summary>
        Sql = 1 << 1,
    }
}
