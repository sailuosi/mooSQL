# KNOWN_BUG-repo-expression-getfirst-and

## ID

`KNOWN_BUG-repo-expression-getfirst-and`

## 场景

`SooRepository.GetFirst(x => x.A == a && x.B == b)`：两个字符串字段等值用 `&&` 组合（对标业务上传 hash 去重：`KnowledgeBaseId` + `FileHash`）。

底层走 `useDbBus` → `Where(...).Take(1).ToList()`（Fast LINQ）。

## 现象

抛出 `System.Reflection.TargetInvocationException`。

典型栈：

- `FastMethodVisitor.WhenRunQuery`
- `MethodBase.Invoke`
- `EntityQueryable.GetEnumerator` / 查询执行

真实异常在 `InnerException`；外层仅反射包装，业务侧若只看 `Message` 几乎不可读。

## 对照（应成功）

同库同条件的 Clip：

```csharp
repo.GetFirst((c, t) =>
{
    c.where(() => t.A, a)
     .where(() => t.B, b);
});
```

不抛；有匹配返回实体；无匹配返回 `null`/`default`。

## 业务触发

- 产品：`bidaibuddy` `KnowledgeService.UploadFileAsync`
- 原调用：Expression `GetFirst(k => k.KnowledgeBaseId == id && k.FileHash == hash)`
- **业务已改 Clip 绕过**，上传主路径不再依赖本 bug 修复

## 期望修复

1. Expression `GetFirst` / `Where(x => A==a && B==b).Take(1).ToList()` 不抛
2. 无匹配返回 `null`/`default`；有匹配返回实体
3. 若仍经反射调用，异常勿只剩外层 `TargetInvocationException`（至少保留可读 `InnerException` 或 unwrap）

## 关联测试

- `Tests/TestBug/src/TestPure/Repo/RepoExpressionGetFirstAndBugTests.cs`
- Expression / `useDbBus` 用例带 `[Fact(Skip = "KNOWN_BUG-repo-expression-getfirst-and")]`
- Clip 对照为普通 `[Fact]`，须保持绿

**修完后去掉 Skip，若仍红即未修完。**

## 本批范围

不修复 `FastMethodVisitor` / Fast LINQ；仅登记文档 + Skip 复现 + Clip 绿对照。
