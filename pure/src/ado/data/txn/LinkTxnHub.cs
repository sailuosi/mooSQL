using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace mooSQL.data
{
    /// <summary>
    /// 关联事务配置池：持有登记 List 并负责扇出。
    /// 未开事务时可挂在 SQLBuilder；开启/继承事务后贴靠 <see cref="DBExecutor.LinkTxnHub"/>。
    /// </summary>
    public sealed class LinkTxnHub
    {
        private readonly List<LinkTxnRegistration> _linkTxns = new List<LinkTxnRegistration>();

        /// <summary>当前登记数量（配置跨会话保留时可观测）。</summary>
        public int Count => _linkTxns.Count;

        /// <summary>注册关联事务；返回新登记项（供调用方在主已开启时立即 begin）。</summary>
        public LinkTxnRegistration WithTxn(
            ILinkTransaction link,
            TxnMountMode mode,
            Action<TxnParticipantFault> onFailKeepUp,
            IExeLog log)
        {
            if (link == null)
                throw new ArgumentNullException(nameof(link));

            var id = link.ParticipantId;
            EnsureNoDuplicateId(id);

            if (mode == TxnMountMode.Optimistic)
            {
                // TODO 波次 2：真正乐观分流。一期按悲观执行。
                if (log != null && log.IsEnabled(LogLv.Warning))
                    log.LogWarning("ILinkTransaction Optimistic 尚未实施，按 Pessimistic 执行。ParticipantId=" + id);
            }

            var reg = new LinkTxnRegistration
            {
                Link = link,
                Mode = mode,
                OnFailKeepUp = onFailKeepUp
            };
            _linkTxns.Add(reg);
            return reg;
        }

        /// <summary>按 ParticipantId 移除（须在未开事务时由调用方门禁）。</summary>
        public void UnWithTxn(string participantId)
        {
            if (string.IsNullOrEmpty(participantId))
                return;
            for (var i = _linkTxns.Count - 1; i >= 0; i--)
            {
                if (_linkTxns[i].Link != null &&
                    string.Equals(_linkTxns[i].Link.ParticipantId, participantId, StringComparison.Ordinal))
                    _linkTxns.RemoveAt(i);
            }
        }

        /// <summary>按实例移除。</summary>
        public void UnWithTxn(ILinkTransaction link)
        {
            if (link == null)
                return;
            for (var i = _linkTxns.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_linkTxns[i].Link, link))
                    _linkTxns.RemoveAt(i);
            }
        }

        /// <summary>
        /// 将 <paramref name="other"/> 的登记合并进本 Hub；ParticipantId 重复则抛错。
        /// </summary>
        public void MergeFrom(LinkTxnHub other)
        {
            if (other == null || ReferenceEquals(other, this))
                return;
            for (var i = 0; i < other._linkTxns.Count; i++)
            {
                var reg = other._linkTxns[i];
                if (reg?.Link == null) continue;
                EnsureNoDuplicateId(reg.Link.ParticipantId);
                _linkTxns.Add(reg);
            }
        }

        /// <summary>清空登记（仅 kit Dispose 等显式生命周期结束时调用；commit 后不清）。</summary>
        public void Clear()
        {
            _linkTxns.Clear();
        }

        /// <summary>主 begin 成功后：按 List 被动 begin。</summary>
        public void OnAfterMainBegin(IsolationLevel? isolationLevel, IExeLog log)
        {
            for (var i = 0; i < _linkTxns.Count; i++)
                BeginOne(_linkTxns[i], isolationLevel, log);
        }

        /// <summary>对单个登记项被动 begin。</summary>
        public void BeginOne(LinkTxnRegistration reg, IsolationLevel? isolationLevel, IExeLog log)
        {
            if (reg?.Link == null)
                return;
            try
            {
                if (reg.Link.InTransaction)
                    return;

                if (isolationLevel.HasValue)
                    reg.Link.beginTransaction(isolationLevel.Value);
                else
                    reg.Link.beginTransaction();
            }
            catch (Exception ex)
            {
                NotifyFailKeepUp(reg, TxnParticipantPhase.BeginTransaction, mainSucceeded: true, ex, log);
            }
        }

        /// <summary>一期：主 commit 成功后从 commit。</summary>
        public void OnAfterMainCommitSuccess(bool autoRollBack, IExeLog log)
        {
            // TODO 波次 2: 按 Mode 分流 Optimistic
            for (var i = 0; i < _linkTxns.Count; i++)
            {
                var reg = _linkTxns[i];
                if (reg?.Link == null) continue;
                try
                {
                    if (!reg.Link.InTransaction)
                        continue;
                    reg.Link.commit(autoRollBack);
                }
                catch (Exception ex)
                {
                    NotifyFailKeepUp(reg, TxnParticipantPhase.Commit, mainSucceeded: true, ex, log);
                }
            }
        }

        /// <summary>主败 / 显式 rollback / Dispose：从 rollback（InTransaction==false 略过）。</summary>
        public void OnMainFailOrRollback(IExeLog log)
        {
            for (var i = 0; i < _linkTxns.Count; i++)
            {
                var reg = _linkTxns[i];
                if (reg?.Link == null) continue;
                try
                {
                    if (!reg.Link.InTransaction)
                        continue;
                    reg.Link.rollback();
                }
                catch (Exception ex)
                {
                    NotifyFailKeepUp(reg, TxnParticipantPhase.Rollback, mainSucceeded: false, ex, log);
                }
            }
        }

        private void EnsureNoDuplicateId(string id)
        {
            for (var i = 0; i < _linkTxns.Count; i++)
            {
                if (_linkTxns[i].Link != null &&
                    string.Equals(_linkTxns[i].Link.ParticipantId, id, StringComparison.Ordinal))
                    throw new InvalidOperationException("关联事务 ParticipantId 重复: " + id);
            }
        }

        private static void NotifyFailKeepUp(
            LinkTxnRegistration reg,
            TxnParticipantPhase phase,
            bool mainSucceeded,
            Exception ex,
            IExeLog log)
        {
            if (reg == null)
                return;

            var fault = new TxnParticipantFault
            {
                ParticipantId = reg.Link != null ? reg.Link.ParticipantId : null,
                Mode = reg.Mode,
                Phase = phase,
                MainSucceeded = mainSucceeded,
                Exception = ex
            };

            var sb = new StringBuilder();
            sb.Append("LinkTxn ");
            sb.Append(phase);
            sb.Append(" failed. ParticipantId=");
            sb.Append(fault.ParticipantId);
            sb.Append("; Mode=");
            sb.Append(fault.Mode);
            sb.Append("; MainSucceeded=");
            sb.Append(fault.MainSucceeded);
            if (ex != null)
            {
                sb.Append("; ");
                sb.Append(ex.GetType().Name);
                sb.Append(": ");
                sb.Append(ex.Message);
            }

            if (log != null && log.IsEnabled(LogLv.Error))
                log.LogError(sb.ToString());
            else
                System.Diagnostics.Debug.WriteLine(sb.ToString());

            var handler = reg.OnFailKeepUp ?? (reg.Link != null ? reg.Link.OnFailKeepUp : null);
            if (handler == null)
                return;
            try
            {
                handler(fault);
            }
            catch (Exception handlerEx)
            {
                var msg2 = "LinkTxn OnFailKeepUp threw. ParticipantId=" + fault.ParticipantId + "; " +
                           handlerEx.GetType().Name + ": " + handlerEx.Message;
                if (log != null && log.IsEnabled(LogLv.Error))
                    log.LogError(msg2);
                else
                    System.Diagnostics.Debug.WriteLine(msg2);
            }
        }
    }
}
