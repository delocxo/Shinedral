using System.Diagnostics;
using System.Globalization;
using System.IO.Pipelines;
using System.Numerics;
using System.Runtime.ConstrainedExecution;

class Parser
{
    List<Token> _tokens;
    int _i = 0;

    public Parser(List<Token> tokens)
    {
        _tokens = tokens;
    }

    public List<Stmt> Parse()
    {
        List<Stmt> stmts = new List<Stmt>();

        while (NotAtEnd())
        {
            try
            {
                stmts.Add(ParseStmt());
            }
            catch (Error error)
            {
                Error.ErrorReports.Add(error);
                Synchronize();
            }
        }

        return stmts;
    }

    Stmt ParseStmt()
    {
        if (Check(TokenType.Function, TokenType.Variadic))
            return ParseFunction();

        if (Check(TokenType.Return))
            return ParseReturn();

        if (Check(TokenType.Var))
            return ParseVar();

        if (Check(TokenType.Const))
            return ParseVar(true);

        if (Check(TokenType.Extern))
            return ParseExtern();

        if (Check(TokenType.If))
            return ParseIf();

        if (Check(TokenType.While))
            return ParseWhile();

        if (Check(TokenType.Break))
        {
            var pos = PosNext();
            Expect(TokenType.Semicolon);
            return new BreakStmt(pos);
        }

        if (Check(TokenType.Continue))
        {
            var pos = PosNext();
            Expect(TokenType.Semicolon);
            return new ContinueStmt(pos);
        }

        if (Check(TokenType.For))
            return ParseFor();

        if (Check(TokenType.Struct))
            return ParseStruct();

        if (Check(TokenType.Import))
            return ParseImport();

        if (Check(TokenType.State))
            return ParseStruct(true);

        if (Check(TokenType.Enum, TokenType.Partial))
            return ParseEnum();

        return ParseBare();
    }

    void Synchronize(bool consumeBrace = true)
    {
        while (NotAtEnd())
        {
            if (Check(TokenType.Semicolon))
            {
                Next();
                return;
            }

            if (Check(TokenType.RightBrace))
            {
                if (consumeBrace)
                    Next();
                return;
            }

            if (Check(
                TokenType.Function,
                TokenType.Variadic,
                TokenType.Extern))
                return;

            Next();
        }
    }

    Error ThrowUnexpected()
    {
        Token token = Current();
        throw new Error($"Unexpected token '{token.TokenType}'", token.Position);
    }

    BareStmt ParseBare()
    {
        Expr expr = ParseExpr();
        Expect(TokenType.Semicolon);
        return new(expr);
    }

    FunctionStmt ParseFunction(bool parseBody = true)
    {
        bool isVariadic = Check(TokenType.Variadic);

        var pos = PosNext();

        string name = ParseName();

        Expect(TokenType.LeftParen);

        List<AstParameter> parameters = [];

        if (!Check(TokenType.RightParen))
        {
            parameters.Add(ParseParameter());
            while (Match(TokenType.Comma))
                parameters.Add(ParseParameter());
        }

        Expect(TokenType.RightParen);

        string? overload = null;

        List<FunctionFieldPermissionInfo> permissionInfos = [];

        while (Check("read", "write"))
        {
            bool isReadAccess = Check("read");

            Next();

            Expect(TokenType.LeftParen);

            string parent = ParseName();

            Expect(TokenType.Period);

            string field = ParseName();

            Expect(TokenType.RightParen);

            permissionInfos.Add(new(parent, field, isReadAccess));
        }

        if (Match(TokenType.Colon))
            overload = Expect(TokenType.Identifier);

        Expect(TokenType.SkinnyArrow);

        var returnSymbol = ParseSymbol();

        List<Stmt> body = [];

        if (parseBody)
            body = ParseBody();

        return new(
            name,
            returnSymbol,
            parameters,
            body,
            isVariadic,
            overload,
            permissionInfos,
            pos
        );
    }

    ReturnStmt ParseReturn()
    {
        var pos = PosNext();

        if (Match(TokenType.Semicolon))
            return new(null, pos);

        var expr = ParseExpr();

        Expect(TokenType.Semicolon);

        return new ReturnStmt(expr, pos);
    }

    VarStmt ParseVar(bool isConst = false)
    {
        var pos = PosNext();

        var name = ParseName();

        Expect(TokenType.Colon);

        var symbol = ParseSymbol();

        Expect(TokenType.Equal);

        var expr = ParseExpr();

        Expect(TokenType.Semicolon);

        return new(name, symbol, expr, isConst, pos);
    }

