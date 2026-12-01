using System.Diagnostics;
using System.Globalization;
using LLVMAbstraction;

class IrGeneration
{
    public Dictionary<StructSymbol, IrType> Structs { get; } = [];

    Semantics semantics;
    IrBuilder ir;

    Dictionary<string, IrFunction> functions = [];
    Dictionary<Local, IrValue> locals = [];
    Stack<(IrLabel ContinueLabel, IrLabel EndLabel)> loopLabelStack = [];
    Dictionary<StructSymbol, IrValue> states = [];

    bool isInsideFunction;

    public IrGeneration(Semantics semantics)
    {
        this.semantics = semantics;
        ir = new();
        ir.EmitWindowsX64TargetTriple();
        ir.DeclareIntrinsics();
    }

    public void GenerateStmts(List<Stmt> stmts)
    {
        foreach (var stmt in stmts)
            if (stmt is BoundFunctionStmt function)
            {
                var symbol = semantics.BoundFunctions[function.Name];
                ResolveFunctionIrFirstPhase(symbol);
            }

        foreach (var stmt in stmts)
        {
            if (isInsideFunction && ir.IsBlockTerminated)
                break;
            GenerateStmt(stmt);
        }
    }

    public void Registeration()
    {
        foreach (var externSymbol in semantics.ExternFunctions.Values)
        {
            var irFunction = ResolveFunctionIrFirstPhase(externSymbol);
            ir.DeclareExtern(
                irFunction.Name.TrimStart('@'),
                irFunction.IsVariadic,
                irFunction.ReturnType,
                irFunction.Parameters
                    .Select(param => param.IrType)
                    .ToArray()
            );
        }

        var structs = Symbols.Registery
            .Where(s => s.Value is StructSymbol)
            .Select(s => (StructSymbol)s.Value);

        foreach (var structSymbol in structs)
        {
            var irStruct = new IrType("%" + structSymbol.Name);
            Structs[structSymbol] = irStruct;
        }

        foreach (var structSymbol in structs)
        {
            var fieldTypes = structSymbol.Fields
               .Select(x => x.Value.ToIr(this))
               .ToArray();

            var irStruct = Structs[structSymbol];
            ir.DefineStruct(irStruct.Name, fieldTypes);

            if (structSymbol.IsState)
            {
                var state = ir.DeclareGlobal(
                    structSymbol.Name,
                    irStruct,
                    Initializers.ZeroInitializer,
                    isInternal: true
                );

                states[structSymbol] = state;
            }
        }
    }

    IrFunction ResolveFunctionIrFirstPhase(FunctionSymbol function)
    {
        var returnType = function.ReturnSymbol.ToIr(this);
        var parameters = function.Parameters
            .Select(p =>
            {
                var irType = p.Symbol.ToIr(this);
                return new IrValue(irType, "");
            }).ToArray();
        var irFunction = new IrFunction("@" + function.Name, returnType, parameters, function.IsVariadic);
        functions.Add(function.Name, irFunction);
        return irFunction;
    }

