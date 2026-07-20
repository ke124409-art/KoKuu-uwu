using UnityEngine;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float runMultiplier = 1.8f;
    public float comboWindow = 0.65f;
    public float attackDuration = 0.3f;
    public float fullComboEndDelay = 0.5f;
    public float comboVacuumTime = 0.4f;

    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] bool lockAirTurnaround = true;
    [SerializeField] float groundedCheckDistance = 0.08f;
    [SerializeField] float paperFlipDuration = 0.18f;
    [SerializeField] float paperFlipThinScale = 0.08f;
    [SerializeField] float paperFlipTilt = 4f;

    Collider2D playerCollider;
    SpriteRenderer flipRenderer;
    Coroutine flipCoroutine;
    Coroutine attackCoroutine;
    bool isFacingLeft;
    int airMoveDirection;
    bool wasGrounded;
    private bool isAttacking = false;
    private int attackCombo = 0;
    private float comboTimer;
    private bool queueNextAttack = false;
    private float attackInputCd;
    private float vacuumEndTime;
    private Animator anim;

    void Awake()
    {
        playerCollider = GetComponent<Collider2D>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        if (spriteRenderer != null)
        {
            isFacingLeft = spriteRenderer.flipX;
            CreateFlipRenderer();
        }
        anim = GetComponent<Animator>();
        vacuumEndTime = 0;
    }

    void Update()
    {
        float x = 0f;
        if (!isAttacking)
        {
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            {
                x = -1f;
            }
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            {
                x = 1f;
            }
        }

        if (Input.GetKeyDown(KeyCode.J) && Time.time > attackInputCd)
        {
            attackInputCd = Time.time + 0.12f;
            if (Time.time < vacuumEndTime)
                return;

            if (!isAttacking)
            {
                StartAttack();
            }
            else
            {
                if (attackCombo == 1 || attackCombo == 2)
                {
                    queueNextAttack = true;
                }
            }
        }

        bool holdShift = Input.GetKey(KeyCode.LeftShift);
        float moveSpeed = holdShift ? speed * runMultiplier : speed;
        x = ApplyAirTurnLock(x);
        UpdateFacingDirection(x);
        if (!isAttacking)
        {
            transform.position += new Vector3(x * moveSpeed * Time.deltaTime, 0, 0);
        }

        bool isMoving = Mathf.Abs(x) > 0.01f;
        bool isGrounded = IsGrounded();
        bool isJumping = !isGrounded;

        if (anim != null)
        {
            anim.SetBool("IsMoving", isMoving);
            anim.SetBool("IsJumping", isJumping);
            anim.SetBool("IsRunning", holdShift);
            anim.SetBool("IsAttacking", isAttacking);
            anim.SetInteger("AttackCombo", attackCombo);
        }
    }

    void StartAttack()
    {
        if (Time.time - comboTimer > comboWindow)
        {
            attackCombo = 0;
        }
        attackCombo++;
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
        }
        attackCoroutine = StartCoroutine(AttackCoroutine());
        comboTimer = Time.time;
    }

    IEnumerator AttackCoroutine()
    {
        isAttacking = true;
        float waitTime = attackCombo == 3 ? fullComboEndDelay : attackDuration;
        int currentCombo = attackCombo;
        yield return new WaitForSeconds(waitTime);
        isAttacking = false;
        attackCoroutine = null;

        if (currentCombo == 3)
        {
            queueNextAttack = false;
            attackCombo = 0;
            vacuumEndTime = Time.time + comboVacuumTime;
        }
        else
        {
            if (queueNextAttack)
            {
                queueNextAttack = false;
                StartAttack();
            }
        }
    }

    float ApplyAirTurnLock(float inputX)
    {
        if (!lockAirTurnaround)
            return inputX;
        bool grounded = IsGrounded();
        if (grounded)
        {
            wasGrounded = true;
            airMoveDirection = 0;
            return inputX;
        }
        if (wasGrounded)
        {
            airMoveDirection = GetDirectionSign(inputX);
            if (airMoveDirection == 0)
                airMoveDirection = isFacingLeft ? -1 : 1;
            wasGrounded = false;
        }
        int inputDir = GetDirectionSign(inputX);
        return inputDir == airMoveDirection ? inputX : 0f;
    }

    bool IsGrounded()
    {
        if (playerCollider == null) return true;
        Bounds bounds = playerCollider.bounds;
        Vector2 checkPos = new Vector2(bounds.center.x, bounds.min.y - groundedCheckDistance * 0.5f);
        Vector2 checkSize = new Vector2(bounds.size.x * 0.8f, groundedCheckDistance);
        Collider2D[] hits = Physics2D.OverlapBoxAll(checkPos, checkSize, 0f);
        foreach (Collider2D hit in hits)
        {
            if (hit != playerCollider && !hit.isTrigger)
                return true;
        }
        return false;
    }

    int GetDirectionSign(float x)
    {
        if (x > 0f) return 1;
        if (x < 0f) return -1;
        return 0;
    }

    void OnDisable()
    {
        if (flipCoroutine != null) StopCoroutine(flipCoroutine);
        if (attackCoroutine != null) StopCoroutine(attackCoroutine);
        flipCoroutine = null;
        attackCoroutine = null;
        if (flipRenderer != null) flipRenderer.enabled = false;
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        spriteRenderer.flipX = isFacingLeft;
        isAttacking = false;
        queueNextAttack = false;
        vacuumEndTime = 0;
    }

    void UpdateFacingDirection(float x)
    {
        if (spriteRenderer == null || Mathf.Approximately(x, 0f)) return;
        bool left = x < 0f;
        if (left == isFacingLeft) return;
        if (paperFlipDuration <= 0f || flipRenderer == null)
        {
            isFacingLeft = left;
            spriteRenderer.flipX = left;
            return;
        }
        if (flipCoroutine != null) StopCoroutine(flipCoroutine);
        flipCoroutine = StartCoroutine(AnimatePaperFlip(left));
    }

    void CreateFlipRenderer()
    {
        GameObject flipObj = new GameObject("PaperFlipVisual");
        flipObj.transform.SetParent(transform, false);
        flipRenderer = flipObj.AddComponent<SpriteRenderer>();
        flipRenderer.enabled = false;
    }

    IEnumerator AnimatePaperFlip(bool faceLeft)
    {
        bool startLeft = isFacingLeft;
        isFacingLeft = faceLeft;
        CopyRendererState(spriteRenderer, flipRenderer);
        flipRenderer.flipX = startLeft;
        flipRenderer.enabled = true;
        spriteRenderer.enabled = false;
        float half = paperFlipDuration * 0.5f;
        float timer = 0f;
        while (timer < half)
        {
            float t = Mathf.Clamp01(timer / half);
            SetFlipVisual(t, 1f, paperFlipThinScale, startLeft);
            timer += Time.deltaTime;
            yield return null;
        }
        spriteRenderer.flipX = faceLeft;
        flipRenderer.flipX = faceLeft;
        timer = 0f;
        while (timer < half)
        {
            float t = Mathf.Clamp01(timer / half);
            SetFlipVisual(t, paperFlipThinScale, 1f, faceLeft);
            timer += Time.deltaTime;
            yield return null;
        }
        flipRenderer.enabled = false;
        spriteRenderer.enabled = true;
        spriteRenderer.flipX = faceLeft;
        flipCoroutine = null;
    }

    void SetFlipVisual(float t, float from, float to, bool left)
    {
        CopyRendererState(spriteRenderer, flipRenderer);
        float ease = 1f - Mathf.Pow(1f - t, 2f);
        float sx = Mathf.Lerp(from, to, ease);
        float dir = left ? -1f : 1f;
        flipRenderer.transform.localScale = new Vector3(sx, 1f + (1f - sx) * 0.04f, 1f);
        flipRenderer.transform.localRotation = Quaternion.Euler(0, 0, dir * paperFlipTilt * Mathf.Sin(t * Mathf.PI));
    }

    void CopyRendererState(SpriteRenderer src, SpriteRenderer dst)
    {
        if (src == null || dst == null) return;
        dst.sprite = src.sprite;
        dst.color = src.color;
        dst.sortingLayerID = src.sortingLayerID;
        dst.sortingOrder = src.sortingOrder;
        dst.material = src.sharedMaterial;
        dst.flipY = src.flipY;
    }

    void OnValidate()
    {
        speed = Mathf.Max(0f, speed);
        runMultiplier = Mathf.Max(1f, runMultiplier);
        comboWindow = Mathf.Max(0.1f, comboWindow);
        attackDuration = Mathf.Max(0.1f, attackDuration);
        fullComboEndDelay = Mathf.Max(0.1f, fullComboEndDelay);
        comboVacuumTime = Mathf.Max(0.1f, comboVacuumTime);
        groundedCheckDistance = Mathf.Max(0.01f, groundedCheckDistance);
        paperFlipDuration = Mathf.Max(0f, paperFlipDuration);
        paperFlipThinScale = Mathf.Clamp(paperFlipThinScale, 0.01f, 1f);
        paperFlipTilt = Mathf.Max(0f, paperFlipTilt);
    }
}