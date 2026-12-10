using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.VFX;

public sealed class SkillVFXDemo : MonoBehaviour
{
    [Header("Omega Blast")]
    [FormerlySerializedAs("castPoint")]
    [SerializeField] private Transform omegaCastPoint;
    [FormerlySerializedAs("targetPoint")]
    [SerializeField] private Transform omegaTargetPoint;
    [SerializeField] private VFXWrapper omegaStanceBreakPrefab;
    [SerializeField] private VisualEffect omegaBeamPrefab;
    [SerializeField] private VisualEffect omegaBeamImpactPrefab;

    [Header("Bouncing Jolt")]
    [SerializeField] private Transform joltCastPoint;
    [SerializeField] private Transform joltTargetPoint;
    [SerializeField] private Transform bounceTargetPoint;
    [SerializeField] private Transform finalBounceTargetPoint;
    [SerializeField] private GameObject lightningBallPrefab;

    [Header("The Missile")]
    [SerializeField] private Transform missileCastPoint;
    [SerializeField] private Transform missileLandingPoint;
    [SerializeField] private GameObject missilePrefab;
    [SerializeField] private GameObject missileExplosionPrefab;

    [Header("Cleave")]
    [SerializeField] private Transform cleaveCastPoint;
    [SerializeField] private Transform cleaveTargetPoint;
    [SerializeField] private VisualEffect cleaveSlashPrefab;
    [SerializeField, Min(1)] private int cleaveRange = 3;

    [Header("Sparkling Firework")]
    [SerializeField] private Transform fireworkCastPoint;
    [SerializeField] private Transform fireworkTargetPoint;
    [SerializeField] private GameObject fireworkProjectilePrefab;
    [SerializeField] private GameObject fireworkExplosionPrefab;

    [Header("Hit Effects")]
    [FormerlySerializedAs("cleaveHitPrefab")]
    [SerializeField] private GameObject weaponHitPrefab;

    public IEnumerator PlayOmegaBlast()
    {
        yield return new WaitForSeconds(0.2f);

        Vector3 start = omegaCastPoint.position;
        VFXWrapper stanceBreak = Instantiate(omegaStanceBreakPrefab, start, Quaternion.identity, transform);
        stanceBreak.Play();
        Destroy(stanceBreak.gameObject, 3f);

        yield return new WaitForSecondsRealtime(0.65f);

        Vector3 target = omegaTargetPoint.position;
        Vector3 beamDirection = target - start;
        VisualEffect beam = Instantiate(omegaBeamPrefab, start, Quaternion.LookRotation(beamDirection), transform);
        // The two-unit mesh is further scaled by the graph's particle size of 2.
        beam.SetFloat("Length", beamDirection.magnitude * 0.25f);

        yield return new WaitForSecondsRealtime(0.1f);

        VisualEffect impact = Instantiate(omegaBeamImpactPrefab, target, Quaternion.identity, transform);
        impact.Play();
    }

    public IEnumerator PlayBouncingJolt()
    {
        yield return new WaitForSeconds(0.25f);

        Vector3 start = joltCastPoint.position;
        Vector3 firstTarget = joltTargetPoint.position;
        GameObject ball = Instantiate(lightningBallPrefab, start, Quaternion.identity, transform);
        yield return TravelJoltArc(ball.transform, start, firstTarget);
        Instantiate(weaponHitPrefab, firstTarget, Quaternion.identity, transform);

        Vector3 secondTarget = bounceTargetPoint.position;
        yield return TravelJoltArc(ball.transform, firstTarget, secondTarget);
        Instantiate(weaponHitPrefab, secondTarget, Quaternion.identity, transform);

        Vector3 thirdTarget = finalBounceTargetPoint.position;
        yield return TravelJoltArc(ball.transform, secondTarget, thirdTarget);
        Instantiate(weaponHitPrefab, thirdTarget, Quaternion.identity, transform);
        Destroy(ball);
    }

    private static IEnumerator TravelJoltArc(Transform ball, Vector3 start, Vector3 end)
    {
        const float speed = 16f;
        Vector3 chord = end - start;
        float distance = chord.magnitude;
        if (distance < 0.001f)
        {
            ball.position = end;
            yield break;
        }

        Vector3 along = chord / distance;
        Vector3 up = Vector3.ProjectOnPlane(Vector3.up, along).normalized;
        if (up.sqrMagnitude < 0.001f)
            up = Vector3.forward;

        float radius = distance * 0.5f;
        Vector3 center = (start + end) * 0.5f;
        float duration = Mathf.Max(0.2f, Mathf.PI * radius / speed);

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float angle = Mathf.PI * elapsed / duration;
            ball.position = center - along * (radius * Mathf.Cos(angle)) + up * (radius * Mathf.Sin(angle));
            yield return null;
        }

