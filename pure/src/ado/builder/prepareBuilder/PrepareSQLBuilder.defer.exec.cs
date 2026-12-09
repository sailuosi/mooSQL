using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data.context;

namespace mooSQL.data
{
    /// <summary>
    /// 执行 / 物化出口：先 <see cref="runBuild"/>，再委托内核。
    /// 内核内部若再调 toSelect 等非虚方法，此时队列已回放完成。
    /// </summary>
    public partial class PrepareSQLBuilder
    {
        // ---- toXxx ----

        /// <summary>
        /// toSelectExist。
        /// </summary>
        public override SQLCmd toSelectExist()
        {
            runBuild();
            return _inner.toSelectExist();
        }

        /// <summary>
        /// toInsertFrom。
        /// </summary>
        public override SQLCmd toInsertFrom()
        {
            runBuild();
            return _inner.toInsertFrom();
        }

        /// <summary>
        /// toInsertWithDuplicateUpdate。
        /// </summary>
        public override SQLCmd toInsertWithDuplicateUpdate(string duplicateUpdateKeyword)
        {
            runBuild();
            return _inner.toInsertWithDuplicateUpdate(duplicateUpdateKeyword);
        }

        /// <summary>
        /// toInsertReturnId。
        /// </summary>
        public override SQLCmd toInsertReturnId(string identityColumn = null)
        {
            runBuild();
            return _inner.toInsertReturnId(identityColumn);
        }

        /// <summary>
        /// toInsertReturnIds。
        /// </summary>
        public override SQLCmd toInsertReturnIds(string identityColumn = null)
        {
            runBuild();
            return _inner.toInsertReturnIds(identityColumn);
        }

        /// <summary>
        /// toUpdateFrom。
        /// </summary>
        public override SQLCmd toUpdateFrom()
        {
            runBuild();
            return _inner.toUpdateFrom();
        }

        /// <summary>
        /// toMergeInto。
        /// </summary>
        public override SQLCmd toMergeInto()
        {
            runBuild();
            return _inner.toMergeInto();
        }

        // ---- doXxx ----