    void GenerateStmt(Stmt stmt)
    {
        if (stmt is BoundFunctionStmt functionStmt)
        {
            locals.Clear();

            var functionSig = functions[functionStmt.Name];
            var function = ir.BeginFunction(
                functionSig.Name.TrimStart('@'),
                functionSig.IsVariadic,
                functionSig.ReturnType,
                functionSig.Parameters
                    .Select(p => p.IrType)
                    .ToArray());

            var bound = semantics.BoundFunctions[functionStmt.Name];
            for (int i = 0; i < bound.Parameters.Count; i++)
            {
                var boundParam = bound.Parameters[i];
                var local = Scopes.GetSavedLocal(boundParam);
                var param = function.GetArgument(i);
                var storage = ir.Alloca(param.IrType);
                ir.Store(storage, param);
                locals[local] = storage;
            }

            isInsideFunction = true;

            GenerateStmts(functionStmt.Body);

            if (functionStmt.ReturnSymbol.Compare(Symbols.Void) && !ir.IsBlockTerminated)
                ir.ReturnVoid();

            isInsideFunction = false;

            ir.EndFunction();
        }

        if (stmt is ReturnStmt returnStmt)
        {
            if (returnStmt.Expr is null)
                ir.ReturnVoid();
            else
            {
                var value = GenerateExpr(returnStmt.Expr);
                ir.Return(value);
            }
        }

        if (stmt is BoundVarStmt varStmt)
        {
            var local = Scopes.GetSavedLocal(varStmt);
            var storage = ir.Alloca(varStmt.Symbol.ToIr(this));
            var value = GenerateExpr(varStmt.Expr);
            ir.Store(storage, value);
            locals[local] = storage;
        }

        if (stmt is BareStmt bareStmt)
        {
            GenerateExpr(bareStmt.Expr);
        }

        if (stmt is IfStmt ifStmt)
        {
            var endLabel = ir.CreateLabel();
            bool needsEndBlock = false;
            bool hasElse = ifStmt.ElseBody is not null;

            for (int i = 0; i < ifStmt.IfBranches.Count; i++)
            {
                var branch = ifStmt.IfBranches[i];

                var bodyLabel = ir.CreateLabel();

                bool hasNext = i + 1 < ifStmt.IfBranches.Count || hasElse;

                var nextLabel = hasNext ? ir.CreateLabel() : endLabel;

                if (!hasNext)
                    needsEndBlock = true;

                var condition = GenerateExpr(branch.Expr);

                ir.ConditionBranch(condition, bodyLabel, nextLabel);

                ir.BeginBlock(bodyLabel);

                GenerateStmts(branch.Body);

                if (!ir.IsBlockTerminated)
                {
                    needsEndBlock = true;
                    ir.Branch(endLabel);
                }

                if (hasNext)
                    ir.BeginBlock(nextLabel);
            }

            if (hasElse)
            {
                GenerateStmts(ifStmt.ElseBody!);
                if (!ir.IsBlockTerminated)
                {
                    needsEndBlock = true;
                    ir.Branch(endLabel);
                }
            }

            if (needsEndBlock)
                ir.BeginBlock(endLabel);
        }

        if (stmt is WhileStmt whileStmt)
        {
            var branch = whileStmt.IfBranch;

            var bodyLabel = ir.CreateLabel();
            var endLabel = ir.CreateLabel();
            var conditionLabel = ir.CreateLabel();

            ir.Branch(conditionLabel);

            ir.BeginBlock(conditionLabel);

            var condition = GenerateExpr(branch.Expr);

            ir.ConditionBranch(condition, bodyLabel, endLabel);

            ir.BeginBlock(bodyLabel);

            loopLabelStack.Push((conditionLabel, endLabel));

            GenerateStmts(branch.Body);

            loopLabelStack.Pop();

            if (!ir.IsBlockTerminated)
                ir.Branch(conditionLabel);

            ir.BeginBlock(endLabel);
        }

        if (stmt is BreakStmt)
        {
            var loopLabels = loopLabelStack.Peek();
            ir.Branch(loopLabels.EndLabel);
        }

        if (stmt is ContinueStmt)
        {
            var loopLabels = loopLabelStack.Peek();
            ir.Branch(loopLabels.ContinueLabel);
        }

        if (stmt is BoundForStmt forStmt)
        {
            var bodyLabel = ir.CreateLabel();
            var endLabel = ir.CreateLabel();
            var conditionLabel = ir.CreateLabel();
            var incrementLabel = ir.CreateLabel();

            GenerateStmt(forStmt.Initializer);

            ir.Branch(conditionLabel);

            ir.BeginBlock(conditionLabel);

            var condition = GenerateExpr(forStmt.Condition);

            ir.ConditionBranch(condition, bodyLabel, endLabel);

            ir.BeginBlock(bodyLabel);

            loopLabelStack.Push((incrementLabel, endLabel));

            GenerateStmts(forStmt.Body);

            loopLabelStack.Pop();

            if (!ir.IsBlockTerminated)
                ir.Branch(incrementLabel);

            ir.BeginBlock(incrementLabel);

            GenerateExpr(forStmt.Increment);

            if (!ir.IsBlockTerminated)
                ir.Branch(conditionLabel);

            ir.BeginBlock(endLabel);
        }
    }

