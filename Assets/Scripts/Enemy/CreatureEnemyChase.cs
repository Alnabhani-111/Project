using UnityEngine;

/// <summary>
/// For ithappy animals with <see cref="ithappy.Animals_FREE.CreatureMover"/> + <see cref="CharacterController"/>:
/// when the player enters <see cref="aggroDistance"/>, the creature chases them; if the player moves beyond
/// <see cref="loseChaseDistance"/>, chase stops. Contact with the player applies <see cref="PlayerHealth.TakeDamage"/>.
/// Wire with <see cref="ithappy.Animals_FREE.MovePlayerInput"/> autonomous mode (same GameObject).
/// </summary>
[RequireComponent(typeof(CharacterController))]
[DisallowMultipleComponent]
public class CreatureEnemyChase : MonoBehaviour
{
    [Header("Detect player")]
    [SerializeField]
    private string playerTag = "Player";

    [Tooltip("Horizontal distance at which the animal starts chasing.")]
    [SerializeField]
    private float aggroDistance = 10f;

    [Tooltip("Must be greater than aggro: player escapes chase beyond this horizontal distance.")]
    [SerializeField]
    private float loseChaseDistance = 22f;

    [Header("Combat")]
    [SerializeField]
    private float damagePerHit = 12f;

    [Tooltip("Minimum seconds between damage ticks while colliding with the player.")]
    [SerializeField]
    private float damageCooldownSeconds = 0.7f;

    [Tooltip("Only apply contact damage while actively chasing (recommended).")]
    [SerializeField]
    private bool damageOnlyWhileChasing = true;

    [Header("Movement while chasing")]
    [SerializeField]
    private bool runWhileChasing = true;

    [SerializeField]
    private float lookHeightOffset = 0.65f;

    private bool _chasing;
    private Transform _playerRoot;
    private float _nextDamageTime;
    private float _nextPlayerResolveTime;

    private void OnValidate()
    {
        aggroDistance = Mathf.Max(0.5f, aggroDistance);
        loseChaseDistance = Mathf.Max(loseChaseDistance, aggroDistance + 1f);
    }

    private void Update()
    {
        ResolvePlayerTransform();
    }

    /// <summary>
    /// Called each frame from autonomous <c>MovePlayerInput</c> before random wander.
    /// </summary>
    public bool TryGetChaseInput(out Vector2 axis, out Vector3 target, out bool run)
    {
        axis = Vector2.zero;
        target = transform.position + transform.forward * 6f + Vector3.up * lookHeightOffset;
        run = false;

        if (!isActiveAndEnabled)
            return false;

        if (!TryGetPlayerPlanarOffset(out var toPlayer, out float dist))
        {
            _chasing = false;
            return false;
        }

        if (_chasing)
        {
            if (dist > loseChaseDistance)
                _chasing = false;
        }
        else
        {
            if (dist <= aggroDistance)
                _chasing = true;
        }

        if (!_chasing)
            return false;

        var dir = dist > 0.08f ? toPlayer / dist : HorizontalForward(transform.forward);
        target = _playerRoot.position + Vector3.up * lookHeightOffset;

        float lateral = Vector3.Dot(transform.right, dir);
        axis = new Vector2(Mathf.Clamp(lateral, -0.45f, 0.45f), 0.92f);
        axis = Vector2.ClampMagnitude(axis, 1f);
        run = runWhileChasing;
        return true;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!isActiveAndEnabled || damagePerHit <= 0f)
            return;
        if (!hit.collider.CompareTag(playerTag))
            return;
        if (Time.time < _nextDamageTime)
            return;

        if (damageOnlyWhileChasing && !_chasing)
            return;

        if (!TryGetPlayerPlanarOffset(out _, out float dist))
            return;
        if (dist > loseChaseDistance + 2f)
            return;

        var health = hit.collider.GetComponent<PlayerHealth>() ?? hit.collider.GetComponentInParent<PlayerHealth>();
        if (health == null)
            health = PlayerHealth.FindOnPlayer();
        if (health == null || health.IsDead)
            return;

        health.TakeDamage(damagePerHit);
        _nextDamageTime = Time.time + Mathf.Max(0.05f, damageCooldownSeconds);
    }

    private bool TryGetPlayerPlanarOffset(out Vector3 planarToPlayer, out float distance)
    {
        planarToPlayer = default;
        distance = float.MaxValue;

        if (_playerRoot == null)
            ResolvePlayerTransform();
        if (_playerRoot == null)
            return false;

        var p = _playerRoot.position;
        var self = transform.position;
        planarToPlayer = new Vector3(p.x - self.x, 0f, p.z - self.z);
        distance = planarToPlayer.magnitude;
        return true;
    }

    private void ResolvePlayerTransform()
    {
        if (_playerRoot != null && _playerRoot.gameObject.activeInHierarchy)
            return;

        if (Time.time < _nextPlayerResolveTime)
            return;

        _nextPlayerResolveTime = Time.time + 0.35f;
        var go = GameObject.FindGameObjectWithTag(playerTag);
        _playerRoot = go != null ? go.transform : null;
    }

    private static Vector3 HorizontalForward(Vector3 dir)
    {
        var h = new Vector3(dir.x, 0f, dir.z);
        return h.sqrMagnitude > 0.0001f ? h.normalized : Vector3.forward;
    }
}
