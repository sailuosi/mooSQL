# KNOWN_BUG-repo-expression-getfirst-and

## ID

`KNOWN_BUG-repo-expression-getfirst-and`

## 场景

`SooRepository.GetFirst(x => x.A == a && x.B == b)`（两字符串等值，对标上传 hash 去重：`KnowledgeBaseId` + `FileHash`）。

底层走 `useDbBus` → `Where(...).Take(1).ToList()` → Fast LINQ → `FastMethodVisitor.WhenRunQuery` 用 `MethodBase.Invoke` 调 `ExecuteQueryEnumT`。

## 现象

当底层 SQL/映射抛错时，外层变成 `System.Reflection.TargetInvocationException`（`Exception has been thrown by the target of an invocation.`），真实原因在 `InnerException`。

典型栈：

- `FastMethodVisitor.WhenRunQuery` → `MethodBase.Invoke`
- `EntityQueryable.GetEnumerator` / `ToList`
- `SooRepository.GetFirst(Expression)`

**澄清（2026-12-01 复现）：** 双字符串 `&&` 在列齐全时 **可以正常查询**；生产上传炸的是「Expression 路径把 SQL 异常（如缺 `Kk_FileHash`）反射包装成 TargetInvocationException」。同条件 Clip `GetFirst` 抛的是带 SQL 文本的 `Exception`，不是 TargetInvocation。

## 对照

| 路径 | 缺列 / SQL 失败时 |
|------|-------------------|
| Expression `GetFirst` / `useDbBus` | `TargetInvocationException`（可读信息在 Inner） |
| Clip `GetFirst((c,t)=> c.where…where…)` | 普通 `Exception`，Message 含 SQL 与驱动错误 |

列齐全时两条路径都应命中/未命中正常返回。

## 业务触发

- 产品：`bidaibuddy` `KnowledgeService.UploadFileAsync`
- 原调用：Expression `GetFirst(k => k.KnowledgeBaseId == id && k.FileHash == hash)`
- 存量库可能缺 `Kk_FileHash` 等列 → SQL 失败 → 前端只见 TargetInvocation
- **业务已改 Clip 绕过 + EnsureColumn**；本 bug 仍记在框架反射包装层

## 期望修复

1. `WhenRunQuery` / `Invoke` 路径：捕获 `TargetInvocationException` 后抛出 `InnerException`（或等价 unwrap），使外层消息可读
2. 列齐全时 Expression `GetFirst` / `Where(...&&...).Take(1).ToList()` 行为与 Clip 一致（不抛、命中返回实体、未命中 default）
3. 修完后：诊断用例改为断言「不再包成 TargetInvocation」；Skip 契约用例去掉 Skip 变绿

## 关联测试

- `Tests/TestBug/src/TestPure/Repo/RepoExpressionGetFirstAndBugTests.cs`
  - `Clip_…_OK`：列齐全对照（须绿）
  - `KNOWN_BUG_Expression_WrapsSqlError_AsTargetInvocation`：**现行复现（须绿=仍能看到包装）**；修 unwrap 后改断言
  - `KNOWN_BUG_Clip_MissingColumn_ThrowsReadableException`：对照 Clip 不包 TargetInvocation（须绿）
  - `KNOWN_BUG_Expression_GetFirst_TwoStringAnd_HitAndMiss` 等：`[Fact(Skip=…)]` 期望行为契约

## 本批范围

不修复 `FastMethodVisitor`；只留可复现用例 + 文档 + 业务侧 Clip/EnsureColumn 绕过。