    ExternStmt ParseExtern()
    {
        var pos = PosNext();

        var function = ParseFunction(false);

        Expect(TokenType.Semicolon);

        return new(function, pos);
    }

    IfStmt ParseIf()
    {
        var pos = PosNext();

        List<IfBranch> branches = [ParseBranch()];

        while (Check(TokenType.Else) && PeekNotAtEnd() && Peek().TokenType == TokenType.If)
        {
            Next();
            Next();
            branches.Add(ParseBranch());
        }

        List<Stmt>? elseBranch = null;

        if (Match(TokenType.Else))
            elseBranch = ParseBody();

        return new(branches, elseBranch, pos);
    }

    WhileStmt ParseWhile()
    {
        var pos = PosNext();

        var branch = ParseBranch();

        return new(branch, pos);
    }

    ForStmt ParseFor()
    {
        var pos = PosNext();

        Expect(TokenType.LeftParen);

        var Initializer = ParseVar();

        var condition = ParseExpr();

        Expect(TokenType.Semicolon);

        var increment = ParseExpr();

        Expect(TokenType.RightParen);

        var body = ParseBody();

        return new(Initializer, condition, increment, body, pos);
    }

    StructStmt ParseStruct(bool isState = false)
    {
        FieldInfo ParseField()
        {
            var field = ParseParameter();

            // name: type;
            if (Match(TokenType.Semicolon))
                return new(field, FieldAccess.Public, FieldAccess.Public);

            FieldAccess readAccess = FieldAccess.Public;
            FieldAccess writeAccess = FieldAccess.Public;

            Expect(TokenType.LeftBrace);

            if (MatchLexeme("read"))
            {
                Expect(TokenType.Colon);

                readAccess = ParseFieldAccess();

                if (Match(TokenType.Comma))
                {
                    Expect("write");

                    Expect(TokenType.Colon);

                    writeAccess = ParseFieldAccess();
                }
            }
            else if (MatchLexeme("write"))
            {
                Expect(TokenType.Colon);

                writeAccess = ParseFieldAccess();
            }
            else
            {
                throw new Error($"Invalid field mode '{CurrentLexeme()}'");
            }

            Expect(TokenType.RightBrace);

            return new(field, readAccess, writeAccess);
        }

        var pos = PosNext();

        string name = ParseName();

        if (Match(TokenType.Semicolon))
            return new(name, [], isState, pos);

        Expect(TokenType.LeftBrace);

        if (Match(TokenType.RightBrace))
            return new(name, [], isState, pos);

        List<FieldInfo> fields = [ParseField()];

        while (Check(TokenType.Identifier))
        {
            fields.Add(ParseField());
        }

        Expect(TokenType.RightBrace);

        return new(name, fields, isState, pos);
    }

    ImportStmt ParseImport()
    {
        var pos = PosNext();
        var path = Expect(TokenType.String);
        Expect(TokenType.Semicolon);
        return new(path, pos);
    }

    EnumStmt ParseEnum()
    {
        EnumValue ParseEnumValue()
        {
            var pos = CurrentPos();

            string name = ParseName();

            Expect(TokenType.Equal);

            var expr = ParseExpr();

            return new(name, expr, pos);
        }

        var pos = CurrentPos();

        bool isPartial = Match(TokenType.Partial);

        Expect(TokenType.Enum);

        string name = ParseName();

        Expect(TokenType.Colon);

        var symbol = ParseSymbol();

        Expect(TokenType.LeftBrace);

        if (Match(TokenType.RightBrace))
            return new(name, symbol, isPartial, [], pos);

        List<EnumValue> values = [ParseEnumValue()];

        while (Match(TokenType.Comma))
            values.Add(ParseEnumValue());

        Expect(TokenType.RightBrace);

        return new(name, symbol, isPartial, values, pos);
    }

    FieldAccess ParseFieldAccess()
    {
        if (Match(TokenType.Public))
            return FieldAccess.Public;

        else if (Match(TokenType.Guarded))
            return FieldAccess.Gaurded;

        throw new Error($"Invalid field access type '{CurrentType()}'", CurrentPos());
    }

    IfBranch ParseBranch()
    {
        var pos = CurrentPos();

        Expect(TokenType.LeftParen);

        Expr condition = ParseExpr();

        Expect(TokenType.RightParen);

        var body = ParseBody();

        return new(condition, body, pos);
    }

