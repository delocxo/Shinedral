using System.Globalization;
using System.Runtime.Serialization;
using System.Text;

namespace LLVMAbstraction;

class IrBuilder
{
    public bool IsBlockTerminated { get; private set; }
    readonly StringBuilder _functionBuffer = new();
    readonly StringBuilder _globalBuffer = new();
    readonly StringBuilder _generated = new();
    readonly StringBuilder _entryAllocations = new();
    int _temporaryCount;
    int _labelCount;
    int _stringCount;
    int _entryAllocationIndex;

    const int _indentSize = 4;
    int _indentLevel;

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
    IrFunction _vaStart;
    IrFunction _vaEnd;
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

    public void DeclareIntrinsics()
    {
        _vaStart = DeclareExtern("llvm.va_start.p0", false, IrType.Void, IrType.Pointer);
        _vaEnd = DeclareExtern("llvm.va_end.p0", false, IrType.Void, IrType.Pointer);
    }

    public string GetNextTemporaryName()
    {
        int next = _temporaryCount++;
        return $"%t{next}";
    }

    public string GetNextLabelName()
    {
        int next = _labelCount++;
        return $"b{next}";
    }

    public string GetNextStringName()
    {
        int next = _stringCount++;
        return $"@.str{next}";
    }

    public void CombineBuffers()
    {
        _generated.AppendLine(_globalBuffer.ToString());
        _generated.AppendLine(_functionBuffer.ToString());
    }

    public void Emit(string instruction)
    {
        _functionBuffer
            .Append(' ', _indentLevel * _indentSize)
            .AppendLine(instruction);
    }

    public void Emit(string instruction, StringBuilder buffer)
    {
        buffer
            .Append(' ', _indentLevel * _indentSize)
            .AppendLine(instruction);
    }

    IrValue EmitBinary(string opcode, IrValue left, IrValue right)
    {
        if (left.IrType != right.IrType)
            throw new TypeMismatchException($"Types must match, but '{left.IrType}' and '{right.IrType}' don't.");

        string temporaryName = GetNextTemporaryName();
        Emit($"{temporaryName} = {opcode} {left.IrType} {left.Operand}, {right.Operand}");

        return new IrValue(left.IrType, temporaryName);
    }

    public IrValue Add(IrValue left, IrValue right)
        => EmitBinary("add", left, right);

    public IrValue Sub(IrValue left, IrValue right)
        => EmitBinary("sub", left, right);

    public IrValue Mul(IrValue left, IrValue right)
        => EmitBinary("mul", left, right);

    public IrValue SDiv(IrValue left, IrValue right)
        => EmitBinary("sdiv", left, right);

    public IrValue UDiv(IrValue left, IrValue right)
        => EmitBinary("udiv", left, right);

    public IrValue SRem(IrValue left, IrValue right)
        => EmitBinary("srem", left, right);

    public IrValue URem(IrValue left, IrValue right)
        => EmitBinary("urem", left, right);

    public IrValue FAdd(IrValue left, IrValue right)
        => EmitBinary("fadd", left, right);

    public IrValue FSub(IrValue left, IrValue right)
        => EmitBinary("fsub", left, right);

    public IrValue FMul(IrValue left, IrValue right)
        => EmitBinary("fmul", left, right);

    public IrValue FDiv(IrValue left, IrValue right)
        => EmitBinary("fdiv", left, right);

    public IrValue FRem(IrValue left, IrValue right)
        => EmitBinary("frem", left, right);

    public IrValue And(IrValue left, IrValue right)
        => EmitBinary("and", left, right);

    public IrValue Or(IrValue left, IrValue right)
        => EmitBinary("or", left, right);

    public IrValue Xor(IrValue left, IrValue right)
        => EmitBinary("xor", left, right);

    public IrValue Shl(IrValue left, IrValue right)
        => EmitBinary("shl", left, right);

    public IrValue AShr(IrValue left, IrValue right)
        => EmitBinary("ashr", left, right);

    public IrValue LShr(IrValue left, IrValue right)
        => EmitBinary("lshr", left, right);

    public IrValue Neg(IrValue right)
    {
        string temporaryName = GetNextTemporaryName();
        Emit($"{temporaryName} = sub {right.IrType} 0, {right.Operand}");
        return new IrValue(right.IrType, temporaryName);
    }

