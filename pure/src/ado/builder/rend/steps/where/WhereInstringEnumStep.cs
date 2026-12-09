using System.Collections;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereIn(...).</summary>
    public sealed class WhereInstringEnumStep : WhereListStep, ILiveBindStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196713; } }

        private readonly IEnumerable _values;

        /// <summary>
        /// 初始化 WhereInstringEnumStep 的新实例。
        /// </summary>
        public WhereInstringEnumStep(string key, IEnumerable values)
            : base(key, values)
        {
            _values = values;
        }

        /// <summary>
        /// CollectLive。
        /// </summary>
        public IDelayPara CollectLive(SQLBuilder builder)
        {
            if (_values == null) return null;
            return builder.Inner.CreateDelayWhereIn(Key, " IN ", () => WhereListBag.newBag(_values, builder.DBLive));
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            if (_values == null) return;
            builder.Inner.whereLiveInList(Key, " IN ", () => WhereListBag.newBag(_values, builder.DBLive));
        }
    }
}
