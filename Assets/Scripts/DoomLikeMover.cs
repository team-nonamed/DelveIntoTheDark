using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class DoomLikeMover : MonoBehaviour
{
    [Header("Mouse / View")]
    [SerializeField] float mouseSensitivity = 2.2f; // 마우스 감도 (Yaw만)
    [SerializeField] Transform cameraPivot;         // 카메라가 붙은 빈 트랜스폼(또는 카메라 자체)
    [SerializeField] bool lockCursor = true;

    [Header("Movement Speeds (m/s target)")]
    [SerializeField] float walkSpeed = 4.2f;        // 전진 기본 목표속도
    [SerializeField] float backSpeed = 3.5f;        // 후진 목표속도
    [SerializeField] float strafeSpeed = 4.2f;      // 좌/우 목표속도
    [SerializeField] bool alwaysRun = true;         // 항상 달리기 토글
    [SerializeField] float runMultiplier = 1.6f;    // 런 배수

    [Header("Acceleration & Friction")]
    [SerializeField] float accel = 30f;             // 지면 가속(목표속도로 붙는 힘)
    [SerializeField] float friction = 12f;          // 지면 마찰(속도 감소)
    [SerializeField] float airAccel = 4f;           // 공중 가속(도움닫기 정도)
    [SerializeField] float airFriction = 1f;        // 공중 마찰(아주 약하게)
    [SerializeField] float gravity = 20f;           // 중력 (DOOM은 수직움직임이 없었지만, 계단 처리를 위해 약간 둠)

    [Header("Classic Options")]
    [SerializeField] bool allowClassicDiagonalBoost = true; // 대각선 정규화 안함 → 더 빠름
    [SerializeField] bool clampPitch = true;                // 안전히 피치 0으로 고정

    // 내부 상태
    CharacterController cc;
    Vector3 vel;           // 월드 속도 (수평+수직)
    float yaw;             // 좌우 회전
    float doomTick = 1f / 35f;  // DOOM 틱(35Hz)
    float tickAccum;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (!cameraPivot) cameraPivot = Camera.main ? Camera.main.transform : null;
        yaw = transform.eulerAngles.y;

        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        // 입력 읽기(프레임 기반). 실제 물리 갱신은 틱에서 수행.
        ReadMouseYaw();

        // 35Hz 틱 누적
        tickAccum += Time.deltaTime;
        while (tickAccum >= doomTick)
        {
            TickUpdate(doomTick);
            tickAccum -= doomTick;
        }
    }

    void ReadMouseYaw()
    {
        float mx = Input.GetAxisRaw("Mouse X");
        yaw += mx * mouseSensitivity;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (cameraPivot)
        {
            // 클래식 DOOM은 위/아래 보기 없음 → 피치 0 고정
            if (clampPitch) cameraPivot.localRotation = Quaternion.identity;
        }
    }

    void TickUpdate(float dt)
    {
        // 1) 입력 → 목표 속도 벡터 만들기 (로컬 평면)
        float f = Input.GetAxisRaw("Vertical");   // W/S
        float s = Input.GetAxisRaw("Horizontal"); // A/D

        // 전/후/좌/우 속도 목표값(로컬)
        float forwardTarget = (f > 0f ? walkSpeed : (f < 0f ? backSpeed : 0f));
        float strafeTarget  = (s != 0f ? strafeSpeed : 0f);

        // 런 배수 적용
        float runMul = (alwaysRun || Input.GetKey(KeyCode.LeftShift)) ? runMultiplier : 1f;
        forwardTarget *= runMul;
        strafeTarget  *= runMul;

        // 방향 조합(로컬→월드)
        Vector3 wishLocal =
            Vector3.forward * Mathf.Sign(f) * forwardTarget +
            Vector3.right   * Mathf.Sign(s) * strafeTarget;

        if (!allowClassicDiagonalBoost && wishLocal.sqrMagnitude > 0f)
        {
            // 현대식 정규화: 대각선 속도를 동일하게
            float max = Mathf.Max(forwardTarget, strafeTarget);
            wishLocal = wishLocal.normalized * max;
        }

        Vector3 wishWorld = transform.TransformDirection(wishLocal);

        // 2) 지면/공중 판정
        bool grounded = cc.isGrounded;

        // 3) 수평 성분 분리해서 가속/마찰 적용
        Vector3 horizVel = new Vector3(vel.x, 0f, vel.z);

        // 마찰
        float fr = grounded ? friction : airFriction;
        ApplyFriction(ref horizVel, fr, dt);

        // 가속
        float ac = grounded ? accel : airAccel;
        Accelerate(ref horizVel, wishWorld, ac, dt);

        // 4) 중력/수직 처리
        float vy = vel.y;
        if (grounded && vy < 0f)
            vy = -2f; // 바닥에 살짝 붙여줌(꾸러앉지 않도록 작은 음수)
        else
            vy -= gravity * dt;

        // 5) 통합 및 이동
        vel = new Vector3(horizVel.x, vy, horizVel.z);

        Vector3 motion = vel * dt;
        cc.Move(motion);

        // 충돌 시 슬라이딩은 CharacterController가 처리
    }

    void ApplyFriction(ref Vector3 v, float fric, float dt)
    {
        float speed = v.magnitude;
        if (speed <= 0.0001f) { v = Vector3.zero; return; }

        float drop = fric * speed * dt;      // 속도에 비례하는 감쇠
        float newSpeed = Mathf.Max(speed - drop, 0f);
        if (newSpeed != speed)
            v *= (newSpeed / speed);
    }

    void Accelerate(ref Vector3 v, Vector3 wish, float accelRate, float dt)
    {
        if (wish.sqrMagnitude < 0.0001f) return;

        // 목표 방향(수평)으로 가속
        Vector3 wishDir = new Vector3(wish.x, 0f, wish.z);
        float wishSpeed = wishDir.magnitude;
        wishDir = wishDir.normalized;

        // 현재 속도를 목표 방향으로 투영한 속도
        float currentAlong = Vector3.Dot(v, wishDir);

        // 부족한 만큼만 더해줌
        float add = Mathf.Max(wishSpeed - currentAlong, 0f);
        float accelAmount = accelRate * dt;
        add = Mathf.Min(add, accelAmount * wishSpeed); // 프레임 독립적 가속 한계

        v += wishDir * add;
    }

    // 디버그용 깔끔한 토글: CapsLock으로 Always Run 토글
    void OnGUI()
    {
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.CapsLock)
            alwaysRun = !alwaysRun;
    }
}
