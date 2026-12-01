using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

record Expr(Position Position) : IPosition;
record IntExpr(BigInteger Value, AstSymbol Symbol, Position Position) : Expr(Position);
record FloatExpr(double Value, AstSymbol Symbol, Position Position) : Expr(Position);
record BoundIntExpr(BigInteger Value, Symbol Symbol, Position Position) : Expr(Position);
record BoundFloatExpr(double Value, Symbol Symbol, Position Position) : Expr(Position);
record StringExpr(string Value, Position Position) : Expr(Position);
record BoolExpr(bool Value, Position Position) : Expr(Position);
record CharExpr(char Value, Position Position) : Expr(Position);
record NullExpr(Position Position) : Expr(Position);
record NameExpr(string Name, Position Position) : Expr(Position);
record UnaryExpr(Expr Right, TokenType Op, Position Position) : Expr(Position);
record BoundUnaryExpr(Expr Right, TokenType Op, Symbol Symbol, Position Position) : Expr(Position);
record BinaryExpr(Expr Left, Expr Right, TokenType Op, Position Position) : Expr(Position);
record BoundBinaryExpr(Expr Left, Expr Right, Symbol LeftSymbol, Symbol RightSymbol, TokenType Op, Position Position) : Expr(Position);
record AssignExpr(string Target, Expr Expr, Position Position) : Expr(Position);
record CastExpr(Expr Source, AstSymbol Target, Position Position) : Expr(Position);
record BoundCastExpr(Expr Source, Symbol SourceSymbol, Symbol Target, Position Position) : Expr(Position);
record BitcastExpr(Expr Source, AstSymbol Target, Position Position) : Expr(Position);
record BoundBitcastExpr(Expr Source, Symbol SourceSymbol, Symbol Target, Position Position) : Expr(Position);
record CallExpr(Expr Target, List<Expr> Exprs) : Expr(Target.Position);
record BoundCallExpr(Expr Target, List<Expr> Exprs, FunctionSymbol Symbol) : Expr(Target.Position);
record AddressOfExpr(Expr Target, Position Position) : Expr(Position);
record DerefExpr(Expr Expr, Position Position) : Expr(Position);
record BoundDerefExpr(Expr Expr, Symbol Pointee, Position Position) : Expr(Position);
record DerefAssignExpr(DerefExpr DerefExpr, Expr Expr) : Expr(DerefExpr.Position);
record BoundDerefAssignExpr(BoundDerefExpr DerefExpr, Expr Expr) : Expr(DerefExpr.Position);
record IndexExpr(Expr Target, Expr Index) : Expr(Target.Position);
record SizeOfExpr(AstSymbol AstSymbol, Position Position) : Expr(Position);
record BoundSizeOfExpr(Symbol Symbol, Position Position) : Expr(Position);
record IndexAssignExpr(IndexExpr IndexExpr, Expr Value) : Expr(IndexExpr.Position);
record ConstructorExpr(string Name, List<Expr> Arguments, Position Position) : Expr(Position);
record BoundConstructorExpr(StructSymbol Symbol, List<Expr> Arguments, Position Position) : Expr(Position);
record MemberExpr(Expr Target, string Member, bool BypassReadRestriction = false) : Expr(Target.Position);
record BoundMemberExpr(Expr Target, StructSymbol StructSymbol, int Index) : Expr(Target.Position);
record MemberAssignExpr(MemberExpr MemberExpr, Expr Value) : Expr(MemberExpr.Position);
record BoundMemberAssignExpr(BoundMemberExpr BoundMemberExpr, Expr Value) : Expr(BoundMemberExpr.Position);
record VaStartExpr(Position Position) : Expr(Position);
record VaArgExpr(Expr Expr, AstSymbol Symbol, Position Position) : Expr(Position);
record BoundVaArgExpr(Expr Expr, Symbol Symbol, Position Position) : Expr(Position);
record VaEndExpr(Expr Expr, Position Position) : Expr(Position);
record EraseExpr(Expr Expr, Position Position) : Expr(Position);
record BoundEraseExpr(Resolved Resolved, Position Position) : Expr(Position);
record UneraseExpr(Expr Expr, AstSymbol AstSymbol, Position Position) : Expr(Position);
record BoundUneraseExpr(Expr Expr, Symbol Symbol, Position Position) : Expr(Position);
record BoundStateExpr(StructSymbol StructSymbol, Position Position) : Expr(Position);

abstract record AstSymbol(Position Position) : IPosition;
record AstNameSymbol(string Name, Position Position) : AstSymbol(Position);
record AstPointerSymbol(AstSymbol Inner) : AstSymbol(Inner.Position);
record AstFunctionSymbol(AstSymbol ReturnSymbol, List<AstSymbol> Parameters, bool IsVariadic, Position Position) : AstSymbol(Position);

record AstParameter(string Name, AstSymbol AstSymbol, Position Position) : IPosition;
record BoundParameter(string Name, Symbol Symbol);

abstract record Stmt(bool TopLevelAllowed, Position Position) : IPosition;
record BareStmt(Expr Expr) : Stmt(false, Expr.Position);
record FunctionFieldPermissionInfo(string ParentName, string FieldName, bool IsReadAccess);
record FunctionStmt(
    string Name,
    AstSymbol ReturnSymbol,
    List<AstParameter> Parameters,
    List<Stmt> Body,
    bool isVariaic,
    string? Overload,
    List<FunctionFieldPermissionInfo> FieldPermissions,
    Position Position
) : Stmt(true, Position);
record BoundFunctionStmt(
    string Name,
    Symbol ReturnSymbol,
    List<BoundParameter> Parameters,
    List<Stmt> Body,
    Position Position
) : Stmt(true, Position);
record ReturnStmt(Expr? Expr, Position Position) : Stmt(false, Position);
record VarStmt(string Name, AstSymbol Symbol, Expr Expr, bool IsConst, Position Position) : Stmt(false, Position);
record BoundVarStmt(string Name, Symbol Symbol, Expr Expr, Position Position) : Stmt(false, Position);
record ExternStmt(FunctionStmt FunctionStmt, Position Position) : Stmt(true, Position);
record IfBranch(Expr Expr, List<Stmt> Body, Position Position) : IPosition;
record IfStmt(List<IfBranch> IfBranches, List<Stmt>? ElseBody, Position Position) : Stmt(false, Position);
record WhileStmt(IfBranch IfBranch, Position Position) : Stmt(false, Position);
record BreakStmt(Position Position) : Stmt(false, Position);
record ContinueStmt(Position Position) : Stmt(false, Position);
record ForStmt(VarStmt Initializer, Expr Condition, Expr Increment, List<Stmt> Body, Position Position) : Stmt(false, Position);
record BoundForStmt(BoundVarStmt Initializer, Expr Condition, Expr Increment, List<Stmt> Body, Position Position) : Stmt(false, Position);
record FieldInfo(
    AstParameter AstParameter,
    FieldAccess ReadAccess = FieldAccess.Public,
    FieldAccess WriteAccess = FieldAccess.Public
);
record StructStmt(string Name, List<FieldInfo> Fields, bool IsState, Position Position) : Stmt(true, Position);
record ImportStmt(string Path, Position Position) : Stmt(true, Position);
record EnumValue(string Name, Expr Value, Position Position) : IPosition;
record EnumStmt(string Name, AstSymbol Symbol, bool IsPartial, List<EnumValue> Values, Position Position) : Stmt(true, Position);