    IrValue GenerateExpr(Expr expr)
    {
        switch (expr)
        {
            case BoundIntExpr intExpr:
                return ir.Const(
                    intExpr.Symbol.ToIr(this),
                    intExpr.Value.ToString(CultureInfo.InvariantCulture)
                );

            case BoundFloatExpr floatExpr:
                {
                    if (floatExpr.Symbol.Compare(Symbols.Float32))
                        return ir.ConstFloat32((float)floatExpr.Value);
                    return ir.ConstFloat64(floatExpr.Value);
                }

            case StringExpr stringExpr:
                return ir.EmitString(stringExpr.Value);

            case BoolExpr boolExpr:
                return ir.ConstBool(boolExpr.Value);

            case NullExpr:
                return ir.ConstNull();

            case NameExpr nameExpr:
                {
                    if (functions.TryGetValue(nameExpr.Name, out var function))
                        return new IrValue(IrType.Pointer, function.Name);
                    var saved = Scopes.GetSavedLocal(nameExpr);
                    var local = locals[saved];
                    var storage = ir.Load(saved.Symbol.ToIr(this), local);
                    return storage;
                }

            case AssignExpr assignExpr:
                {
                    var saved = Scopes.GetSavedLocal(assignExpr);
                    var local = locals[saved];
                    var value = GenerateExpr(assignExpr.Expr);
                    ir.Store(local, value);
                    return ir.Load(saved.Symbol.ToIr(this), local);
                }

            case BoundBinaryExpr binaryExpr:
                {
                    if (binaryExpr.Op is TokenType.And or TokenType.Or)
                    {
                        var result = ir.Alloca(IrType.Bool);
                        var leftCondition = GenerateExpr(binaryExpr.Left);
                        ir.Store(result, leftCondition);

                        var rightLabel = ir.CreateLabel();
                        var endLabel = ir.CreateLabel();

                        if (binaryExpr.Op is TokenType.And)
                            ir.ConditionBranch(leftCondition, rightLabel, endLabel);
                        else
                            ir.ConditionBranch(leftCondition, endLabel, rightLabel);

                        ir.BeginBlock(rightLabel);
                        var rightCondition = GenerateExpr(binaryExpr.Right);
                        ir.Store(result, rightCondition);
                        ir.Branch(endLabel);

                        ir.BeginBlock(endLabel);
                        var loadedResult = ir.Load(IrType.Bool, result);

                        return loadedResult;
                    }

                    var left = GenerateExpr(binaryExpr.Left);
                    var right = GenerateExpr(binaryExpr.Right);

                    // Only possible through TokenType.Add and TokenType.Sub
                    if (binaryExpr.LeftSymbol is PointerSymbol pointerSymbol1 &&
                        binaryExpr.RightSymbol is NumericSymbol numericSymbol1)
                    {
                        if (binaryExpr.Op is TokenType.Sub)
                            right = ir.Neg(right);
                        return ir.ElementAddress(
                            pointerSymbol1.InnerSymbol.ToIr(this),
                            left,
                            right
                        );
                    }

                    if (binaryExpr.LeftSymbol is NumericSymbol numericSymbol)
                    {
                        var value = binaryExpr.Op switch
                        {
                            TokenType.IsEqual when numericSymbol.IsFloat => ir.FCmp(FCmpPredicates.Equal, left, right),
                            TokenType.IsEqual => ir.ICmp(ICmpPredicates.Equal, left, right),

                            TokenType.NotEqual when numericSymbol.IsFloat => ir.FCmp(FCmpPredicates.NotEqual, left, right),
                            TokenType.NotEqual => ir.ICmp(ICmpPredicates.NotEqual, left, right),

                            TokenType.Less when numericSymbol.IsFloat => ir.FCmp(FCmpPredicates.LessThan, left, right),
                            TokenType.Less when numericSymbol.IsSigned => ir.ICmp(ICmpPredicates.SignedLessThan, left, right),
                            TokenType.Less when !numericSymbol.IsSigned => ir.ICmp(ICmpPredicates.UnsignedLessThan, left, right),

                            TokenType.Greater when numericSymbol.IsFloat => ir.FCmp(FCmpPredicates.GreaterThan, left, right),
                            TokenType.Greater when numericSymbol.IsSigned => ir.ICmp(ICmpPredicates.SignedGreaterThan, left, right),
                            TokenType.Greater when !numericSymbol.IsSigned => ir.ICmp(ICmpPredicates.UnsignedGreaterThan, left, right),

                            TokenType.LessEq when numericSymbol.IsFloat => ir.FCmp(FCmpPredicates.LessEquals, left, right),
                            TokenType.LessEq when numericSymbol.IsSigned => ir.ICmp(ICmpPredicates.SignedLessEquals, left, right),
                            TokenType.LessEq when !numericSymbol.IsSigned => ir.ICmp(ICmpPredicates.UnsignedLessEquals, left, right),

                            TokenType.GreaterEq when numericSymbol.IsFloat => ir.FCmp(FCmpPredicates.GreaterEquals, left, right),
                            TokenType.GreaterEq when numericSymbol.IsSigned => ir.ICmp(ICmpPredicates.SignedGreaterEquals, left, right),
                            TokenType.GreaterEq when !numericSymbol.IsSigned => ir.ICmp(ICmpPredicates.UnsignedGreaterEquals, left, right),

                            TokenType.Add when numericSymbol.IsFloat => ir.FAdd(left, right),
                            TokenType.Add => ir.Add(left, right),

                            TokenType.Sub when numericSymbol.IsFloat => ir.FSub(left, right),
                            TokenType.Sub => ir.Sub(left, right),

                            TokenType.Mul when numericSymbol.IsFloat => ir.FMul(left, right),
                            TokenType.Mul => ir.Mul(left, right),

                            TokenType.Div when numericSymbol.IsFloat => ir.FDiv(left, right),
                            TokenType.Div when numericSymbol.IsSigned => ir.SDiv(left, right),
                            TokenType.Div when !numericSymbol.IsSigned => ir.UDiv(left, right),

                            TokenType.Mod when numericSymbol.IsFloat => ir.FRem(left, right),
                            TokenType.Mod when numericSymbol.IsSigned => ir.SRem(left, right),
                            TokenType.Mod when !numericSymbol.IsSigned => ir.URem(left, right),

                            TokenType.BitwiseAnd => ir.And(left, right),
                            TokenType.BitwiseOr => ir.Or(left, right),
                            TokenType.BitwiseXor => ir.Xor(left, right),
                            TokenType.BitwiseLeftShift => ir.Shl(left, right),

                            TokenType.BitwiseRightShift when numericSymbol.IsSigned => ir.AShr(left, right),
                            TokenType.BitwiseRightShift when !numericSymbol.IsSigned => ir.LShr(left, right),

                            _ => throw new UnreachableException(binaryExpr.Op.ToString())
                        };

                        return value;
                    }

                    if (binaryExpr.Op is TokenType.Sub &&
                        binaryExpr.LeftSymbol is PointerSymbol pointerSymbol)
                    {
                        var leftInt = ir.EmitCast(CastOperations.PointerToInt, left, IrType.Int64);
                        var rightInt = ir.EmitCast(CastOperations.PointerToInt, right, IrType.Int64);
                        var subtracted = ir.Sub(leftInt, rightInt);
                        var size = ir.SizeOf(pointerSymbol.InnerSymbol.ToIr(this));
                        return ir.SDiv(subtracted, size);
                    }

                    if (binaryExpr.Op is TokenType.IsEqual)
                        return ir.ICmp(ICmpPredicates.Equal, left, right);

                    if (binaryExpr.Op is TokenType.NotEqual)
                        return ir.ICmp(ICmpPredicates.NotEqual, left, right);

                    throw new UnreachableException(binaryExpr.Op.ToString());
                }

            case BoundUnaryExpr unaryExpr:
                {
                    var right = GenerateExpr(unaryExpr.Right);
                    return unaryExpr.Op switch
                    {
                        TokenType.Sub when
                            unaryExpr.Symbol is NumericSymbol numericSymbol &&
                            numericSymbol.IsFloat => ir.FNeg(right),
                        TokenType.Sub => ir.Neg(right),
                        TokenType.BitwiseNot => ir.Not(right),
                        TokenType.Bang => ir.Not(right),
                        _ => throw new UnreachableException(unaryExpr.Op.ToString())
                    };
                }

            case BoundCastExpr castExpr:
                {
                    var source = GenerateExpr(castExpr.Source);

                    if (source.IrType == castExpr.Target.ToIr(this))
                        return source;

                    if (castExpr.SourceSymbol is PointerSymbol && castExpr.Target is NumericSymbol)
                        return ir.EmitCast(CastOperations.PointerToInt, source, castExpr.Target.ToIr(this));

                    if (castExpr.SourceSymbol is NumericSymbol && castExpr.Target is PointerSymbol)
                        return ir.EmitCast(CastOperations.IntToPointer, source, castExpr.Target.ToIr(this));

                    if (castExpr.SourceSymbol is NumericSymbol sourceSymbol &&
                        castExpr.Target is NumericSymbol targetSymbol)
                    {
                        var operation = (sourceSymbol, targetSymbol) switch
                        {
                            ({ IsFloat: false }, { IsFloat: false })
                                when sourceSymbol.Bits > targetSymbol.Bits
                                    => CastOperations.Truncate,

                            ({ IsFloat: false, IsSigned: true }, { IsFloat: false })
                                => CastOperations.SignExtend,

                            ({ IsFloat: false, IsSigned: false }, { IsFloat: false })
                                => CastOperations.ZeroExtend,

                            ({ IsFloat: true }, { IsFloat: true })
                                when sourceSymbol.Bits < targetSymbol.Bits
                                    => CastOperations.FloatExtend,

                            ({ IsFloat: true }, { IsFloat: true })
                                when sourceSymbol.Bits > targetSymbol.Bits
                                    => CastOperations.FloatTruncate,

                            ({ IsFloat: false, IsSigned: true, }, { IsFloat: true })
                                => CastOperations.SignedToFloat,

                            ({ IsFloat: false, IsSigned: false, }, { IsFloat: true })
                                => CastOperations.UnsignedToFloat,

                            ({ IsFloat: true }, { IsFloat: false, IsSigned: true, })
                                => CastOperations.FloatToSigned,

                            ({ IsFloat: true }, { IsFloat: false, IsSigned: false, })
                                => CastOperations.FloatToUnsigned,

                            _ => throw new UnreachableException($"'{sourceSymbol}' -> '{targetSymbol}'")
                        };

                        return ir.EmitCast(operation, source, targetSymbol.ToIr(this));
                    }

                    throw new UnreachableException();
                }

            case BoundBitcastExpr bitcastExpr:
                {
                    var source = GenerateExpr(bitcastExpr.Source);
                    var target = bitcastExpr.Target.ToIr(this);

                    if (source.IrType == target)
                        return source;

                    return ir.EmitCast(CastOperations.BitCast, source, target);
                }

            case BoundCallExpr callExpr:
                {
                    var target = GenerateExpr(callExpr.Target);
                    var arguments = callExpr.Exprs
                        .Select(GenerateExpr)
                        .ToArray();

                    var symbol = callExpr.Symbol;
                    var functionParameters = symbol.Parameters
                        .Select(p => new IrValue(p.Symbol.ToIr(this), ""))
                        .ToArray();

                    if (symbol.ReturnSymbol.Compare(Symbols.Void))
                    {
                        ir.CallVoid(target, functionParameters, symbol.IsVariadic, arguments);
                        return target; // blocked in semantics anyways, gotta return somthing
                    }

                    return ir.Call(target, functionParameters, symbol.ReturnSymbol.ToIr(this), symbol.IsVariadic, arguments);
                }

            case BoundDerefExpr derefExpr:
                {
                    var pointer = GenerateExpr(derefExpr.Expr);
                    return ir.Load(derefExpr.Pointee.ToIr(this), pointer);
                }

            case AddressOfExpr addressOfExpr:
                {
                    return GenerateAddress(addressOfExpr.Target);
                }

            case BoundDerefAssignExpr derefAssignExpr:
                {
                    var address = GenerateAddress(derefAssignExpr.DerefExpr);
                    var value = GenerateExpr(derefAssignExpr.Expr);
                    ir.Store(address, value);
                    return value;
                }

            case BoundSizeOfExpr sizeOfExpr:
                {
                    var size = ir.SizeOf(sizeOfExpr.Symbol.ToIr(this));
                    return size;
                }

            case BoundConstructorExpr boundConstructorExpr:
                {
                    var symbol = boundConstructorExpr.Symbol;
                    var arguments = boundConstructorExpr.Arguments;

                    var aggregate = new IrValue(
                        symbol.ToIr(this),
                        "zeroinitializer"
                    );

                    int index = 0;

                    foreach (var argument in arguments)
                    {
                        var value = GenerateExpr(argument);
                        aggregate = ir.InsertValue(aggregate, value, index);
                        index++;
                    }

                    return aggregate;
                }

            case BoundMemberExpr boundMemberExpr:
                {
                    var memberType = boundMemberExpr.StructSymbol.Fields
                        .ElementAt(boundMemberExpr.Index).Value.ToIr(this);

                    if (HasAddress(boundMemberExpr.Target))
                        return ir.Load(memberType, GenerateAddress(boundMemberExpr));

                    var aggregate = GenerateExpr(boundMemberExpr.Target);

                    return ir.ExtrctValue(aggregate, memberType, boundMemberExpr.Index);
                }

            case BoundMemberAssignExpr boundMemberAssignExpr:
                {
                    var address = GenerateAddress(boundMemberAssignExpr.BoundMemberExpr);
                    var value = GenerateExpr(boundMemberAssignExpr.Value);
                    ir.Store(address, value);
                    return value;
                }

            case VaStartExpr vaStartExpr:
                {
                    return ir.VaStart();
                }

            case BoundVaArgExpr vaArgExpr:
                {
                    var list = GenerateExpr(vaArgExpr.Expr);
                    var type = vaArgExpr.Symbol.ToIr(this);
                    return ir.VaArg(list, type);
                }

            case VaEndExpr vaEndExpr:
                {
                    var list = GenerateExpr(vaEndExpr.Expr);
                    ir.VaEnd(list);
                    return ir.ConstNull();
                }

            case BoundEraseExpr eraseExpr:
                {
                    var value = GenerateExpr(eraseExpr.Resolved.Expr);
                    var storage = ir.Alloca(eraseExpr.Resolved.Symbol.ToIr(this));
                    ir.Store(storage, value);
                    return storage;
                }

            case BoundUneraseExpr boundUneraseExpr:
                {
                    var address = GenerateExpr(boundUneraseExpr.Expr);
                    return ir.Load(boundUneraseExpr.Symbol.ToIr(this), address);
                }

            case BoundStateExpr boundStateExpr:
                {
                    return states[boundStateExpr.StructSymbol];
                }
        }

        throw new UnreachableException(expr.GetType().Name);
    }

    IrValue GenerateAddress(Expr expr)
    {
        if (expr is NameExpr nameExpr)
        {
            var savedLocal = Scopes.GetSavedLocal(nameExpr);
            return locals[savedLocal];
        }
        else if (expr is BoundDerefExpr boundDerefExpr)
        {
            return GenerateExpr(boundDerefExpr.Expr);
        }
        else if (expr is BoundMemberExpr boundMemberExpr)
        {
            var address = GenerateAddress(boundMemberExpr.Target);
            var type = boundMemberExpr.StructSymbol.ToIr(this);
            return ir.FieldAddress(type, address, boundMemberExpr.Index);
        }
        else if (expr is BoundStateExpr boundStateExpr)
        {
            return states[boundStateExpr.StructSymbol];
        }
        throw new UnreachableException(expr.GetType().Name);
    }

    public void WriteToFile(string path)
    {
        ir.WriteToFile(path);
    }

    public void CombineBuffers()
    {
        ir.CombineBuffers();
    }

    bool HasAddress(Expr expr) => expr switch
    {
        NameExpr or BoundStateExpr or BoundDerefExpr => true,
        BoundMemberExpr member => HasAddress(member.Target),
        _ => false
    };
}