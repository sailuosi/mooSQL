using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data.builder;
using mooSQL.data.cluster;
using mooSQL.data.health;
using mooSQL.data.model;

namespace mooSQL.data
{
    /// <summary>
    /// 组合转发：配置 / 事务 / 路由 / 非构造出口属性，一律落到 <see cref="_inner"/>。
    /// </summary>
    public partial class PrepareSQLBuilder
    {
        // ---- 常用属性 / 字段 ----
        /// <summary>
        /// 获取或设置 DBLive。
        /// </summary>
        public override DBInstance DBLive { get => _inner.DBLive; protected set { } }
        /// <summary>
        /// 获取或设置 MooClient。
        /// </summary>
        public override MooClient MooClient { get => _inner.MooClient; }
        /// <summary>
        /// 获取或设置 Client。
        /// </summary>
        public override MooClient Client { get => _inner.Client; }
        /// <summary>
        /// 获取或设置 Dialect。
        /// </summary>
        public override Dialect Dialect { get => _inner.Dialect; }
        /// <summary>
        /// 获取或设置 Executor。
        /// </summary>
        public override DBExecutor Executor { get => _inner.Executor; protected set { } }
        /// <summary>
        /// 获取或设置 expression。
        /// </summary>
        public override SQLExpression expression { get => _inner.expression; set => _inner.expression = value; }
        /// <summary>
        /// 获取或设置 position。
        /// </summary>
        public override int position { get => _inner.position; set => _inner.position = value; }
        /// <summary>
        /// 获取或设置 Signal。
        /// </summary>
        public override string Signal { get => _inner.Signal; set => _inner.Signal = value; }
        /// <summary>
        /// 获取或设置 _MakeUps。
        /// </summary>
        public override SQLMakeUps _MakeUps { get => _inner._MakeUps; set => _inner._MakeUps = value; }
        /// <summary>
        /// 获取或设置 preSQL。
        /// </summary>
        public override SqlGoup preSQL { get => _inner.preSQL; set => _inner.preSQL = value; }
        /// <summary>
        /// 获取或设置 paraSeed。
        /// </summary>
        public override string paraSeed { get => _inner.paraSeed; }
        /// <summary>
        /// 获取或设置 level。
        /// </summary>
        public override int level { get => _inner.level; set => _inner.level = value; }
        /// <summary>
        /// 获取或设置 name。
        /// </summary>
        public override string name { get => _inner.name; set => _inner.name = value; }
        /// <summary>
        /// 获取或设置 ps。
        /// </summary>
        public override Paras ps { get => _inner.ps; set => _inner.ps = value; }
        /// <summary>
        /// 获取或设置 preWhere。
        /// </summary>
        public override string preWhere { get => _inner.preWhere; set => _inner.preWhere = value; }
        // paraRule：见 SQLBuilder.stats.cs（门面自主字段）
        /// <summary>
        /// 获取或设置 InsertRowIndex。
        /// </summary>
        public override int InsertRowIndex { get => _inner.InsertRowIndex; }
        /// <summary>
        /// 获取或设置 ConditionCount。
        /// </summary>
        public override int ConditionCount
        {
            get { return WhereConditionCount; }
        }
        /// <summary>
        /// 获取或设置 ShardSplit。
        /// </summary>
        public override ShardSplitContext ShardSplit
        {
            get => _inner.ShardSplit;
            set => _inner.ShardSplit = value;
        }
        /// <summary>
        /// 获取或设置 RouteContext。
        /// </summary>
        public override SQLRouteContext RouteContext
        {
            get => _inner.RouteContext;
            internal set => _inner.RouteContext = value;
        }
        /// <summary>
        /// 获取或设置 current。
        /// </summary>
        public override SqlGoup current { get => _inner.current; set => _inner.current = value; }
        internal override UnionCollection unionHolder { get => _inner.unionHolder; set => _inner.unionHolder = value; }

