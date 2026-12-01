using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;

enum VisitState
{
    Unvisited,
    Visiting,
    Visited
}

partial class Semantics
{
    public Dictionary<string, FunctionSymbol> BoundFunctions { get; set; } = [];
    public Dictionary<string, FunctionSymbol> ExternFunctions { get; set; } = [];
    public Dictionary<string, List<FunctionSymbol>> Overloads { get; set; } = [];
    public Dictionary<StructSymbol, Dictionary<string, SemanticFieldInfo>> SemanticFieldInfo { get; set; } = [];
    public Dictionary<StructSymbol, HashSet<string>> ReadPermissions = [];
    public Dictionary<StructSymbol, HashSet<string>> WritePermissions = [];
    public Dictionary<string, EnumSymbol> Enums = [];
    public Symbol ReturnType { get; set; } = Symbols.Void;
    public bool InsideVariadic { get; set; } = false;

    int loopDepth;

    public List<Stmt> ResolveStmts(List<Stmt> ast, bool registrationPass = false)
    {
        List<Stmt> resolved = [];

        try
        {
            if (registrationPass)
            {
                foreach (Stmt stmt in ast)
                {
                    if (stmt is StructStmt structStmt)
                    {
                        if (structStmt.IsState)
                            VerfiyName(structStmt.Name, structStmt);

                        if (!Symbols.Registery.TryAdd(structStmt.Name, new StructSymbol(structStmt.Name, [], structStmt.IsState)))
                            throw new Error($"'{structStmt.Name}' is already a type", structStmt);
                    }

                    if (stmt is EnumStmt enumStmt)
                    {
                        VerfiyName(enumStmt.Name, enumStmt, !enumStmt.IsPartial);

                        var symbol = ResolveSymbol(enumStmt.Symbol);
                        if (symbol is not NumericSymbol numericSymbol || numericSymbol.IsFloat)
                            throw new Error($"'{symbol}' is not a valid enum type", enumStmt);

                        if (!Enums.TryGetValue(enumStmt.Name, out var enumSymbol))
                        {
                            if (Symbols.Registery.ContainsKey(enumStmt.Name))
                                throw new Error($"'{enumStmt.Name}' is already a type", enumStmt);

                            Symbols.Register((symbol, enumStmt.Name));

                            enumSymbol = new EnumSymbol(
                                enumStmt.Name,
                                [],
                                enumStmt.IsPartial,
                                symbol
                            );

                            Enums[enumStmt.Name] = enumSymbol;
                        }
                        else
                        {
                            if (!enumSymbol.IsPartial)
                                throw new Error($"'{enumStmt.Name}' is not partial");

                            if (!enumSymbol.Symbol.Compare(symbol))
                                throw new Error($"Partial enum '{enumStmt.Name}' contains '{enumSymbol.Symbol}', got '{symbol}'");
                        }

                        foreach (var value in enumStmt.Values)
                        {
                            var result = Evaluate(value.Value);

                            if (!enumSymbol.Symbol.Compare(result.Symbol))
                                throw new Error($"Enum value '{value.Name}' is '{result.Symbol}', enum '{enumSymbol.Name}' expects '{enumSymbol.Symbol}'", value);

                            if (enumSymbol.Values.TryGetValue(value.Name, out var other))
                            {
                                Error.ErrorReports.Add(new($"Naming conflict with '{value.Name}' of '{enumSymbol.Name}'", value.Position));
                                throw new Error($"Naming conflict with '{value.Name}' of '{enumSymbol.Name}'", other.Position);
                            }

                            var conflict = enumSymbol.Values.Values
                                .FirstOrDefault(x => x.Value == result.Value);

                            if (conflict.Name is not null)
                            {
                                Error.ErrorReports.Add(new($"Value conflict between '{value.Name}' and '{conflict.Name}' of '{enumSymbol.Name}'", value.Position));
                                throw new Error($"Value conflict Between '{conflict.Name}' and '{value.Name}' of '{enumSymbol.Name}'", conflict.Position);
                            }

                            enumSymbol.Values.Add(value.Name, (result.Value, value.Name, value.Position));
                        }
                    }
                }

                Dictionary<StructSymbol, VisitState> visitStates = [];

                foreach (Stmt stmt in ast)
                {
                    if (stmt is StructStmt structStmt)
                    {
                        var symbol = (StructSymbol)Symbols.Registery[structStmt.Name];

                        Dictionary<string, SemanticFieldInfo> fieldInfoRegistery = [];
                        SemanticFieldInfo[symbol] = fieldInfoRegistery;

                        HashSet<string> knownFields = [];
                        foreach (var field in structStmt.Fields)
                        {
                            var fieldParam = field.AstParameter;

                            if (!knownFields.Add(fieldParam.Name))
                                throw new Error($"'{fieldParam.Name}' is a duplicate field from '{structStmt.Name}'");

                            var fieldSymbol = ResolveSymbol(fieldParam.AstSymbol);
                            symbol.Fields[fieldParam.Name] = fieldSymbol;

                            fieldInfoRegistery[fieldParam.Name] = new(
                                fieldParam.Name,
                                field.ReadAccess,
                                field.WriteAccess
                            );
                        }

                        visitStates[symbol] = VisitState.Unvisited;
                    }
                }

                foreach (Stmt stmt in ast)
                {
                    if (stmt is StructStmt structStmt)
                    {
                        var symbol = (StructSymbol)Symbols.Registery[structStmt.Name];
                        VerifyStruct(symbol, visitStates, stmt.Position);
                    }
                }

                foreach (Stmt stmt in ast)
                {
                    if (stmt is FunctionStmt functionStmt)
                    {
                        var functionSymbol = ResolveFunctionSigniture(functionStmt);

                        foreach (var permission in functionStmt.FieldPermissions)
                        {
                            if (!Symbols.Registery.TryGetValue(permission.ParentName, out var symbol))
                                throw new Error($"'{permission.ParentName}' does not exist", functionStmt);

                            if (symbol is not StructSymbol structSymbol)
                                throw new Error($"'{symbol}' is not a valid struct", functionStmt);

                            if (!structSymbol.Fields.ContainsKey(permission.FieldName))
                                throw new Error($"'{structSymbol}' does not contain field '{permission.FieldName}'", functionStmt);
                        }

                        BoundFunctions[functionStmt.Name] = functionSymbol;
                    }

                    if (stmt is ExternStmt externStmt)
                    {
                        if (externStmt.FunctionStmt.FieldPermissions.Count > 0)
                            throw new Error($"Extern functions are not allowed to have field permissions", externStmt.Position);
                        var functionSymbol = ResolveFunctionSigniture(externStmt.FunctionStmt);
                        ExternFunctions[externStmt.FunctionStmt.Name] = functionSymbol;
                    }
                }

                // Overloads.Values.ToList().ForEach(x => x.ForEach(Console.WriteLine));
            }
        }
        catch (Error error)
        {
            Error.ErrorReports.Add(error);
        }

        foreach (Stmt stmt in ast)
        {
            try
            {
                resolved.Add(ResolveStmt(stmt));
            }
            catch (Error error)
            {
                Error.ErrorReports.Add(error);
            }
        }

        return resolved;
    }

