using System;
using System.Collections.Generic;
using System.Text;

public record struct Position(int Line, int Column, string Source)
{
    public static readonly Position Protocal = new(1, 1, "<protocal>");

    public override string ToString()
    {
        return $"{Line}:{Column}:{Source}";
    }
}

public interface IPosition
{
    Position Position { get; }
}

class Error : Exception
{
    public static List<Error> ErrorReports = [];

    public Position? Position { get; }

    public Error(string message, Position? position) : base(message)
    {
        Position = position;
    }

    public Error(string message, IPosition position) : base(message)
    {
        Position = position.Position;
    }

    public Error(string message) : base(message)
    {
        Position = null;
    }

    public void Print()
    {
        if (Position != null)
            Console.Error.WriteLine($"Error: {Position.Value}: {Message}");
        else
            Console.Error.WriteLine($"Error: {Message}");
    }
}