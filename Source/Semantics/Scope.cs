class Local
{
    public Local(string name, Symbol symbol, bool isConst)
    {
        Name = name;
        Symbol = symbol;
        IsConst = isConst;
    }

    public string Name { get; }
    public Symbol Symbol { get; }
    public bool IsConst { get; }
}

static class Scopes
{
    public static Stack<Dictionary<string, Local>> ScopesData { get; set; } = new([new()]);
    public static Dictionary<string, Local> Scope => ScopesData.Peek();
    public static Dictionary<object, Local> SavedLocals =
        new(ReferenceEqualityComparer.Instance);

    public static bool AtGlobalLevel => ScopesData.Count == 1 /* || FunctionLevel > 0*/;
    public static int FunctionLevel = 0;

    public static Local Declare(string name, Symbol symbol, bool isConst, IPosition position)
    {
        if (Scope.ContainsKey(name))
            throw new Error($"Local '{name}' has already been declared", position);

        var local = new Local(name, symbol, isConst);
        Scope.Add(name, local);

        return local;
    }

    public static Local Assign(string name, Symbol valueSymbol, bool overrideConstCheck, IPosition position)
    {
        Local local = Resolve(name, position);

        if (!overrideConstCheck && local.IsConst)
            throw new Error($"'{name}' is const, thus cannot be reassigned", position);

        if (!local.Symbol.CanBeAssignedBy(valueSymbol))
            throw new Error($"Cannot assign '{valueSymbol}' to '{local.Symbol}'", position);

        return local;
    }

    public static bool TryResolve(string name, out Local? local)
    {
        foreach (var scope in ScopesData)
            if (scope.TryGetValue(name, out local))
                return true;
        local = null;
        return false;
    }

    public static Local Resolve(string name, Position position)
    {
        if (!TryResolve(name, out var local))
            throw new Error($"Local '{name}' does not exist", position);
        return local!;
    }

    public static Local Resolve(string name, IPosition position)
    {
        return Resolve(name, position.Position);
    }

    public static void BeginScope() => ScopesData.Push(new());
    public static void EndScope() => ScopesData.Pop();

    public static void SaveLocal(object key, Local local)
    {
        SavedLocals[key] = local;
    }

    public static Local GetSavedLocal(object key)
    {
        return SavedLocals[key];
    }
}