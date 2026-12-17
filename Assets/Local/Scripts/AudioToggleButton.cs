using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class AudioToggleButton : MonoBehaviour
{
    public enum AudioChannel { Music, SFX }

    [Header("Channel")]
    public AudioChannel channel = AudioChannel.Music;

    [Header("Visual Feedback (Tùy chọn)")]
    [Tooltip("Ảnh hiển thị icon (mặc định tự lấy Image trên chính Button này).")]
    public Image targetImage;
    public Sprite iconOn;
    public Sprite iconOff;
    public Color colorOn = Color.white;
    public Color colorOff = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("Label (Tùy chọn)")]
    public TMP_Text labelText;
    public string textOn = "ON";
    public string textOff = "OFF";

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (targetImage == null)
            targetImage = GetComponent<Image>();

        button.onClick.AddListener(HandleClick);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(HandleClick);
    }

    private void OnEnable()
    {
        if (channel == AudioChannel.Music)
        {
            MusicManager.OnMusicMuteChanged += RefreshVisual;
            RefreshVisual(MusicManager.IsMusicMuted);
        }
        else
        {
            SFXManager.OnSfxMuteChanged += RefreshVisual;
            RefreshVisual(SFXManager.IsSfxMuted);
        }
    }

    private void OnDisable()
    {
        if (channel == AudioChannel.Music)
            MusicManager.OnMusicMuteChanged -= RefreshVisual;
        else
            SFXManager.OnSfxMuteChanged -= RefreshVisual;
    }

    private void HandleClick()
    {
        if (channel == AudioChannel.Music)
            MusicManager.ToggleMusic();
        else
            SFXManager.ToggleSfx();
    }

    private void RefreshVisual(bool isMuted)
    {
        bool isOn = !isMuted;

        if (targetImage != null)
        {
            if (iconOn != null && iconOff != null)
                targetImage.sprite = isOn ? iconOn : iconOff;

            targetImage.color = isOn ? colorOn : colorOff;
        }

        if (labelText != null)
        {
            labelText.text = isOn ? textOn : textOff;
        }
    }
}