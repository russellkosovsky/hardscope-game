using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A bottle for the player's right hand: taken by the neck where it stands, opened with the thumb, emptied in a hurry, thrown away. The hand (Player/DrinkPose.cs) says when; the bottle knows what it looks like and sounds like.
    /// Its origin is where the palm closes round the neck, +Y points to the mouth. It belongs to the player from PlayDrink on.
    /// </summary>
    public abstract class Drink : MonoBehaviour
    {
        /// <summary>Seconds after paying. Hand, machine, sounds and the effect of the drink all go by these. From Empty on a player in a hurry gets the gun back at once (trigger, sights or knife).</summary>
        public const float Given = 0.05f, Taken = 0.4f, Opened = 0.74f, Empty = 1.4f, Thrown = 1.54f, Length = 1.68f;
        public static readonly float[] Gulps = { 0.99f, 1.13f, 1.27f };

        /// <summary>From the palm to the lip, in metres.</summary>
        public abstract float Lip { get; }
        /// <summary>The neck of the one that stands ready in the machine, in the world. False: the player paid from too far away or from the side, and the hand simply comes up with the bottle.</summary>
        public abstract bool Stands(out Vector3 neck, out Vector3 up);
        /// <summary>The fingers have closed: from now on it is this one, in the hand.</summary>
        public abstract void Take();
        /// <summary>The thumb flicks the cap off.</summary>
        public abstract void Open();
        public abstract void Gulp(int number);
        /// <summary>1 full, 0 empty. Every picture while it is in the hand.</summary>
        public abstract void Left(float share);
        /// <summary>The hand lets go. From here it flies by itself.</summary>
        public abstract void Throw(Vector3 velocity);

        /// <summary>From a place in the hands' picture to the place in the world that looks the same: hands and world have lenses of their own.</summary>
        public System.Func<Vector3, Vector3> ToWorld = p => p;
    }
}