    AstSymbol ParseSymbol(bool allowPointers = true)
    {
        var pos = CurrentPos();

        if (Check(TokenType.Function, TokenType.Variadic))
        {
            bool isVariadic = Check(TokenType.Variadic);

            Next();

            List<AstSymbol> parameters = [];

            Expect(TokenType.LeftParen);

            if (!Check(TokenType.RightParen))
            {
                parameters.Add(ParseSymbol());
                while (Match(TokenType.Comma))
                    parameters.Add(ParseSymbol());
            }

            Expect(TokenType.RightParen);

            Expect(TokenType.SkinnyArrow);

            var returnSymbol = ParseSymbol();

            return new AstFunctionSymbol(returnSymbol, parameters, isVariadic, pos);
        }

        string name = ParseName("Expected type name");

        AstSymbol symbol = new AstNameSymbol(name, pos);

        if (allowPointers)
            while (Match(TokenType.Mul))
                symbol = new AstPointerSymbol(symbol);

        return symbol;
    }

    string ParseName()
    {
        return Expect(TokenType.Identifier);
    }

    string ParseName(string message)
    {
        string name = Current().Lexeme;
        Eat(message, TokenType.Identifier);
        return name;
    }

    AstParameter ParseParameter()
    {
        var pos = CurrentPos();
        var name = ParseName();
        Expect(TokenType.Colon);
        var symbol = ParseSymbol();
        return new(name, symbol, pos);
    }

    List<Stmt> ParseBody()
    {
        List<Stmt> stmts = new List<Stmt>();

        Expect(TokenType.LeftBrace);

        while (NotAtEnd() && !Check(TokenType.RightBrace))
        {
            try
            {
                stmts.Add(ParseStmt());
            }
            catch (Error error)
            {
                Error.ErrorReports.Add(error);
                Synchronize(false);
            }
        }

        Expect(TokenType.RightBrace);

        return stmts;
    }

    List<string> ParseNames(TokenType end)
    {
        if (Match(end))
            return new List<string>();

        List<string> names = new List<string>()
            {
                ParseName()
            };

        while (Match(TokenType.Comma))
            names.Add(ParseName());

        Expect(end);

        return names;
    }

    List<string> ParseNames(TokenType start, TokenType end)
    {
        Expect(start);
        return ParseNames(end);
    }

    List<Expr> ParseArgs(TokenType start, TokenType end)
    {
        Expect(start);

        if (Match(end))
            return new List<Expr>();

        List<Expr> args = new List<Expr>()
            {
                ParseExpr()
            };

        while (Match(TokenType.Comma))
            args.Add(ParseExpr());

        Expect(end);

        return args;
    }

    bool Check(params TokenType[] types)
    {
        for (int i = 0; i < types.Length; i++)
            if (Current().TokenType == types[i])
                return true;
        return false;
    }

    bool Check(params string[] lexemes)
    {
        return lexemes.Contains(CurrentLexeme());
    }

    Token Current() => _tokens[_i];
    Token Peek() => _tokens[_i + 1];
    bool NotAtEnd() => !Check(TokenType.Eof);
    bool PeekNotAtEnd() => _i + 1 < _tokens.Count;
    bool AtEnd() => Check(TokenType.Eof);
    void Next() => _i++;
    Position CurrentPos() => Current().Position;
    string CurrentLexeme() => Current().Lexeme;
    TokenType CurrentType() => Current().TokenType;

    Position PosNext()
    {
        Position pos = Current().Position;
        Next();
        return pos;
    }

    Token TokNext()
    {
        Token token = Current();
        Next();
        return token;
    }

    void Eat(string message, params TokenType[] types)
    {
        if (Check(types))
        {
            Next();
            return;
        }
        throw new Error(message, Current().Position);
    }

    bool Match(params TokenType[] types)
    {
        if (Check(types))
        {
            Next();
            return true;
        }
        return false;
    }

    bool MatchLexeme(params string[] lexemes)
    {
        if (lexemes.Contains(CurrentLexeme()))
        {
            Next();
            return true;
        }
        return false;
    }

    string Expect(TokenType type)
    {
        if (Check(type))
        {
            string lexeme = CurrentLexeme();
            Next();
            return lexeme;
        }
        throw new Error($"Expected token '{type}', got '{CurrentType()}'", CurrentPos());
    }

    void Expect(string lexeme)
    {
        if (MatchLexeme(lexeme))
        {
            return;
        }
        throw new Error($"Expected lexeme '{lexeme}', got '{CurrentType()}'", CurrentPos());
    }

