using UnityEngine;

namespace AirStrafing;

/// <summary>Source-style AirAccelerate (meters).</summary>
internal static class SourcePhysics
{
	internal static Vector3 AirAccelerate(Vector3 velocity, Vector3 wishDir, float wishSpeed, float accel, float airCap, float deltaTime)
	{
		if (wishDir.sqrMagnitude < 1e-8f)
		{
			return Vector3.zero;
		}

		wishDir = wishDir.normalized;
		float wishSpd = Mathf.Min(wishSpeed, airCap);
		float currentSpeed = Vector3.Dot(velocity, wishDir);
		float addSpeed = wishSpd - currentSpeed;
		if (addSpeed <= 0f)
		{
			return Vector3.zero;
		}

		float accelSpeed = accel * wishSpeed * deltaTime;
		if (accelSpeed > addSpeed)
		{
			accelSpeed = addSpeed;
		}

		return wishDir * accelSpeed;
	}

	internal static bool NearlyZero(Vector2 v, float eps = 1e-6f) => v.sqrMagnitude < eps * eps;
}
