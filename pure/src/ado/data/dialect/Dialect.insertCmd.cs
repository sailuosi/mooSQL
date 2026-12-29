using System;
using System.Collections.Generic;
using System.Text;
using mooSQL.data.builder;
using mooSQL.data.model;

namespace mooSQL.data
{
    public abstract partial class Dialect
    {
        /// <summary>
        /// 从 <see cref="SqlGoup"/> 的 set 状态构建插入命令。
        /// 多行时按批直接扫 <see cref="SetFrag"/> 参数化并切片为多个 <see cref="SQLSeg"/>；
        /// 单行走分组 <c>buildInsert</c>。
        /// </summary>
        /// <param name="group">当前 SQL 分组（持有列/行编辑态）。</param>
        /// <param name="basePs">已有参数基底（where 等）；每段 Copy 后追加本批 VALUES。可为 null。</param>
        /// <param name="batchSize">每片最大行数；≤0 时仅按 <see cref="paramMaxSize"/> 切。</param>
        public virtual SQLCmd BuildInsertCmd(SqlGoup group, Paras basePs, int batchSize)
        {
            if (group == null)
                throw new ArgumentNullException(nameof(group));

            if (!group.HasMultiRowInsertState())
            {
                var sql = group.buildInsert();
                var one = new SQLCmd(sql, basePs ?? group.ps);
                one.type = QueryType.Insert;
                one.TargetTable = group.tableName ?? "";
                return one;
            }

            // 仅有数据的行（跳过 newRow 空占位），避免批大小/列清单被空行干扰
            var rowIds = group.GetInsertRowIndices();
            if (rowIds == null || rowIds.Count == 0)
            {
                var sql = group.buildInsert();
                var one = new SQLCmd(sql, basePs ?? group.ps);
                one.type = QueryType.Insert;
                one.TargetTable = group.tableName ?? "";
                return one;
            }

            var maxPara = paramMaxSize > 0 ? paramMaxSize : 2500;
            var baseCount = basePs != null ? basePs.Count : 0;
            var room = maxPara - baseCount;
            var batchCap = batchSize > 0 ? batchSize : int.MaxValue;

            // 只统计有效行。columns 按首次出现排序，某列可能只在后续分片有值。
            var paramCounts = new int[rowIds.Count];
            var columnIndexes = new List<int>(group.columns.Count);
            var uniform = rowIds[rowIds.Count - 1] == group.RowIndex;
            var totalParams = 0;
            for (var c = 0; c < group.columns.Count; c++)
            {
                var field = group.columns[c];
                if (field == null) continue;
                var present = 0;
                for (var r = 0; r < rowIds.Count; r++)
                {
                    if (!field.values.TryGetValue(rowIds[r], out var pair) || !pair.insetable)
                        continue;
                    present++;
                    if (pair.paramed)
                    {
                        paramCounts[r]++;
                        totalParams++;
                    }
                }
                if (present == 0) continue;
                columnIndexes.Add(c);
                if (present != rowIds.Count) uniform = false;
            }

            // 只有每行写入相同列时，才可以按当前行取列名。
            if (uniform && rowIds.Count <= batchCap && totalParams <= room)
            {
                var sql = group.buildInsert();
                var one = new SQLCmd(sql, basePs ?? group.ps);
                one.type = QueryType.Insert;
                one.TargetTable = group.tableName ?? "";
                return one;
            }

            var prefix = expression != null ? expression.paraPrefix : "@";
            var insertCols = string.Join(",", columnIndexes.ConvertAll(i => group.columns[i].key));
            var segments = new List<SQLSeg>();

            for (var i = 0; i < rowIds.Count;)
            {
                var start = i;
                var remaining = room;
                // 单行已超限时仍按已有行为单独交给方言执行。
                do
                {
                    remaining -= paramCounts[i++];
                }
                while (i < rowIds.Count && i - start < batchCap && paramCounts[i] <= remaining);

                var para = columnIndexes.Count == group.columns.Count
                    ? new Paras() : new InsertSegmentParas(columnIndexes);
                if (basePs != null)
                    para.Copy(basePs);

                var valueSqls = new List<string>(i - start);
                for (var r = start; r < i; r++)
                {
                    var rowIndex = rowIds[r];
                    var cellSql = ParameterizeInsertRowFromGroup(group, rowIndex, para, prefix);
                    if (!string.IsNullOrEmpty(cellSql))
                        valueSqls.Add(cellSql);
                }

                if (valueSqls.Count == 0)
                    continue;

                var slice = new FragSQL();
                slice.insertInto = group.tableName;
                slice.tableName = group.tableName;
                slice.insertCols = insertCols;
                slice.insertValues = valueSqls;

                var sql = expression.buildInsert(slice);
                segments.Add(new SQLSeg(sql, para));
            }

            SQLCmd cmd;
            if (segments.Count == 0)
            {
                cmd = new SQLCmd();
                cmd.type = QueryType.Insert;
                cmd.TargetTable = group.tableName ?? "";
            }
            else if (segments.Count == 1)
            {
                cmd = new SQLCmd(segments[0].sql, segments[0].para);
                cmd.type = QueryType.Insert;
                cmd.TargetTable = group.tableName ?? "";
            }
            else
            {
                cmd = new SQLCmd();
                cmd.type = QueryType.Insert;
                cmd.TargetTable = group.tableName ?? "";
                cmd.UseSegments(segments);
            }

            group.FinalizeInsertCmd(cmd);
            return cmd;
        }

        // 保留虚方法签名。仅当存在整批不可插入列时，随段传递列下标，避免修改共享的 group。
        private sealed class InsertSegmentParas : Paras
        {
            public readonly List<int> ColumnIndexes;
            public InsertSegmentParas(List<int> columnIndexes) { ColumnIndexes = columnIndexes; }
        }

        /// <summary>
        /// 从分组指定行直接参数化进 <paramref name="para"/>，返回 VALUES 元组内文本（不含外层括号）。
        /// </summary>
        protected virtual string ParameterizeInsertRowFromGroup(SqlGoup group, int rowIndex, Paras para, string paraPrefix)
        {
            if (group?.columns == null)
                return null;

            var sb = new StringBuilder();
            var indexes = (para as InsertSegmentParas)?.ColumnIndexes;
            var count = indexes != null ? indexes.Count : group.columns.Count;
            for (var col = 0; col < count; col++)
            {
                var field = group.columns[indexes != null ? indexes[col] : col];
                if (col > 0) sb.Append(",");
                if (!field.values.TryGetValue(rowIndex, out var pair) || !pair.insetable)
                {
                    sb.Append("NULL");
                    continue;
                }

                if (pair.paramed)
                {
                    var key = pair.paramKey;
                    if (string.IsNullOrWhiteSpace(key))
                        key = "ins_r" + rowIndex + "_c" + col;
                    para.AddByPrefix(key, pair.value, paraPrefix, pair.dataFam);
                    sb.Append(paraPrefix);
                    sb.Append(key);
                }
                else
                {
                    var lit = pair.value != null ? pair.value.ToString() : "";
                    if (string.IsNullOrEmpty(lit))
                        lit = "NULL";
                    sb.Append(lit);
                }
            }
            return count == 0 ? null : sb.ToString();
        }
    }
}
