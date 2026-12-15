using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace mooSQL.data
{
    public partial class StepBuilder
    {
        private List<LinkTxnRegistration> _linkTxns;

        private List<LinkTxnRegistration> EnsureLinkTxns()
        {
            if (_linkTxns == null)
                _linkTxns = new List<LinkTxnRegistration>();
            return _linkTxns;
        }

        /// <inheritdoc />
        public override SQLBuilder withTxn(ILinkTransaction link)
        {
            return withTxn(link, link != null ? link.Mode : TxnMountMode.Pessimistic, null);
        }

        /// <inheritdoc />
        public override SQLBuilder withTxn(ILinkTransaction link, TxnMountMode mode)
        {
            return withTxn(link, mode, null);
        }

        /// <inheritdoc />
        public override SQLBuilder withTxn(ILinkTransaction link, Action<TxnParticipantFault> onFailKeepUp)
        {
            return withTxn(link, link != null ? link.Mode : TxnMountMode.Pessimistic, onFailKeepUp);
        }

        /// <inheritdoc />
        public override SQLBuilder withTxn(ILinkTransaction link, TxnMountMode mode, Action<TxnParticipantFault> onFailKeepUp)
        {
            if (link == null)
                throw new ArgumentNullException(nameof(link));
            if (ReferenceEquals(link, this))
                throw new InvalidOperationException("禁止将自身注册为关联事务。");

            var list = EnsureLinkTxns();
            var id = link.ParticipantId;
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i].Link != null && string.Equals(list[i].Link.ParticipantId, id, StringComparison.Ordinal))
                    throw new InvalidOperationException("关联事务 ParticipantId 重复: " + id);
            }

            if (mode == TxnMountMode.Optimistic)
            {
                // TODO 波次 2：真正乐观分流。一期按悲观执行。
                var log = Client?.Loggor;
                if (log != null && log.IsEnabled(LogLv.Warning))
                    log.LogWarning("ILinkTransaction Optimistic 尚未实施，按 Pessimistic 执行。ParticipantId=" + id);
            }

            var reg = new LinkTxnRegistration
            {
                Link = link,
                Mode = mode,
                OnFailKeepUp = onFailKeepUp
            };
            list.Add(reg);

            // 主已开启：立即被动 begin（G7）；隔离级别沿用主 Executor
            if (Executor != null)
                linkTxn_BeginOne(reg, Executor.IsolationLevel);

            return this;
        }

        /// <inheritdoc />
        public override SQLBuilder unWithTxn(string participantId)
        {
            if (Executor != null)
                throw new InvalidOperationException("已在事务中，禁止 unWithTxn；请先完成 begin 前的注册变更。");
            if (_linkTxns == null || string.IsNullOrEmpty(participantId))
                return this;
            for (var i = _linkTxns.Count - 1; i >= 0; i--)
            {
                if (_linkTxns[i].Link != null &&
                    string.Equals(_linkTxns[i].Link.ParticipantId, participantId, StringComparison.Ordinal))
                    _linkTxns.RemoveAt(i);
            }
            return this;
        }

        /// <inheritdoc />
        public override SQLBuilder unWithTxn(ILinkTransaction link)
        {
            if (Executor != null)
                throw new InvalidOperationException("已在事务中，禁止 unWithTxn；请先完成 begin 前的注册变更。");
            if (_linkTxns == null || link == null)
                return this;
            for (var i = _linkTxns.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_linkTxns[i].Link, link))
                    _linkTxns.RemoveAt(i);
            }
            return this;
        }

        /// <summary>主 begin 成功后：按 List 被动 begin。</summary>
        private void linkTxn_OnAfterMainBegin(IsolationLevel? isolationLevel)
        {
            if (_linkTxns == null || _linkTxns.Count == 0)
                return;
            for (var i = 0; i < _linkTxns.Count; i++)
                linkTxn_BeginOne(_linkTxns[i], isolationLevel);
        }

        /// <summary>对单个登记项被动 begin；已开启则略过（G6）；异常吞并通知。</summary>
        private void linkTxn_BeginOne(LinkTxnRegistration reg, IsolationLevel? isolationLevel)
        {
            if (reg?.Link == null)
                return;
            try
            {
                var asKit = reg.Link as SQLBuilder;
                if (asKit != null && asKit.Executor != null)
                    return;

                if (isolationLevel.HasValue)
                    reg.Link.beginTransaction(isolationLevel.Value);
                else
                    reg.Link.beginTransaction();
            }
            catch (Exception ex)
            {
                linkTxn_NotifyFailKeepUp(reg, TxnParticipantPhase.BeginTransaction, mainSucceeded: true, ex);
            }
        }

        /// <summary>一期：主 commit 成功后从 commit（悲观；含 Optimistic 登记项）。</summary>
        private void linkTxn_OnAfterMainCommitSuccess(bool autoRollBack)
        {
            if (_linkTxns == null || _linkTxns.Count == 0)
                return;
            // TODO 波次 2: linkTxn_OnMainCommitPhaseOptimistic — 按 Mode 分流
            for (var i = 0; i < _linkTxns.Count; i++)
            {
                var reg = _linkTxns[i];
                if (reg?.Link == null) continue;
                try
                {
                    reg.Link.commit(autoRollBack);
                }
                catch (Exception ex)
                {
                    linkTxn_NotifyFailKeepUp(reg, TxnParticipantPhase.Commit, mainSucceeded: true, ex);
                }
            }
        }

        /// <summary>主败 / 显式 rollback / Dispose：从 rollback（已收尾 SQLBuilder 略过，§6.5）。</summary>
        private void linkTxn_OnMainFailOrRollback()
        {
            if (_linkTxns == null || _linkTxns.Count == 0)
                return;
            for (var i = 0; i < _linkTxns.Count; i++)
            {
                var reg = _linkTxns[i];
                if (reg?.Link == null) continue;
                try
                {
                    // 与 begin 侧 G6 对称：已提交/已回滚的 SQLBuilder 从方不再 rollback，避免噪音日志
                    var asKit = reg.Link as SQLBuilder;
                    if (asKit != null && asKit.Executor == null)
                        continue;

                    reg.Link.rollback();
                }
                catch (Exception ex)
                {
                    linkTxn_NotifyFailKeepUp(reg, TxnParticipantPhase.Rollback, mainSucceeded: false, ex);
                }
            }
        }

        /// <summary>Dispose 兜底：先从 rollback。</summary>
        private void linkTxn_OnDispose()
        {
            linkTxn_OnMainFailOrRollback();
            if (_linkTxns != null)
                _linkTxns.Clear();
        }

        /// <summary>Client.Loggor + 已注册 OnFailKeepUp。</summary>
        private void linkTxn_NotifyFailKeepUp(
            LinkTxnRegistration reg,
            TxnParticipantPhase phase,
            bool mainSucceeded,
            Exception ex)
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

            var log = Client?.Loggor;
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