    Expr ParsePrimary()
    {
        Token token = Current();

        if (Match(TokenType.Number))
        {
            var symbol = ParseSymbol(false);

            if (BigInteger.TryParse(token.Lexeme, CultureInfo.InvariantCulture, out BigInteger bigIntResult))
                return new IntExpr(bigIntResult, symbol, token.Position);

            else if (double.TryParse(token.Lexeme, CultureInfo.InvariantCulture, out double doubleResult))
                return new FloatExpr(doubleResult, symbol, token.Position);

            throw new Error("Failed to parse number literal", token.Position);
        }
        else if (Match(TokenType.String))
            return new StringExpr(token.Lexeme, token.Position);
        else if (Match(TokenType.True))
            return new BoolExpr(true, token.Position);
        else if (Match(TokenType.False))
            return new BoolExpr(false, token.Position);
        else if (Match(TokenType.Identifier))
        {
            if (Check(TokenType.LeftBrace))
            {
                var arguments = ParseArgs(TokenType.LeftBrace, TokenType.RightBrace);
                return new ConstructorExpr(token.Lexeme, arguments, token.Position);
            }
            return new NameExpr(token.Lexeme, token.Position);
        }
        else if (Match(TokenType.LeftParen))
        {
            Expr expr = ParseExpr();
            Expect(TokenType.RightParen);
            return expr;
        }

        else if (Match(TokenType.Null))
            return new NullExpr(token.Position);

        else if (Match(TokenType.Cast))
        {
            Expect(TokenType.LeftParen);

            var source = ParseExpr();

            Expect(TokenType.Comma);

            var symbol = ParseSymbol();

            Expect(TokenType.RightParen);

            return new CastExpr(source, symbol, token.Position);
        }

        else if (Match(TokenType.Bitcast))
        {
            Expect(TokenType.LeftParen);

            var source = ParseExpr();

            Expect(TokenType.Comma);

            var symbol = ParseSymbol();

            Expect(TokenType.RightParen);

            return new BitcastExpr(source, symbol, token.Position);
        }

        else if (Match(TokenType.Sizeof))
        {
            Expect(TokenType.LeftParen);

            var symbol = ParseSymbol();

            Expect(TokenType.RightParen);

            return new SizeOfExpr(symbol, token.Position);
        }

        else if (Match(TokenType.VaStart))
        {
            Expect(TokenType.LeftParen);
            Expect(TokenType.RightParen);
            return new VaStartExpr(token.Position);
        }

        else if (Match(TokenType.VaArg))
        {
            Expect(TokenType.LeftParen);

            var expr = ParseExpr();

            Expect(TokenType.Comma);

            var symbol = ParseSymbol();

            Expect(TokenType.RightParen);

            return new VaArgExpr(expr, symbol, token.Position);
        }

        else if (Match(TokenType.VaEnd))
        {
            Expect(TokenType.LeftParen);

            var expr = ParseExpr();

            Expect(TokenType.RightParen);

            return new VaEndExpr(expr, token.Position);
        }

        else if (Match(TokenType.Erase))
        {
            Expect(TokenType.LeftParen);

            var expr = ParseExpr();

            Expect(TokenType.RightParen);

            return new EraseExpr(expr, token.Position);
        }

        else if (Match(TokenType.Unerase))
        {
            Expect(TokenType.LeftParen);

            var expr = ParseExpr();

            Expect(TokenType.Comma);

            var symbol = ParseSymbol();

            Expect(TokenType.RightParen);

            return new UneraseExpr(expr, symbol, token.Position);
        }

        else if (Match(TokenType.Char))
            return new CharExpr(token.Lexeme[0], token.Position);

        throw ThrowUnexpected();
    }

    Expr ParsePostfix()
    {
        Expr left = ParsePrimary();

        while (Check(TokenType.LeftParen, TokenType.LeftBracket, TokenType.Period, TokenType.SkinnyArrow))
        {
            if (Check(TokenType.LeftParen))
            {
                List<Expr> args = ParseArgs(TokenType.LeftParen, TokenType.RightParen);

                left = new CallExpr(left, args);

                continue;
            }

            //     if (Match(TokenType.Is))
            //     {
            //         var symbol = ParseSymbol();

            //         left = new IsExpr(left, symbol);

            //         continue;
            //     }

            if (Check(TokenType.LeftBracket))
            {
                Expect(TokenType.LeftBracket);

                Expr index = ParseExpr();

                Expect(TokenType.RightBracket);

                left = new IndexExpr(left, index);

                continue;
            }

            if (Check(TokenType.Period))
            {
                Next();

                string name = ParseName();

                left = new MemberExpr(left, name);

                continue;
            }

            if (Check(TokenType.SkinnyArrow))
            {
                var pos = PosNext();
                var name = ParseName();

                left = new MemberExpr(
                    new DerefExpr(left, pos),
                    name
                );

                continue;
            }

            break;
        }
        return left;
    }

