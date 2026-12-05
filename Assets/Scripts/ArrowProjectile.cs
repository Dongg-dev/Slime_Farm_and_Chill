using UnityEngine;

/// <summary>
/// Physical anime arrow projectile fired by PlayerBowCombat.
/// Uses swept SphereCast hit detection so high-speed full-draw arrows never tunnel through Slimes.
/// </summary>
public class ArrowProjectile : MonoBehaviour
{
    private Vector3 velocity;
    private float gravity;
    private float damage;
    private float knockback;
    private bool isFullCharge;
    private WeaponTrait weaponTrait;
    private Transform shooter;
    private PlayerStats shooterStats;
    private LayerMask hitMask;

    private bool hasHit = false;
    private float lifeTimer = 0f;
    private float maxFlightTime = 6f;
    private float stickDuration = 4.5f;
    private float stickTimer = 0f;

    private TrailRenderer trail;
    private Material runtimeTipMat;
    private Material runtimeShaftMat;
    private Material runtimeTrailMat;

    public static ArrowProjectile Spawn(
        Vector3 startPos,
        Vector3 launchVelocity,
        float arrowGravity,
        float finalDamage,
        float finalKnockback,
        bool fullCharge,
        WeaponTrait trait,
        Transform owner,
        PlayerStats ownerStats,
        LayerMask collisionMask)
    {
        GameObject go = new GameObject("AnimeArrowProjectile");
        go.transform.position = startPos;
        if (launchVelocity.sqrMagnitude > 0.001f)
            go.transform.rotation = Quaternion.LookRotation(launchVelocity.normalized, Vector3.up);

        ArrowProjectile arrow = go.AddComponent<ArrowProjectile>();
        arrow.Initialize(launchVelocity, arrowGravity, finalDamage, finalKnockback, fullCharge, trait, owner, ownerStats, collisionMask);
        return arrow;
    }

    private void Initialize(
        Vector3 launchVelocity,
        float arrowGravity,
        float finalDamage,
        float finalKnockback,
        bool fullCharge,
        WeaponTrait trait,
        Transform owner,
        PlayerStats ownerStats,
        LayerMask collisionMask)
    {
        velocity = launchVelocity;
        gravity = arrowGravity;
        damage = finalDamage;
        knockback = finalKnockback;
        isFullCharge = fullCharge;
        weaponTrait = trait;
        shooter = owner;
        shooterStats = ownerStats;
        hitMask = collisionMask;

        BuildVisual();
    }

    private void BuildVisual()
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");

        runtimeShaftMat = new Material(litShader);
        SetMatColor(runtimeShaftMat, new Color(0.54f, 0.34f, 0.16f, 1f), Color.black);

        Color tipGlow = isFullCharge
            ? new Color(1.0f, 0.85f, 0.22f, 1f)
            : new Color(0.42f, 0.94f, 1.0f, 1f);
        if (weaponTrait == WeaponTrait.FireStrike)
            tipGlow = new Color(1.0f, 0.42f, 0.12f, 1f);

        runtimeTipMat = new Material(litShader);
        SetMatColor(runtimeTipMat, Color.Lerp(Color.white, tipGlow, 0.55f), tipGlow * (isFullCharge ? 2.4f : 1.35f));

        // Shaft along +Z
        CreateChildPrimitive(PrimitiveType.Cylinder, "Shaft", new Vector3(0f, 0f, -0.10f), new Vector3(0.032f, 0.38f, 0.032f), new Vector3(90f, 0f, 0f), runtimeShaftMat);

        // Glowing arrowhead tip at +Z
        CreateChildPrimitive(PrimitiveType.Cube, "ArrowHead", new Vector3(0f, 0f, 0.32f), new Vector3(0.08f, 0.035f, 0.18f), new Vector3(0f, 0f, 45f), runtimeTipMat);

