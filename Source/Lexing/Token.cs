internal enum TokenType
{
    String, Number, Identifier, Char,

    True, False, New, Return, Is, If, Else,
    While, Break, Continue, Null, For,
    Function, Var, Const, Cast, Bitcast,
    Extern, Sizeof, Struct, Variadic, VaStart,
    VaArg, VaEnd, Erase, Unerase, Import,
    Public, Guarded, State, Enum, Partial,

    Add, Sub, Mul, Div, Mod,
    IsEqual, NotEqual, Less, Greater,
    LessEq, GreaterEq, And, Or, Bang,
    BitwiseNot, BitwiseLeftShift, BitwiseRightShift,
    BitwiseAnd, BitwiseOr, BitwiseXor,

    Equal, Semicolon, LeftBracket, RightBracket,
    LeftBrace, RightBrace, LeftParen, RightParen,
    Comma, Period, Hash, Arrow, At, Hook, Colon,
    SkinnyArrow,

    Eof
}

internal record Token(TokenType TokenType, string Lexeme, Position Position);