    public IrValue Not(IrValue right)
    {
        string temporaryName = GetNextTemporaryName();
        Emit($"{temporaryName} = xor {right.IrType} {right.Operand}, -1");
        return new IrValue(right.IrType, temporaryName);
    }

    public IrValue FNeg(IrValue right)
    {
        string temporaryName = GetNextTemporaryName();
        Emit($"{temporaryName} = fneg {right.IrType} {right.Operand}");
        return new IrValue(right.IrType, temporaryName);
    }

    IrValue EmitComparison(string opcode, string predicate, IrValue left, IrValue right)
    {
        if (left.IrType != right.IrType)
            throw new TypeMismatchException($"Types must match, but '{left.IrType}' and '{right.IrType}' don't.");

        string temporaryName = GetNextTemporaryName();
        Emit($"{temporaryName} = {opcode} {predicate} {left.IrType} {left.Operand}, {right.Operand}");

        return new IrValue(IrType.Bool, temporaryName);
    }

    public IrValue ICmp(ICmpPredicate predicate, IrValue left, IrValue right)
        => EmitComparison("icmp", predicate.ToString(), left, right);

    public IrValue FCmp(FCmpPredicate predicate, IrValue left, IrValue right)
        => EmitComparison("fcmp", predicate.ToString(), left, right);

    public IrValue EmitCast(CastOperation opcode, IrValue source, IrType targetType)
    {
        string temporaryName = GetNextTemporaryName();
        Emit($"{temporaryName} = {opcode} {source.IrType} {source.Operand} to {targetType}");
        return new IrValue(targetType, temporaryName);
    }

    public IrValue Alloca(IrType type)
    {
        string temporaryName = GetNextTemporaryName();
        _entryAllocations
            .Append(' ', _indentSize)
            .AppendLine($"{temporaryName} = alloca {type}");
        return new IrValue(IrType.Pointer, temporaryName);
    }

    public IrValue Load(IrType type, IrValue address)
    {
        string temporaryName = GetNextTemporaryName();
        Emit($"{temporaryName} = load {type}, ptr {address.Operand}");
        return new IrValue(type, temporaryName);
    }

    public void Store(IrValue address, IrValue value)
    {
        Emit($"store {value.IrType} {value.Operand}, ptr {address.Operand}");
    }

    public IrFunction BeginFunction(string name, bool IsVariadic, IrType returnType, params IrType[] parameterTypes)
    {
        IsBlockTerminated = false;

        name = "@" + name;

        var stringParameterTypes = new List<string>();
        var parameters = new List<IrValue>();

        for (int i = 0; i < parameterTypes.Length; i++)
        {
            var type = parameterTypes[i];
            string parameterName = $"%p{i.ToString(CultureInfo.InvariantCulture)}";
            stringParameterTypes.Add($"{type} {parameterName}");
            parameters.Add(new IrValue(type, parameterName));
        }

        if (IsVariadic)
            stringParameterTypes.Add("...");

        var stringParameterTypesJoined = string.Join(", ", stringParameterTypes);

        Emit($"define {returnType} {name}({stringParameterTypesJoined}) {{");
        Emit("entry:");

        _indentLevel++;

        _entryAllocationIndex = _functionBuffer.Length;
        _entryAllocations.Clear();

        return new IrFunction(name, returnType, parameters.ToArray(), IsVariadic);
    }

    public void Return(IrValue value)
    {
        IsBlockTerminated = true;
        Emit($"ret {value.IrType} {value.Operand}");
        _indentLevel--;
    }

    public void ReturnVoid()
    {
        IsBlockTerminated = true;
        Emit($"ret void");
        _indentLevel--;
    }

    public void EndFunction()
    {
        _functionBuffer.Insert(_entryAllocationIndex, _entryAllocations.ToString());
        _entryAllocations.Clear();
        if (_indentLevel != 0)
            _indentLevel--;
        Emit("}");
    }

    public void WriteToFile(string path)
    {
        File.WriteAllText(path, _generated.ToString());
    }

    public IrLabel CreateLabel()
        => new IrLabel(GetNextLabelName());

    public void BeginBlock(IrLabel label)
    {
        IsBlockTerminated = false;
        Emit($"{label}:");
        _indentLevel++;
    }

