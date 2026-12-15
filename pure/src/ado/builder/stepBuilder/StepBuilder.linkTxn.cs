using System;
using System.Data;

namespace mooSQL.data
{
    public partial class StepBuilder
    {
        /// <summary>kit 侧配置池（跨 commit/clear 保留；reset/Dispose 时 Clear）。</summary>
        private LinkTxnHub _linkTxnHub;

        private IExeLog LinkTxnLog => Client?.Loggor;

        /// <summary>懒创建 kit 自有 Hub。</summary>
        private LinkTxnHub EnsureKitHub()
        {
            if (_linkTxnHub == null)
                _linkTxnHub = new LinkTxnHub();
            return _linkTxnHub;
        }

        /// <summary>优先 Executor 上贴靠的 Hub，否则 kit 自有 Hub。</summary>
        private LinkTxnHub ResolveHub()
        {
            if (Executor != null && Executor.LinkTxnHub != null)
                return Executor.LinkTxnHub;
            return EnsureKitHub();
        }

        /// <summary>将 kit Hub 贴靠或合并到 Executor，并使 kit 引用同一实例。</summary>
        private void AttachOrMergeHubOntoExecutor(DBExecutor exe)
        {
            if (exe == null)
                return;
            var kitHub = EnsureKitHub();
            if (exe.LinkTxnHub == null)
            {
                exe.LinkTxnHub = kitHub;
            }
            else if (!ReferenceEquals(exe.LinkTxnHub, kitHub))
            {
                exe.LinkTxnHub.MergeFrom(kitHub);
                _linkTxnHub = exe.LinkTxnHub;
            }
            else
            {
                _linkTxnHub = exe.LinkTxnHub;
            }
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

            var hub = ResolveHub();
            var reg = hub.WithTxn(link, mode, onFailKeepUp, LinkTxnLog);

            // 主已开启：立即被动 begin（G7）
            if (InTransaction)
                hub.BeginOne(reg, Executor.IsolationLevel, LinkTxnLog);

            return this;
        }

        /// <inheritdoc />
        public override SQLBuilder unWithTxn(string participantId)
        {
            if (InTransaction)
                throw new InvalidOperationException("已在事务中，禁止 unWithTxn；请先完成 begin 前的注册变更。");
            ResolveHub().UnWithTxn(participantId);
            return this;
        }

        /// <inheritdoc />
        public override SQLBuilder unWithTxn(ILinkTransaction link)
        {
            if (InTransaction)
                throw new InvalidOperationException("已在事务中，禁止 unWithTxn；请先完成 begin 前的注册变更。");
            ResolveHub().UnWithTxn(link);
            return this;
        }

        /// <summary>主 begin 成功后被动 begin。</summary>
        private void linkTxn_OnAfterMainBegin(IsolationLevel? isolationLevel)
        {
            ResolveHub().OnAfterMainBegin(isolationLevel, LinkTxnLog);
        }

        /// <summary>主 commit 成功后从 commit。</summary>
        private void linkTxn_OnAfterMainCommitSuccess(bool autoRollBack)
        {
            ResolveHub().OnAfterMainCommitSuccess(autoRollBack, LinkTxnLog);
        }

        /// <summary>主败 / rollback / Dispose：从 rollback。</summary>
        private void linkTxn_OnMainFailOrRollback()
        {
            ResolveHub().OnMainFailOrRollback(LinkTxnLog);
        }

        /// <summary>Dispose 入口：委托 <see cref="linkTxn_TearDownSessionAndHub"/>。</summary>
        private void linkTxn_OnDispose()
        {
            linkTxn_TearDownSessionAndHub();
        }

        /// <summary>reset / Dispose：从方 rollback、Clear Hub、释放本 kit Executor。</summary>
        private void linkTxn_TearDownSessionAndHub()
        {
            var hub = ResolveHub();
            hub.OnMainFailOrRollback(LinkTxnLog);
            hub.Clear();
            _linkTxnHub = hub;
            if (Executor != null)
            {
                try { Executor.Dispose(); }
                catch { /* 收尾尽力而为 */ }
                Executor = null;
            }
        }
    }
}
