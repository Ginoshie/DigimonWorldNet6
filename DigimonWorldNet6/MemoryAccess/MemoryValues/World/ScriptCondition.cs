namespace MemoryAccess.MemoryValues.World;

/// <summary>A part of an "if" in a script: something to check, or a jump that depends on the checks before it.</summary>
public readonly record struct ScriptCondition(byte Type, int Argument)
{
    private const int TRIGGER = 0x00;
    private const int VARIABLE = 0x08;
    private const int JUMP_WHEN_TRUE = 0x10;
    private const int JUMP_WHEN_FALSE = 0x18;
    private const int OTHER = 0x20;

    private int Kind => Type & 0x38;

    private int Comparison => Type & 7;

    public int Length => Kind != OTHER
        ? 4
        : Comparison switch
        {
            2 or 3 => 4, // A technique or a condition of the partner
            5 => 8, // Money
            _ => 6 // A stat, a card or an item
        };

    public bool IsJump => Kind is JUMP_WHEN_TRUE or JUMP_WHEN_FALSE;

    public bool JumpsWhen => Kind == JUMP_WHEN_TRUE;

    public bool IsTrigger => Kind == TRIGGER;

    public bool ChecksVariable => Kind == VARIABLE;

    public byte Variable => (byte)Argument;

    /// <returns>Null when it is not about a trigger or a variable.</returns>
    public bool? IsMet(Func<int, bool> isTriggerSet, Func<byte, byte> readVariable) => Kind switch
    {
        TRIGGER => isTriggerSet(Argument) == (Comparison == 0),
        VARIABLE => Compare(readVariable(Variable), Argument >> 8),
        _ => null
    };

    public bool Combine(bool result, bool isMet) => (Type & 0xC0) switch
    {
        0x00 => isMet,
        0x40 => result || isMet,
        _ => result && isMet
    };

    private bool Compare(int left, int right) => Comparison switch
    {
        0 => left == right,
        1 => left != right,
        2 => left >= right,
        3 => left <= right,
        4 => left > right,
        5 => left < right,
        _ => false
    };
}