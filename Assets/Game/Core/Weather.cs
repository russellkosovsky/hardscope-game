using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Weather as other modules need to know it. The effects module raises Thunder at each lightning flash; the audio module plays it.</summary>
    public static class Weather
    {
        /// <summary>Lightning struck; the number is how many seconds later its thunder is heard. Small = close.</summary>
        public static event Action<float> Thunder;
        public static void RaiseThunder(float delay) => Thunder?.Invoke(delay);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Thunder = null;
    }
}
