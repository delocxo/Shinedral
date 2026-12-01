using System.Globalization;
using System.Numerics;

partial class Semantics
{
    public (BigInteger Value, Symbol Symbol) Evaluate(Expr expr)
    {
        switch (expr)
        {
            case IntExpr intExpr:
                {
                    var symbol = ResolveSymbol(intExpr.Symbol);

                    if (symbol is not NumericSymbol numericSymbol || numericSymbol.IsFloat)
                        throw new Error($"'{intExpr.Symbol}' is not a valid integer type");

                    if (!FitsInteger(intExpr.Value, numericSymbol))
                        throw new Error(
                            $"Integer literal '{intExpr.Value.ToString(CultureInfo.InvariantCulture)}' does not fit '{numericSymbol}'",
                            intExpr);

                    return new(intExpr.Value, symbol);
                }

            case CharExpr charExpr:
                {
                    var value = (byte)charExpr.Value;
                    return new(value, Symbols.Uint8);
                }

            case UnaryExpr unaryExpr:
                {
                    var (value, symbol) =
                        unaryExpr.Op is TokenType.Sub &&
                        unaryExpr.Right is IntExpr literal
                            ? (literal.Value, ResolveSymbol(literal.Symbol))
                            : Evaluate(unaryExpr.Right);

                    if (symbol is not NumericSymbol numericSymbol
                        || numericSymbol.IsFloat)
                        throw new Error($"Expected an integer", unaryExpr);

                    if (unaryExpr.Op is TokenType.Sub)
                    {
                        if (!numericSymbol.IsSigned)
                            throw new Error($"Negation requires a signed integer", unaryExpr);

                        value = -value;

                        if (unaryExpr.Right is IntExpr)
                        {
                            if (!FitsInteger(value, numericSymbol))
                                throw new Error($"Integer overflow", unaryExpr);
                        }
                        else
                            value = WrapInteger(value, numericSymbol);
                    }

                    else if (unaryExpr.Op is TokenType.BitwiseNot)
                    {
                        value = WrapInteger(~value, numericSymbol);
                    }

                    else
                        throw new Error($"Invalid compile-time unary operator", unaryExpr);

                    return (value, symbol);
                }

            case BinaryExpr binaryExpr:
                {
                    var left = Evaluate(binaryExpr.Left);
                    var right = Evaluate(binaryExpr.Right);

                    if (!left.Symbol.Compare(right.Symbol))
                        throw new Error($"Binary types must match, '{left.Symbol}' and '{right.Symbol}' dont", binaryExpr);

                    var numericSymbol = (NumericSymbol)left.Symbol;

                    if (binaryExpr.Op is TokenType.Div or TokenType.Mod)
                    {
                        if (right.Value == 0)
                            throw new Error("Division by zero", binaryExpr);

                        if (numericSymbol.IsSigned)
                        {
                            var min = -(BigInteger.One << (numericSymbol.Bits - 1));
                            if (left.Value == min && right.Value == -1)
                                throw new Error("Integer division overflow", binaryExpr);
                        }
                    }

                    if (binaryExpr.Op is TokenType.BitwiseLeftShift or TokenType.BitwiseRightShift)
                    {
                        if (right.Value < 0 || right.Value >= numericSymbol.Bits)
                            throw new Error($"Shift count must be bewtween 0 and {numericSymbol.Bits - 1}", expr.Position);

                        if (binaryExpr.Op is TokenType.BitwiseLeftShift)
                        {
                            var value = WrapInteger(left.Value << (int)right.Value, numericSymbol);
                            return (value, left.Symbol);
                        }

                        return (left.Value >> (int)right.Value, left.Symbol);
                    }

                    var newValue = binaryExpr.Op switch
                    {
                        TokenType.Add => left.Value + right.Value,
                        TokenType.Sub => left.Value - right.Value,
                        TokenType.Mul => left.Value * right.Value,
                        TokenType.Div => left.Value / right.Value,
                        TokenType.Mod => left.Value % right.Value,
                        TokenType.BitwiseAnd => left.Value & right.Value,
                        TokenType.BitwiseOr => left.Value | right.Value,
                        TokenType.BitwiseXor => left.Value ^ right.Value,
                        _ => throw new Error($"Invalid compile-time binary operator", binaryExpr)
                    };

                    newValue = WrapInteger(newValue, numericSymbol);

                    return (newValue, numericSymbol);
                }
        }

        throw new Error($"Cannot use '{expr.GetType().Name}' at compile-time", expr);
    }

    BigInteger WrapInteger(BigInteger value, NumericSymbol numericSymbol)
    {
        var modulus = BigInteger.One << numericSymbol.Bits;

        value &= modulus - 1;

        if (numericSymbol.IsSigned && value >= (modulus >> 1))
            value -= modulus;

        return value;
    }
}