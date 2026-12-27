namespace Volumetra.Models.Ifc;

internal struct StepGrammar()
{
    private enum Inside
    {
        Statement,
        Text,
        Comment,
    }

    private Inside _inside;
    private byte _previous;
    private int _depth;

    public int Line { get; private set; } = 1;

    public readonly bool InsideStatement => _depth != 0 || _inside != Inside.Statement;

    public bool Accept(ReadOnlySpan<byte> bytes)
    {
        foreach (var current in bytes)
        {
            if (current == '\n')
            {
                Line++;
            }

            if (!Accept(current))
            {
                return false;
            }
        }

        return true;
    }

    private bool Accept(byte current)
    {
        var previous = _previous;
        _previous = current;
        switch (_inside)
        {
            case Inside.Text:
                if (current == '\'')
                {
                    _inside = Inside.Statement;
                }

                return true;
            case Inside.Comment:
                if (current == '/' && previous == '*')
                {
                    _inside = Inside.Statement;
                }

                return true;
            default:
                return AcceptInStatement(current, previous);
        }
    }

    private bool AcceptInStatement(byte current, byte previous)
    {
        switch (current)
        {
            case (byte)'\'':
                _inside = Inside.Text;
                return true;
            case (byte)'*' when previous == '/':
                _inside = Inside.Comment;
                _previous = 0;
                return true;
            case (byte)'(':
                _depth++;
                return true;
            case (byte)')':
                return --_depth >= 0;
            case (byte)';':
                return _depth == 0;
            default:
                return true;
        }
    }
}