        // ---- 配置 / 事务 / 工厂 ----
        /// <summary>
        /// configClear。
        /// </summary>
        public override SQLBuilder configClear(CleanWay way) { _inner.configClear(way); return this; }
        /// <summary>
        /// useSignal。
        /// </summary>
        public override SQLBuilder useSignal(string signalName) { _inner.useSignal(signalName); return this; }
        /// <summary>
        /// resetSignal。
        /// </summary>
        public override SQLBuilder resetSignal() { _inner.resetSignal(); return this; }
        /// <summary>
        /// setPosition。
        /// </summary>
        public override SQLBuilder setPosition(int position) { _inner.setPosition(position); return this; }
        /// <summary>
        /// print。
        /// </summary>
        public override SQLBuilder print(Action<string> onPrint) { _inner.print(onPrint); return this; }
        /// <summary>
        /// setCacheHolder。
        /// </summary>
        public override SQLBuilder setCacheHolder(ISooCache cacher) { _inner.setCacheHolder(cacher); return this; }
        /// <summary>
        /// setDBInstance。
        /// </summary>
        public override SQLBuilder setDBInstance(DBInstance db) { _inner.setDBInstance(db); return this; }
        /// <summary>
        /// beginTransaction。
        /// </summary>
        public override SQLBuilder beginTransaction() { _inner.beginTransaction(); return this; }
        /// <summary>
        /// beginTransaction。
        /// </summary>
        public override SQLBuilder beginTransaction(IsolationLevel lv) { _inner.beginTransaction(lv); return this; }
        /// <summary>
        /// useTransaction。
        /// </summary>
        public override SQLBuilder useTransaction(DBExecutor executor) { _inner.useTransaction(executor); return this; }
        /// <summary>
        /// commit。
        /// </summary>
        public override void commit(bool autoRollBack = true) => _inner.commit(autoRollBack);
        /// <summary>
        /// rollback。
        /// </summary>
        public override void rollback() => _inner.rollback();
        /// <summary>
        /// withTxn。
        /// </summary>
        public override SQLBuilder withTxn(ILinkTransaction link) { _inner.withTxn(link); return this; }
        /// <summary>
        /// withTxn。
        /// </summary>
        public override SQLBuilder withTxn(ILinkTransaction link, TxnMountMode mode) { _inner.withTxn(link, mode); return this; }
        /// <summary>
        /// withTxn。
        /// </summary>
        public override SQLBuilder withTxn(ILinkTransaction link, Action<TxnParticipantFault> onFailKeepUp) { _inner.withTxn(link, onFailKeepUp); return this; }
        /// <summary>
        /// withTxn。
        /// </summary>
        public override SQLBuilder withTxn(ILinkTransaction link, TxnMountMode mode, Action<TxnParticipantFault> onFailKeepUp) { _inner.withTxn(link, mode, onFailKeepUp); return this; }
        /// <summary>
        /// unWithTxn。
        /// </summary>
        public override SQLBuilder unWithTxn(string participantId) { _inner.unWithTxn(participantId); return this; }
        /// <summary>
        /// unWithTxn。
        /// </summary>
        public override SQLBuilder unWithTxn(ILinkTransaction link) { _inner.unWithTxn(link); return this; }
        /// <summary>
        /// SqlFilter。
        /// </summary>
        public override string SqlFilter(string source, bool onlyWrite) => _inner.SqlFilter(source, onlyWrite);
        /// <summary>
        /// addPara。
        /// </summary>
        public override string addPara(string key, Object val) => _inner.addPara(key, val);
        /// <summary>
        /// addListPara。
        /// </summary>
        public override List<string> addListPara(IEnumerable<object> list, string prefix) => _inner.addListPara(list, prefix);
        /// <summary>
        /// setCache。
        /// </summary>
        public override SQLBuilder setCache(string key, int timeout) { _inner.setCache(key, timeout); return this; }

        /// <summary>启用 SELECT 结果缓存（无外界 key，使用 SQLCmd 指纹 + <see cref="useCachePrefix"/>）。</summary>
        public override SQLBuilder setCache(int timeoutSeconds)
        {
            _inner.setCache(timeoutSeconds);
            return this;
        }

        /// <summary>
        /// 自动结果缓存键前缀（降低指纹碰撞）；见 <see cref="StepBuilder.useCachePrefix"/>。
        /// </summary>
        public override SQLBuilder useCachePrefix(string prefix)
        {
            _inner.useCachePrefix(prefix);
            return this;
        }

        /// <summary>
        /// setSeed。
        /// </summary>
        public override SQLBuilder setSeed(string seed) { _inner.setSeed(seed); return this; }

        /// <summary>
        /// getBrotherBuilder。
        /// </summary>
        public override SQLBuilder getBrotherBuilder() { var b = _inner.getBrotherBuilder(); return Attach(b.Inner); }
        /// <summary>
        /// copy。
        /// </summary>
        public override SQLBuilder copy() { var b = _inner.copy(); return Attach(b.Inner); }

        /// <summary>
        /// useSQL。
        /// </summary>
        public override SQLBuilder useSQL(bool useTransaction = true) => _inner.useSQL(useTransaction);
        /// <summary>
        /// useDDL。
        /// </summary>
        public override DDLBuilder useDDL() => _inner.useDDL();
        /// <summary>
        /// useSentence。
        /// </summary>
        public override SQLSentence useSentence() => _inner.useSentence();