        // Anime fletching feathers at -Z tail
        CreateChildPrimitive(PrimitiveType.Cube, "FletchA", new Vector3(0f, 0f, -0.42f), new Vector3(0.14f, 0.015f, 0.16f), new Vector3(0f, 0f, 35f), runtimeTipMat);
        CreateChildPrimitive(PrimitiveType.Cube, "FletchB", new Vector3(0f, 0f, -0.42f), new Vector3(0.14f, 0.015f, 0.16f), new Vector3(0f, 0f, -35f), runtimeTipMat);

        // Crisp glowing wind trail
        trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = isFullCharge ? 0.24f : 0.15f;
        trail.startWidth = isFullCharge ? 0.11f : 0.065f;
        trail.endWidth = 0.005f;
        trail.minVertexDistance = 0.08f;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;

        runtimeTrailMat = new Material(unlitShader);
        if (runtimeTrailMat.HasProperty("_BaseColor")) runtimeTrailMat.SetColor("_BaseColor", tipGlow);
        if (runtimeTrailMat.HasProperty("_Color")) runtimeTrailMat.SetColor("_Color", tipGlow);
        trail.sharedMaterial = runtimeTrailMat;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(tipGlow, 0.45f), new GradientColorKey(tipGlow, 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.55f, 0.55f), new GradientAlphaKey(0f, 1f) }
        );
        trail.colorGradient = grad;
    }

    private void CreateChildPrimitive(PrimitiveType type, string partName, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.transform.localEulerAngles = localEuler;

        Collider c = part.GetComponent<Collider>();
        if (c != null) Destroy(c);

        MeshRenderer mr = part.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static void SetMatColor(Material mat, Color baseCol, Color emissionCol)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
        if (emissionCol.maxColorComponent > 0.01f && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionCol);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (hasHit)
        {
            stickTimer += dt;
            if (stickTimer >= stickDuration)
                Destroy(gameObject);
            return;
        }

        lifeTimer += dt;
        if (lifeTimer >= maxFlightTime)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 prevPos = transform.position;
        velocity += Vector3.down * (gravity * dt);
        Vector3 step = velocity * dt;
        float stepDist = step.magnitude;

        if (stepDist > 0.0001f)
        {
            Vector3 dir = step / stepDist;
            if (TrySweptHit(prevPos, dir, stepDist, out RaycastHit hit))
            {
                HandleImpact(hit, dir);
                return;
            }

            transform.position = prevPos + step;
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }

    private bool TrySweptHit(Vector3 origin, Vector3 dir, float dist, out RaycastHit bestHit)
    {
        RaycastHit[] hits = Physics.SphereCastAll(origin, 0.14f, dir, dist + 0.05f, hitMask, QueryTriggerInteraction.Collide);
        bestHit = default;
        float bestDist = float.MaxValue;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit h = hits[i];
            if (h.collider == null) continue;
            if (shooter != null && h.collider.transform.IsChildOf(shooter)) continue;
            if (h.collider.isTrigger && h.collider.GetComponentInParent<EnemyHealth>() == null) continue;

            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                bestHit = h;
                found = true;
            }
        }
        return found;
    }

    private void HandleImpact(RaycastHit hit, Vector3 travelDir)
    {
        hasHit = true;
        transform.position = hit.point - travelDir * 0.12f;
        transform.rotation = Quaternion.LookRotation(travelDir, Vector3.up);

        if (trail != null)
            trail.emitting = false;

        EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
        if (enemy != null && !enemy.IsDead)
        {
            float finalDamage = damage;
            if (weaponTrait == WeaponTrait.FireStrike)
            {
                finalDamage *= 1.3f;
            }
            else if (weaponTrait == WeaponTrait.CriticalStrike && Random.value < 0.28f)
            {
                finalDamage *= 1.75f;
                Debug.Log("Mũi tên Chí Mạng (Critical Strike)!");
            }
            else if (weaponTrait == WeaponTrait.DoubleDrop)
            {
                enemy.GrantDoubleDropOnKill();
            }

            Vector3 knockDir = new Vector3(travelDir.x, 0f, travelDir.z);
            if (knockDir.sqrMagnitude < 0.001f) knockDir = travelDir;
            knockDir = knockDir.normalized + Vector3.up * 0.25f;

            Vector3 attackerPos = shooter != null ? shooter.position : (hit.point - travelDir * 3f);
            enemy.TakeDamage(finalDamage, attackerPos, knockback, shooter, knockDir);

            if (weaponTrait == WeaponTrait.Vampiric && shooterStats != null)
                shooterStats.Heal(finalDamage * 0.15f);

            SpawnImpactSparks(hit.point, isFullCharge ? new Color(1f, 0.85f, 0.25f, 1f) : new Color(0.45f, 0.95f, 1f, 1f), isFullCharge ? 24 : 14);
            if (Camera.main != null)
            {
                CameraFollow camFollow = Camera.main.GetComponent<CameraFollow>();
                if (camFollow != null)
                    camFollow.ShakeCamera(isFullCharge ? 0.14f : 0.07f, isFullCharge ? 0.12f : 0.045f);
            }
            Destroy(gameObject, 0.08f);
            return;
        }

        // Stick arrow into terrain/wood/rock
        SpawnImpactSparks(hit.point, new Color(1f, 0.94f, 0.78f, 1f), 7);
        transform.SetParent(hit.collider.transform, true);
    }

    private static void SpawnImpactSparks(Vector3 pos, Color color, int count)
    {
        GameObject fx = new GameObject("ArrowImpactSparks");
        fx.transform.position = pos;

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.duration = 0.35f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
        main.startColor = color;
        main.gravityModifier = 0.7f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;

        ParticleSystemRenderer psr = fx.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (psr != null && shader != null)
        {
            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            psr.sharedMaterial = mat;
        }

        ps.Play();
        Destroy(fx, 0.9f);
    }

    void OnDestroy()
    {
        if (runtimeTipMat != null) Destroy(runtimeTipMat);
        if (runtimeShaftMat != null) Destroy(runtimeShaftMat);
        if (runtimeTrailMat != null) Destroy(runtimeTrailMat);
    }
}