    public void Branch(IrLabel label)
    {
        IsBlockTerminated = true;
        Emit($"br label %{label}");
        _indentLevel--;
    }

    public void ConditionBranch(IrValue condition, IrLabel trueLabel, IrLabel falseLabel)
    {
        IsBlockTerminated = true;
        Emit($"br i1 {condition.Operand}, label %{trueLabel}, label %{falseLabel}");
        _indentLevel--;
    }

    public IrValue Call(IrFunction function, params IrValue[] arguments)
    {
        string joinedStringArguments = JoinCallArguments(arguments);
        string temporaryName = GetNextTemporaryName();
        string vaSig = GetVariadicSigniture(function.Parameters, function.IsVariadic);
        Emit($"{temporaryName} = call {function.ReturnType}{vaSig}{function.Name}({joinedStringArguments})");
        return new IrValue(function.ReturnType, temporaryName);
    }

    public void CallVoid(IrFunction function, params IrValue[] arguments)
    {
        string joinedStringArguments = JoinCallArguments(arguments);
        string vaSig = GetVariadicSigniture(function.Parameters, function.IsVariadic);
        Emit($"call void{vaSig}{function.Name}({joinedStringArguments})");
    }

    string GetVariadicSigniture(IrValue[] parameters, bool isVariadic)
    {
        if (!isVariadic)
            return " ";
        string joined = string.Join(", ", parameters.Select(x => x.IrType));
        joined += ", ...";
        return $"({joined})";
    }

    public IrValue Call(IrValue target, IrValue[] parameters, IrType returnType, bool isVariadic, params IrValue[] arguments)
    {
        string joinedStringArguments = JoinCallArguments(arguments);
        string temporaryName = GetNextTemporaryName();
        string vaSig = GetVariadicSigniture(parameters, isVariadic);
        Emit($"{temporaryName} = call {returnType}{vaSig}{target.Operand}({joinedStringArguments})");
        return new IrValue(returnType, temporaryName);
    }

    public void CallVoid(IrValue target, IrValue[] parameters, bool isVariadic, params IrValue[] arguments)
    {
        string joinedStringArguments = JoinCallArguments(arguments);
        string vaSig = GetVariadicSigniture(parameters, isVariadic);
        Emit($"call void{vaSig}{target.Operand}({joinedStringArguments})");
    }

    string JoinCallArguments(IrValue[] arguments)
    {
        var stringArguments = arguments
            .Select(argument => $"{argument.IrType} {argument.Operand}")
            .ToList();
        string joinedStringArguments = string.Join(", ", stringArguments);
        return joinedStringArguments;
    }

    public void EmitWindowsX64TargetTriple()
    {
        Emit("target triple = \"x86_64-w64-windows-gnu\"", _globalBuffer);
    }

    public IrFunction DeclareExtern(string name, bool IsVariadic, IrType returnType, params IrType[] parameterTypes)
    {
        name = "@" + name;
        var parameters = parameterTypes
            .Select(parameter => new IrValue(parameter, ""))
            .ToArray();
        string variadic = IsVariadic ? "..." : "";
        if (parameters.Length > 0 && IsVariadic)
            variadic = ", " + variadic;
        string joinedParameters = string.Join(", ", parameterTypes);
        Emit($"declare {returnType} {name}({joinedParameters}{variadic})", _globalBuffer);
        return new IrFunction(name, returnType, parameters, IsVariadic);
    }

    public IrValue EmitString(string value)
    {
        string name = GetNextStringName();

        byte[] bytes = Encoding.UTF8.GetBytes(value);
        StringBuilder escaped = new();

        foreach (byte b in bytes)
        {
            if (b >= 32 && b <= 126 && b != '"' && b != '\\')
                escaped.Append((char)b);
            else
                escaped.Append($"\\{b:X2}");
        }

        escaped.Append("\\00");

        Emit($"{name} = private constant [{bytes.Length + 1} x i8] c\"{escaped}\"", _globalBuffer);

        return new IrValue(IrType.Pointer, name);
    }

    public IrValue ElementAddress(IrType elementType, IrValue pointer, IrValue index)
    {
        string temporary = GetNextTemporaryName();
        Emit($"{temporary} = getelementptr {elementType}, ptr {pointer.Operand}, {index.IrType} {index.Operand}");
        return new IrValue(IrType.Pointer, temporary);
    }