        /// <summary>
        /// mergeInto。
        /// </summary>
        public override MergeIntoBuilder mergeInto(string tbName, string asName = null) => _inner.mergeInto(tbName, asName);

        /// <summary>搜索式 CASE 构建器（参数写入本构建器）。</summary>
        public override CaseBuilder caseWhen() => _inner.caseWhen();

        /// <summary>简单 CASE 构建器：CASE expr WHEN …。</summary>
        public override CaseBuilder caseOf(string expression) => _inner.caseOf(expression);

        /// <summary>构建搜索 CASE 并 select AS alias。</summary>
        public override SQLBuilder selectCase(Action<CaseBuilder> build, string alias)
        {
            if (build == null) throw new ArgumentNullException(nameof(build));
            var c = caseWhen();
            build(c);
            return select(c.end(alias));
        }

        /// <summary>构建简单 CASE 并 select AS alias。</summary>
        public override SQLBuilder selectCaseOf(string expression, Action<CaseBuilder> build, string alias)
        {
            if (build == null) throw new ArgumentNullException(nameof(build));
            var c = caseOf(expression);
            build(c);
            return select(c.end(alias));
        }

        /// <summary>窗口函数构建器：<c>func OVER (...)</c>。</summary>
        public override WindowBuilder window(string functionSql) => _inner.window(functionSql);

        /// <summary>仅构建 <c>OVER (...)</c>。</summary>
        public override WindowBuilder over() => _inner.over();

        /// <summary><see cref="window"/> 别名。</summary>
        public override WindowBuilder over(string functionSql) => _inner.over(functionSql);

        /// <summary><c>ROW_NUMBER() OVER (...)</c>。</summary>
        public override WindowBuilder windowRowNumber() => _inner.windowRowNumber();

        /// <summary><c>RANK() OVER (...)</c>。</summary>
        public override WindowBuilder windowRank() => _inner.windowRank();

        /// <summary><c>DENSE_RANK() OVER (...)</c>。</summary>
        public override WindowBuilder windowDenseRank() => _inner.windowDenseRank();

        /// <summary>构建窗口表达式并 select AS alias。</summary>
        public override SQLBuilder selectWindow(string functionSql, Action<WindowBuilder> build, string alias)
        {
            if (build == null) throw new ArgumentNullException(nameof(build));
            var w = window(functionSql);
            build(w);
            return select(w.end(alias));
        }

        /// <summary>构建 <c>ROW_NUMBER()</c> 窗口并 select AS alias。</summary>
        public override SQLBuilder selectRowNumber(Action<WindowBuilder> build, string alias)
            => selectWindow("ROW_NUMBER()", build, alias);

        /// <summary>
        /// start。
        /// </summary>
        public override WhereItem start() => start(true);

        /// <summary>
        /// start。
        /// </summary>
        public override WhereItem start(bool addBracket)
        {
            runBuild();
            return _inner.start(addBracket);
        }

        /// <summary>
        /// useReadReplica。
        /// </summary>
        public override SQLBuilder useReadReplica() { _inner.useReadReplica(); return this; }
        /// <summary>
        /// useMaster。
        /// </summary>
        public override SQLBuilder useMaster() { _inner.useMaster(); return this; }
        /// <summary>
        /// useDualWrite。
        /// </summary>
        public override SQLBuilder useDualWrite(params int[] slavePositions) { _inner.useDualWrite(slavePositions); return this; }
        /// <summary>
        /// useFailover。
        /// </summary>
        public override SQLBuilder useFailover(FailoverMode mode) { _inner.useFailover(mode); return this; }
        /// <summary>
        /// useTarget。
        /// </summary>
        public override SQLBuilder useTarget(int position) { _inner.useTarget(position); return this; }
        /// <summary>
        /// useTarget。
        /// </summary>
        public override SQLBuilder useTarget(DBInstance instance) { _inner.useTarget(instance); return this; }
        /// <summary>
        /// useReadPolicy。
        /// </summary>
        public override SQLBuilder useReadPolicy(ReadRoutePolicy policy) { _inner.useReadPolicy(policy); return this; }
        /// <summary>
        /// useRoute。
        /// </summary>
        public override SQLBuilder useRoute(Action<SQLRouteContext> configure) { _inner.useRoute(configure); return this; }
        /// <summary>
        /// resetRoute。
        /// </summary>
        public override SQLBuilder resetRoute() { _inner.resetRoute(); return this; }

        /// <summary>
        /// getEmptySelect。
        /// </summary>
        public override string getEmptySelect(string tableName) => _inner.getEmptySelect(tableName);
        /// <summary>
        /// getLikeSQL。
        /// </summary>
        public override string getLikeSQL(string key, object value) => _inner.getLikeSQL(key, value);
        /// <summary>
        /// getSetedValue。
        /// </summary>
        public override object getSetedValue(string fieldName) => _inner.getSetedValue(fieldName);

