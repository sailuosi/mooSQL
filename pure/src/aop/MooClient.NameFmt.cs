using System;
using mooSQL.data.Mapping;

namespace mooSQL.data
{
    public partial class MooClient
    {
        /// <summary>
        /// 注册表级 <c>FmtKey</c> 命名转换（委托 <see cref="EntityNameConvert.Register"/>）。
        /// </summary>
        /// <example>
        /// client.RegisterNameFmt("acme", s =&gt; "t_" + EntityNameConvert.ToSnakeCase(s));
        /// </example>
        public MooClient RegisterNameFmt(string key, Func<string, string> convert)
        {
            EntityNameConvert.Register(key, convert);
            return this;
        }
    }
}
