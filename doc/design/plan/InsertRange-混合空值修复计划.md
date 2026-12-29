# InsertRange 混合空值修复计划

状态为框架修复已实施，未发布。基线为 mooSQL2024 `d559ddd`，现场 NuGet 包为 8.2.1.17（`928f70d`）。本次核对的仓储分流、字段赋值、插入组装文件在两个版本间无差异。本次只改 INSERT 命令生成及回归测试，实施结果见第 6 节。

## 1. 修订结论

**多行 INSERT 复用 `SqlGoup.columns`，整批确定一次有序列清单，所有 VALUES 元组按同一清单输出，缺值位置写 SQL 字面量 `NULL`。** 不按列组合拆批，不按行重排，不修改实体和底层字段收集逻辑。

[SqlGoup.columns](../../../pure/src/ado/builder/rend/SQLPart/SqlGoup.cs#L65) 是已有的 `List<SetFrag>`。[getSetFrag / addColumnNoRepeat](../../../pure/src/ado/builder/rend/SQLPart/SqlGoup.cs#L415) 按 key 复用字段，顺序取决于首次出现的位置。[SetFrag.values](../../../pure/src/ado/builder/rend/SQLPart/SqlField.cs#L71) 用行号映射 ColPair，足以判断某行某列是否有值。直接复用这一结构，无需额外维护一套实体列映射。

| 场景 | 生成规则 |
|---|---|
| 有效行中至少一行有可插入值 | 该列进入整批列清单，顺序沿用 columns。即使只在最后一片出现，第一片也要列出 |
| 本行在该列没有 ColPair | 在该位置写不带引号的 NULL，不生成参数，不跳过位置 |
| 同列部分行禁止插入 | 只读取 pair.insetable 为真的值。对其他行补 NULL，禁止把受限值写入 SQL 或参数 |
| 整批都没有可插入值 | 不输出该列。包括全批均被 IgnoreNull 过滤的字段和仅用于 UPDATE 的字段 |
| 显式 DBNull、AsDBNull、零、false、空字符串、表达式 | 沿用现有参数或字面量规则，不能用真假或空字符串判断字段是否缺失 |
| 空 newRow 占位、单行 INSERT | 保持现有行为，不把空占位扩成一行 NULL |

**默认值边界**：某列在全批缺省时仍可使用数据库 DEFAULT。一旦该列进入清单，缺值行将写入 NULL，即使该列配置了默认值也不会触发默认值。若列定义为 NOT NULL，数据库可能拒绝写入。单行路径和批量路径在这里存在明确区别，必须在测试与发布说明中体现。不要把全局 IgnoreNull 切到 AsDBNull。

例如第一行仅有 Id、Name，第二行仅有 Id、Branch，第三行仅有 Id、Name。参数预算允许时生成一条语句。

```sql
INSERT INTO Demo (Id, Name, Branch) VALUES
  (:id1, :name1, NULL),
  (:id2, NULL, :branch2),
  (:id3, :name3, NULL);
```

现场 87 行中有 17 行没有 ParentId，另 70 行有值。修复后共 22 列，每行均有 22 个位置，仅 17 处 ParentId 补 NULL。SortNo 整批未设置，仍然省略。

### 源码依据

- [SooRepository.InsertRangeCore](../../../pure/src/adoext/repository/SooRepository.cs#L850) 默认 32 行起进入多行路径，2000 行起尝试 Bulk。小样例必须明确触发多行路径。
- [EntityBatchWriter.InsertMultiValues](../../../pure/src/adoext/repository/batch/EntityBatchWriter.cs#L215) 依次执行 newRow 和 prepareInsert。[StepBuilderSave.setCore](../../../pure/src/ado/builder/stepBuilder/StepBuilderSave.cs#L129) 在 IgnoreNull 下跳过空值，这一语义保留。
- [SqlGoup.buildInsertFields](../../../pure/src/ado/builder/rend/SQLPart/SqlGoup.cs#L696) 读取当前行，一般为末行。[buildInsertRowVal](../../../pure/src/ado/builder/rend/SQLPart/SqlGoup.cs#L715) 逐行取值。列集合变化时，未分片路径会错位。
- [Dialect.BuildInsertCmd](../../../pure/src/ado/data/dialect/Dialect.insertCmd.cs#L19) 已分片路径统一取第一行列名，参数预算也按首行估算。只修未分片路径仍会出错。

## 2. 修改范围

| 类别 | 本次允许变更 |
|---|---|
| 生产代码 | 只允许 [Dialect.insertCmd.cs](../../../pure/src/ado/data/dialect/Dialect.insertCmd.cs) 中的 BuildInsertCmd、多行值渲染逻辑和必要的私有辅助方法，保留现有方法签名及扩展点 |
| 新增测试 | `Tests/TestBug/src/TestPure/SQLBuilder/InsertMixedColumnsTests.cs`、`Tests/TestBug/src/TestPure/Repo/RepoInsertMixedColumnsTests.cs` |
| 计划与记录 | 本文，记录基线、失败证据、修复后结果和实际 diff |

禁止修改 SqlGoup 公共行为、setCore、EntityTranslator、仓储阈值、Bulk、Update、Upsert、执行器和事务策略。禁止改公共 API、依赖、目标框架、全局空值策略、现有测试期望和业务项目。不得顺手整理格式、编码或重构无关路径。不得降级为逐行写入，不得向单行、整批未出现的列或其他写入路径补 NULL。

若验证发现必须越过上述文件、需要改变事务边界、依赖特定方言新语法，或生成主键的顺序无法保证，先保留失败用例并记录证据，另行评审范围。不得直接扩大补丁。框架修复发布及业务端恢复批量写入分开安排。

## 3. 第一步，先写测试锁定现场

使用 xUnit、FluentAssertions，参照 [SQLCmdSegmentsInsertValuesTests](../../../Tests/TestBug/src/TestPure/SQLBuilder/SQLCmdSegmentsInsertValuesTests.cs) 和 [RepoBatchWriteRangeTests](../../../Tests/TestBug/src/TestPure/Repo/RepoBatchWriteRangeTests.cs)。测试使用合成数据，不依赖招采项目、业务库、源 HTML 或网络。

**两层验证**

1. PostgreSQL 离线命令层使用 TestDatabaseHelper.CreateTestDBInstance，按实际 prepareInsert → newRow → prepareInsert → toInsert 路径构造 SQLCmd。遍历 ExpandSegments()，对每段核对列清单、每个元组的参数绑定、主键顺序、参数范围和缺省列。使用受控简单值，禁止仅以字符串逗号数或 toRawSQL 文本判断正确性。
2. SQLite 使用现有隔离测试夹具和测试专用表。建议列为 Id、ParentId（可空）、Name 和 Branch（同类型，分别设置不同的非空默认值）。按主键逐字段回读，对照预先写明的期望值。混合缺值时单独断言 NULL 和数据库默认值的差别。小样本强制 MultiValues 或下调当前仓储实例阈值，不动全局配置。用例完成后清理专用测试数据。

| 编号 | 输入与路径 | 必须断言 |
|---|---|---|
| T01 | 两行 ParentId 分别为 null、有效值，再反序执行 | 两种顺序都列出 ParentId。缺值位置为 SQL NULL，无占位参数；有值位置绑定准确外键 |
| T02 | 行 1 仅 Name=N1，行 2 仅 Branch=B2，行 3 仅 Name=N3 | 同宽错列回归。依次回读 (N1,NULL)、(NULL,B2)、(N3,NULL)，逐字段校验 |
| T03 | 同列全部被 IgnoreNull 过滤、全部有值、单行、空列表 | 全部被过滤时列清单省略该列，回读数据库默认值。原有单行、同列和空列表行为保持不变 |
| T04 | 5 行中仅第 3 行提供 ParentId，分别设置批大小 1、2、3、200 | 参数预算充足时段数依次为 5、3、2、1。所有段列名及顺序相同，只有第 3 行绑定外键，其余 4 行补 NULL |
| T05 | 87 行依次为 6 无父键、15 有父键、11 无父键、55 有父键，再测反序。构造 21 个公共列和 1 个可选列 | 每个元组 22 个位置，17 个缺位补 NULL，70 个外键准确，87 个 ID 各一次。预算充足时批大小 200 得 1 段，大小 10 得 9 段 |
| T06 | IgnoreNull、AsDBNull、DBNull、从未 set、仅更新列、部分行 insetable=false | 混合缺值回读 NULL，全批缺省触发默认值，显式 NULL 保留。受限值不得进入参数；仅更新列不进入清单 |
| T07 | 首行少参数、后行多参数，包含基础参数和非参数化常量，预算恰好够或少一个 | 各段均不超预算，NULL 不占参数。参数和值逐列对应，不串段。同名字段不同 set 顺序仍正确 |
| T08 | 默认阈值 31、32、33 行；仓储 InsertRange 和 UnitOfWork.InsertRange | 可空无默认值列跨阈值回读一致。对带默认值的混合缺失列，逐行路径取默认值，多行路径补 NULL。保留既有 SaveRange 回归 |
| T09 | 显式事务下后段制造主键冲突，调用方回滚；另测正常提交 | 异常向上传递、回滚后零残留；成功时无丢行、无重复。不得假定无事务的多段写入天然原子 |
| T10 | 现有单行及分片 InsertReturnId/Ids、SQL 前后缀、空 newRow 占位；同列 5 行批大小 2 | 保持现有返回主键顺序和命令元数据；同列分片仍为 2+2+1，空占位不产生额外记录 |

**测试先行门槛**：先只提交测试差异。在基线至少证实 T01 的列值不等、T02 的同宽错列、T04 的跨段问题以及 T05 的现场分布失败，保存失败断言和生成 SQL。T03 等对照用例应通过。若没有复现，先检查是否误走逐行或 Bulk 分支，不能直接修改框架。测试不得把错误 SQL 当作预期结果。

## 4. 第二步，具体修改位置

### 4.1 在 BuildInsertCmd 中只确定一次列清单

1. 保留单行和空输入早返回。沿用 group.GetInsertRowIndices() 过滤空占位，使用原始 rowIndex 访问 values。多行状态若仅剩一条有效记录，按实际有效行生成，空占位不能决定列名。
2. 在分片前扫描 group.columns。按现有顺序保留至少一个有效行存在可插入 ColPair 的字段。只引用已有 SetFrag，不复制各行值，不回填或修改 values，不按列名排序。比较每列的有效可插入行数与有效行数即可识别缺位，不能仅比较每行字段数量。不要拿实体反射列集合替代 columns。
3. 仅当整批列一致且预算安全时保留原有快速路径。存在缺位时，即使未超批，也要绕开 [group.buildInsert() 快速返回](../../../pure/src/ado/data/dialect/Dialect.insertCmd.cs#L52)，复用后面的分片组装流程，只有一段时仍返回普通 SQLCmd。
4. 将 [按第一行取列](../../../pure/src/ado/data/dialect/Dialect.insertCmd.cs#L63) 改为使用整批有序列清单，所有分片共享 insertCols。禁止按分片重新计算列并集。

### 4.2 按相同列序填充每行

[现有多行渲染](../../../pure/src/ado/data/dialect/Dialect.insertCmd.cs#L138) 中的 continue 会丢失位置。下列伪代码描述目标行为，省略原有参数与字面量写法。

```csharp
for (int col = 0; col < insertFields.Count; col++)
{
    var field = insertFields[col];
    if (col > 0) sb.Append(",");
    if (!field.values.TryGetValue(rowIndex, out var pair) || !pair.insetable)
    {
        sb.Append("NULL");
        continue;
    }
    // 保留已有参数键、前缀、DataFam、表达式和字面量处理。
    // 无参数名时仍用原始 rowIndex 和当前清单列序号 col 构造。
}
```

仅在渲染时写 NULL，不添加空参数，不把字符串 "NULL" 作为参数值。保留 ParameterizeInsertRowFromGroup 的 protected virtual 签名和原有扩展行为。不得在 Dialect 实例上缓存本次命令的列清单，也不得临时替换共享 group.columns。若传递过滤后的列集合必须改变外部方言扩展契约，停下评审，不静默绕开重写方法。

### 4.3 参数预算和命令封装

- [现有首行估算](../../../pure/src/ado/data/dialect/Dialect.insertCmd.cs#L44) 无法覆盖后续行参数更多的情况。沿用 CountInsertParamsForRow 统计实际参数，按批大小和剩余参数预算切片。每段先扣除 basePs，再按行累计，超过限制前结束当前段。单行本身超限沿用既有错误处理，不放宽方言限制。
- 同一列清单用于所有段。仅当达到批大小或参数上限时切段。复用现有 expression.buildInsert、SQLSeg、SQLCmd、FinalizeInsertCmd 和表名前后缀逻辑。每段参数独立，单段保持原返回形式。
- 复杂度按行数乘列数控制，不在逐单元格循环内重复扫描整列。禁止创建行数乘列数的补空对象矩阵。不得重复调用实体翻译、保存钩子或 SQL 事件。

## 5. 第三步，回归与发布门槛

从 mooSQL2024 根目录执行。先针对新增用例，再跑关联套件。仅使用测试夹具或离线方言，不连接生产数据库。

```powershell
$project = 'Tests/TestBug/mooSQL.Tests.csproj'
dotnet test $project -f net10.0 --filter 'FullyQualifiedName~InsertMixedColumnsTests'
dotnet test $project -f net10.0 --filter 'FullyQualifiedName~InsertMixedColumnsTests|FullyQualifiedName~RepoBatchWriteRangeTests|FullyQualifiedName~SQLCmdSegmentsInsertValuesTests|FullyQualifiedName~InsertReturnIdTests|FullyQualifiedName~SQLBuilderInsertListTableSqliteTests|FullyQualifiedName~RepoUpdateBatchTests'
git status --short --untracked-files=all
git diff --check
git diff --stat
git diff --cached --stat
```

- [x] 记录基线提交、实际测试数量和失败原因，确认两类新增测试均被发现。修复后原样重跑，全绿，连续两次无状态污染。
- [x] 对项目声明的 net6.0、net8.0、net10.0、net11.0 运行关联回归。缺失运行时须标记未验证，不得以跳过代替通过。
- [x] PostgreSQL 离线命令验证及 SQLite 实际回读均通过。在隔离 PostgreSQL 测试库复核 T01、T02、T05、T06、T09，记录数据库版本与结果。不能以离线 SQL 代替实际执行结论。
- [x] 比较修复前后同列 87 行和 1000 行的 SQL 段数、参数数及生成耗时。无额外数据库往返，无明显性能退化。交替缺值不额外拆段。
- [x] 对照变更清单复核已跟踪、已暂存和新增文件。生产文件最多 1 个，测试文件最多 2 个。任何越界、行为变化未解释或关键验证缺失均暂缓发布。
- 回退仅撤销本次生产补丁，保留复现证据和测试记录。业务端现有逐行事务方案保持不动。

## 6. 实施结果

生产改动仅在 [Dialect.insertCmd.cs](../../../pure/src/ado/data/dialect/Dialect.insertCmd.cs)。新增 [PostgreSQL 命令测试](../../../Tests/TestBug/src/TestPure/SQLBuilder/InsertMixedColumnsTests.cs) 和 [SQLite 回读测试](../../../Tests/TestBug/src/TestPure/Repo/RepoInsertMixedColumnsTests.cs)。未调整项目依赖、事务层、业务端或 NuGet 版本。

| 验证项 | 结果 |
|---|---|
| 基线 d559ddd | 首批 22 例中 18 例失败。补齐基础参数、空占位用例后，用原版程序集重跑最终 24 例，20 例失败、4 例通过。复现 22 列仅 21 个值，且 SQLite 回读第 2 行 Name 得到原应写入 Branch 的 B2 |
| 修复后 | net6.0、net8.0、net10.0、net11.0 各 66 个关联用例通过。net10.0 再次独立运行新增 24 例全部通过。Pure 另外通过 net451、net462 Release 编译 |
| PostgreSQL 18.6 临时实例 | T01 正反序、T02 同宽错列、T05 87 行单段与 9 段、T06 显式 NULL 与默认值、T09 新建 builder 后首个操作开启事务，均实写通过。后段主键冲突后零残留，成功提交前其他连接不可见、提交后可见。实例已关闭 |
| 同列 SQL 生成抽查 | .NET 10 Release、4 列、批大小 200，关闭分层编译，交替运行三轮取各轮中位数的中位数。87 行均为 1 段 348 参数，约 58.8 → 61.3 微秒。1000 行均为 5 段 4000 参数，约 1145.3 → 1085.9 微秒。仅测 toInsert，本机计时有波动，不作为数据库吞吐结论 |

**独立风险，未纳入本次修复**。在 PostgreSQL 18.6 上使用同一个 builder 先执行普通写入，随后 clear、beginTransaction，再写入两段同列数据并在后一段制造重复主键。基线和修复版都保留了前一段的两行。普通写入会创建 Executor，[InTransaction](../../../pure/src/ado/builder/basis/SQLBuilder.cs#L49) 仅检查 Executor 是否存在，[beginTransaction](../../../pure/src/ado/builder/stepBuilder/StepBuilder.cs#L368) 因此可能提前返回。此路径不能据此认为事务已开启。需单独评审事务状态判断；本次未更改事务层。要求原子写入时，使用新的 builder 在首次执行前开启事务。