    // Long ass name
    FunctionSymbol ResolveFunctionSigniture(FunctionStmt functionStmt)
    {
        if (functionStmt.isVariaic && functionStmt.Parameters.Count < 1)
            throw new Error($"'{functionStmt.Name}' requires atleast 1 parameter since its variadic", functionStmt);

        HashSet<string> knownParameters = [];
        List<BoundParameter> boundParameters = [];

        foreach (var parameter in functionStmt.Parameters)
        {
            if (!knownParameters.Add(parameter.Name))
                throw new Error($"'{parameter.Name}' is a duplicate parameter from '{functionStmt.Name}'", parameter);
            var symbol = ResolveSymbol(parameter.AstSymbol);
            symbol.RejectVoid(parameter);
            boundParameters.Add(new(parameter.Name, symbol));
        }

        var returnSymbol = ResolveSymbol(functionStmt.ReturnSymbol);
        var functionSymbol = new FunctionSymbol(
            returnSymbol,
            boundParameters,
            functionStmt.Name,
            functionStmt.isVariaic,
            functionStmt.Overload is not null
        );

        VerfiyName(functionStmt.Name, functionStmt);

        if (functionStmt.Overload is not null)
        {
            if (!Overloads.TryGetValue(functionStmt.Overload, out var overloadSet))
            {
                VerfiyName(functionStmt.Overload, functionStmt);
                overloadSet = new();
                Overloads[functionStmt.Overload] = overloadSet;
            }

            foreach (var overload in overloadSet)
            {
                if (functionSymbol.CompareWithoutReturnSymbol(overload))
                    throw new Error($"'{functionStmt.Overload}' already contains overload '{overload}'", functionStmt);
            }

            overloadSet.Add(functionSymbol);
        }

        return functionSymbol;
    }

    void VerifyStruct(
        StructSymbol thisStruct,
        Dictionary<StructSymbol, VisitState> visitStates,
        Position position)
    {
        if (visitStates[thisStruct] is VisitState.Visiting)
            throw new Error($"Circular structure detected: '{thisStruct}'", position);

        if (visitStates[thisStruct] is VisitState.Visited)
            return;

        visitStates[thisStruct] = VisitState.Visiting;

        foreach (var field in thisStruct.Fields)
        {
            if (field.Value is StructSymbol structSymbol)
                VerifyStruct(structSymbol, visitStates, position);
        }

        visitStates[thisStruct] = VisitState.Visited;
    }

    (FunctionSymbol Function, BoundFunctionStmt Stmt) BoundFunction(FunctionStmt functionStmt, FunctionSymbol symbol)
    {
        var previousScopes = Scopes.ScopesData;

        try
        {
            Scopes.ScopesData = new([previousScopes.Last()]);
            Scopes.BeginScope();

            foreach (var parameter in symbol.Parameters)
            {
                var local = Scopes.Declare(parameter.Name, parameter.Symbol, false, functionStmt);
                Scopes.SaveLocal(parameter, local);
            }

            var readPerms = functionStmt.FieldPermissions
                .Where(x => x.IsReadAccess)
                .GroupBy(x => (StructSymbol)Symbols.Registery[x.ParentName])
                .ToDictionary(x => x.Key, x => x.Select(p => p.FieldName).ToHashSet());

            var writePerms = functionStmt.FieldPermissions
                .Where(x => !x.IsReadAccess)
                .GroupBy(x => (StructSymbol)Symbols.Registery[x.ParentName])
                .ToDictionary(x => x.Key, x => x.Select(p => p.FieldName).ToHashSet());

            var semantics = new Semantics()
            {
                BoundFunctions = BoundFunctions,
                ExternFunctions = ExternFunctions,
                Overloads = Overloads,
                SemanticFieldInfo = SemanticFieldInfo,
                ReadPermissions = readPerms,
                WritePermissions = writePerms,
                Enums = Enums,
                ReturnType = symbol.ReturnSymbol,
                InsideVariadic = functionStmt.isVariaic
            };

            var body = semantics.ResolveStmts(functionStmt.Body);

            if (!symbol.ReturnSymbol.Compare(Symbols.Void) &&
                (body.Count == 0 ||
                body[^1] is not ReturnStmt functionReturn ||
                functionReturn.Expr is null))
                throw new Error($"'{functionStmt.Name}' must have a final return value", functionStmt);

            return (
                symbol,
                new BoundFunctionStmt(
                    symbol.Name,
                    symbol.ReturnSymbol,
                    symbol.Parameters,
                    body,
                    functionStmt.Position
                )
            );
        }
        finally
        {
            Scopes.EndScope();
            Scopes.ScopesData = previousScopes;
        }
    }


