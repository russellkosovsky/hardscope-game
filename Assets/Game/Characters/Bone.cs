namespace Hardscope
{
    /// <summary>The skeleton every humanoid body shares, in hierarchy order. All bones have identity rotation in the reference pose.</summary>
    public enum Bone
    {
        Hips, Spine, Spine1, Spine2, Neck, Head, Jaw,
        L_Clavicle, L_UpperArm, L_Forearm, L_Hand, R_Clavicle, R_UpperArm, R_Forearm, R_Hand,
        L_Thigh, L_Calf, L_Foot, L_Toe, R_Thigh, R_Calf, R_Foot, R_Toe,
        L_Thumb1, L_Thumb2, L_Thumb3, L_Index1, L_Index2, L_Index3, L_Middle1, L_Middle2, L_Middle3, L_Ring1, L_Ring2, L_Ring3, L_Pinky1, L_Pinky2, L_Pinky3,
        R_Thumb1, R_Thumb2, R_Thumb3, R_Index1, R_Index2, R_Index3, R_Middle1, R_Middle2, R_Middle3, R_Ring1, R_Ring2, R_Ring3, R_Pinky1, R_Pinky2, R_Pinky3,
        Count
    }
}
