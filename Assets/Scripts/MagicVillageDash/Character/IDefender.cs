namespace MagicVillageDash.Character
{
    /// <summary>
    /// A character that can brace to hold its lane against an intruder. While defending,
    /// a lane-swap reaction repels the intruder instead of displacing this character.
    /// </summary>
    public interface IDefender
    {
        bool IsDefending { get; }
    }
}
