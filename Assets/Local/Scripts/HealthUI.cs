using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HealthUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Kéo object Player vào đây (để trống sẽ tự tìm PlayerHealth trong Scene).")]
    public PlayerHealth playerHealth;
    [Tooltip("Container có gắn Horizontal Layout Group để xếp ngang các biểu tượng tim.")]
    public Transform heartsContainer;

    [Header("Heart Sprites")]
    [Tooltip("Sprite trái tim đầy máu (bắt buộc).")]
    public Sprite fullHeartSprite;
    [Tooltip("Sprite trái tim rỗng (tùy chọn - để trống sẽ tự dùng sprite tim đầy làm tối màu).")]
    public Sprite emptyHeartSprite;
    public Color fullHeartColor = Color.white;
    public Color emptyHeartColor = new Color(0.25f, 0.25f, 0.25f, 0.65f);

    [Header("Layout & Feedback")]
    [Tooltip("Kích thước mỗi trái tim trên màn hình (pixel).")]
    public Vector2 heartSize = new Vector2(48f, 48f);
    [Tooltip("Độ phóng to nảy nhẹ khi mất máu hoặc hồi máu.")]
    public float punchScale = 1.3f;
    public float punchReturnSpeed = 10f;

    private readonly List<Image> heartImages = new List<Image>();
    private int lastKnownHealth = -1;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (heartsContainer == null)
            heartsContainer = transform;
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged.AddListener(UpdateHearts);
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged.RemoveListener(UpdateHearts);
    }

    private void Start()
    {
        if (playerHealth != null)
            UpdateHearts(playerHealth.CurrentHealth, playerHealth.maxHealth);
    }

    private void Update()
    {
        for (int i = 0; i < heartImages.Count; i++)
        {
            RectTransform rt = heartImages[i].rectTransform;
            if (rt.localScale != Vector3.one)
            {
                rt.localScale = Vector3.Lerp(rt.localScale, Vector3.one, punchReturnSpeed * Time.unscaledDeltaTime);
            }
        }
    }

    public void UpdateHearts(int currentHealth, int maxHealth)
    {
        EnsureHeartCount(maxHealth);

        for (int i = 0; i < heartImages.Count; i++)
        {
            bool isFull = i < currentHealth;
            Image heartImg = heartImages[i];

            if (isFull)
            {
                heartImg.sprite = fullHeartSprite;
                heartImg.color = fullHeartColor;
            }
            else
            {
                heartImg.sprite = emptyHeartSprite != null ? emptyHeartSprite : fullHeartSprite;
                heartImg.color = emptyHeartSprite != null ? fullHeartColor : emptyHeartColor;
            }
        }

        // Tạo hiệu ứng nảy ở đúng trái tim vừa mất hoặc vừa hồi
        if (lastKnownHealth >= 0 && lastKnownHealth != currentHealth)
        {
            int changedIndex = currentHealth < lastKnownHealth ? currentHealth : currentHealth - 1;
            if (changedIndex >= 0 && changedIndex < heartImages.Count)
            {
                heartImages[changedIndex].rectTransform.localScale = Vector3.one * punchScale;
            }
        }

        lastKnownHealth = currentHealth;
    }

    private void EnsureHeartCount(int targetCount)
    {
        while (heartImages.Count < targetCount)
        {
            int index = heartImages.Count;
            GameObject heartObj = new GameObject($"Heart_{index + 1}", typeof(RectTransform), typeof(Image));
            heartObj.transform.SetParent(heartsContainer, false);

            RectTransform rt = heartObj.GetComponent<RectTransform>();
            rt.sizeDelta = heartSize;

            Image img = heartObj.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;

            heartImages.Add(img);
        }

        for (int i = 0; i < heartImages.Count; i++)
        {
            heartImages[i].gameObject.SetActive(i < targetCount);
        }
    }
}