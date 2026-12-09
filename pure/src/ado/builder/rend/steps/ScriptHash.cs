using System;

namespace mooSQL.data
{
    /// <summary>
    /// 编排指纹累加器。net6+ 直接使用 <see cref="HashCode.Combine"/>；旧框架使用确定性混洗。
    /// 热路径零堆分配。
    /// </summary>
    public struct ScriptHash
    {
        private int _hash;

        /// <summary>
        /// Add。
        /// </summary>
        public void Add(int value)
        {
#if NET6_0_OR_GREATER
            _hash = HashCode.Combine(_hash, value);
#else
            _hash = Combine(_hash, value);
#endif
        }

        /// <summary>
        /// Add。
        /// </summary>
        public void Add(bool value)
        {
#if NET6_0_OR_GREATER
            _hash = HashCode.Combine(_hash, value);
#else
            Add(value ? 1 : 0);
#endif
        }

        /// <summary>
        /// Add。
        /// </summary>
        public void Add(string value)
        {
#if NET6_0_OR_GREATER
            _hash = HashCode.Combine(_hash, value);
#else
            Add(value == null ? 0 : value.GetHashCode());
#endif
        }

        /// <summary>
        /// Add。
        /// </summary>
        public void Add(object value)
        {
            // 装箱值类型必须拆开再累加：HashCode.Combine(object) 在 T=object 时走引用分支，
            // 虽对多数装箱值可用 GetHashCode，但与显式 Add(int/bool/string) 路径对齐更稳妥。
            if (value == null)
            {
                Add(0);
                return;
            }
            if (value is string s)
            {
                Add(s);
                return;
            }
            if (value is int i)
            {
                Add(i);
                return;
            }
            if (value is bool b)
            {
                Add(b);
                return;
            }
            if (value is long l)
            {
                Add(unchecked((int)l) ^ (int)(l >> 32));
                return;
            }
#if NET6_0_OR_GREATER
            _hash = HashCode.Combine(_hash, value.GetHashCode());
#else
            Add(value.GetHashCode());
#endif
        }

        /// <summary>
        /// ToHashCode。
        /// </summary>
        public int ToHashCode()
        {
            return _hash;
        }

#if !NET6_0_OR_GREATER
        /// <summary>仿 System.HashCode 混洗（确定性、无随机种子）。</summary>
        private static int Combine(int h1, int h2)
        {
            unchecked
            {
                uint rol5 = ((uint)h1 << 5) | ((uint)h1 >> 27);
                return ((int)rol5 + h1) ^ h2;
            }
        }
#endif
    }
}