    public IrValue SizeOf(IrType irType)
    {
        var address = ElementAddress(irType, ConstNull(), ConstInt64(1));
        return EmitCast(CastOperations.PointerToInt, address, IrType.Int64);
    }

    public IrType DefineStruct(string name, params IrType[] fieldTypes)
    {
        var fields = string.Join(", ", fieldTypes);
        Emit($"{name} = type {{ {fields} }}", _globalBuffer);
        return new IrType(name);
    }

    public IrValue FieldAddress(IrType elementType, IrValue pointer, int fieldIndex)
    {
        string temporary = GetNextTemporaryName();
        Emit($"{temporary} = getelementptr {elementType}, ptr {pointer.Operand}, i32 0, i32 {fieldIndex}");
        return new IrValue(IrType.Pointer, temporary);
    }

    public IrValue VaStart()
    {
        var list = Alloca(IrType.Pointer);
        CallVoid(_vaStart, list);
        return list;
    }

    public void VaEnd(IrValue list)
    {
        CallVoid(_vaEnd, list);
    }

    public IrValue VaArg(IrValue list, IrType type)
    {
        var current = Load(IrType.Pointer, list);
        var next = ElementAddress(IrType.Int8, current, ConstInt64(8));
        Store(list, next);
        return Load(type, current);
    }

    public IrValue InsertValue(IrValue aggregate, IrValue value, int index)
    {
        var temp = GetNextTemporaryName();
        Emit($"{temp} = insertvalue {aggregate.IrType} {aggregate.Operand}, {value.IrType} {value.Operand}, {index}");
        return new IrValue(aggregate.IrType, temp);
    }

    public IrValue DeclareGlobal(string name, IrType type, Initializer initializer, bool isConstant = false, bool isInternal = false)
    {
        name = $"@{name}";
        string internalString = isInternal ? "internal " : "";
        string globalString = isConstant ? "constant" : "global";
        Emit($"{name} = {internalString}{globalString} {type} {initializer}", _globalBuffer);
        return new IrValue(IrType.Pointer, name);
    }

    public IrValue ExtrctValue(IrValue aggregate, IrType type, int index)
    {
        var temp = GetNextTemporaryName();
        Emit($"{temp} = extractvalue {aggregate.IrType} {aggregate.Operand}, {index}");
        return new IrValue(type, temp);
    }

    public IrValue Const(IrType type, string operand)
        => new(type, operand);

    public IrValue ConstInt8(sbyte value)
        => new(IrType.Int8, value.ToString(CultureInfo.InvariantCulture));

    public IrValue ConstUint8(byte value)
       => new(IrType.Int8, value.ToString(CultureInfo.InvariantCulture));

    public IrValue ConstInt16(short value)
        => new(IrType.Int16, value.ToString(CultureInfo.InvariantCulture));

    public IrValue ConstUint16(ushort value)
       => new(IrType.Int16, value.ToString(CultureInfo.InvariantCulture));

    public IrValue ConstInt32(int value)
        => new(IrType.Int32, value.ToString(CultureInfo.InvariantCulture));

    public IrValue ConstUint32(uint value)
       => new(IrType.Int32, value.ToString(CultureInfo.InvariantCulture));

    public IrValue ConstInt64(long value)
        => new(IrType.Int64, value.ToString(CultureInfo.InvariantCulture));

    public IrValue ConstUint64(ulong value)
       => new(IrType.Int64, value.ToString(CultureInfo.InvariantCulture));

    public IrValue ConstFloat32(float value)
        => new(IrType.Float32, $"0x{BitConverter.DoubleToInt64Bits((double)value):X16}");

    public IrValue ConstFloat64(double value)
        => new(IrType.Float64, $"0x{BitConverter.DoubleToInt64Bits(value):X16}");

    public IrValue ConstBool(bool value)
        => new(IrType.Bool, value ? "true" : "false");

    public IrValue ConstNull()
        => new(IrType.Pointer, "null");
}

class TypeMismatchException : Exception
{
    public TypeMismatchException()
    {
    }

    public TypeMismatchException(string? message) : base(message)
    {
    }

    public TypeMismatchException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}