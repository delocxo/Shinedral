enum FieldAccess
{
    Public,
    Gaurded
}

enum FieldAccessMode
{
    Read,
    Write,
    ReadWrite,
}


record SemanticFieldInfo(string Name, FieldAccess ReadAccess, FieldAccess WriteAccess);