using System;
using System.Threading.Tasks;

namespace MyObjects;

public interface IOneOf
{    
    object Value { get; }
}

public class OneOf<T0, T1> : IOneOf where T0 : notnull where T1 : notnull
{
    public object Value { get; }

    public OneOf(T0 value) => this.Value = value;
    public OneOf(T1 value) => this.Value = value;

    public async Task<OneOf<TR0, TR1>> SwitchAsync<TR0, TR1>(Func<T0, Task<TR0>> f0, Func<T1, Task<TR1>> f1)
    {
        return this.Value switch
        {
            T0 t0 => await f0(t0),
            T1 t1 => await f1(t1),
            _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
        };
    }
    
    public async Task<TR> SwitchAsync<TR>(Func<T0, Task<TR>> f0, Func<T1, Task<TR>> f1)
    {
        return this.Value switch
        {
            T0 t0 => await f0(t0),
            T1 t1 => await f1(t1),
            _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
        };
    }
    
    public OneOf<TR0, TR1> Switch<TR0, TR1>(Func<T0, TR0> f0, Func<T1, TR1> f1)
    {
        return this.Value switch
        {
            T0 t0 => new OneOf<TR0, TR1>(f0(t0)),
            T1 t1 => new OneOf<TR0, TR1>(f1(t1)),
            _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
        };
    }

    public TR Switch<TR>(Func<T0, TR> f0, Func<T1, TR> f1)
    {
        return this.Value switch
        {
            T0 t0 => f0(t0),
            T1 t1 => f1(t1),
            _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
        };
    }
    
    public static implicit operator OneOf<T0, T1>(T1 t) => new(t);
    public static implicit operator OneOf<T0, T1>(T0 t) => new(t);
}

public class OneOf<T0, T1, T2> : IOneOf where T0 : notnull where T1 : notnull where T2 : notnull
{
    public object Value { get; }

    public OneOf(T0 value) => this.Value = value;
    public OneOf(T1 value) => this.Value = value;
    public OneOf(T2 value) => this.Value = value;

    public OneOf<TR0, TR1, TR2> Switch<TR0, TR1, TR2>(Func<T0, TR0> f0, Func<T1, TR1> f1, Func<T2, TR2> f2)
    {
        return this.Value switch
        {
            T0 t0 => new OneOf<TR0, TR1, TR2>(f0(t0)),
            T1 t1 => new OneOf<TR0, TR1, TR2>(f1(t1)),
            T2 t2 => new OneOf<TR0, TR1, TR2>(f2(t2)),
            _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
        };
    }

    public TR Switch<TR>(Func<T0, TR> f0, Func<T1, TR> f1, Func<T2, TR> f2)
    {
        return this.Value switch
        {
            T0 t0 => f0(t0),
            T1 t1 => f1(t1),
            T2 t2 => f2(t2),
            _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
        };
    }
    
    public static implicit operator OneOf<T0, T1, T2>(T0 t) => new(t);
    public static implicit operator OneOf<T0, T1, T2>(T1 t) => new(t);
    public static implicit operator OneOf<T0, T1, T2>(T2 t) => new(t);
    public static implicit operator OneOf<T0, T1, T2>(OneOf<T0, T1> t) => t.Switch<OneOf<T0, T1, T2>>(t1 => t1, t2 => t2);
    public static implicit operator OneOf<T0, T1, T2>(OneOf<T0, T2> t) => t.Switch<OneOf<T0, T1, T2>>(t0 => t0, t2 => t2);
    public static implicit operator OneOf<T0, T1, T2>(OneOf<T1, T2> t) => t.Switch<OneOf<T0, T1, T2>>(t1 => t1, t2 => t2);
}

public class OneOf<T0, T1, T2, T3> : IOneOf where T0 : notnull where T1 : notnull where T2 : notnull where T3 : notnull
 {
     public object Value { get; }
 
     public OneOf(T0 value) => this.Value = value;
     public OneOf(T1 value) => this.Value = value;
     public OneOf(T2 value) => this.Value = value;
     public OneOf(T3 value) => this.Value = value;
 
     public OneOf<TR0, TR1, TR2, TR3> Switch<TR0, TR1, TR2, TR3>(Func<T0, TR0> f0, Func<T1, TR1> f1, Func<T2, TR2> f2, Func<T3, TR3> f3)
     {
         return this.Value switch
         {
             T0 t0 => new OneOf<TR0, TR1, TR2, TR3>(f0(t0)),
             T1 t1 => new OneOf<TR0, TR1, TR2, TR3>(f1(t1)),
             T2 t2 => new OneOf<TR0, TR1, TR2, TR3>(f2(t2)),
             T3 t3 => new OneOf<TR0, TR1, TR2, TR3>(f3(t3)),
             _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
         };
     }
 
     public TR Switch<TR>(Func<T0, TR> f0, Func<T1, TR> f1, Func<T2, TR> f2, Func<T3, TR> f3)
     {
         return this.Value switch
         {
             T0 t0 => f0(t0),
             T1 t1 => f1(t1),
             T2 t2 => f2(t2),
             T3 t3 => f3(t3),
             _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
         };
     }     
     
     public static implicit operator OneOf<T0, T1, T2, T3>(T0 t) => new(t);
     public static implicit operator OneOf<T0, T1, T2, T3>(T1 t) => new(t);
     public static implicit operator OneOf<T0, T1, T2, T3>(T2 t) => new(t);
     public static implicit operator OneOf<T0, T1, T2, T3>(T3 t) => new(t);
 
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T0, T1, T2> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t0 => t0, t1 => t1, t2 => t2);
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T0, T1, T3> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t0 => t0, t1 => t1, t3 => t3);
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T0, T2, T3> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t0 => t0, t2 => t2, t3 => t3);
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T1, T2, T3> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t1 => t1, t2 => t2, t3 => t3);

     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T0, T1> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t0 => t0, t1 => t1);
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T0, T2> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t0 => t0, t2 => t2);
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T0, T3> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t0 => t0, t3 => t3);
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T1, T2> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t1 => t1, t2 => t2);
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T1, T3> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t1 => t1, t3 => t3);
     public static implicit operator OneOf<T0, T1, T2, T3>(OneOf<T2, T3> t) => t.Switch<OneOf<T0, T1, T2, T3>>(t2 => t2, t3 => t3);
 }