/// <summary>
/// Expanding anime air-shockwave ring spawned at bow muzzle on heavy/full-charge shots and full-draw power lock.
/// </summary>
public class BowShockwaveRing : MonoBehaviour
{
    private LineRenderer lr;
    private Material ringMat;
    private Color baseColor;
    private float startRadius;
    private float endRadius;
    private float duration;
    private float elapsed;
    private const int Segments = 24;

    public void Initialize(Color color, float rStart, float rEnd, float lifeDuration)
    {
        baseColor = color;
        startRadius = rStart;
        endRadius = rEnd;
        duration = Mathf.Max(0.06f, lifeDuration);

        lr = gameObject.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = Segments;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        ringMat = new Material(s);
        if (ringMat.HasProperty("_BaseColor")) ringMat.SetColor("_BaseColor", color);
        if (ringMat.HasProperty("_Color")) ringMat.SetColor("_Color", color);
        lr.sharedMaterial = ringMat;

        UpdateRing(0f);
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        UpdateRing(t);
        if (t >= 1f)
            Destroy(gameObject);
    }

    private void UpdateRing(float t)
    {
        float ease = 1f - (1f - t) * (1f - t);
        float radius = Mathf.Lerp(startRadius, endRadius, ease);
        float width = Mathf.Lerp(0.055f, 0.004f, t);
        lr.startWidth = width;
        lr.endWidth = width;

        Color c = baseColor;
        c.a = 1f - t;
        lr.startColor = c;
        lr.endColor = c;

        for (int i = 0; i < Segments; i++)
        {
            float ang = ((float)i / Segments) * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius, 0f));
        }
    }

    void OnDestroy()
    {
        if (ringMat != null) Destroy(ringMat);
    }
}
