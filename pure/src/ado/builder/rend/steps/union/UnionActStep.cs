using System;

namespace mooSQL.data
{
    /// <summary>
    /// 表示 UnionActStep。
    /// </summary>
    public sealed class UnionActStep : StepBase
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 327749; } }
        /// <summary>
        /// 获取或设置 Kind。
        /// </summary>
        public override StepKind Kind { get { return StepKind.Union; } }

        private readonly Action<SQLBuilder> _doUnion;
        /// <summary>
        /// 初始化 UnionActStep 的新实例。
        /// </summary>
        public UnionActStep(Action<SQLBuilder> doUnion) { _doUnion = doUnion; }
        /// <summary>
        /// ContributeHash。
        /// </summary>
        public override void ContributeHash(ref ScriptHash hc, string paraRule, ref bool opened)
        {
            hc.Add(Id);
            hc.Add(1);
        }
        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            builder.Inner.union(inner =>
            {
                var facade = SQLBuilder.Attach(inner.Inner, materializing: true);
                _doUnion(facade);
            });
        }
    }
}
