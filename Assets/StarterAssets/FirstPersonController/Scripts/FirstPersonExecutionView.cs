using UnityEngine;

namespace StarterAssets
{
    // The view during a finishing strike (CombatController.GuideView): a soft guide toward the execution point and a
    // slight dip as the body's weight is committed. Always additive to the player's own look, never a lock: the mouse
    // keeps working the whole time, and nothing rolls the horizon.
    public partial class FirstPersonController
    {
        public float ViewPitch=>_cinemachineTargetPitch;
        public void NudgeView(float yaw,float pitch)
        {
            if(!CinemachineCameraTarget)return;
            if(pitch!=0)
            {
                _cinemachineTargetPitch=ClampAngle(_cinemachineTargetPitch+pitch,BottomClamp,TopClamp);
                CinemachineCameraTarget.transform.localRotation=Quaternion.Euler(_cinemachineTargetPitch,0,0);
            }
            if(yaw!=0)transform.Rotate(Vector3.up*yaw);
        }
    }
}
