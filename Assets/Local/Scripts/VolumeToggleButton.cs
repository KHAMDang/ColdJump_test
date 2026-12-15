using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class VolumeToggleButton : MonoBehaviour
{
    [Header("Target Icon")]
    [Tooltip("Kéo Image hiển thị icon loa vào đây (để trống sẽ tự lấy Image của Button).")]
    public Image iconImage;
    public Sprite volumeOnSprite;
    [Tooltip("Tùy chọn: nếu chỉ có 1 sprite loa, script sẽ tự làm mờ màu khi tắt tiếng.")]
    public Sprite volumeOffSprite;

    [Header("Colors")]
    public Color activeColor = Color.white;
    public Color mutedColor = new Color(0.55f, 0.55f, 0.55f, 0.85f);

    private const string MutePrefKey = "GameMuted";
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (iconImage == null)
            iconImage = GetComponent<Image>();
    }

    private void OnEnable()
    {
        button.onClick.AddListener(ToggleVolume);
        ApplySavedState();
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(ToggleVolume);
    }

    public void ToggleVolume()
    {
        bool isCurrentlyMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
        bool nextMuted = !isCurrentlyMuted;

        PlayerPrefs.SetInt(MutePrefKey, nextMuted ? 1 : 0);
        PlayerPrefs.Save();

        ApplyVolumeState(nextMuted);
    }

    private void ApplySavedState()
    {
        bool isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
        ApplyVolumeState(isMuted);
    }

    private void ApplyVolumeState(bool isMuted)
    {
        AudioListener.volume = isMuted ? 0f : 1f;

        if (iconImage == null) return;

        if (isMuted)
        {
            if (volumeOffSprite != null)
            {
                iconImage.sprite = volumeOffSprite;
                iconImage.color = activeColor;
            }
            else if (volumeOnSprite != null)
            {
                iconImage.sprite = volumeOnSprite;
                iconImage.color = mutedColor;
            }
        }
        else
        {
            if (volumeOnSprite != null)
                iconImage.sprite = volumeOnSprite;

            iconImage.color = activeColor;
        }
    }
}