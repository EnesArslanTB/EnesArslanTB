// Short fixed lists whose places have different types, like [name, amount].
using System;

namespace Korada
{
    public interface ITup { int length { get; } object At(int i); void Put(int i, object v); object Clone(); }

    public sealed class Tup<T0, T1> : ITup
    {
        public T0 _0; public T1 _1;
        public Tup() { }
        public Tup(T0 a0, T1 a1) { _0 = a0; _1 = a1; }
        public int length => 2;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; } }
        public Tup<T0, T1> Copy() => (Tup<T0, T1>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2) { _0 = a0; _1 = a1; _2 = a2; }
        public int length => 3;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; } }
        public Tup<T0, T1, T2> Copy() => (Tup<T0, T1, T2>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; }
        public int length => 4;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; } }
        public Tup<T0, T1, T2, T3> Copy() => (Tup<T0, T1, T2, T3>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; }
        public int length => 5;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; } }
        public Tup<T0, T1, T2, T3, T4> Copy() => (Tup<T0, T1, T2, T3, T4>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4, T5> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4; public T5 _5;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; _5 = a5; }
        public int length => 6;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; case 5: return _5; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; case 5: _5 = JS.To<T5>(v); break; } }
        public Tup<T0, T1, T2, T3, T4, T5> Copy() => (Tup<T0, T1, T2, T3, T4, T5>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4, T5, T6> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4; public T5 _5; public T6 _6;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; _5 = a5; _6 = a6; }
        public int length => 7;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; case 5: return _5; case 6: return _6; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; case 5: _5 = JS.To<T5>(v); break; case 6: _6 = JS.To<T6>(v); break; } }
        public Tup<T0, T1, T2, T3, T4, T5, T6> Copy() => (Tup<T0, T1, T2, T3, T4, T5, T6>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4, T5, T6, T7> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4; public T5 _5; public T6 _6; public T7 _7;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6, T7 a7) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; _5 = a5; _6 = a6; _7 = a7; }
        public int length => 8;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; case 5: return _5; case 6: return _6; case 7: return _7; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; case 5: _5 = JS.To<T5>(v); break; case 6: _6 = JS.To<T6>(v); break; case 7: _7 = JS.To<T7>(v); break; } }
        public Tup<T0, T1, T2, T3, T4, T5, T6, T7> Copy() => (Tup<T0, T1, T2, T3, T4, T5, T6, T7>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4; public T5 _5; public T6 _6; public T7 _7; public T8 _8;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6, T7 a7, T8 a8) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; _5 = a5; _6 = a6; _7 = a7; _8 = a8; }
        public int length => 9;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; case 5: return _5; case 6: return _6; case 7: return _7; case 8: return _8; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; case 5: _5 = JS.To<T5>(v); break; case 6: _6 = JS.To<T6>(v); break; case 7: _7 = JS.To<T7>(v); break; case 8: _8 = JS.To<T8>(v); break; } }
        public Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8> Copy() => (Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4; public T5 _5; public T6 _6; public T7 _7; public T8 _8; public T9 _9;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6, T7 a7, T8 a8, T9 a9) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; _5 = a5; _6 = a6; _7 = a7; _8 = a8; _9 = a9; }
        public int length => 10;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; case 5: return _5; case 6: return _6; case 7: return _7; case 8: return _8; case 9: return _9; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; case 5: _5 = JS.To<T5>(v); break; case 6: _6 = JS.To<T6>(v); break; case 7: _7 = JS.To<T7>(v); break; case 8: _8 = JS.To<T8>(v); break; case 9: _9 = JS.To<T9>(v); break; } }
        public Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9> Copy() => (Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4; public T5 _5; public T6 _6; public T7 _7; public T8 _8; public T9 _9; public T10 _10;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6, T7 a7, T8 a8, T9 a9, T10 a10) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; _5 = a5; _6 = a6; _7 = a7; _8 = a8; _9 = a9; _10 = a10; }
        public int length => 11;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; case 5: return _5; case 6: return _6; case 7: return _7; case 8: return _8; case 9: return _9; case 10: return _10; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; case 5: _5 = JS.To<T5>(v); break; case 6: _6 = JS.To<T6>(v); break; case 7: _7 = JS.To<T7>(v); break; case 8: _8 = JS.To<T8>(v); break; case 9: _9 = JS.To<T9>(v); break; case 10: _10 = JS.To<T10>(v); break; } }
        public Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> Copy() => (Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4; public T5 _5; public T6 _6; public T7 _7; public T8 _8; public T9 _9; public T10 _10; public T11 _11;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6, T7 a7, T8 a8, T9 a9, T10 a10, T11 a11) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; _5 = a5; _6 = a6; _7 = a7; _8 = a8; _9 = a9; _10 = a10; _11 = a11; }
        public int length => 12;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; case 5: return _5; case 6: return _6; case 7: return _7; case 8: return _8; case 9: return _9; case 10: return _10; case 11: return _11; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; case 5: _5 = JS.To<T5>(v); break; case 6: _6 = JS.To<T6>(v); break; case 7: _7 = JS.To<T7>(v); break; case 8: _8 = JS.To<T8>(v); break; case 9: _9 = JS.To<T9>(v); break; case 10: _10 = JS.To<T10>(v); break; case 11: _11 = JS.To<T11>(v); break; } }
        public Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> Copy() => (Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
    public sealed class Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> : ITup
    {
        public T0 _0; public T1 _1; public T2 _2; public T3 _3; public T4 _4; public T5 _5; public T6 _6; public T7 _7; public T8 _8; public T9 _9; public T10 _10; public T11 _11; public T12 _12;
        public Tup() { }
        public Tup(T0 a0, T1 a1, T2 a2, T3 a3, T4 a4, T5 a5, T6 a6, T7 a7, T8 a8, T9 a9, T10 a10, T11 a11, T12 a12) { _0 = a0; _1 = a1; _2 = a2; _3 = a3; _4 = a4; _5 = a5; _6 = a6; _7 = a7; _8 = a8; _9 = a9; _10 = a10; _11 = a11; _12 = a12; }
        public int length => 13;
        public object At(int i) { switch (i) { case 0: return _0; case 1: return _1; case 2: return _2; case 3: return _3; case 4: return _4; case 5: return _5; case 6: return _6; case 7: return _7; case 8: return _8; case 9: return _9; case 10: return _10; case 11: return _11; case 12: return _12; } return null; }
        public void Put(int i, object v) { switch (i) { case 0: _0 = JS.To<T0>(v); break; case 1: _1 = JS.To<T1>(v); break; case 2: _2 = JS.To<T2>(v); break; case 3: _3 = JS.To<T3>(v); break; case 4: _4 = JS.To<T4>(v); break; case 5: _5 = JS.To<T5>(v); break; case 6: _6 = JS.To<T6>(v); break; case 7: _7 = JS.To<T7>(v); break; case 8: _8 = JS.To<T8>(v); break; case 9: _9 = JS.To<T9>(v); break; case 10: _10 = JS.To<T10>(v); break; case 11: _11 = JS.To<T11>(v); break; case 12: _12 = JS.To<T12>(v); break; } }
        public Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> Copy() => (Tup<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>)MemberwiseClone(); object ITup.Clone() => MemberwiseClone();
    }
}