    Expr ParseUnary()
    {
        if (Check(TokenType.Less))
        {
            var pos = PosNext();
            var symbol = ParseSymbol();
            Expect(TokenType.Greater);
            Expr right = ParseUnary();
            return new UneraseExpr(right, symbol, pos);
        }

        if (Check(TokenType.Sub, TokenType.Bang, TokenType.BitwiseNot, TokenType.BitwiseAnd, TokenType.Mul, TokenType.At))
        {
            Token op = Current();

            Next();

            Expr right = ParseUnary();

            if (op.TokenType is TokenType.BitwiseAnd)
                return new AddressOfExpr(right, op.Position);

            if (op.TokenType is TokenType.Mul)
                return new DerefExpr(right, op.Position);

            if (op.TokenType is TokenType.At)
                return new EraseExpr(right, op.Position);

            return new UnaryExpr(right, op.TokenType, op.Position);
        }

        return ParsePostfix();
    }

    Expr ParseTerm()
    {
        Expr left = ParseUnary();

        while (Check(TokenType.Mul, TokenType.Div, TokenType.Mod))
        {
            Token op = Current();

            Next();

            Expr right = ParseUnary();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseFactor()
    {
        Expr left = ParseTerm();

        while (Check(TokenType.Add, TokenType.Sub))
        {
            Token op = Current();

            Next();

            Expr right = ParseTerm();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseBitwiseShift()
    {
        Expr left = ParseFactor();

        while (true)
        {
            TokenType targetType = TokenType.Eof;

            if (Check(TokenType.Less) && PeekNotAtEnd() && Peek().TokenType == TokenType.Less)
                targetType = TokenType.BitwiseLeftShift;
            else if (Check(TokenType.Greater) && PeekNotAtEnd() && Peek().TokenType == TokenType.Greater)
                targetType = TokenType.BitwiseRightShift;
            else
                break;

            Token op = Current();

            Next();
            Next();

            Expr right = ParseFactor();

            left = new BinaryExpr(left, right, targetType, op.Position);
        }

        return left;
    }

    Expr ParseBitwiseAnd()
    {
        Expr left = ParseBitwiseShift();

        while (Check(TokenType.BitwiseAnd))
        {
            Token op = Current();

            Next();

            Expr right = ParseBitwiseShift();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseBitwiseXor()
    {
        Expr left = ParseBitwiseAnd();

        while (Check(TokenType.BitwiseXor))
        {
            Token op = Current();

            Next();

            Expr right = ParseBitwiseAnd();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseBitwiseOr()
    {
        Expr left = ParseBitwiseXor();

        while (Check(TokenType.BitwiseOr))
        {
            Token op = Current();

            Next();

            Expr right = ParseBitwiseXor();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseComparison()
    {
        Expr left = ParseBitwiseOr();

        while (Check(TokenType.Less, TokenType.Greater, TokenType.LessEq, TokenType.GreaterEq))
        {
            Token op = Current();

            Next();

            Expr right = ParseBitwiseOr();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseEquality()
    {
        Expr left = ParseComparison();

        while (Check(TokenType.NotEqual, TokenType.IsEqual))
        {
            Token op = Current();

            Next();

            Expr right = ParseComparison();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseAnd()
    {
        Expr left = ParseEquality();

        while (Check(TokenType.And))
        {
            Token op = Current();

            Next();

            Expr right = ParseEquality();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseOr()
    {
        Expr left = ParseAnd();

        while (Check(TokenType.Or))
        {
            Token op = Current();

            Next();

            Expr right = ParseAnd();

            left = new BinaryExpr(left, right, op.TokenType, op.Position);
        }

        return left;
    }

    Expr ParseAssign()
    {
        Expr left = ParseOr();

        if (Match(TokenType.Equal))
        {
            Expr expr = ParseAssign();

            if (left is NameExpr nameExpr)
                return new AssignExpr(nameExpr.Name, expr, left.Position);

            if (left is DerefExpr derefExpr)
                return new DerefAssignExpr(derefExpr, expr);

            if (left is IndexExpr indexExpr)
                return new IndexAssignExpr(
                    indexExpr,
                    expr
                );

            if (left is MemberExpr memberExpr)
                return new MemberAssignExpr(
                    memberExpr,
                    expr
                );

            throw new Error("Invalid assign target", left);
        }

        return left;
    }

    Expr ParseExpr() => ParseAssign();
}