        /// <summary>按 position 解析库实例；可被子类覆写，或通过 <see cref="loadDBInstance"/> 注入。</summary>
        public override DBInstance getDB(int position) => _inner.getDB(position);

        /// <summary>注入按 position 取库的委托（转发内核 <see cref="StepBuilder.loadDBInstance"/>）。</summary>
        public override Func<int, DBInstance> loadDBInstance
        {
            get => _inner.loadDBInstance;
            set => _inner.loadDBInstance = value;
        }

        /// <summary>
        /// paraReplaceInto。
        /// </summary>
        public override string paraReplaceInto(string sql, Paras para) => _inner.paraReplaceInto(sql, para);

        /// <summary>
        /// popPreWhere。
        /// </summary>
        public override SQLBuilder popPreWhere() { _inner.popPreWhere(); return this; }
        /// <summary>
        /// addInsert。
        /// </summary>
        public override SQLBuilder addInsert() { runBuild(); _inner.addInsert(); return this; }
        /// <summary>
        /// addUpdate。
        /// </summary>
        public override SQLBuilder addUpdate() { runBuild(); _inner.addUpdate(); return this; }
        /// <summary>
        /// addUpdateFrom。
        /// </summary>
        public override SQLBuilder addUpdateFrom() { runBuild(); _inner.addUpdateFrom(); return this; }

        /// <summary>
        /// exeNonQuery。
        /// </summary>
        public override int exeNonQuery(string SQL, Paras para = null)
        {
            runBuild();
            return _inner.exeNonQuery(SQL, para);
        }

        /// <summary>
        /// exeNonQuery。
        /// </summary>
        public override int exeNonQuery(SQLCmd sql)
        {
            runBuild();
            return _inner.exeNonQuery(sql);
        }

        /// <summary>
        /// exeNonQueryAsync。
        /// </summary>
        public override Task<int> exeNonQueryAsync(SQLCmd sql, CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.exeNonQueryAsync(sql, cancellationToken);
        }

        /// <summary>
        /// exeNonQuery。
        /// </summary>
        public override int exeNonQuery(IEnumerable<SQLCmd> cmds)
        {
            runBuild();
            return _inner.exeNonQuery(cmds);
        }

        /// <summary>
        /// exeQuery。
        /// </summary>
        public override DataTable exeQuery(string SQL, Paras para = null)
        {
            runBuild();
            return _inner.exeQuery(SQL, para);
        }

        /// <summary>
        /// exeQuery。
        /// </summary>
        public override DataTable exeQuery(string orderByPart, string readsql, int pageSize, int pageNum)
        {
            runBuild();
            return _inner.exeQuery(orderByPart, readsql, pageSize, pageNum);
        }

        /// <summary>
        /// exeQuery。
        /// </summary>
        public override DataTable exeQuery(SQLCmd sql)
        {
            runBuild();
            return _inner.exeQuery(sql);
        }

        /// <summary>
        /// exeQueryAsync。
        /// </summary>
        public override Task<DataTable> exeQueryAsync(SQLCmd sql, CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.exeQueryAsync(sql, cancellationToken);
        }

        /// <summary>
        /// exeQuery<T>。
        /// </summary>
        public override IEnumerable<T> exeQuery<T>(string SQL, Paras para = null)
        {
            runBuild();
            return _inner.exeQuery<T>(SQL, para);
        }

        /// <summary>
        /// exeQuery<T>。
        /// </summary>
        public override IEnumerable<T> exeQuery<T>(SQLCmd SQL)
        {
            runBuild();
            return _inner.exeQuery<T>(SQL);
        }

        /// <summary>
        /// exeQueryAsync<T>。
        /// </summary>
        public override Task<IEnumerable<T>> exeQueryAsync<T>(SQLCmd SQL, CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.exeQueryAsync<T>(SQL, cancellationToken);
        }

        /// <summary>
        /// exeQueryCount。
        /// </summary>
        public override int exeQueryCount(SQLCmd sqlCmd)
        {
            runBuild();
            return _inner.exeQueryCount(sqlCmd);
        }

        /// <summary>
        /// exeQueryCountAsync。
        /// </summary>
        public override Task<int> exeQueryCountAsync(SQLCmd sqlCmd, CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.exeQueryCountAsync(sqlCmd, cancellationToken);
        }

        // withRecurTo / withRecur：见 PrepareSQLBuilder.defer.b.cs（编排期展开为 withSelect）

        // Apart：record / stop / toApart / useApart 见 SQLBuilder.apart.cs（编排磁带）
    }
}
