using System.Diagnostics;
using System.Numerics;
using LLVMAbstraction;

record Symbol(string Name, bool IsPointer = false)
{
    public virtual bool Compare(Symbol other)
    {
        return this == other;
    }

    public bool Compare(params Symbol[] others)
    {
        return others.Any(Compare);
    }

    public IrType ToIr(IrGeneration irGeneration)
    {
        if (Compare(Symbols.Int8, Symbols.Uint8))
            return IrType.Int8;

        else if (Compare(Symbols.Int16, Symbols.Uint16))
            return IrType.Int16;

        else if (Compare(Symbols.Int32, Symbols.Uint32))
            return IrType.Int32;

        else if (Compare(Symbols.Int64, Symbols.Uint64))
            return IrType.Int64;

        else if (Compare(Symbols.Float32))
            return IrType.Float32;

        else if (Compare(Symbols.Float64))
            return IrType.Float64;

        else if (Compare(Symbols.Void))
            return IrType.Void;

        else if (Compare(Symbols.Bool))
            return IrType.Bool;

        else if (IsPointer)
            return IrType.Pointer;

        else if (this is StructSymbol structSymbol)
            return irGeneration.Structs[structSymbol];

        throw new UnreachableException($"Invalid Type: '{this}'");
    }

    public void RejectVoid(Position position)
    {
        if (Compare(Symbols.Void))
            throw new Error("Cannot use 'void' in this context", position);
    }

    public void RejectVoid(IPosition position)
    {
        RejectVoid(position.Position);
    }

    public bool CanBeAssignedBy(Symbol symbol)
    {
        if (Compare(symbol))
            return true;

        if (this is PointerSymbol && symbol is NullSymbol)
            return true;

        if (this is FunctionSymbol && symbol is NullSymbol)
            return true;

        return false;
    }

    public void RejectIfNotSymbol(Symbol symbol, IPosition position)
    {
        if (!Compare(symbol))
            throw new Error($"Expected '{symbol}', got '{this}'");
    }

    public bool CrossCompare<T1, T2>(Symbol other)
        where T1 : Symbol
        where T2 : Symbol
    {
        return (this is T1 && other is T2) ||
            (this is T2 && other is T1);
    }

    public sealed override string ToString()
    {
        if (this is FunctionSymbol functionSymbol)
            return $"{(functionSymbol.IsVariadic ? "variadic " : "")}{functionSymbol.Name}({string.Join(", ", functionSymbol.Parameters.Select(x => $"{x.Name}: {x.Symbol}"))}) -> {functionSymbol.ReturnSymbol}";
        return Name;
    }
}

record NumericSymbol(string Name, int Bits, bool IsSigned, bool IsFloat) : Symbol(Name);
record BoolSymbol() : Symbol("bool");
record VoidSymbol() : Symbol("void");
record FunctionSymbol(Symbol ReturnSymbol, List<BoundParameter> Parameters, string Name = "function", bool IsVariadic = false, bool IsOverloaded = false) : Symbol(Name, true)
{
    public override bool Compare(Symbol other)
    {
        if (other is not FunctionSymbol right)
            return false;

        return Parameters.Count == right.Parameters.Count &&
            Parameters
                .Zip(right.Parameters)
                .All(x => x.First.Symbol.Compare(x.Second.Symbol)) &&
            ReturnSymbol.Compare(right.ReturnSymbol) &&
            IsVariadic == right.IsVariadic;
    }

    public bool CompareWithoutReturnSymbol(FunctionSymbol right)
    {
        return Parameters.Count == right.Parameters.Count &&
            Parameters
                .Zip(right.Parameters)
                .All(x => x.First.Symbol.Compare(x.Second.Symbol)) &&
            IsVariadic == right.IsVariadic;
    }
}
record PointerSymbol(Symbol InnerSymbol) : Symbol($"{InnerSymbol}*", true)
{
    public override bool Compare(Symbol other)
    {
        if (other is not PointerSymbol right)
            return false;
        return InnerSymbol.Compare(right.InnerSymbol);
    }
}
record NullSymbol() : Symbol("null", true);
record StructSymbol(string Name, Dictionary<string, Symbol> Fields, bool IsState) : Symbol(Name, false);
record VaListSymbol() : Symbol("va_list", true);
record EnumSymbol(
    string Name,
    Dictionary<string, (BigInteger Value, string Name, Position Position)> Values,
    bool IsPartial,
    Symbol Symbol
);

static class Symbols
{
    public static Dictionary<string, Symbol> Registery = new()
    {
    };

    public static void Register(params Symbol[] symbols)
    {
        foreach (var symbol in symbols)
        {
            if (!Registery.TryAdd(symbol.Name, symbol))
                throw new InvalidOperationException($"Type '{symbol}' already exist");
        }
    }

    public static void Register(params (Symbol Symbol, string Name)[] symbols)
    {
        foreach (var symbol in symbols)
        {
            if (!Registery.TryAdd(symbol.Name, symbol.Symbol))
                throw new InvalidOperationException($"Type '{symbol}' already exist");
        }
    }

    public static readonly Symbol Int8 = new NumericSymbol("i8", 8, true, false);
    public static readonly Symbol Int16 = new NumericSymbol("i16", 16, true, false);
    public static readonly Symbol Int32 = new NumericSymbol("i32", 32, true, false);
    public static readonly Symbol Int64 = new NumericSymbol("i64", 64, true, false);

    public static readonly Symbol Uint8 = new NumericSymbol("u8", 8, false, false);
    public static readonly Symbol Uint16 = new NumericSymbol("u16", 16, false, false);
    public static readonly Symbol Uint32 = new NumericSymbol("u32", 32, false, false);
    public static readonly Symbol Uint64 = new NumericSymbol("u64", 64, false, false);

    public static readonly Symbol Float32 = new NumericSymbol("f32", 32, true, true);
    public static readonly Symbol Float64 = new NumericSymbol("f64", 64, true, true);

    public static readonly Symbol Void = new VoidSymbol();
    public static readonly Symbol Bool = new BoolSymbol();
    public static readonly Symbol VaList = new VaListSymbol();

    public static readonly Symbol VoidPointer = new PointerSymbol(Void);
    public static readonly Symbol CharPointer = new PointerSymbol(Uint8);

    public static readonly Symbol Null = new NullSymbol();
}