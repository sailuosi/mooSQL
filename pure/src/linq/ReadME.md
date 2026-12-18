
# Fast LINQ（`pure/src/linq`）

## 架构定位

**Fast LINQ 是 mooSQL 的本 ORM 特色查询层**，经 **`useBus` / `useDbBus`** 进入 `IDbBus<T>` / `EnDbBus<T>`，由 `FastLinqFactory` → `FastLinqCompiler` 编译。与 Ext LINQ（标准 Queryable、对标 EF）**并行发展**，本路径 **持续增强**，不作为被 Ext 替换的过渡实现。

- 全景与对比：`ext/src/linq/LINQ全景分析与项目对比.md`
- 架构详解：`doc/docs/moohelp/arch/linq-architecture.md`

---

basis -- 基础框架层，支撑 Queryable的基础实现

总明面上的入口  DbBus
	实际入口    EnDbBus

实体
	查询器 EntityQueryable
	提供器 EntityQueryProvider
	约束   IAsyncQueryProvider

实体查询的执行引擎
	
	约束 IQueryCompiler





translator 文件夹  -- 存放真正执行 expression翻译的核心逻辑。

fast      -- 直译LINQ的解析器



表达式方面：
	where like 传统是使用 Contains方法指代


	所有扩展方法表达式，基于 IQueryable 接口进行扩展，
	对于无法在扩展方法中实现的方法，采用在IDbBus中声明，在BaseDbBus中实现的方式进行处理；
	对于需要降格到Bus的问题，通过 ToBus桥接方法来实现。
