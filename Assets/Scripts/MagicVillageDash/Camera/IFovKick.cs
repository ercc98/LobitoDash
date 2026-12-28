namespace MagicVillageDash.Cameras
{
    /// <summary>A short push of the field of view that always eases back to where the run has it.</summary>
    public interface IFovKick
    {
        /// <summary>Positive widens. A new kick replaces the current one: they never add up.</summary>
        void Kick(float degrees, float seconds);
    }
}