    Stmt ResolveStmt(Stmt stmt)
    {
        if (!stmt.TopLevelAllowed && Scopes.AtGlobalLevel)
            throw new Error($"Cannot use statement '{stmt.GetType().Name}' at the top level", stmt);

        if (stmt is FunctionStmt functionStmt)
        {
            if (!Scopes.AtGlobalLevel)
                throw new Error($"Can only declare functions at the global scope", functionStmt);

            if (!BoundFunctions.TryGetValue(functionStmt.Name, out var function))
                throw new Error($"Function '{functionStmt.Name}' does not exist, most likely a binding error", functionStmt);

            return BoundFunction(functionStmt, BoundFunctions[functionStmt.Name]).Stmt;
        }

        if (stmt is ReturnStmt returnStmt)
        {
            if (returnStmt.Expr is null)
            {
                if (ReturnType.Compare(Symbols.Void))
                    return returnStmt;
                throw new Error($"Return must return a value in a non-void function", returnStmt);
            }

            var resolved = ResolveExpr(returnStmt.Expr);
            resolved.Symbol.RejectVoid(returnStmt);
            if (!ReturnType.CanBeAssignedBy(resolved.Symbol))
                throw new Error($"Cannot return '{resolved.Symbol}' from a function with a return type '{ReturnType}'", returnStmt);

            return new ReturnStmt(resolved.Expr, returnStmt.Position);
        }

        if (stmt is VarStmt varStmt)
        {
            VerfiyName(varStmt.Name, varStmt);

            var symbol = ResolveSymbol(varStmt.Symbol);
            symbol.RejectVoid(varStmt.Symbol);

            var resolved = ResolveExpr(varStmt.Expr);

            if (!symbol.CanBeAssignedBy(resolved.Symbol))
                throw new Error($"Cannot assign '{resolved.Symbol}' to '{symbol}'", varStmt);

            var local = Scopes.Declare(varStmt.Name, symbol, varStmt.IsConst, varStmt);

            var bound = new BoundVarStmt(
                varStmt.Name,
                symbol,
                resolved.Expr,
                varStmt.Position
            );

            Scopes.SaveLocal(bound, local);

            return bound;
        }

        if (stmt is BareStmt bareStmt)
        {
            var expr = ResolveExpr(bareStmt.Expr).Expr;
            return new BareStmt(expr);
        }

        if (stmt is ExternStmt)
        {
            if (!Scopes.AtGlobalLevel)
                throw new Error($"Can only declare functions at the global scope");
            return stmt;
        }

        if (stmt is IfStmt ifStmt)
        {
            List<IfBranch> newBranches = [];

            foreach (var branch in ifStmt.IfBranches)
            {
                newBranches.Add(ResolveIfBranch(branch));
            }

            List<Stmt>? elseBody = null;

            if (ifStmt.ElseBody is not null)
            {
                try
                {
                    Scopes.BeginScope();
                    elseBody = ResolveStmts(ifStmt.ElseBody);
                }
                finally
                {
                    Scopes.EndScope();
                }
            }

            return new IfStmt(newBranches, elseBody, ifStmt.Position);
        }

        if (stmt is WhileStmt whileStmt)
        {
            var branch = ResolveIfBranch(whileStmt.IfBranch, true);
            return new WhileStmt(branch, whileStmt.Position);
        }

        if (stmt is BreakStmt)
        {
            if (loopDepth < 1)
                throw new Error($"Cannot use break outside a loop", stmt);
            return stmt;
        }

        if (stmt is ContinueStmt)
        {
            if (loopDepth < 1)
                throw new Error($"Cannot use continue outside a loop", stmt);
            return stmt;
        }

        if (stmt is ForStmt forStmt)
        {
            int outerLoopDepth = loopDepth;
            Scopes.BeginScope();

            try
            {
                var initializer = (BoundVarStmt)ResolveStmt(forStmt.Initializer);

                var condition = ResolveExpr(forStmt.Condition);
                condition.Symbol.RejectIfNotSymbol(Symbols.Bool, forStmt.Condition);

                var increment = ResolveExpr(forStmt.Increment);

                loopDepth++;

                var body = ResolveStmts(forStmt.Body);

                return new BoundForStmt(
                    initializer,
                    condition.Expr,
                    increment.Expr,
                    body,
                    forStmt.Position
                );
            }
            finally
            {
                loopDepth = outerLoopDepth;
                Scopes.EndScope();
            }
        }

        if (stmt is StructStmt)
        {
            if (!Scopes.AtGlobalLevel)
                throw new Error($"Can only declare structs at the global scope", stmt);
            return stmt;
        }

        if (stmt is ImportStmt)
        {
            if (!Scopes.AtGlobalLevel)
                throw new Error($"Cannot import at the local level", stmt);
            return stmt;
        }

        if (stmt is EnumStmt)
        {
            if (!Scopes.AtGlobalLevel)
                throw new Error($"Can only declare enumes at the global scope", stmt);
            return stmt;
        }

        throw new UnreachableException($"Invalid Statement: '{stmt.GetType().Name}'");
    }

    IfBranch ResolveIfBranch(IfBranch branch, bool isLoop = false)
    {
        int outerLoopDepth = loopDepth;

        var resolved = ResolveExpr(branch.Expr);
        resolved.Symbol.RejectIfNotSymbol(Symbols.Bool, branch);

        Scopes.BeginScope();

        try
        {

            if (isLoop)
                loopDepth++;

            var body = ResolveStmts(branch.Body);

            return new(resolved.Expr, body, branch.Position);
        }
        finally
        {
            loopDepth = outerLoopDepth;
            Scopes.EndScope();
        }
    }

