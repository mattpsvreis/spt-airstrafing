using UnityEngine;

namespace SourceMovement;

/// <summary>
/// Fragsurf / Source-style movement helpers (meters, not hammer units).
/// Ported from Olezen/UnitySourceMovement SurfPhysics.
/// </summary>
internal static class SourcePhysics
{
	internal const float StopSpeed = 0.3f;

	internal static void Friction(ref Vector2 velocity, float stopSpeed, float friction, float deltaTime)
	{
		float speed = velocity.magnitude;
		if (speed < 0.0001905f)
		{
			velocity = Vector2.zero;
			return;
		}

		float control = speed < stopSpeed ? stopSpeed : speed;
		float drop = control * friction * deltaTime;
		float newSpeed = speed - drop;
		if (newSpeed < 0f)
		{
			newSpeed = 0f;
		}

		newSpeed /= speed;
		velocity *= newSpeed;
	}

	internal static void Friction(ref Vector3 velocity, float stopSpeed, float friction, float deltaTime)
	{
		Vector2 flat = new Vector2(velocity.x, velocity.z);
		Friction(ref flat, stopSpeed, friction, deltaTime);
		velocity.x = flat.x;
		velocity.z = flat.y;
	}

	internal static Vector2 Accelerate(Vector2 currentVelocity, Vector2 wishDir, float wishSpeed, float accel, float deltaTime, float surfaceFriction = 1f)
	{
		if (wishDir.sqrMagnitude < 1e-8f || wishSpeed <= 0f)
		{
			return Vector2.zero;
		}

		wishDir = wishDir.normalized;
		float currentSpeed = Vector2.Dot(currentVelocity, wishDir);
		float addSpeed = wishSpeed - currentSpeed;
		if (addSpeed <= 0f)
		{
			return Vector2.zero;
		}

		float accelSpeed = accel * deltaTime * wishSpeed * surfaceFriction;
		if (accelSpeed > addSpeed)
		{
			accelSpeed = addSpeed;
		}

		return wishDir * accelSpeed;
	}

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

	internal static void ClampHorizontal(ref Vector3 velocity, float maxSpeed)
	{
		Vector2 flat = new Vector2(velocity.x, velocity.z);
		if (flat.magnitude > maxSpeed && maxSpeed > 0f)
		{
			flat = flat.normalized * maxSpeed;
			velocity.x = flat.x;
			velocity.z = flat.y;
		}
	}

	internal static void ClampHorizontal(ref Vector2 velocity, float maxSpeed)
	{
		if (velocity.magnitude > maxSpeed && maxSpeed > 0f)
		{
			velocity = velocity.normalized * maxSpeed;
		}
	}

	internal static bool NearlyZero(Vector2 v, float eps = 1e-6f) => v.sqrMagnitude < eps * eps;

	internal static bool NearlyZero(Vector3 v, float eps = 1e-6f) => v.sqrMagnitude < eps * eps;
}