public class OneOf<T0, T1, T2, T3, T4> : IOneOf 
    where T0 : notnull where T1 : notnull where T2 : notnull where T3 : notnull where T4 : notnull
{
    public object Value { get; }

    public OneOf(T0 value) => this.Value = value;
    public OneOf(T1 value) => this.Value = value;
    public OneOf(T2 value) => this.Value = value;
    public OneOf(T3 value) => this.Value = value;
    public OneOf(T4 value) => this.Value = value;

    public OneOf<TR0, TR1, TR2, TR3, TR4> Switch<TR0, TR1, TR2, TR3, TR4>(
        Func<T0, TR0> f0,
        Func<T1, TR1> f1,
        Func<T2, TR2> f2,
        Func<T3, TR3> f3,
        Func<T4, TR4> f4)
    {
        return this.Value switch
        {
            T0 t0 => new OneOf<TR0, TR1, TR2, TR3, TR4>(f0(t0)),
            T1 t1 => new OneOf<TR0, TR1, TR2, TR3, TR4>(f1(t1)),
            T2 t2 => new OneOf<TR0, TR1, TR2, TR3, TR4>(f2(t2)),
            T3 t3 => new OneOf<TR0, TR1, TR2, TR3, TR4>(f3(t3)),
            T4 t4 => new OneOf<TR0, TR1, TR2, TR3, TR4>(f4(t4)),
            _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
        };
    }

    public TR Switch<TR>(
        Func<T0, TR> f0,
        Func<T1, TR> f1,
        Func<T2, TR> f2,
        Func<T3, TR> f3,
        Func<T4, TR> f4)
    {
        return this.Value switch
        {
            T0 t0 => f0(t0),
            T1 t1 => f1(t1),
            T2 t2 => f2(t2),
            T3 t3 => f3(t3),
            T4 t4 => f4(t4),
            _ => throw new InvalidOperationException("Invalid type stored in OneOf.")
        };
    }

    // implicit conversions from single types
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(T0 t) => new(t);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(T1 t) => new(t);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(T2 t) => new(t);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(T3 t) => new(t);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(T4 t) => new(t);

    // implicit conversions from 4-type OneOf (exclude each type)
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T1, T2, T3> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t1 => t1, t2 => t2, t3 => t3);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T1, T2, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t1 => t1, t2 => t2, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T1, T3, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t1 => t1, t3 => t3, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T2, T3, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t2 => t2, t3 => t3, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T1, T2, T3, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t1 => t1, t2 => t2, t3 => t3, t4 => t4);

    // implicit conversions from 3-type OneOf (all combinations)
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T1, T2> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t1 => t1, t2 => t2);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T1, T3> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t1 => t1, t3 => t3);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T1, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t1 => t1, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T2, T3> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t2 => t2, t3 => t3);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T2, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t2 => t2, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T3, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t3 => t3, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T1, T2, T3> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t1 => t1, t2 => t2, t3 => t3);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T1, T2, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t1 => t1, t2 => t2, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T1, T3, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t1 => t1, t3 => t3, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T2, T3, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t2 => t2, t3 => t3, t4 => t4);

    // implicit conversions from 2-type OneOf (all combinations)
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T1> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t1 => t1);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T2> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t2 => t2);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T3> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t3 => t3);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T0, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t0 => t0, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T1, T2> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t1 => t1, t2 => t2);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T1, T3> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t1 => t1, t3 => t3);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T1, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t1 => t1, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T2, T3> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t2 => t2, t3 => t3);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T2, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t2 => t2, t4 => t4);
    public static implicit operator OneOf<T0, T1, T2, T3, T4>(OneOf<T3, T4> t) 
        => t.Switch<OneOf<T0, T1, T2, T3, T4>>(t3 => t3, t4 => t4);
}
