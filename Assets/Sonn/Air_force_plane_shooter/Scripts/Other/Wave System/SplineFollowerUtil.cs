using Dreamteck.Splines;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    /// <summary>
    /// Cấu hình SplineFollower dùng chung cho EnemySplineFollower và FormationAnchorFollower.
    /// </summary>
    public static class SplineFollowerUtil
    {
        public static void Configure(
            SplineFollower follower,
            SplineComputer spline,
            float speed,
            SplineFollower.Wrap wrapMode,
            bool applyDirectionRotation)
        {
            follower.spline = spline;
            follower.followSpeed = speed;
            follower.wrapMode = wrapMode;
            follower.followMode = SplineFollower.FollowMode.Uniform;
            follower.applyDirectionRotation = applyDirectionRotation;
            follower.autoStartPosition = false;

            // Dreamteck mặc định bật motion.applyRotation = true; phải tắt để không tự xoay theo tiếp tuyến (gây xoay Y = 180).
            var motion = follower.motion;
            motion.applyRotation = applyDirectionRotation;
            motion.applyRotationX = applyDirectionRotation;
            motion.applyRotationY = applyDirectionRotation;
            motion.applyRotationZ = applyDirectionRotation;
            motion.applyRotation2D = applyDirectionRotation;

            if (!applyDirectionRotation)
            {
                follower.transform.rotation = Quaternion.identity;
            }
        }
    }
}
