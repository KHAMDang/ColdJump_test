using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class PlayerMovement : MonoBehaviour
{
    public enum State { Grounded, Airborne, Swinging, SuperDash }

    [Header("Sprites & Animation")]
    [Tooltip("Kéo thả đủ 22 frame xoay theo thứ tự từ 1 đến 22 (799 -> 841).")]
    public Sprite[] spinSprites;
    [Tooltip("Các frame animation khi Yeti phóng lên (từ xà hoặc nhảy từ đất).")]
    public Sprite[] launchSprites;
    [Tooltip("Các frame animation lặp lại khi Yeti đang rơi xuống.")]
    public Sprite[] fallingSprites;
    [Tooltip("Các frame animation riêng của Player khi kích hoạt Super Dash.")]
    public Sprite[] superDashSprites;
    [Tooltip("Tốc độ khung hình (FPS) cho animation riêng của Player khi Super Dash.")]
    [Min(1f)]
    public float superDashAnimFps = 14f;
    [Tooltip("Sprite hiển thị khi đứng yên trên mặt đất (hoặc dự phòng nếu chưa gán mảng trên).")]
    public Sprite idleAirSprite;
    [Tooltip("Tốc độ chạy khung hình (FPS) cho animation launch và rơi.")]
    public float airAnimFps = 14f;
    [Tooltip("Tích chọn để lặp lại animation launch; bỏ tích để chạy 1 lần rồi giữ frame cuối.")]
    public bool loopLaunchAnimation = true;
    [Tooltip("Giữ tích chọn khi sprite xoay gốc đã có sẵn khoảng trống quỹ đạo quanh tâm Pivot.")]
    public bool spriteHasBuiltInOrbit = true;
    [Tooltip("Các frame animation lặp lại khi Yeti chạy trên mặt đất (mặc định hướng mặt sang phải).")]
    public Sprite[] runSprites;
    [Tooltip("Tốc độ khung hình (FPS) khi chạy dưới đất.")]
    public float runAnimFps = 12f;
    [Tooltip("Ngưỡng nghiêng/di chuyển tối thiểu để kích hoạt animation chạy.")]
    public float runInputThreshold = 0.1f;
    [Tooltip("Tự động lật ngang sprite khi chạy sang trái.")]
    public bool flipSpriteOnMove = true;
    [Tooltip("Các frame animation lặp lại khi Yeti đứng yên trên mặt đất.")]
    public Sprite[] idleSprites;
    [Tooltip("Tốc độ khung hình (FPS) khi đứng yên.")]
    public float idleAnimFps = 8f;
    [Tooltip("Tích chọn nếu ảnh sprite đứng/chạy gốc đang quay mặt sang TRÁI.")]
    public bool spriteFacesLeftByDefault = true;

    [Header("Super Overlay VFX (Lớp phủ mờ đè lên animation Super của Player)")]
    [Tooltip("SpriteRenderer con nằm đè lên Player (tự tìm/tạo object con SuperOverlayVFX nếu để trống).")]
    public SpriteRenderer superOverlayRenderer;
    [Tooltip("Kéo 4 frame theo đúng thứ tự: 1027 -> 1029 -> 1031 -> 1033.")]
    public Sprite[] superOverlayFrames;
    [Min(1f)]
    public float overlayAnimFps = 12f;
    [Tooltip("Màu phủ (kênh Alpha được điều khiển trực tiếp bởi thanh Super Overlay Alpha bên dưới).")]
    public Color overlayColor = Color.white;
    [Tooltip("Độ mờ Alpha của 4 ảnh phủ lên trên (0.25 - 0.5 để thấy rõ animation Super của Player bên dưới).")]
    [Range(0f, 1f)]
    public float superOverlayAlpha = 0.4f;
    [Tooltip("Để trống sẽ tự nằm cùng Sorting Layer với Player và cao hơn +1 Order.")]
    public string overlaySortingLayer = "VFX";
    public int overlaySortingOrder = 5;
    [Tooltip("Tự xoay mũi hiệu ứng theo hướng bay của Yeti khi SuperDash.")]
    public bool rotateOverlayWithVelocity = true;
    [Min(0.05f)]
    public float minVelocityForRotation = 0.25f;

    [Header("Movement & Grounded")]
    public float groundMoveSpeed = 6f;
    public float airControlAccel = 22f;
    public float maxAirSpeed = 7f;
    public float groundJumpForce = 11f;
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Mobile Controls (Tilt & Tap/Swipe)")]
    [Tooltip("Tích chọn: chạm màn hình để nhảy/phóng ngay lập tức. Bỏ tích: vuốt lên để nhảy.")]
    public bool tapToJump = true;
    [Tooltip("Bỏ qua độ nghiêng nhỏ dưới ngưỡng này để chống rung tay.")]
    [Range(0.01f, 0.25f)]
    public float tiltDeadzone = 0.06f;
    [Tooltip("Góc nghiêng đạt 100% tốc độ ngang (~0.35 tương đương ~20 độ).")]
    [Range(0.15f, 0.8f)]
    public float maxTiltInput = 0.35f;
    [Tooltip("Độ mượt khi lọc nhiễu cảm biến nghiêng.")]
    public float tiltSmoothing = 14f;
    [Tooltip("Quãng đường vuốt lên tối thiểu theo % chiều cao màn hình (dùng khi tắt Tap To Jump).")]
    [Range(0.02f, 0.15f)]
    public float minSwipeScreenPercent = 0.05f;

    [Header("Pole Swinging")]
    [Tooltip("Bán kính tính điểm tiếp xúc khi bám vào thanh xà từ trên xuống hoặc dưới lên.")]
    public float swingRadius = 0.85f;
    public float swingAngularSpeed = 5.2f;
    public float poleSlideSpeed = 4.5f;
    public float regrabCooldown = 0.25f;
    [Tooltip("Frame bắt đầu hiển thị phía trước thanh xà (đếm từ 1).")]
    public int frontStartFrame = 11;
    [Tooltip("Frame kết thúc hiển thị phía trước thanh xà (đếm từ 1).")]
    public int frontEndFrame = 17;
    public float superPoleSpeedMultiplier = 1.4f;

    [Header("Launch & Super Dash")]
    [Tooltip("Ngưỡng vùng đáy vòng xoay (0 -> 0.7). Nhấn trong vùng này lực phóng = 0 để Yeti buông tay rơi xuống.")]
    [Range(0f, 0.7f)]
    public float dropZoneThreshold = 0.4f;
    public float maxLaunchForce = 16.5f;
    public float minUpwardLaunchForce = 5f;
    [Range(0.5f, 1.0f)]
    public float launchCurveExponent = 0.72f;
    public float superLaunchForce = 26f;
    [Range(0.5f, 0.98f)]
    public float superSweetSpotThreshold = 0.82f;
    public float superDashExitVelocity = 8f;

    [Header("Audio")]
    public AudioSource audioSource;

    [Tooltip("Audio phát 1 lần khi Yeti chạm/bám vào xà.")]
    public AudioClip poleGrabClip;
    [Range(0f, 1f)] public float poleGrabVolume = 0.85f;

    [Tooltip("Audio phát 1 lần khi Yeti phóng/nhảy lên khỏi xà (gồm cả SuperDash).")]
    public AudioClip jumpUpFromPoleClip;
    [Range(0f, 1f)] public float jumpUpFromPoleVolume = 0.85f;

    [Tooltip("Audio phát 1 lần khi Yeti buông/nhảy xuống khỏi xà.")]
    public AudioClip jumpDownFromPoleClip;
    [Range(0f, 1f)] public float jumpDownFromPoleVolume = 0.85f;

    [Tooltip("Audio lặp liên tục khi đang xoay trên Super Pole.")]
    public AudioClip superPoleSpinLoopClip;
    [Range(0f, 1f)] public float superPoleLoopVolume = 0.45f;

    [Tooltip("Audio lặp liên tục khi đang ở trạng thái SuperDash.")]
    public AudioClip superStateLoopClip;
    [Range(0f, 1f)] public float superStateLoopVolume = 0.5f;

    [Tooltip("Âm lượng cho các âm thanh đi kèm trên thanh xà (gãy xà gỉ, whoosh điểm ngọt).")]
    [Range(0f, 1f)] public float poleExtraSfxVolume = 0.85f;

    [Tooltip("Để trống để script tự tạo AudioSource con riêng, tránh đè hoặc ngắt tiếng của object khác.")]
    public AudioSource superPoleLoopSource;
    public AudioSource superStateLoopSource;

    public State CurrentState { get; private set; } = State.Airborne;
    // Lưu vận tốc ngay trước bước tính va chạm vật lý để húc vỡ băng không bị mất đà
    public Vector2 PreCollisionVelocity { get; private set; }
    public Vector2 CurrentVelocity => rb != null ? rb.linearVelocity : Vector2.zero;
    public bool CanBreakIce => CurrentState == State.SuperDash;
    public bool IsInvincible => CurrentState == State.SuperDash;

    // Trả về 0 trong vùng đáy (dropZoneThreshold), tăng dần lên 1.0 tại đỉnh frame 11-13
    public float ReleasePhase
    {
        get
        {
            if (CurrentState != State.Swinging) return 0f;
            float heightPhase = (1f - Mathf.Cos(swingAngle)) * 0.5f;
            return Mathf.InverseLerp(dropZoneThreshold, 1f, heightPhase);
        }
    }

    public bool IsInSuperSweetSpot =>
        CurrentState == State.Swinging &&
        currentPole != null &&
        currentPole.isSuperPole &&
        ReleasePhase >= superSweetSpotThreshold;

    private Rigidbody2D rb;
    private SpriteRenderer sr;

    private BarSwing currentPole;
    private BarSwing lastPole;
    private float regrabTimer;

    private float swingAngle;
    private float slideOffset;
    private bool playedWhooshThisCycle;
    private float iceSlideVelocity;
    private float accumulatedSpinAngle;

    private float moveInput;
    private float smoothedTilt;
    private bool actionPressed;

    private int activeTouchId = -1;
    private Vector2 swipeStartPos;
    private bool swipeConsumed;

    private float airAnimTimer;
    private bool wasFallingLastFrame;
    private float runAnimTimer;
    private float idleAnimTimer;
    private bool isFacingRight = true;

    private bool isSuperStateActive;
    private bool isSuperPoleSpinning;
    private bool loopsPaused;
    private int superOverlayFrameIndex;
    private float superOverlayFrameTimer;

    public float CameraFocusY => (CurrentState == State.Swinging && currentPole != null)
        ? currentPole.GetWorldPoint(slideOffset).y
        : transform.position.y;

    private RigidbodyInterpolation2D defaultInterpolation;

    private void OnEnable()
    {
        SFXManager.OnSfxMuteChanged += HandleSfxMuteChanged;
        HandleSfxMuteChanged(SFXManager.IsSfxMuted);
    }

    private void OnDisable()
    {
        SFXManager.OnSfxMuteChanged -= HandleSfxMuteChanged;
        ForceStopSuperAndLoops();
    }

    private void HandleSfxMuteChanged(bool muted)
    {
        if (superPoleLoopSource != null)
            superPoleLoopSource.mute = muted;

        if (superStateLoopSource != null)
            superStateLoopSource.mute = muted;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        defaultInterpolation = rb.interpolation;

        EnsureSuperOverlayRenderer();
        EnsureAudioSources();
        PreloadAllAudioClips();
        SetSuperOverlayVisible(false);
    }

    private void OnValidate()
    {
        if (superOverlayRenderer != null)
            ApplyOverlayColor();

        if (superPoleLoopSource != null)
            superPoleLoopSource.volume = superPoleLoopVolume;

        if (superStateLoopSource != null)
            superStateLoopSource.volume = superStateLoopVolume;
    }


    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            PauseLoops();
            return;
        }

        ResumeLoopsIfNeeded();

        ReadTiltInput();
        ReadActionInput();

        if (regrabTimer > 0f)
            regrabTimer -= Time.deltaTime;

        if (CurrentState == State.Swinging)
        {
            UpdateSwing();
            if (actionPressed)
            {
                LaunchFromPole();
                actionPressed = false;
            }
        }
        else
        {
            UpdateAirAndGroundAnimation();
        }

        UpdateSuperStateEffects();
    }

    private void ReadTiltInput()
    {
        float rawTilt = Input.acceleration.x;
        float absTilt = Mathf.Abs(rawTilt);
        float targetTilt = 0f;

        if (absTilt > tiltDeadzone)
        {
            float normalized = Mathf.InverseLerp(tiltDeadzone, maxTiltInput, absTilt);
            targetTilt = Mathf.Sign(rawTilt) * normalized;
        }

        smoothedTilt = Mathf.Lerp(smoothedTilt, targetTilt, tiltSmoothing * Time.deltaTime);

        float keyInput = Input.GetAxisRaw("Horizontal");
        moveInput = Mathf.Abs(keyInput) > 0.01f ? keyInput : smoothedTilt;
    }

    private void ReadActionInput()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space))
        {
            actionPressed = true;
        }

        if (Input.touchCount > 0)
        {
            if (tapToJump)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    if (Input.GetTouch(i).phase == TouchPhase.Began)
                    {
                        actionPressed = true;
                        break;
                    }
                }
                return;
            }

            float minSwipePixels = Screen.height * minSwipeScreenPercent;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);

                if (t.phase == TouchPhase.Began && activeTouchId == -1)
                {
                    activeTouchId = t.fingerId;
                    swipeStartPos = t.position;
                    swipeConsumed = false;
                }
                else if (t.fingerId == activeTouchId)
                {
                    if (t.phase == TouchPhase.Moved && !swipeConsumed)
                    {
                        Vector2 delta = t.position - swipeStartPos;
                        if (delta.y >= minSwipePixels && delta.y > Mathf.Abs(delta.x))
                        {
                            actionPressed = true;
                            swipeConsumed = true;
                        }
                    }
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        activeTouchId = -1;
                        swipeConsumed = false;
                    }
                }
            }
            return;
        }

        if (tapToJump)
        {
            if (Input.GetMouseButtonDown(0))
                actionPressed = true;
            return;
        }

        float minMouseSwipe = Screen.height * minSwipeScreenPercent;
        if (Input.GetMouseButtonDown(0))
        {
            swipeStartPos = Input.mousePosition;
            swipeConsumed = false;
        }
        else if (Input.GetMouseButton(0) && !swipeConsumed)
        {
            Vector2 delta = (Vector2)Input.mousePosition - swipeStartPos;
            if (delta.y >= minMouseSwipe && delta.y > Mathf.Abs(delta.x))
            {
                actionPressed = true;
                swipeConsumed = true;
            }
        }
    }

    private void FixedUpdate()
    {
        if (CurrentState == State.Swinging) return;

        bool isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        if (CurrentState == State.SuperDash)
        {
            ApplyAirSteering();
            if (rb.linearVelocity.y < superDashExitVelocity)
            {
                CurrentState = State.Airborne;
                sr.color = Color.white;
                SyncSuperStateEffects(false);
            }
            actionPressed = false;
            return;
        }

        CurrentState = isGrounded ? State.Grounded : State.Airborne;

        if (CurrentState == State.Grounded)
        {
            rb.linearVelocity = new Vector2(moveInput * groundMoveSpeed, rb.linearVelocity.y);
            if (actionPressed)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, groundJumpForce);
                CurrentState = State.Airborne;
                airAnimTimer = 0f;
                wasFallingLastFrame = false;
            }
        }
        else
        {
            ApplyAirSteering();
        }

        actionPressed = false;
        if (rb.bodyType == RigidbodyType2D.Dynamic)
            PreCollisionVelocity = rb.linearVelocity;
    }

    private void ApplyAirSteering()
    {
        float vx = rb.linearVelocity.x + moveInput * airControlAccel * Time.fixedDeltaTime;
        vx = Mathf.Clamp(vx, -maxAirSpeed, maxAirSpeed);
        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    private void AttachToPole(BarSwing pole)
    {
        float incomingVelY = rb.linearVelocity.y;

        currentPole = pole;
        CurrentState = State.Swinging;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.None;
        rb.linearVelocity = Vector2.zero;

        slideOffset = pole.WorldToSlideOffset(transform.position);

        Vector2 anchor = pole.GetWorldPoint(slideOffset);
        float contactHeight = Vector2.Dot((Vector2)transform.position - anchor, pole.transform.up);
        float normalizedY = Mathf.Clamp(contactHeight / swingRadius, -1f, 1f);

        float frontArcAngle = Mathf.Acos(-normalizedY);
        swingAngle = incomingVelY <= 0f
            ? (Mathf.PI * 2f) - frontArcAngle
            : frontArcAngle;

        sr.flipX = false;
        runAnimTimer = 0f;
        idleAnimTimer = 0f;
        playedWhooshThisCycle = false;
        iceSlideVelocity = 0f;
        accumulatedSpinAngle = 0f;

        PlaySfx(poleGrabClip, poleGrabVolume);
        SetSuperPoleLoop(pole.isSuperPole);

        UpdateSwing();
    }

    private void UpdateSwing()
    {
        float currentAngularSpeed = currentPole.isSuperPole
            ? swingAngularSpeed * superPoleSpeedMultiplier
            : swingAngularSpeed;

        float deltaAngle = currentAngularSpeed * Time.deltaTime;
        swingAngle += deltaAngle;
        if (swingAngle >= Mathf.PI * 2f)
        {
            swingAngle -= Mathf.PI * 2f;
            playedWhooshThisCycle = false;
        }

        // 1. Xử lý Rusty Pole: đếm đủ n vòng sẽ gãy và thả nhân vật rơi xuống
        if (currentPole.IsRustyPole)
        {
            accumulatedSpinAngle += deltaAngle;
            float maxSpinAngle = currentPole.spinsBeforeBreak * Mathf.PI * 2f;
            currentPole.SetRustyWarning(Mathf.Clamp01(accumulatedSpinAngle / maxSpinAngle));

            if (accumulatedSpinAngle >= maxSpinAngle)
            {
                if (currentPole.breakClip != null)
                    SFXManager.Play2D(currentPole.breakClip, poleExtraSfxVolume);

                currentPole.BreakPole();
                DropFromPole(Vector2.zero, false);
                return;
            }
        }

        // 2. Xử lý trượt dọc thanh xà (Ice Pole khóa điều khiển ngang và tự kéo xuống theo góc nghiêng)
        if (currentPole.IsIcePole)
        {
            float slopeFactor = Vector2.Dot(Vector2.down, currentPole.transform.right);
            iceSlideVelocity += slopeFactor * currentPole.iceSlideAcceleration * Time.deltaTime;
            iceSlideVelocity = Mathf.Clamp(iceSlideVelocity, -currentPole.maxIceSlideSpeed, currentPole.maxIceSlideSpeed);
            slideOffset += iceSlideVelocity * Time.deltaTime;

            if (currentPole.dropOffAtIceEnd && Mathf.Abs(slideOffset) > currentPole.halfLength)
            {
                Vector2 exitVel = (Vector2)currentPole.transform.right * iceSlideVelocity;
                DropFromPole(exitVel);
                return;
            }

            slideOffset = Mathf.Clamp(slideOffset, -currentPole.halfLength, currentPole.halfLength);
        }
        else
        {
            slideOffset += moveInput * poleSlideSpeed * Time.deltaTime;
            slideOffset = Mathf.Clamp(slideOffset, -currentPole.halfLength, currentPole.halfLength);
        }

        // 3. Cập nhật vị trí, góc xoay và frame sprite
        float verticalOffset = -Mathf.Cos(swingAngle) * swingRadius;
        Vector2 anchor = currentPole.GetWorldPoint(slideOffset);
        transform.position = spriteHasBuiltInOrbit
            ? anchor
            : anchor + (Vector2)currentPole.transform.up * verticalOffset;

        transform.rotation = currentPole.transform.rotation;

        if (spinSprites != null && spinSprites.Length > 0)
        {
            float normalizedCycle = Mathf.Repeat(swingAngle, Mathf.PI * 2f) / (Mathf.PI * 2f);
            int frameIndex = Mathf.FloorToInt(normalizedCycle * spinSprites.Length) % spinSprites.Length;
            sr.sprite = spinSprites[frameIndex];

            int frameNumber = frameIndex + 1;
            bool isInFront = frameNumber >= frontStartFrame && frameNumber <= frontEndFrame;
            sr.sortingOrder = isInFront ? 1 : -1;
        }

        // 4. Hiệu ứng điểm ngọt cho Super Pole
        if (currentPole.isSuperPole)
        {
            bool inSweetSpot = ReleasePhase >= superSweetSpotThreshold;
            currentPole.SetSweetSpotHighlight(inSweetSpot);

            if (inSweetSpot && !playedWhooshThisCycle)
            {
                playedWhooshThisCycle = true;
                if (currentPole.whooshClip != null)
                    SFXManager.Play2D(currentPole.whooshClip, poleExtraSfxVolume);
            }
        }
    }

    private void LaunchFromPole()
    {
        float phase = ReleasePhase;
        Vector2 launchAxis = currentPole.transform.up;
        bool isSuper = currentPole.isSuperPole && phase >= superSweetSpotThreshold;
        currentPole.ResetVisualState();
        SetSuperPoleLoop(false);

        lastPole = currentPole;
        currentPole = null;
        regrabTimer = regrabCooldown;

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.interpolation = defaultInterpolation;
        transform.rotation = Quaternion.identity;
        sr.sortingOrder = 1;
        airAnimTimer = 0f;

        Vector2 launchVelocity;
        if (isSuper)
        {
            CurrentState = State.SuperDash;
            wasFallingLastFrame = false;
            launchVelocity = launchAxis * superLaunchForce;
            rb.linearVelocity = launchVelocity;

            // Hiển thị ngay frame đầu của animation Super riêng của Player
            if (superDashSprites != null && superDashSprites.Length > 0)
                sr.sprite = superDashSprites[0];
            else if (launchSprites != null && launchSprites.Length > 0)
                sr.sprite = launchSprites[0];

            PlaySfx(jumpUpFromPoleClip, jumpUpFromPoleVolume);
            SyncSuperStateEffects(true);
            UpdateSuperOverlayAnimationAndRotation();
            return;
        }

        CurrentState = State.Airborne;
        if (phase <= 0f)
        {
            // Trong vùng đáy (dropZoneThreshold): lực phóng = 0, Yeti buông tay và rơi xuống
            wasFallingLastFrame = true;
            launchVelocity = new Vector2(moveInput * 2.5f, 0f);

            if (fallingSprites != null && fallingSprites.Length > 0)
                sr.sprite = fallingSprites[0];
            else if (idleAirSprite != null)
                sr.sprite = idleAirSprite;

            PlaySfx(jumpDownFromPoleClip, jumpDownFromPoleVolume);
        }
        else
        {
            wasFallingLastFrame = false;
            float curvedPhase = Mathf.Pow(phase, launchCurveExponent);
            float force = Mathf.Lerp(minUpwardLaunchForce, maxLaunchForce, curvedPhase);
            launchVelocity = launchAxis * force + new Vector2(moveInput * 2.5f, 0f);

            if (launchSprites != null && launchSprites.Length > 0)
                sr.sprite = launchSprites[0];
            else if (idleAirSprite != null)
                sr.sprite = idleAirSprite;

            PlaySfx(jumpUpFromPoleClip, jumpUpFromPoleVolume);
        }

        rb.linearVelocity = launchVelocity;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryGrabPole(other);
    private void OnTriggerStay2D(Collider2D other) => TryGrabPole(other);

    private void TryGrabPole(Collider2D other)
    {
        if (CurrentState == State.Swinging || CurrentState == State.SuperDash) return;

        if (other.TryGetComponent(out BarSwing pole))
        {
            if (pole.IsBroken || (pole == lastPole && regrabTimer > 0f)) return;
            AttachToPole(pole);
        }
    }

    private void DropFromPole(Vector2 exitVelocity, bool playDropSfx = true)
    {
        if (currentPole != null)
            currentPole.ResetVisualState();

        SetSuperPoleLoop(false);
        if (playDropSfx)
            PlaySfx(jumpDownFromPoleClip, jumpDownFromPoleVolume);

        lastPole = currentPole;
        currentPole = null;
        regrabTimer = regrabCooldown;

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.interpolation = defaultInterpolation;
        transform.rotation = Quaternion.identity;
        sr.sortingOrder = 1;
        CurrentState = State.Airborne;
        airAnimTimer = 0f;
        wasFallingLastFrame = true;

        rb.linearVelocity = exitVelocity;
    }

    private void UpdateAirAndGroundAnimation()
    {
        // 1. Trạng thái Super Dash (Animation riêng của Player nằm dưới lớp phủ Alpha thấp)
        if (CurrentState == State.SuperDash)
        {
            sr.flipX = false;
            runAnimTimer = 0f;
            idleAnimTimer = 0f;

            Sprite[] dashSet = (superDashSprites != null && superDashSprites.Length > 0)
                ? superDashSprites
                : launchSprites;

            if (dashSet != null && dashSet.Length > 0)
            {
                airAnimTimer += Time.deltaTime;
                float fps = (superDashSprites != null && superDashSprites.Length > 0)
                    ? superDashAnimFps
                    : airAnimFps;
                int index = Mathf.FloorToInt(airAnimTimer * fps) % dashSet.Length;
                sr.sprite = dashSet[index];
            }
            else if (idleAirSprite != null)
            {
                sr.sprite = idleAirSprite;
            }
            return;
        }

        // 2. Trạng thái trên không (Airborne): tự động tách pha Bay lên và Rơi xuống
        if (CurrentState == State.Airborne)
        {
            sr.flipX = false;
            runAnimTimer = 0f;
            idleAnimTimer = 0f;

            bool isFalling = rb.linearVelocity.y <= 0.1f;

            if (isFalling != wasFallingLastFrame)
            {
                airAnimTimer = 0f;
                wasFallingLastFrame = isFalling;
            }

            airAnimTimer += Time.deltaTime;

            if (!isFalling && launchSprites != null && launchSprites.Length > 0)
            {
                int rawIndex = Mathf.FloorToInt(airAnimTimer * airAnimFps);
                int index = loopLaunchAnimation
                    ? rawIndex % launchSprites.Length
                    : Mathf.Min(rawIndex, launchSprites.Length - 1);
                sr.sprite = launchSprites[index];
                return;
            }

            if (isFalling && fallingSprites != null && fallingSprites.Length > 0)
            {
                int index = Mathf.FloorToInt(airAnimTimer * airAnimFps) % fallingSprites.Length;
                sr.sprite = fallingSprites[index];
                return;
            }

            if (idleAirSprite != null)
                sr.sprite = idleAirSprite;
            return;
        }

        // 3. Trạng thái trên mặt đất (Grounded): Chạy hoặc Đứng yên (Idle)
        airAnimTimer = 0f;
        wasFallingLastFrame = false;

        bool isRunning = Mathf.Abs(moveInput) > runInputThreshold;
        if (isRunning)
        {
            isFacingRight = moveInput > 0f;
        }

        if (flipSpriteOnMove)
        {
            sr.flipX = spriteFacesLeftByDefault ? isFacingRight : !isFacingRight;
        }

        if (isRunning && runSprites != null && runSprites.Length > 0)
        {
            idleAnimTimer = 0f;
            runAnimTimer += Time.deltaTime;
            int index = Mathf.FloorToInt(runAnimTimer * runAnimFps) % runSprites.Length;
            sr.sprite = runSprites[index];
            return;
        }

        runAnimTimer = 0f;
        if (idleSprites != null && idleSprites.Length > 0)
        {
            idleAnimTimer += Time.deltaTime;
            int index = Mathf.FloorToInt(idleAnimTimer * idleAnimFps) % idleSprites.Length;
            sr.sprite = idleSprites[index];
        }
        else if (idleAirSprite != null)
        {
            sr.sprite = idleAirSprite;
        }
    }

    // --- Xử lý lớp phủ Super (Alpha thấp) & Audio tách kênh không đè object khác ---

    private void EnsureSuperOverlayRenderer()
    {
        if (superOverlayRenderer == null)
        {
            Transform existing = transform.Find("SuperOverlayVFX");
            if (existing != null)
            {
                superOverlayRenderer = existing.GetComponent<SpriteRenderer>();
                if (superOverlayRenderer == null)
                    superOverlayRenderer = existing.gameObject.AddComponent<SpriteRenderer>();
            }
            else
            {
                GameObject overlayObj = new GameObject("SuperOverlayVFX");
                overlayObj.transform.SetParent(transform, false);
                overlayObj.transform.localPosition = Vector3.zero;
                superOverlayRenderer = overlayObj.AddComponent<SpriteRenderer>();
            }
        }

        if (!string.IsNullOrEmpty(overlaySortingLayer))
        {
            superOverlayRenderer.sortingLayerName = overlaySortingLayer;
            superOverlayRenderer.sortingOrder = overlaySortingOrder;
        }
        else
        {
            superOverlayRenderer.sortingLayerID = sr.sortingLayerID;
            superOverlayRenderer.sortingOrder = sr.sortingOrder + 1;
        }

        ApplyOverlayColor();
    }

    private void ApplyOverlayColor()
    {
        if (superOverlayRenderer == null) return;
        Color c = overlayColor;
        c.a = superOverlayAlpha;
        superOverlayRenderer.color = c;
    }

    private void EnsureAudioSources()
    {
        if (audioSource != null)
            audioSource.spatialBlend = 0f;

        // Tách cứng 2 kênh lặp độc lập, hạ priority = 160 để không chiếm voice của object khác
        if (superPoleLoopSource == null || superPoleLoopSource == audioSource)
            superPoleLoopSource = CreateChildAudioSource("Loop_SuperPoleAudio", true, superPoleLoopVolume, 160);
        else
            ConfigureLoopSource(superPoleLoopSource, superPoleLoopVolume, 160);

        if (superStateLoopSource == null || superStateLoopSource == audioSource || superStateLoopSource == superPoleLoopSource)
            superStateLoopSource = CreateChildAudioSource("Loop_SuperStateAudio", true, superStateLoopVolume, 160);
        else
            ConfigureLoopSource(superStateLoopSource, superStateLoopVolume, 160);
        
        HandleSfxMuteChanged(SFXManager.IsSfxMuted);
    }

    private AudioSource CreateChildAudioSource(string childName, bool isLoop, float volume, int priority)
    {
        Transform existing = transform.Find(childName);
        GameObject obj = existing != null ? existing.gameObject : new GameObject(childName);
        if (existing == null)
            obj.transform.SetParent(transform, false);

        AudioSource src = obj.GetComponent<AudioSource>();
        if (src == null)
            src = obj.AddComponent<AudioSource>();

        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.loop = isLoop;
        src.volume = volume;
        src.priority = priority;
        return src;
    }

    private void ConfigureLoopSource(AudioSource src, float volume, int priority)
    {
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.loop = true;
        src.volume = volume;
        src.priority = priority;
    }

    private void PreloadAllAudioClips()
    {
        PreloadOneShotClip(poleGrabClip);
        PreloadOneShotClip(jumpUpFromPoleClip);
        PreloadOneShotClip(jumpDownFromPoleClip);

        PreloadLoopClip(superPoleSpinLoopClip);
        PreloadLoopClip(superStateLoopClip);
    }

    private void PreloadOneShotClip(AudioClip clip)
    {
        if (clip == null) return;
        if (clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
        SFXManager.Prewarm(clip);
    }

    private void PreloadLoopClip(AudioClip clip)
    {
        if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
    }

    private void UpdateSuperStateEffects()
    {
        bool nowInSuper = CurrentState == State.SuperDash;
        if (nowInSuper != isSuperStateActive)
        {
            SyncSuperStateEffects(nowInSuper);
        }

        if (isSuperStateActive)
        {
            UpdateSuperOverlayAnimationAndRotation();
        }

        if (isSuperPoleSpinning && (CurrentState != State.Swinging || currentPole == null || !currentPole.isSuperPole))
        {
            SetSuperPoleLoop(false);
        }
    }

    private void SyncSuperStateEffects(bool active)
    {
        if (isSuperStateActive == active) return;
        isSuperStateActive = active;

        SetSuperOverlayVisible(active);

        if (active)
        {
            superOverlayFrameIndex = 0;
            superOverlayFrameTimer = 0f;
            if (superOverlayRenderer != null && superOverlayFrames != null && superOverlayFrames.Length > 0)
                superOverlayRenderer.sprite = superOverlayFrames[0];

            StartLoop(superStateLoopSource, superStateLoopClip, superStateLoopVolume);
        }
        else
        {
            StopLoop(superStateLoopSource);
        }
    }

    private void UpdateSuperOverlayAnimationAndRotation()
    {
        if (superOverlayRenderer == null) return;

        ApplyOverlayColor();

        if (superOverlayFrames != null && superOverlayFrames.Length > 1)
        {
            superOverlayFrameTimer += Time.deltaTime;
            float frameDuration = 1f / overlayAnimFps;

            while (superOverlayFrameTimer >= frameDuration)
            {
                superOverlayFrameTimer -= frameDuration;
                superOverlayFrameIndex = (superOverlayFrameIndex + 1) % superOverlayFrames.Length;
                superOverlayRenderer.sprite = superOverlayFrames[superOverlayFrameIndex];
            }
        }

        if (rotateOverlayWithVelocity && rb != null)
        {
            Vector2 vel = rb.linearVelocity;
            if (vel.sqrMagnitude >= minVelocityForRotation * minVelocityForRotation)
            {
                // Sprite hướng lên trên (+Y) nên trừ 90 độ so với trục +X
                float angle = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90f;
                superOverlayRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
        else
        {
            superOverlayRenderer.transform.localRotation = Quaternion.identity;
        }
    }

    private void SetSuperOverlayVisible(bool visible)
    {
        if (superOverlayRenderer == null) return;
        superOverlayRenderer.enabled = visible;
        ApplyOverlayColor();
        if (!visible)
            superOverlayRenderer.transform.localRotation = Quaternion.identity;
    }

    private void SetSuperPoleLoop(bool isSpinning)
    {
        if (isSuperPoleSpinning == isSpinning) return;
        isSuperPoleSpinning = isSpinning;

        if (isSpinning)
            StartLoop(superPoleLoopSource, superPoleSpinLoopClip, superPoleLoopVolume);
        else
            StopLoop(superPoleLoopSource);
    }

    private void PlaySfx(AudioClip clip, float volume)
    {
        if (clip == null) return;
        SFXManager.Play2D(clip, volume);
    }

    private void StartLoop(AudioSource source, AudioClip clip, float volume)
    {
        if (source == null || clip == null) return;
        if (source.clip != clip)
            source.clip = clip;

        source.volume = volume;
        source.loop = true;

        if (Time.timeScale == 0f)
        {
            loopsPaused = true;
            return;
        }

        if (!source.isPlaying)
            source.Play();
    }

    private void PauseLoops()
    {
        if (loopsPaused) return;
        loopsPaused = true;
        if (superPoleLoopSource != null) superPoleLoopSource.Pause();
        if (superStateLoopSource != null) superStateLoopSource.Pause();
    }

    private void ResumeLoopsIfNeeded()
    {
        if (!loopsPaused) return;
        loopsPaused = false;
        ResumeOrPlayLoop(superPoleLoopSource, isSuperPoleSpinning, superPoleSpinLoopClip, superPoleLoopVolume);
        ResumeOrPlayLoop(superStateLoopSource, isSuperStateActive, superStateLoopClip, superStateLoopVolume);
    }

    private void ResumeOrPlayLoop(AudioSource source, bool shouldPlay, AudioClip clip, float volume)
    {
        if (!shouldPlay || source == null || clip == null) return;
        source.volume = volume;

        if (source.clip != clip)
        {
            source.clip = clip;
            source.loop = true;
            source.Play();
            return;
        }

        source.UnPause();
        if (!source.isPlaying)
        {
            source.loop = true;
            source.Play();
        }
    }

    private void StopLoop(AudioSource source)
    {
        if (source != null && source.isPlaying)
            source.Stop();
    }

    private void ForceStopSuperAndLoops()
    {
        isSuperStateActive = false;
        isSuperPoleSpinning = false;
        loopsPaused = false;
        SetSuperOverlayVisible(false);
        StopLoop(superPoleLoopSource);
        StopLoop(superStateLoopSource);
    }

    /// <summary>
    /// Nhận lực đẩy nảy từ môi trường (Đá nảy, lò xo...)
    /// </summary>
    public void ApplyExternalBounce(Vector2 bounceVelocity, bool keepSuperDash = false)
    {
        if (CurrentState == State.Swinging) return;

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.interpolation = defaultInterpolation;
        transform.rotation = Quaternion.identity;
        sr.sortingOrder = 1;

        if (!keepSuperDash || CurrentState != State.SuperDash)
            CurrentState = State.Airborne;

        SyncSuperStateEffects(CurrentState == State.SuperDash);

        rb.linearVelocity = bounceVelocity;
        PreCollisionVelocity = bounceVelocity;

        airAnimTimer = 0f;
        wasFallingLastFrame = bounceVelocity.y <= 0.1f;
    }

    /// <summary>
    /// Giữ hướng bay xuyên qua vật cản và nhân vận tốc theo tỷ lệ retentionMultiplier (nhỏ hơn 1 để giảm tốc)
    /// </summary>
    public void RestoreMomentumAfterSmash(float retentionMultiplier = 0.75f, bool fromCollision = true)
    {
        if (rb.bodyType != RigidbodyType2D.Dynamic) return;

        Vector2 baseVelocity = fromCollision && PreCollisionVelocity.sqrMagnitude > rb.linearVelocity.sqrMagnitude
            ? PreCollisionVelocity
            : rb.linearVelocity;

        rb.linearVelocity = baseVelocity * retentionMultiplier;
        PreCollisionVelocity = rb.linearVelocity;
    }

    /// <summary>
    /// Buộc nhả tay khỏi xà (nếu đang đu) và đẩy lùi nhân vật khi nhận sát thương
    /// </summary>
    public void ApplyDamageKnockback(Vector2 knockbackVelocity)
    {
        if (CurrentState == State.Swinging)
        {
            if (currentPole != null)
                currentPole.ResetVisualState();

            lastPole = currentPole;
            currentPole = null;
            regrabTimer = regrabCooldown;
        }

        SetSuperPoleLoop(false);
        SyncSuperStateEffects(false);

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.interpolation = defaultInterpolation;
        transform.rotation = Quaternion.identity;
        sr.sortingOrder = 1;
        CurrentState = State.Airborne;
        airAnimTimer = 0f;
        wasFallingLastFrame = knockbackVelocity.y <= 0.1f;

        rb.linearVelocity = knockbackVelocity;
        PreCollisionVelocity = knockbackVelocity;
    }
}