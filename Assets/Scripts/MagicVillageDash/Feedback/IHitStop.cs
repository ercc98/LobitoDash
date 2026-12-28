namespace MagicVillageDash.Feedback
{
    /// <summary>A short slow motion that gives weight to a hit.</summary>
    public interface IHitStop
    {
        /// <summary>Runs the game at this scale for these real seconds. Does nothing unless the game runs at full speed.</summary>
        void Play(float scale, float seconds);
    }
}
