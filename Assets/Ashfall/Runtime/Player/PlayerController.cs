using UnityEngine;

namespace AshfallSurvivors
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Min(.1f)] public float moveSpeed = 6f;
        public VirtualJoystick joystick;
        public float inputSensitivity = 1f;
        public bool Dodging => dashTime > 0;
        public float DodgeCooldown => Mathf.Max(0, cooldown);
        public bool Grounded { get; private set; } = true;
        public bool Running { get; private set; }
        public bool AutoRun { get; private set; }
        Rigidbody body;
        Vector3 intent, dashDirection;
        float cooldown, dashTime, jumpBuffer, dodgeBuffer;
        bool CanAct => Time.timeScale > 0 && GameBootstrap.Instance && !GameBootstrap.Instance.RunEnded;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            inputSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("ashfall_joystick_sensitivity", 1f), .5f, 1.5f);
            body.useGravity = true;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
        public void Jump() { if (CanAct) jumpBuffer = .14f; }
        public void Dodge() { if (CanAct && cooldown <= 0) dodgeBuffer = .14f; }
        public void ToggleRun() { if (CanAct) AutoRun = !AutoRun; }
        void Update()
        {
            if (!CanAct) { intent = Vector3.zero; jumpBuffer = dodgeBuffer = 0; return; }
            Vector2 axes = joystick && joystick.Input.sqrMagnitude > .01f ? joystick.Input * inputSensitivity :
                new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            intent = Vector3.ClampMagnitude(new Vector3(axes.x,0,axes.y),1);
            Running = AutoRun || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.Space)) Jump();
            if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.E)) Dodge();
        }
        void FixedUpdate()
        {
            if (!CanAct) return;
            float dt = Time.fixedDeltaTime;
            cooldown -= dt; dashTime -= dt;
            Vector3 pos = body.position;
            float vertical = body.linearVelocity.y;
            Grounded = vertical <= .1f && Physics.SphereCast(pos, .33f, Vector3.down, out RaycastHit hit, .75f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > .55f;
            if (Grounded && !Dodging && dodgeBuffer > 0 && cooldown <= 0)
            {
                dashDirection = intent.sqrMagnitude > .01f ? intent.normalized : transform.forward;
                dashTime = .22f; cooldown = 1.6f; dodgeBuffer = jumpBuffer = 0;
                Sigil.Arc(pos,1.45f,new Color(1,.61f,.23f));
            }
            if (Grounded && !Dodging && jumpBuffer > 0)
            {
                vertical = 7.6f; Grounded = false; jumpBuffer = 0;
            }
            if (!Grounded) vertical -= 12f * dt;
            jumpBuffer -= dt; dodgeBuffer -= dt;
            Vector3 velocity = Dodging ? dashDirection * 17f : intent * moveSpeed * (Running ? 1.32f : 1f);
            if (velocity.sqrMagnitude > .01f)
                body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(velocity), dt * 950f));
            velocity.x = (Mathf.Clamp(pos.x + velocity.x * dt,-46,46)-pos.x)/dt;
            velocity.z = (Mathf.Clamp(pos.z + velocity.z * dt,-46,46)-pos.z)/dt;
            velocity.y = vertical;
            body.linearVelocity = velocity;
        }
        public void AddMoveSpeed(float amount) => moveSpeed += amount;
    }
}
