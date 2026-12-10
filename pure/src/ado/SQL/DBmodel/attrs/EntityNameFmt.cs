namespace mooSQL.data
{
    /// <summary>
    /// 实体表/列隐式命名风格（特性未写 Name 时生效）。
    /// </summary>
    public enum EntityNameFmt
    {
        /// <summary>不启用表级策略，回退 Analyser 全局钩子。</summary>
        None = 0,

        /// <summary>大驼峰：created_at → CreatedAt。</summary>
        PascalCase = 1,

        /// <summary>小驼峰：CreatedAt → createdAt。</summary>
        CamelCase = 2,

        /// <summary>下划线小写：CreatedAt → created_at。</summary>
        SnakeCase = 3,
    }
}
