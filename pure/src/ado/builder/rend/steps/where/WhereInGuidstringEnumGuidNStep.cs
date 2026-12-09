using System;
using System.Collections.Generic;

namespace mooSQL.data
{
    /// <summary>对应 SQLBuilder.whereInGuid(...)。</summary>
    public sealed class WhereInGuidstringEnumGuidNStep : WhereListStep, ILiveBindStep
    {
        /// <summary>
        /// 获取或设置 Id。
        /// </summary>
        public override int Id { get { return 196710; } }

        private readonly IEnumerable<Guid?> _OIDs;

        /// <summary>
        /// 初始化 WhereInGuidstringEnumGuidNStep 的新实例。
        /// </summary>
        public WhereInGuidstringEnumGuidNStep(string key, IEnumerable<Guid?> OIDs)
            : base(key, OIDs)
        {
            _OIDs = OIDs;
        }

        /// <summary>
        /// CollectLive。
        /// </summary>
        public IDelayPara CollectLive(SQLBuilder builder)
        {
            if (_OIDs == null) return null;
            return new DelayWhereInGuid(Key, _OIDs, builder.DBLive);
        }

        /// <summary>
        /// Apply。
        /// </summary>
        public override void Apply(SQLBuilder builder)
        {
            if (_OIDs == null) return;
            builder.Inner.whereLive(new DelayWhereInGuid(Key, _OIDs, builder.DBLive));
        }
    }
}