        ball.position = end;
    }

    public IEnumerator PlayTheMissile()
    {
        yield return new WaitForSeconds(0.65f);

        const float arcHeight = 8f;
        const float flightDuration = 1f;
        Vector3 start = missileCastPoint.position;
        Vector3 end = missileLandingPoint.position;
        Vector3 gravity = Vector3.down * (8f * arcHeight / (flightDuration * flightDuration));
        Vector3 initialVelocity = (end - start) / flightDuration - 0.5f * gravity * flightDuration;
        GameObject missile = Instantiate(missilePrefab, start, Quaternion.identity, transform);
        Transform missileTransform = missile.transform;

        for (float elapsed = 0f; elapsed < flightDuration; elapsed += Time.deltaTime)
        {
            missileTransform.position = start + initialVelocity * elapsed + 0.5f * gravity * elapsed * elapsed;
            missileTransform.up = initialVelocity + gravity * elapsed;
            yield return null;
        }

        Destroy(missile);
        Instantiate(missileExplosionPrefab, end, Quaternion.identity, transform);
    }

    public IEnumerator PlayCleave()
    {
        yield return new WaitForSeconds(0.75f);

        Vector3 start = cleaveCastPoint.position;
        Vector3 target = cleaveTargetPoint.position;
        Vector3 direction = Vector3.ProjectOnPlane(target - start, Vector3.up);
        VisualEffect slash = Instantiate(cleaveSlashPrefab, start, Quaternion.LookRotation(direction), transform);
        slash.transform.localScale = Vector3.one * cleaveRange;
        slash.Play();
        Destroy(slash.gameObject, 2f);

        yield return new WaitForSeconds(0.15f);

        Instantiate(weaponHitPrefab, target, Quaternion.identity, transform);
    }

    public IEnumerator PlaySparklingFirework()
    {
        yield return new WaitForSeconds(0.3f);

        Vector3 target = fireworkTargetPoint.position;
        yield return TravelFirework(fireworkCastPoint.position, target);

        yield return new WaitForSeconds(0.2f);

        Instantiate(fireworkExplosionPrefab, target, Quaternion.identity, transform);
    }

    private IEnumerator TravelFirework(Vector3 start, Vector3 end)
    {
        const float initialSpeed = 4f;
        const float acceleration = 20f;
        const float spiralRadius = 0.75f;
        const float spiralTurns = 2.5f;

        Vector3 displacement = end - start;
        float distance = displacement.magnitude;
        if (distance < 0.001f)
            yield break;

        Vector3 direction = displacement / distance;
        Vector3 spiralRight = Vector3.Cross(direction, Vector3.up);
        if (spiralRight.sqrMagnitude < 0.001f)
            spiralRight = Vector3.Cross(direction, Vector3.right);

        spiralRight.Normalize();
        Vector3 spiralUp = Vector3.Cross(direction, spiralRight);
        GameObject projectile = Instantiate(fireworkProjectilePrefab, start, Quaternion.LookRotation(direction), transform);
        Transform projectileTransform = projectile.transform;

        float speed = initialSpeed;
        float traveled = 0f;
        while (traveled < distance)
        {
            speed += acceleration * Time.deltaTime;
            traveled = Mathf.Min(traveled + speed * Time.deltaTime, distance);
            float progress = traveled / distance;
            float angle = progress * spiralTurns * 2f * Mathf.PI;
            float radius = spiralRadius * Mathf.Sin(progress * Mathf.PI);
            Vector3 spiralOffset = radius * (spiralRight * Mathf.Cos(angle) + spiralUp * Mathf.Sin(angle));
            Vector3 position = Vector3.Lerp(start, end, progress) + spiralOffset;
            Vector3 movement = position - projectileTransform.position;
            projectileTransform.position = position;
            if (movement.sqrMagnitude > 0.0001f)
                projectileTransform.forward = movement.normalized;

            yield return null;
        }

        projectile.GetComponentInChildren<MeshRenderer>().enabled = false;
        Instantiate(weaponHitPrefab, end, Quaternion.identity, transform);
        var emission = projectile.GetComponentInChildren<ParticleSystem>().emission;
        emission.rateOverTime = 0 ;

        //Destroy(projectile);
    }
}
