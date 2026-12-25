namespace Hardscope
{
    /// <summary>What a minimap gives away. One rule for the map on the screen and for the bots: a shot leaves a dot on the other side's map unless the gun is quiet, a recon sweep shows everybody, quiet or not.</summary>
    public static class Radar
    {
        /// <summary>Metres from whoever reads the map to its rim.</summary>
        public const float Reach = 30f;
        public static bool LeavesDot(in ShotEvent e) => e.Shooter && (e.Flags & ShotFlags.Suppressed) == 0;
    }
}
