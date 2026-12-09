using System;
using System.Collections;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.configSetNull(...).</summary>
    public sealed class ConfigSetNullUpdateSetNullOptionStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 262195; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Other; } }
                private readonly UpdateSetNullOption _option;

        /// <summary>
        /// 初始化 ConfigSetNullUpdateSetNullOptionStep 的新实例。
        /// </summary>
        public ConfigSetNullUpdateSetNullOptionStep(UpdateSetNullOption option)
        {
            _option = option;
        }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(0);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder) => builder.Inner.configSetNull(_option);
    }
}
