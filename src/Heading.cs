using System;
using UnityEngine;

namespace FlightCompass
{
    internal static class Heading
    {
        // below this horizontal length (~3 deg from vertical) the main direction is useless for a heading
        private const double minHorizontalSqr = 0.0025;

        /// <summary>
        /// Calculates the compass heading in degrees (0 = north, 90 = east) at the position of the vessel.
        /// </summary>
        /// <param name="vessel">the active vessel</param>
        /// <param name="cameraMode">true: direction of the camera, false: direction of the vessel (same as the navball)</param>
        internal static bool TryGet(Vessel vessel, bool cameraMode, out double heading)
        {
            heading = 0;
            CelestialBody body = vessel.mainBody;
            if (body == null)
            {
                return false;
            }

            Vector3d position = vessel.CoMD;
            Vector3d up = (position - body.position).normalized;
            Vector3d northPole = body.position + (Vector3d)body.transform.up * body.Radius;
            Vector3d north = Vector3d.Exclude(up, northPole - position);
            if (north.sqrMagnitude < 1e-6)
            {
                // standing exactly on a pole
                return false;
            }
            north = north.normalized;
            Vector3d east = Vector3d.Cross(up, north);

            Vector3 forward;
            Vector3 fallback;
            if (!GetDirections(vessel, cameraMode, out forward, out fallback))
            {
                return false;
            }

            Vector3d direction = Vector3d.Exclude(up, forward);
            if (direction.sqrMagnitude < minHorizontalSqr)
            {
                // pointing (almost) straight up or down: use the "top" of the vessel / screen instead
                direction = Vector3d.Exclude(up, fallback);
                if (direction.sqrMagnitude < 1e-8)
                {
                    return false;
                }
            }

            heading = Math.Atan2(Vector3d.Dot(direction, east), Vector3d.Dot(direction, north)) * (180.0 / Math.PI);
            if (heading < 0)
            {
                heading += 360.0;
            }
            return true;
        }

        private static bool GetDirections(Vessel vessel, bool cameraMode, out Vector3 forward, out Vector3 fallback)
        {
            forward = Vector3.zero;
            fallback = Vector3.zero;

            if (!cameraMode)
            {
                // same reference the navball uses: up = nose, -forward = top of the cockpit
                Transform reference = vessel.ReferenceTransform;
                if (reference == null)
                {
                    return false;
                }
                forward = reference.up;
                fallback = -reference.forward;
                return true;
            }

            // IVA: the internal camera lives in its own coordinate space
            if (CameraManager.Instance != null && InternalCamera.Instance != null &&
                (CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.IVA ||
                 CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.Internal))
            {
                Quaternion rotation = InternalSpace.InternalToWorld(InternalCamera.Instance.transform.rotation);
                forward = rotation * Vector3.forward;
                fallback = rotation * Vector3.up;
                return true;
            }

            FlightCamera flightCamera = FlightCamera.fetch;
            if (flightCamera == null || flightCamera.mainCamera == null)
            {
                return false;
            }
            Transform cameraTransform = flightCamera.mainCamera.transform;
            forward = cameraTransform.forward;
            fallback = cameraTransform.up;
            return true;
        }
    }
}
