using System.Diagnostics;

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

var buildTime = Stopwatch.StartNew();

try
{
    if (args.Length < 1)
        throw new Error("Usage: shinedral <file.shn>");

    var path = args[0];
    if (!File.Exists(path))
        throw new Error($"'{path}' does not exist");

    var lexer = new Lexer(File.ReadAllText(path), Path.GetFullPath(path));
    var tokens = lexer.Lex();

    var parser = new Parser(tokens);
    var ast = parser.Parse();
    ast = Semantics.ResolveImports(ast, new() { { path, false } }, path);

    var semantics = new Semantics();
    var resolved = semantics.ResolveStmts(ast, true);
    semantics.VerfiyMain();

    if (Error.ErrorReports.Count > 0)
        return;

    var generator = new IrGeneration(semantics);
    generator.Registeration();
    generator.GenerateStmts(resolved);
    generator.CombineBuffers();
    generator.WriteToFile("main.ll");
}
catch (Error err)
{
    Error.ErrorReports.Add(err);
}
finally
{
    buildTime.Stop();

    string secondsFormated = $"{buildTime.Elapsed.TotalSeconds:F3}";

    if (Error.ErrorReports.Count > 0)
    {
        Console.Error.WriteLine($"Build failed with {Error.ErrorReports.Count} error(s) in {secondsFormated} seconds.");
        Error.ErrorReports.ForEach(err => err.Print());
        Environment.Exit(1);
    }
    else
    {
        Console.Error.WriteLine($"Build succeeded in {secondsFormated} seconds.");
        Environment.Exit(0);
    }
}