        /// <summary>
        /// doInsert。
        /// </summary>
        public override int doInsert()
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.doInsert();
            }
            return _inner.exeNonQueryPrepared(toInsert());
        }

        /// <summary>
        /// doInsertReturnId。
        /// </summary>
        public override object doInsertReturnId(string identityColumn = null)
        {
            runBuild();
            return _inner.doInsertReturnId(identityColumn);
        }

        /// <summary>
        /// doInsertReturnKey<TKey>。
        /// </summary>
        public override TKey doInsertReturnKey<TKey>(string identityColumn = null)
        {
            runBuild();
            return _inner.doInsertReturnKey<TKey>(identityColumn);
        }

        /// <summary>
        /// doInsertReturnIds。
        /// </summary>
        public override List<object> doInsertReturnIds(string identityColumn = null)
        {
            runBuild();
            return _inner.doInsertReturnIds(identityColumn);
        }

        /// <summary>
        /// doInsertReturnKeys<TKey>。
        /// </summary>
        public override List<TKey> doInsertReturnKeys<TKey>(string identityColumn = null)
        {
            runBuild();
            return _inner.doInsertReturnKeys<TKey>(identityColumn);
        }

        /// <summary>
        /// doInsertAsync。
        /// </summary>
        public override Task<int> doInsertAsync(CancellationToken cancellationToken = default)
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.doInsertAsync(cancellationToken);
            }
            return _inner.exeNonQueryPreparedAsync(toInsert(), cancellationToken);
        }

        /// <summary>
        /// doUpdate。
        /// </summary>
        public override int doUpdate()
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.doUpdate();
            }
            return _inner.exeNonQueryPrepared(toUpdate());
        }

        /// <summary>
        /// doUpdateAsync。
        /// </summary>
        public override Task<int> doUpdateAsync(CancellationToken cancellationToken = default)
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.doUpdateAsync(cancellationToken);
            }
            return _inner.exeNonQueryPreparedAsync(toUpdate(), cancellationToken);
        }

        /// <summary>
        /// doDelete。
        /// </summary>
        public override int doDelete()
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.doDelete();
            }
            if (!HasWhereStepForDelete())
                return -1;
            return _inner.exeNonQueryPrepared(toDelete());
        }

        /// <summary>
        /// doDeleteAsync。
        /// </summary>
        public override Task<int> doDeleteAsync(CancellationToken cancellationToken = default)
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.doDeleteAsync(cancellationToken);
            }
            if (!HasWhereStepForDelete())
                return Task.FromResult(-1);
            return _inner.exeNonQueryPreparedAsync(toDelete(), cancellationToken);
        }

        /// <summary>
        /// doInsertFrom。
        /// </summary>
        public override int doInsertFrom()
        {
            runBuild();
            return _inner.doInsertFrom();
        }

        /// <summary>
        /// doUpdateFrom。
        /// </summary>
        public override int doUpdateFrom()
        {
            runBuild();
            return _inner.doUpdateFrom();
        }

        /// <summary>
        /// doMergeInto。
        /// </summary>
        public override int doMergeInto()
        {
            runBuild();
            return _inner.doMergeInto();
        }

        /// <summary>
        /// doMergeIntoAsync。
        /// </summary>
        public override Task<int> doMergeIntoAsync(CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.doMergeIntoAsync(cancellationToken);
        }

        /// <summary>
        /// doUpsert。
        /// </summary>
        public override int doUpsert(UpsertMode mode = UpsertMode.Auto)
        {
            runBuild();
            return _inner.doUpsert(mode);
        }

        /// <summary>
        /// doUpsertAsync。
        /// </summary>
        public override Task<int> doUpsertAsync(UpsertMode mode = UpsertMode.Auto, CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.doUpsertAsync(mode, cancellationToken);
        }

        // ---- query / count / exist ----

        /// <summary>
        /// query。
        /// </summary>
        public override DataTable query()
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.query();
            }
            return _inner.queryPrepared(toSelect());
        }

        /// <summary>
        /// queryAsync。
        /// </summary>
        public override Task<DataTable> queryAsync(CancellationToken cancellationToken = default)
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.queryAsync(cancellationToken);
            }
            return _inner.queryPreparedAsync(toSelect(), cancellationToken);
        }

        /// <summary>
        /// query<T>。
        /// </summary>
        public override IEnumerable<T> query<T>()
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.query<T>();
            }
            return _inner.queryPrepared<T>(toSelect());
        }

        /// <summary>
        /// queryAsync<T>。
        /// </summary>
        public override Task<IEnumerable<T>> queryAsync<T>(CancellationToken cancellationToken = default)
        {
            if (!_scriptTemplateCacheEnabled)
            {
                runBuild();
                return _inner.queryAsync<T>(cancellationToken);
            }
            return _inner.queryPreparedAsync<T>(toSelect(), cancellationToken);
        }

        /// <summary>
        /// query<T>。
        /// </summary>
        public override List<T> query<T>(Func<DataRow, T> createEntity)
        {
            runBuild();
            return _inner.query(createEntity);
        }

        /// <summary>
        /// 按行自定义读取（DbDataReader）。
        /// </summary>
        public override IEnumerable<T> queryReader<T>(Func<System.Data.Common.DbDataReader, T> onReadRow)
        {
            runBuild();
            return _inner.queryReader(onReadRow);
        }

        /// <summary>
        /// queryReader<T>。
        /// </summary>
        public override IEnumerable<T> queryReader<T>(string resultTypeTag, Func<System.Data.Common.DbDataReader, T> onReadRow)
        {
            runBuild();
            return _inner.queryReader(resultTypeTag, onReadRow);
        }

        /// <summary>
        /// queryAs<T, TResult>。
        /// </summary>
        public override TResult queryAs<T, TResult>(Func<ExeContext, Type, TResult> onRuning)
        {
            runBuild();
            return _inner.queryAs<T, TResult>(onRuning);
        }

        /// <summary>
        /// queryPaged。
        /// </summary>
        public override PagedDataTable queryPaged()
        {
            runBuild();
            return _inner.queryPaged();
        }

        /// <summary>
        /// queryPaged<T>。
        /// </summary>
        public override PageOutput<T> queryPaged<T>()
        {
            runBuild();
            return _inner.queryPaged<T>();
        }

        /// <summary>
        /// queryPaged<T>。
        /// </summary>
        public override PageOutput<T> queryPaged<T>(string summSQL)
        {
            runBuild();
            return _inner.queryPaged<T>(summSQL);
        }

        /// <summary>
        /// queryPaged<T>。
        /// </summary>
        public override PageOutput<T> queryPaged<T>(Action<PageOutput<T>> activeOther)
        {
            runBuild();
            return _inner.queryPaged(activeOther);
        }

        /// <summary>
        /// queryPagedAsync<T>。
        /// </summary>
        public override Task<PageOutput<T>> queryPagedAsync<T>(CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.queryPagedAsync<T>(cancellationToken);
        }

        /// <summary>
        /// queryPageSum。
        /// </summary>
        public override PagedSumDataTable queryPageSum(string selectCols)
        {
            runBuild();
            return _inner.queryPageSum(selectCols);
        }

        /// <summary>
        /// queryPageSumAsync。
        /// </summary>
        public override Task<PagedSumDataTable> queryPageSumAsync(string selectCols, CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.queryPageSumAsync(selectCols, cancellationToken);
        }

        /// <summary>
        /// queryPageSum<T>。
        /// </summary>
        public override PageSumOutput<T> queryPageSum<T>(string selectCols)
        {
            runBuild();
            return _inner.queryPageSum<T>(selectCols);
        }

        /// <summary>
        /// queryPagedSumAsync<T>。
        /// </summary>
        public override Task<PageSumOutput<T>> queryPagedSumAsync<T>(string selectCols, CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.queryPagedSumAsync<T>(selectCols, cancellationToken);
        }

        /// <summary>
        /// querySummary。
        /// </summary>
        public override Dictionary<string, object> querySummary(string sumSQL, bool containToal)
        {
            runBuild();
            return _inner.querySummary(sumSQL, containToal);
        }

        /// <summary>
        /// queryFirstField<T>。
        /// </summary>
        public override IEnumerable<T> queryFirstField<T>()
        {
            runBuild();
            return _inner.queryFirstField<T>();
        }

        /// <summary>
        /// queryFirst<T>。
        /// </summary>
        public override T queryFirst<T>()
        {
            runBuild();
            return _inner.queryFirst<T>();
        }

        /// <summary>
        /// queryUnique<T>。
        /// </summary>
        public override T queryUnique<T>()
        {
            runBuild();
            return _inner.queryUnique<T>();
        }

        /// <summary>
        /// queryUniqueAsync<T>。
        /// </summary>
        public override Task<T> queryUniqueAsync<T>(CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.queryUniqueAsync<T>(cancellationToken);
        }

        /// <summary>
        /// queryScalar<T>。
        /// </summary>
        public override T queryScalar<T>()
        {
            runBuild();
            return _inner.queryScalar<T>();
        }

        /// <summary>
        /// queryScalarAsync<T>。
        /// </summary>
        public override Task<T> queryScalarAsync<T>(CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.queryScalarAsync<T>(cancellationToken);
        }

        /// <summary>
        /// queryRow。
        /// </summary>
        public override DataRow queryRow()
        {
            runBuild();
            return _inner.queryRow();
        }

        /// <summary>
        /// queryRowAsync。
        /// </summary>
        public override Task<DataRow> queryRowAsync(CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.queryRowAsync(cancellationToken);
        }

        /// <summary>
        /// queryRow<T>。
        /// </summary>
        public override T queryRow<T>()
        {
            runBuild();
            return _inner.queryRow<T>();
        }

        /// <summary>
        /// queryRow<T>。
        /// </summary>
        public override T queryRow<T>(Func<DataRow, T> builder)
        {
            runBuild();
            return _inner.queryRow(builder);
        }

        /// <summary>
        /// queryRowInt。
        /// </summary>
        public override int queryRowInt(int defaultVal)
        {
            runBuild();
            return _inner.queryRowInt(defaultVal);
        }

        /// <summary>
        /// queryRowLong。
        /// </summary>
        public override long queryRowLong(long defaultVal)
        {
            runBuild();
            return _inner.queryRowLong(defaultVal);
        }

        /// <summary>
        /// queryRowString。
        /// </summary>
        public override string queryRowString(string defaultVal)
        {
            runBuild();
            return _inner.queryRowString(defaultVal);
        }

        /// <summary>
        /// queryRowDouble。
        /// </summary>
        public override double queryRowDouble(double defaultVal)
        {
            runBuild();
            return _inner.queryRowDouble(defaultVal);
        }

        /// <summary>
        /// queryRowValue。
        /// </summary>
        public override object queryRowValue()
        {
            runBuild();
            return _inner.queryRowValue();
        }

        /// <summary>
        /// count。
        /// </summary>
        public override int count()
        {
            runBuild();
            return _inner.count();
        }

        /// <summary>
        /// countLong。
        /// </summary>
        public override long countLong()
        {
            runBuild();
            return _inner.countLong();
        }

        /// <summary>
        /// exist。
        /// </summary>
        public override bool exist()
        {
            runBuild();
            return _inner.exist();
        }

        /// <summary>
        /// existAsync。
        /// </summary>
        public override Task<bool> existAsync(CancellationToken cancellationToken = default)
        {
            runBuild();
            return _inner.existAsync(cancellationToken);
        }

        /// <summary>
        /// checkExistKey。
        /// </summary>
        public override bool checkExistKey(string key, object value)
        {
            runBuild();
            return _inner.checkExistKey(key, value);
        }

        /// <summary>
        /// checkExistKey。
        /// </summary>
        public override bool checkExistKey(string key, object value, string tableName)
        {
            runBuild();
            return _inner.checkExistKey(key, value, tableName);
        }

        // ---- where 物化窥视 ----

        /// <summary>
        /// buildWhere。
        /// </summary>
        public override string buildWhere()
        {
            runBuild();
            return _inner.buildWhere();
        }

        /// <summary>
        /// buildWhereContent。
        /// </summary>
        public override string buildWhereContent()
        {
            runBuild();
            return _inner.buildWhereContent();
        }

        // ---- 中间态读取：编排期计数（无需 Flush）；物化真值见 Inner ----

        /// <summary>
        /// 获取或设置 ColumnCount。
        /// </summary>
        public override int ColumnCount
        {
            get { return SetColumnCount; }
        }

        /// <summary>
        /// 获取或设置 FromCount。
        /// </summary>
        public override int FromCount
        {
            get { return FromFragmentCount; }
        }

        /// <summary>
        /// containSetColumn。
        /// </summary>
        public override bool containSetColumn(string name)
        {
            runBuild();
            return _inner.containSetColumn(name);
        }
    }
}
