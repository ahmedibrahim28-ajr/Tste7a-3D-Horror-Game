using UnityEngine;

// First person movement: WASD + mouse, Shift to run (limited stamina).
public class PlayerController : MonoBehaviour
{
    public Transform cam;
    public Light flashlight;
    public bool canMove = true;
    public bool hidden;                 // true while hiding in a wardrobe / under a table
    public float speedMultiplier = 1f;  // laundry makes this smaller

    public float walkSpeed = 3.5f;
    public float runSpeed = 5.5f;
    public float maxStamina = 4f;
    public float stamina = 4f;

    public float yaw;
    public float shake;                 // camera shake (used when you crash through the roof)
    float camY = 1.6f;
    float pitch;
    float bob;
    float stepTimer;
    bool exhausted;
    CharacterController cc;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
    }

    public void Teleport(Vector3 pos, float yawDegrees)
    {
        cc.enabled = false;
        transform.position = pos;
        yaw = yawDegrees;
        pitch = 0;
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cam.localRotation = Quaternion.identity;
        cc.enabled = true;
        if (flashlight != null) flashlight.transform.rotation = cam.rotation;
        stamina = maxStamina;
        exhausted = false;
        hidden = false;
    }

    public void EnterHide(Vector3 pos, float yawDegrees)
    {
        cc.enabled = false;
        transform.position = pos;
        yaw = yawDegrees;
        pitch = 0;
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cam.localRotation = Quaternion.identity;
        hidden = true;
        canMove = false;
    }

    public void ExitHide(Vector3 pos, float yawDegrees)
    {
        Teleport(pos, yawDegrees);
        canMove = true;
    }

    // menu and ending cameras: put the view anywhere, looking any way (you cannot walk meanwhile)
    public void SetView(Vector3 pos, float yawDegrees, float pitchDegrees)
    {
        cc.enabled = false;
        canMove = false;
        transform.position = pos;
        yaw = yawDegrees;
        pitch = pitchDegrees;
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cam.localRotation = Quaternion.Euler(pitch, 0, 0);
        if (flashlight != null) flashlight.transform.rotation = cam.rotation;
    }

    // falling through a hole: no walking, no collisions, the GameManager moves you down
    public void SetFallPosition(Vector3 pos)
    {
        cc.enabled = false;
        canMove = false;
        transform.position = pos;
    }

    // the flashlight beam lags a little behind your view, like a real one in your hand
    void LateUpdate()
    {
        if (cam == null) return;
        cam.localPosition = new Vector3(0, camY, 0) + (shake > 0f ? Random.insideUnitSphere * shake : Vector3.zero);
        if (flashlight == null) return;
        Transform f = flashlight.transform;
        f.rotation = Quaternion.Slerp(f.rotation, cam.rotation, 1f - Mathf.Exp(-16f * Time.deltaTime));
    }

    void Update()
    {
        if (!canMove) return;

        // Look
        Vector2 look = GameInput.Look();
        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        cam.localRotation = Quaternion.Euler(pitch, 0, 0);

        // Move
        Vector2 m = GameInput.Move();
        bool moving = m.sqrMagnitude > 0.01f;
        bool running = GameInput.Run() && moving && !exhausted;

        if (running)
        {
            stamina -= Time.deltaTime;
            if (stamina <= 0) { stamina = 0; exhausted = true; }
        }
        else
        {
            stamina = Mathf.Min(maxStamina, stamina + 0.8f * Time.deltaTime);
            if (exhausted && stamina >= 1.5f) exhausted = false;
        }

        float speed = (running ? runSpeed : walkSpeed) * speedMultiplier;
        Vector3 vel = (transform.right * m.x + transform.forward * m.y) * speed;
        vel.y = -5f;
        cc.Move(vel * Time.deltaTime);

        // footsteps
        if (moving)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0)
            {
                stepTimer = running ? 0.33f : 0.52f;
                SoundFX.Play3D("step", transform.position, 0.4f);
            }
            bob += Time.deltaTime * speed * 2f;
        }
        camY = 1.6f + Mathf.Sin(bob) * 0.04f;
    }
}
