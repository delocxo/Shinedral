string program = """
extern function puts(value: u8*) -> i32;

function main() -> i32 {
    var x: i32 = 100 i32;
    var y: i64 = cast(x, i64);
    return 0i32;
}
""";

Symbols.Register(
    Symbols.Int8,
    Symbols.Int16,
    Symbols.Int32,
    Symbols.Int64,
    Symbols.Uint8,
    Symbols.Uint16,
    Symbols.Uint32,
    Symbols.Uint64,
    Symbols.Float32,
    Symbols.Float64,
    Symbols.Bool,
    Symbols.Void,
    Symbols.VaList
);

try
{
    var lexer = new Lexer(program, "main.shine");
    var tokens = lexer.Lex();

    var parser = new Parser(tokens);
    var ast = parser.Parse();

    var semantics = new Semantics();
    var resolved = semantics.ResolveStmts(ast, true);
    semantics.VerfiyMain();

    var generator = new IrGeneration(semantics);
    generator.Registeration();
    generator.GenerateStmts(resolved);
    generator.CombineBuffers();
    generator.WriteToFile("main.ll");
}
catch (Error err)
{
    err.Print();
}