    Resolved ResolveExpr(Expr expr)
    {
        switch (expr)
        {
            case IntExpr intExpr:
                {
                    var symbol = ResolveSymbol(intExpr.Symbol);
                    if (symbol is not NumericSymbol numericSymbol || numericSymbol.IsFloat)
                        throw new Error($"'{intExpr.Symbol}' is not a valid integer type");
                    if (!FitsInteger(intExpr.Value, numericSymbol))
                        throw new Error($"Integer literal '{intExpr.Value.ToString(CultureInfo.InvariantCulture)}' does not fit '{numericSymbol}'", intExpr);
                    return new(new BoundIntExpr(intExpr.Value, symbol, intExpr.Position), symbol);
                }

            case FloatExpr floatExpr:
                {
                    var symbol = ResolveSymbol(floatExpr.Symbol);
                    if (symbol is not NumericSymbol numericSymbol || !numericSymbol.IsFloat)
                        throw new Error($"'{floatExpr.Symbol}' is not a valid floating point type");
                    if (!FitsFloat(floatExpr.Value, numericSymbol))
                        throw new Error($"Floating-point literal '{floatExpr.Value.ToString("0.#################", CultureInfo.InvariantCulture)}' does not fit '{numericSymbol}'", floatExpr);
                    return new(new BoundFloatExpr(floatExpr.Value, symbol, floatExpr.Position), symbol);
                }

            case StringExpr stringExpr:
                {
                    return new(stringExpr, Symbols.CharPointer);
                }

            case BoolExpr boolExpr:
                {
                    return new(boolExpr, Symbols.Bool);
                }

            case CharExpr charExpr:
                {
                    var value = (byte)charExpr.Value;
                    return new(new BoundIntExpr(value, Symbols.Uint8, charExpr.Position), Symbols.Uint8);
                }

            case NullExpr:
                return new(expr, Symbols.Null);

            case NameExpr nameExpr:
                {
                    if (BoundFunctions.TryGetValue(nameExpr.Name, out var symbol))
                        return new(nameExpr, symbol);
                    if (ExternFunctions.TryGetValue(nameExpr.Name, out var externSymbol))
                        return new(nameExpr, externSymbol);
                    if (Overloads.ContainsKey(nameExpr.Name))
                        throw new Error($"Overload '{nameExpr.Name}' cannot be loaded", nameExpr);
                    var local = Scopes.Resolve(nameExpr.Name, nameExpr.Position);
                    var newExpr = nameExpr with { };
                    Scopes.SaveLocal(newExpr, local);
                    return new(newExpr, local.Symbol);
                }

            case AssignExpr assignExpr:
                {
                    var local = Scopes.Resolve(assignExpr.Target, assignExpr.Position);
                    var resolved = ResolveExpr(assignExpr.Expr);
                    Scopes.Assign(assignExpr.Target, resolved.Symbol, false, assignExpr);
                    var newExpr = assignExpr with
                    {
                        Expr = resolved.Expr
                    };
                    Scopes.SaveLocal(newExpr, local);
                    return new(newExpr, local.Symbol);
                }

            case BinaryExpr binaryExpr:
                {
                    var left = ResolveExpr(binaryExpr.Left);
                    var right = ResolveExpr(binaryExpr.Right);

                    var newExpr = new BoundBinaryExpr(
                        left.Expr,
                        right.Expr,
                        left.Symbol,
                        right.Symbol,
                        binaryExpr.Op,
                        binaryExpr.Position
                    );

                    if (binaryExpr.Op is TokenType.IsEqual or TokenType.NotEqual)
                    {
                        if (left.Symbol.CrossCompare<PointerSymbol, NullSymbol>(right.Symbol))
                            return new(newExpr, Symbols.Bool);

                        if (left.Symbol.CrossCompare<FunctionSymbol, NullSymbol>(right.Symbol))
                            return new(newExpr, Symbols.Bool);

                    }

                    if (binaryExpr.Op is TokenType.Add or TokenType.Sub &&
                        left.Symbol is PointerSymbol pointerSymbol &&
                        right.Symbol is NumericSymbol numericSymbol)
                    {
                        if (pointerSymbol.Compare(Symbols.VoidPointer))
                            throw new Error($"Cannot peform pointer arithmetic on 'void*'", binaryExpr);
                        numericSymbol.RejectIfNotSymbol(Symbols.Int64, binaryExpr);
                        return new(newExpr, pointerSymbol);
                    }

                    if (!left.Symbol.Compare(right.Symbol))
                        throw new Error($"Binary types must match, '{left.Symbol}' and '{right.Symbol}' dont", binaryExpr);

                    left.Symbol.RejectVoid(binaryExpr);

                    if (binaryExpr.Op is TokenType.And or TokenType.Or)
                    {
                        left.Symbol.RejectIfNotSymbol(Symbols.Bool, binaryExpr);
                        return new(newExpr, Symbols.Bool);
                    }

                    if (binaryExpr.Op is
                        TokenType.IsEqual or
                        TokenType.NotEqual)
                    {
                        if (left.Symbol is StructSymbol)
                            throw new Error($"Cannot equality compare structs, compared '{left.Symbol}'", binaryExpr);
                        return new(newExpr, Symbols.Bool);
                    }

                    if (binaryExpr.Op is
                        TokenType.Less or
                        TokenType.Greater or
                        TokenType.LessEq or
                        TokenType.GreaterEq)
                    {
                        if (left.Symbol is not NumericSymbol)
                            throw new Error($"'{left.Symbol}' cannot participate in relational operations", binaryExpr);
                        return new(newExpr, Symbols.Bool);
                    }

                    if (binaryExpr.Op is
                        TokenType.BitwiseAnd or
                        TokenType.BitwiseOr or
                        TokenType.BitwiseXor or
                        TokenType.BitwiseLeftShift or
                        TokenType.BitwiseRightShift)
                    {
                        if (left.Symbol is not NumericSymbol bitLeftNumeric || bitLeftNumeric.IsFloat)
                            throw new Error($"'{left.Symbol}' cannot participate in bitwise operations", binaryExpr);
                        return new(newExpr, left.Symbol);
                    }

                    if (binaryExpr.Op is TokenType.Sub && left.Symbol is PointerSymbol)
                    {
                        if (left.Symbol.Compare(Symbols.VoidPointer))
                            throw new Error($"Cannot subtract two void pointers", binaryExpr);
                        return new(newExpr, Symbols.Int64);
                    }

                    if (left.Symbol is not NumericSymbol)
                        throw new Error($"'{left.Symbol}' cannot participate in arithmetic", binaryExpr);

                    return new(newExpr, left.Symbol);
                }

            case UnaryExpr unaryExpr:
                {
                    if (unaryExpr.Op == TokenType.Sub &&
                        unaryExpr.Right is IntExpr literal &&
                        ResolveSymbol(literal.Symbol) is NumericSymbol { IsSigned: true, IsFloat: false })
                    {
                        return ResolveExpr(literal with
                        {
                            Value = -literal.Value,
                            Position = unaryExpr.Position
                        });
                    }

                    var right = ResolveExpr(unaryExpr.Right);

                    var newExpr = new BoundUnaryExpr(
                        right.Expr,
                        unaryExpr.Op,
                        right.Symbol,
                        unaryExpr.Position
                    );

                    if (unaryExpr.Op is TokenType.Sub)
                    {
                        if (right.Symbol is not NumericSymbol numericSymbol)
                            throw new Error($"'{right.Symbol}' cannot be negated", unaryExpr);

                        if (!numericSymbol.IsSigned)
                            throw new Error($"Cannot negate an unsigned integer: '{right.Symbol}'", unaryExpr);

                        return new(newExpr, numericSymbol);
                    }
                    else if (unaryExpr.Op is TokenType.BitwiseNot)
                    {
                        if (right.Symbol is not NumericSymbol numericSymbol || numericSymbol.IsFloat)
                            throw new Error($"'{right.Symbol}' cannot be bitwise notted", unaryExpr);
                        return new(newExpr, numericSymbol);
                    }
                    else if (unaryExpr.Op is TokenType.Bang)
                    {
                        right.Symbol.RejectIfNotSymbol(Symbols.Bool, unaryExpr);
                        return new(newExpr, right.Symbol);
                    }

                    throw new NotImplementedException(unaryExpr.Op.ToString());
                }

            case CastExpr castExpr:
                {
                    var source = ResolveExpr(castExpr.Source);
                    var target = ResolveSymbol(castExpr.Target);

                    var newExpr = new BoundCastExpr(
                        source.Expr,
                        source.Symbol,
                        target,
                        castExpr.Position
                    );

                    if ((source.Symbol is PointerSymbol && target.Compare(Symbols.Uint64)) ||
                        (source.Symbol.Compare(Symbols.Uint64) && target is PointerSymbol))
                        return new(newExpr, target);

                    if (source.Symbol is NumericSymbol && target is NumericSymbol)
                        return new(newExpr, target);

                    throw new Error($"Cannot cast '{source.Symbol}' to '{target}'", castExpr);
                }

            case BitcastExpr bitcastExpr:
                {
                    var source = ResolveExpr(bitcastExpr.Source);
                    var target = ResolveSymbol(bitcastExpr.Target);

                    if (source.Symbol is PointerSymbol && target is PointerSymbol)
                        return new(source.Expr, target);

                    var newExpr = new BoundBitcastExpr(
                        source.Expr,
                        source.Symbol,
                        target,
                        bitcastExpr.Position
                    );

                    if (source.Symbol is NumericSymbol left && target is NumericSymbol right)
                    {
                        if (left.Bits != right.Bits)
                            throw new Error($"Bitcast requires types to have matching widths, '{source.Symbol}' and '{target}' dont", bitcastExpr);
                        return new(newExpr, target);
                    }

                    throw new Error($"Cannot bitcast '{source.Symbol}' to '{target}'", bitcastExpr);
                }

            case CallExpr callExpr:
                {
                    Resolved target = new(new Expr(callExpr.Position), Symbols.Null);

                    var arguments = callExpr.Exprs
                        .Select(ResolveExpr)
                        .ToList();

                    bool resolveTarget = true;

                    if (callExpr.Target is NameExpr nameExpr)
                    {
                        if (Overloads.TryGetValue(nameExpr.Name, out var overloadSet))
                        {
                            var overload = ResolveOverload(
                                nameExpr.Name,
                                overloadSet,
                                arguments,
                                callExpr
                            );

                            target = new(new NameExpr(overload.Name, nameExpr.Position), overload);
                            resolveTarget = false;
                        }
                    }

                    if (resolveTarget)
                        target = ResolveExpr(callExpr.Target);

                    if (target.Symbol is not FunctionSymbol symbol)
                        throw new Error($"'{target.Symbol}' is not callable", callExpr.Position);

                    if (symbol.IsVariadic)
                    {
                        if (arguments.Count < symbol.Parameters.Count)
                            throw new Error($"'{symbol}' expects atleast {symbol.Parameters.Count} argument(s), got {arguments.Count}", callExpr);
                    }
                    else
                        if (arguments.Count != symbol.Parameters.Count)
                            throw new Error($"'{symbol}' expects {symbol.Parameters.Count} argument(s), got {arguments.Count}", callExpr);


                    for (int i = 0; i < symbol.Parameters.Count; i++)
                    {
                        var argument = arguments[i];
                        var parameter = symbol.Parameters[i];
                        if (!parameter.Symbol.CanBeAssignedBy(argument.Symbol))
                            throw new Error($"Argument {i} that is '{argument.Symbol}', can not be converted to '{parameter.Symbol}' of parameter '{parameter.Name}'", argument.Expr.Position);
                    }

                    var newExpr = new BoundCallExpr(
                        target.Expr,
                        arguments
                            .Select(arg => arg.Expr)
                            .ToList(),
                        symbol
                    );

                    return new(newExpr, symbol.ReturnSymbol);
                }

            case AddressOfExpr addressOfExpr:
                {
                    if (addressOfExpr.Target is NameExpr nameExpr)
                    {
                        var local = Scopes.Resolve(nameExpr.Name, nameExpr);
                        if (local.IsConst)
                            throw new Error($"Cannot address const '{nameExpr.Name}'");
                        var pointer = new PointerSymbol(local.Symbol);
                        var newExpr = nameExpr with { };
                        Scopes.SaveLocal(newExpr, local);
                        return new(addressOfExpr with { Target = newExpr }, pointer);
                    }
                    else if (addressOfExpr.Target is DerefExpr derefExpr)
                    {
                        var resolved = ResolveExpr(derefExpr);
                        var pointer = new PointerSymbol(resolved.Symbol);
                        return new(addressOfExpr with { Target = resolved.Expr }, pointer);
                    }
                    else if (addressOfExpr.Target is IndexExpr indexExpr)
                    {
                        var resolved = ResolveExpr(indexExpr);
                        var pointer = new PointerSymbol(resolved.Symbol);
                        return new(addressOfExpr with { Target = resolved.Expr }, pointer);
                    }
                    else if (addressOfExpr.Target is MemberExpr memberExpr)
                    {
                        var resolved = ResolveMember(memberExpr, FieldAccessMode.ReadWrite);
                        var pointer = new PointerSymbol(resolved.Symbol);
                        return new(addressOfExpr with { Target = resolved.Expr }, pointer);
                    }

                    throw new Error($"'{addressOfExpr.Target.GetType().Name}' is not addressable", addressOfExpr);
                }

            case DerefExpr deferExpr:
                {
                    var resolved = ResolveExpr(deferExpr.Expr);
                    if (resolved.Symbol is not PointerSymbol pointerSymbol
                        || pointerSymbol.Compare(Symbols.VoidPointer))
                        throw new Error($"Cannot deference '{resolved.Symbol}'");
                    return new(
                        new BoundDerefExpr(resolved.Expr, pointerSymbol.InnerSymbol, deferExpr.Position),
                        pointerSymbol.InnerSymbol
                    );
                }

            case DerefAssignExpr derefAssignExpr:
                {
                    var resolved = ResolveExpr(derefAssignExpr.DerefExpr);
                    var value = ResolveExpr(derefAssignExpr.Expr);
                    if (!resolved.Symbol.CanBeAssignedBy(value.Symbol))
                        throw new Error($"Cannot deference assign '{value.Symbol}' to '{resolved.Symbol}'", derefAssignExpr);
                    var newExpr = new BoundDerefAssignExpr((BoundDerefExpr)resolved.Expr, value.Expr);
                    return new(newExpr, resolved.Symbol);
                }

            case IndexExpr indexExpr:
                {
                    var derefExpr = ResolveIndexExpr(indexExpr);
                    var resolved = ResolveExpr(derefExpr);
                    return new(resolved.Expr, resolved.Symbol);
                }

            case SizeOfExpr sizeOfExpr:
                {
                    var symbol = ResolveSymbol(sizeOfExpr.AstSymbol);
                    if (symbol.Compare(Symbols.Void))
                        throw new Error($"Cannot get the size of 'void'", sizeOfExpr);
                    return new(new BoundSizeOfExpr(symbol, sizeOfExpr.Position), Symbols.Uint64);
                }

            case IndexAssignExpr indexAssignExpr:
                {
                    var derefExpr = ResolveIndexExpr(indexAssignExpr.IndexExpr);
                    var derefAssignExpr = new DerefAssignExpr(derefExpr, indexAssignExpr.Value);
                    var resolved = ResolveExpr(derefAssignExpr);
                    return new(resolved.Expr, resolved.Symbol);
                }

            case ConstructorExpr constructorExpr:
                {
                    if (!Symbols.Registery.TryGetValue(constructorExpr.Name, out var symbol))
                        throw new Error($"'{constructorExpr.Name}' does not exist", constructorExpr);

                    if (symbol is not StructSymbol structSymbol || structSymbol.IsState)
                        throw new Error($"'{constructorExpr.Name}' is not constructable", constructorExpr);

                    var fields = structSymbol.Fields;

                    var arguments = constructorExpr.Arguments
                        .Select(ResolveExpr)
                        .ToList();

                    if (arguments.Count != fields.Count)
                        throw new Error($"'{symbol}' expects {fields.Count} argument(s), got {arguments.Count}", constructorExpr);

                    for (int i = 0; i < arguments.Count; i++)
                    {
                        var argument = arguments[i];
                        var field = fields.ElementAt(i);
                        if (!field.Value.CanBeAssignedBy(argument.Symbol))
                            throw new Error($"Argument {i} that is '{argument.Symbol}', can not be converted to '{field.Value}' of parameter '{field.Key}'", argument.Expr.Position);
                    }

                    var newExpr = new BoundConstructorExpr(
                        structSymbol,
                        arguments
                            .Select(arg => arg.Expr)
                            .ToList(),
                        constructorExpr.Position
                    );

                    return new(newExpr, structSymbol);
                }

            case MemberExpr memberExpr:
                {
                    if (memberExpr.Target is NameExpr nameExpr)
                    {
                        if (Enums.TryGetValue(nameExpr.Name, out var symbol))
                        {
                            if (!symbol.Values.TryGetValue(memberExpr.Member, out var result))
                                throw new Error($"'{nameExpr.Name}' does not contain value '{memberExpr.Member}'", memberExpr);

                            return new(new BoundIntExpr(result.Value, symbol.Symbol, memberExpr.Position), symbol.Symbol);
                        }
                    }
                    return ResolveMember(memberExpr, FieldAccessMode.Read);
                }

            case MemberAssignExpr memberAssignExpr:
                {
                    var resolved = ResolveMember(memberAssignExpr.MemberExpr, FieldAccessMode.Write);
                    var value = ResolveExpr(memberAssignExpr.Value);
                    if (!resolved.Symbol.CanBeAssignedBy(value.Symbol))
                        throw new Error($"Cannot member assign '{value.Symbol}' to '{resolved.Symbol}'");
                    return new(new BoundMemberAssignExpr((BoundMemberExpr)resolved.Expr, value.Expr), resolved.Symbol);
                }

            case VaStartExpr vaStartExpr:
                {
                    if (!InsideVariadic)
                        throw new Error($"Cannot use va_start outside a variadic function", vaStartExpr.Position);
                    return new(vaStartExpr, Symbols.VaList);
                }

            case VaArgExpr vaArgExpr:
                {
                    var resolved = ResolveExpr(vaArgExpr.Expr);
                    resolved.Symbol.RejectIfNotSymbol(Symbols.VaList, vaArgExpr);
                    var symbol = ResolveSymbol(vaArgExpr.Symbol);
                    return new(new BoundVaArgExpr(resolved.Expr, symbol, vaArgExpr.Position), symbol);
                }

            case VaEndExpr vaEndExpr:
                {
                    var resolved = ResolveExpr(vaEndExpr.Expr);
                    resolved.Symbol.RejectIfNotSymbol(Symbols.VaList, vaEndExpr);
                    return new(vaEndExpr with { Expr = resolved.Expr }, Symbols.Void);
                }

            case EraseExpr eraseExpr:
                {
                    var resolved = ResolveExpr(eraseExpr.Expr);
                    resolved.Symbol.RejectVoid(eraseExpr);
                    return new(new BoundEraseExpr(resolved, eraseExpr.Position), Symbols.VoidPointer);
                }

            case UneraseExpr uneraseExpr:
                {
                    var resolved = ResolveExpr(uneraseExpr.Expr);
                    if (!resolved.Symbol.Compare(Symbols.VoidPointer))
                        throw new Error($"Cannot unerase '{resolved.Symbol}'");
                    var symbol = ResolveSymbol(uneraseExpr.AstSymbol);
                    symbol.RejectVoid(uneraseExpr);
                    return new(new BoundUneraseExpr(resolved.Expr, symbol, uneraseExpr.Position), symbol);
                }
        }

        throw new NotImplementedException(expr.GetType().Name);
    }

    public Symbol ResolveSymbol(AstSymbol astSymbol)
    {
        if (astSymbol is AstNameSymbol astNameSymbol)
        {
            if (!Symbols.Registery.TryGetValue(astNameSymbol.Name, out var symbol))
                throw new Error($"'{astNameSymbol.Name}' is not a valid type", astSymbol);

            if (symbol is StructSymbol structSymbol && structSymbol.IsState)
                throw new Error($"'{astNameSymbol.Name}' cannot be used as a type", astNameSymbol);

            return symbol;
        }

        if (astSymbol is AstFunctionSymbol astFunctionSymbol)
        {
            var returnSymbol = ResolveSymbol(astFunctionSymbol.ReturnSymbol);
            List<BoundParameter> boundParameters = [];

            for (int i = 0; i < astFunctionSymbol.Parameters.Count; i++)
            {
                var parameter = astFunctionSymbol.Parameters[i];
                var symbol = ResolveSymbol(parameter);
                symbol.RejectVoid(astFunctionSymbol);
                string name = $"p{i}";
                boundParameters.Add(new(name, symbol));
            }

            return new FunctionSymbol(returnSymbol, boundParameters, IsVariadic: astFunctionSymbol.IsVariadic);
        }

        if (astSymbol is AstPointerSymbol astPointerSymbol)
            return new PointerSymbol(ResolveSymbol(astPointerSymbol.Inner));

        throw new UnreachableException($"Invalid Type: '{astSymbol.GetType().Name}'");
    }

    public void VerfiyMain()
    {
        if (!BoundFunctions.TryGetValue("main", out var symbol))
            throw new Error("No main function found");

        if (!symbol.ReturnSymbol.Compare(Symbols.Int32))
            throw new Error($"Function 'main' must return 'int32', not '{symbol.ReturnSymbol}'");

        if (symbol.Parameters.Count > 0)
            throw new Error("Function 'main' must have no parameters");

        if (symbol.IsVariadic)
            throw new Error("Function 'main' cannot be variadic");

        if (symbol.IsOverloaded)
            throw new Error("Funciton 'main' cannot be overloaded");
    }

    void VerfiyName(string name, IPosition position, bool checkEnum = true)
    {
        if (BoundFunctions.ContainsKey(name) || ExternFunctions.ContainsKey(name))
            throw new Error($"'{name}' is an existing function", position);

        if (Overloads.ContainsKey(name))
            throw new Error($"'{name}' is an existing overload", position);

        if (Symbols.Registery.TryGetValue(name, out var symbol) &&
            symbol is StructSymbol structSymbol &&
            structSymbol.IsState)
            throw new Error($"'{name}' is an existing state", position);

        if (Enums.ContainsKey(name) && checkEnum)
            throw new Error($"'{name}' is an existing enum", position);
    }

    DerefExpr ResolveIndexExpr(IndexExpr indexExpr)
    {
        var target = ResolveExpr(indexExpr.Target);
        if (target.Symbol is not PointerSymbol pointerSymbol ||
            pointerSymbol.Compare(Symbols.VoidPointer))
            throw new Error($"Cannot index '{target.Symbol}'", indexExpr);

        var index = ResolveExpr(indexExpr.Index);
        if (index.Symbol is not NumericSymbol numericSymbol ||
            !numericSymbol.Compare(Symbols.Int64))
            throw new Error($"Cannot index '{target.Symbol}' with '{index.Symbol}'", indexExpr);

        var binary = new BinaryExpr(
            indexExpr.Target,
            indexExpr.Index,
            TokenType.Add,
            indexExpr.Position
        );

        return new DerefExpr(binary, indexExpr.Position);
    }

    public static List<Stmt> ResolveImports(List<Stmt> stmts, Dictionary<string, bool> resolving, string sourcePath)
    {
        var newStmts = new List<Stmt>();

        foreach (Stmt stmt in stmts)
        {
            if (stmt is ImportStmt importStmt)
            {
                string path = Path.GetFullPath(sourcePath);

                var dirName = Path.GetDirectoryName(path);
                if (dirName is null)
                    throw new Error($"Failed to import '{importStmt.Path}'");

                string fullPath = Path.GetFullPath(importStmt.Path, dirName);

                if (!File.Exists(fullPath))
                    throw new Error($"Path '{importStmt.Path}' does not exist", importStmt);

                if (resolving.TryGetValue(fullPath, out var done))
                {
                    if (!done)
                        throw new Error($"Circular import detect: '{fullPath}'", importStmt);
                    continue;
                }

                resolving[fullPath] = false;

                var lexer = new Lexer(File.ReadAllText(fullPath), fullPath);
                var tokens = lexer.Lex();

                var parser = new Parser(tokens);
                var ast = parser.Parse();

                var resolvedImportAst = ResolveImports(ast, resolving, fullPath);
                newStmts.AddRange(resolvedImportAst);

                resolving[fullPath] = true;
            }

            newStmts.Add(stmt);
        }

        return newStmts;
    }

    FunctionSymbol ResolveOverload
        (string overloadName,
        List<FunctionSymbol> overloadSet,
        List<Resolved> arguments,
        IPosition position)
    {
        List<FunctionSymbol> initialCandidates = [];

        foreach (var candidate in overloadSet)
        {
            if (candidate.IsOverloaded)
            {
                if (candidate.IsVariadic)
                {
                    if (arguments.Count < candidate.Parameters.Count)
                        continue;
                }
                else
                {
                    if (arguments.Count != candidate.Parameters.Count)
                        continue;
                }

                initialCandidates.Add(candidate);
            }
        }

        List<(FunctionSymbol Symbol, List<int> Ranks)> rankedCandidates = [];

        foreach (var candidate in initialCandidates)
        {
            List<int> ranks = [];
            bool matchesParameters = true;

            for (int i = 0; i < candidate.Parameters.Count; i++)
            {
                var parameterType = candidate.Parameters[i].Symbol;
                var argumentType = arguments[i].Symbol;

                if (parameterType.Compare(argumentType))
                    ranks.Add(2);

                else if (parameterType.CanBeAssignedBy(argumentType))
                    ranks.Add(1);

                else
                {
                    matchesParameters = false;
                    break;
                }
            }

            while (ranks.Count < arguments.Count)
                ranks.Add(0);

            if (matchesParameters)
                rankedCandidates.Add((candidate, ranks));
        }

        FunctionSymbol? bestCandidate = null;
        int bestScore = -1;
        bool ambiguous = false;

        foreach (var ranked in rankedCandidates)
        {
            var sum = ranked.Ranks.Sum();

            if (sum > bestScore)
            {
                bestCandidate = ranked.Symbol;
                bestScore = sum;
                ambiguous = false;
            }

            else if (sum == bestScore)
            {
                // no score can be -1, best candidate shouldnt be null at this time
                if (bestCandidate!.IsVariadic && !ranked.Symbol.IsVariadic)
                {
                    bestCandidate = ranked.Symbol;
                    ambiguous = false;
                }

                else if ((bestCandidate!.IsVariadic && ranked.Symbol.IsVariadic) ||
                    (!bestCandidate!.IsVariadic && !ranked.Symbol.IsVariadic))
                    ambiguous = true;
            }
        }

        if (bestCandidate is null)
            throw new Error($"No matching overload was found of '{overloadName}'", position);

        if (ambiguous)
            throw new Error($"Ambiguous overload '{bestCandidate}' from '{overloadName}'", position);

        return bestCandidate;
    }

    public bool FitsInteger(BigInteger value, NumericSymbol numericSymbol)
    {
        if (numericSymbol.IsFloat)
            return false;

        BigInteger min = 0;
        BigInteger max = 0;

        if (numericSymbol.IsSigned)
        {
            int bits = numericSymbol.Bits - 1;

            min = -BigInteger.Pow(2, bits);
            max = BigInteger.Pow(2, bits) - 1;
        }
        else
        {
            max = BigInteger.Pow(2, numericSymbol.Bits) - 1;
        }

        return value >= min && value <= max;
    }

    public bool FitsFloat(double value, NumericSymbol type)
    {
        if (!type.IsFloat || !double.IsFinite(value))
            return false;

        return type.Bits switch
        {
            32 => Math.Abs(value) <= float.MaxValue,
            64 => true,
            _ => false
        };
    }

    public Resolved ResolveMember(MemberExpr memberExpr, FieldAccessMode accessMode)
    {
        Resolved target;

        if (memberExpr.Target is MemberExpr inner)
            target = ResolveMember(inner, accessMode);
        else if (memberExpr.Target is NameExpr nameExpr &&
            Symbols.Registery.TryGetValue(nameExpr.Name, out var symbol) &&
            symbol is StructSymbol stateStructSymbol &&
            stateStructSymbol.IsState)
        {
            target = new(
                new BoundStateExpr(stateStructSymbol, memberExpr.Position),
                stateStructSymbol
            );
        }
        else
            target = ResolveExpr(memberExpr.Target);

        if (target.Symbol is not StructSymbol structSymbol)
            throw new Error($"'{target.Symbol}' cannot be member accessed", memberExpr);

        if (!structSymbol.Fields.TryGetValue(memberExpr.Member, out var fieldSymbol))
            throw new Error($"'{target.Symbol}' does not contain member '{memberExpr.Member}'", memberExpr);

        var semanticFields = SemanticFieldInfo[structSymbol];

        var targetField = semanticFields[memberExpr.Member];

        ReadPermissions.TryGetValue(structSymbol, out var readPerms);
        readPerms ??= [];

        WritePermissions.TryGetValue(structSymbol, out var writePerms);
        writePerms ??= [];

        if (accessMode is FieldAccessMode.Read or FieldAccessMode.ReadWrite &&
            targetField.ReadAccess is FieldAccess.Gaurded)
        {
            if (!readPerms.Contains(targetField.Name))
                throw new Error($"'{targetField.Name}' does not have read permissions", memberExpr);
        }

        if (accessMode is FieldAccessMode.Write or FieldAccessMode.ReadWrite
            && targetField.WriteAccess is FieldAccess.Gaurded)
        {
            if (!writePerms.Contains(targetField.Name))
                throw new Error($"'{targetField.Name}' does not have write permissions", memberExpr);
        }

        int index = structSymbol.Fields.Keys.ToList().IndexOf(memberExpr.Member);

        return new(new BoundMemberExpr(target.Expr, structSymbol, index), fieldSymbol);
    }
}