// 基础功能说明：


using mooSQL.utils;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace mooSQL.data
{
    /// <summary>
    /// SQL语句中的 whereIn条件集合
    /// </summary>
    public class WhereListBag
    {
        /// <summary>
        /// 当数值集合时，数字在拼入SQL时不会作为字符串处理
        /// </summary>
        public bool isNumberBag=false;

        /// <summary>
        /// 当前库实例；字面量经 <c>DBLive.dialect.mapping</c> 输出。
        /// </summary>
        public DBInstance DBLive { get; }

        /// <summary>
        /// 库字段类型。为 <see cref="DataFam.Undefined"/> 时走原三桶路径；有效时走方言强类型发射。
        /// </summary>
        public DataFam DataFam { get; set; } = DataFam.Undefined;

        /// <summary>
        /// 有效 DataFam 下的安全字面量（完整片段，可含 ::cast）。
        /// </summary>
        public List<string> typedLiterals { get; private set; }

        /// <summary>
        /// 有效 DataFam 下的强类型参数值（与简单 where 同构绑参）。
        /// </summary>
        public List<object> typedParams { get; private set; }

        /// <summary>
        /// 字段名
        /// </summary>
        public string field;
        /// <summary>
        /// 操作符
        /// </summary>
        public string op;
        /// <summary>
        /// 未处理的值集合
        /// </summary>
        public HashSet<string> values;
        /// <summary>
        /// 数值型的。
        /// </summary>
        public HashSet<string> numValues;
        /// <summary>
        /// 无风险的值列表
        /// </summary>
        public HashSet<string> safedStrValues;
        /// <summary>
        /// 有风险的值列表
        /// </summary>
        public HashSet<string> unSafeValues;

        /// <summary>
        /// 构造函数。
        /// </summary>
        /// <param name="dbLive">当前库实例。</param>
        public WhereListBag(DBInstance dbLive) {
            DBLive = dbLive;
            this.values = new HashSet<string>();
            this.numValues = new HashSet<string>();
            this.safedStrValues = new HashSet<string>();
            this.unSafeValues = new HashSet<string>();
            this.typedLiterals = new List<string>();
            this.typedParams = new List<object>();
        }

        /// <summary>
        /// 是否启用强类型发射路径。
        /// </summary>
        public bool IsTyped => DataFam != DataFam.Undefined;

        /// <summary>
        /// 已收录项数（旧三桶或 typed 桶）。
        /// </summary>
        public int ItemCount
        {
            get
            {
                if (IsTyped)
                    return (typedLiterals?.Count ?? 0) + (typedParams?.Count ?? 0);
                return (numValues?.Count ?? 0)
                    + (safedStrValues?.Count ?? 0)
                    + (unSafeValues?.Count ?? 0);
            }
        }

        /// <summary>
        /// 字段类型
        /// </summary>
        public string dataType;

        /// <summary>
        /// 泛型方法 newBag（返回 WhereListBag）。
        /// </summary>
        public static WhereListBag newBag<T>(IEnumerable<T> list, DBInstance dbLive) {
            return newBag(list, dbLive, DataFam.Undefined);
        }

        /// <summary>
        /// 泛型 newBag，可指定 <see cref="DataFam"/>。
        /// </summary>
        public static WhereListBag newBag<T>(IEnumerable<T> list, DBInstance dbLive, DataFam dataFam)
        {
            var bag = new WhereListBag(dbLive);
            bag.DataFam = dataFam;
            var t = typeof(T);
            t = t.UnwrapNullable();
            if (t == typeof(int) || t == typeof(float) || t == typeof(double) || t == typeof(long) || t == typeof(decimal) || t == typeof(short) || t == typeof(byte) || t == typeof(sbyte) || t == typeof(ushort) || t == typeof(uint) || t == typeof(ulong)) {
                bag.isNumberBag = true;
            }
            bag.addValues(list);
            return bag;
        }

        /// <summary>
        /// newBag 方法（返回 WhereListBag）。
        /// </summary>
        public static WhereListBag newBag(IEnumerable list, DBInstance dbLive)
        {
            return newBag(list, dbLive, DataFam.Undefined);
        }

        /// <summary>
        /// newBag，可指定 <see cref="DataFam"/>。
        /// </summary>
        public static WhereListBag newBag(IEnumerable list, DBInstance dbLive, DataFam dataFam)
        {
            var bag = new WhereListBag(dbLive);
            bag.DataFam = dataFam;
            bool isAllNum=true;
            if (list != null)
            {
                foreach (var v in list) {
                    if (v == null)
                        continue;
                    var t = v.GetType();
                    if (isAllNum && !(t == typeof(int) || t == typeof(float) || t == typeof(double)))
                    {
                        //有一个不是数值型，则都不按数值型处理
                        isAllNum = false;
                    }
                    bag.addValue(v);
                }
            }
            if (isAllNum) { 
                bag.isNumberBag= true;
            }
            return bag;
        }

        /// <summary>
        /// 添加一组参数
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="list"></param>
        /// <returns></returns>

        public int addValues<T>(IEnumerable<T> list) {
            int cc = 0;
            if (list == null)
                return cc;
            if (typeof(T) == typeof(string)) {
                foreach (var v in list) { 
                    var str=v as string;
                    cc+=addStrValue(str);
                }
                return cc;
            }

            if (IsTyped)
            {
                foreach (var item in list)
                {
                    if (item == null)
                        continue;
                    if (item is IEnumerable listed && item is not string && item is not byte[])
                    {
                        foreach (var lv in listed)
                            cc += addValue(lv);
                        continue;
                    }
                    cc += EmitTyped(item);
                }
                return cc;
            }

            
            var realType = typeof(T);
            var isNum = realType == typeof(Double) || realType == typeof(float) || realType == typeof(int);

            var isSafeStr= realType == typeof(Guid) || realType == typeof(Boolean);

            foreach (var item in list)
            {
                if (item == null) {
                    continue;
                }
                if (isNum) {
                    if (numValues.Add(item.ToString())) {
                        cc++;
                    }
                }
                // string / byte[] 实现 IEnumerable，但必须整值加入，不能按元素展开
                // （否则 List<object> 里的 GUID 字符串会被拆成 'a','x',...）
                if (item is IEnumerable listed && item is not string && item is not byte[])
                {
                    foreach (var lv in listed)
                    {
                        cc += addValue(lv);
                    }
                    continue;
                }
                var str = item.ToString();
                if (isSafeStr) { 
                    
                    if (string.IsNullOrWhiteSpace(str)) continue;
                    if (safedStrValues.Add(str)) { 
                        cc++;
                    }
                    continue;
                }
                //普通文本字符串
                cc += addStrValue(str);
                
            }
            return cc;
        }
        /// <summary>
        /// 泛型方法 addValue（返回 int）。
        /// </summary>
        public int addValue<T>(T item)
        {

            var cc = 0;
            if (item == null)
            {
                return cc; 
            }

            if (IsTyped)
                return EmitTyped(item);

            var realType = typeof(T);
            var isNum = realType == typeof(Double) || realType == typeof(float) || realType == typeof(int);

            var isSafeStr = realType == typeof(Guid) || realType == typeof(Boolean);

            if (isNum)
            {
                if (numValues.Add(item.ToString()))
                {
                    cc++;
                }
            }
            var str = item.ToString();
            if (isSafeStr)
            {

                if (string.IsNullOrWhiteSpace(str)) return cc; 
                if (safedStrValues.Add(str))
                {
                    cc++;
                }
                return cc;
            }
            //普通文本字符串
            cc += addStrValue(str);

            
            return cc;
        }
        /// <summary>
        /// addStrValues 方法（返回 int）。
        /// </summary>
        public int addStrValues(IEnumerable<string> list)
        {
            int cc = 0;
            foreach (var item in list)
            {
                cc += addStrValue(item);
            }
            return cc;
        }

        /// <summary>
        /// addStrValue 方法（返回 int）。
        /// </summary>
        public int addStrValue(string str) {
            if (string.IsNullOrWhiteSpace(str)) return 0;
            if (IsTyped)
                return EmitTyped(str);

            if (isNum(str))
            {
                return numValues.Add(str) ? 1 : 0;
            }

            if (isSafeStr(str)||RegxUntils.isGUID(str))
            {
                return safedStrValues.Add(str) ? 1 : 0;
            }
            return unSafeValues.Add(str)?1:0;
            
        }

        int EmitTyped(object value)
        {
            var exp = DBLive?.expression ?? DBLive?.dialect?.expression;
            if (exp == null)
                return 0;
            var kind = exp.TryEmitWhereInItem(DataFam, value, out var literalSql, out var paramValue);
            switch (kind)
            {
                case WhereInEmitKind.Literal:
                    if (string.IsNullOrWhiteSpace(literalSql))
                        return 0;
                    typedLiterals.Add(literalSql);
                    return 1;
                case WhereInEmitKind.Parameter:
                    if (paramValue == null)
                        return 0;
                    typedParams.Add(paramValue);
                    return 1;
                default:
                    return 0;
            }
        }


        private bool isSafeStr(string str) {
            //核验是否安全
            //简单纯粹的字符串，由数字、字母的构成的无特殊符号字符串
            var simpleReg = new Regex("^[0-9a-zA-Z._]+$");
            if(simpleReg.IsMatch(str)) { return true; }
            return false;
        }

        private bool isNum(string val) {
            return Regex.IsMatch(val, @"^[+-]?[0-9]*[.]?[0-9]*$");
        }

        /// <summary>
        /// 返回逗号拼接的结果，不含括号。
        /// </summary>
        public string toWhereIn(IEnumerable<string> unSafeParaedNames)
        {
            var vals = this.toWhereInValues(unSafeParaedNames);
            return string.Join(",", vals);
        }

        /// <summary>
        /// 支持自动分组的 where in 参数列表，size 为每组数量，超过则自动分组返回多条结果。
        /// </summary>
        public List<string> toWhereIn(IEnumerable<string> unSafeParaedNames, int? size)
        {
            var tstr = new List<string>();
            var vals = this.toWhereInValues(unSafeParaedNames);
            if (size == null || size < 1)
            {
                var t = string.Join(",", vals);
                if (!string.IsNullOrWhiteSpace(t))
                    tstr.Add(t);
                return tstr;
            }

            int cc = 0;
            var groupValues = new List<string>();
            foreach (string str in vals)
            {
                groupValues.Add(str);
                cc++;
                if (cc >= size)
                {
                    var part = string.Join(",", groupValues);
                    tstr.AddNotEmpty(part);
                    cc = 0;
                    groupValues.Clear();
                }
            }
            if (groupValues.Count > 0)
            {
                var part = string.Join(",", groupValues);
                tstr.AddNotEmpty(part);
            }
            return tstr;
        }

        /// <summary>
        /// 返回 IN 列表片段（安全串经 <c>DBLive.dialect.mapping</c> 输出完整字面量，调用方不得再包引号）。
        /// </summary>
        public List<string> toWhereInValues(IEnumerable<string> unSafeParaedNames)
        {
            if (IsTyped)
            {
                var typed = new List<string>();
                if (typedLiterals != null)
                    typed.AddRange(typedLiterals);
                if (unSafeParaedNames != null)
                {
                    foreach (var v in unSafeParaedNames)
                        typed.Add(v);
                }
                return typed;
            }

            var mapping = DBLive.dialect.mapping;
            var vals = new List<string>();
            if (isNumberBag)
            {
                vals.AddRange(numValues);
            }
            else
            {
                foreach (var v in numValues)
                    vals.Add(mapping.valueToSQLString(v));
            }

            foreach (var v in safedStrValues)
            {
                if (RegxUntils.isGUID(v))
                    vals.Add(mapping.valueToSQLGuid(v));
                else
                    vals.Add(mapping.valueToSQLString(v));
            }
            foreach (var v in unSafeParaedNames)
                vals.Add(v);
            return vals;
        }
    }
}
