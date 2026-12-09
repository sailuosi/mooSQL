using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.configResultColumnName(...).</summary>
    public sealed class ConfigResultColumnNameStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 262196; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Other; } }
        private readonly ResultColumnNameMode _option;

        /// <summary>
        /// 初始化 ConfigResultColumnNameStep 的新实例。
        /// </summary>
        public ConfigResultColumnNameStep(ResultColumnNameMode option)
        {
            _option = option;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add((int)_option);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.configResultColumnName(_option);
    }
}
