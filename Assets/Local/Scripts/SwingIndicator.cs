using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SwingIndicator : MonoBehaviour
{
    public PlayerMovement yeti;

    [Header("Visual Tuning")]
    public float minScale = 0.2f;
    public float maxScale = 0.55f;
    public Color backswingColor = new Color(1f, 1f, 1f, 0.15f);
    public Color risingColor = new Color(1f, 0.95f, 0.6f, 0.65f);
    public Color peakColor = new Color(1f, 0.85f, 0.1f, 1f);
    public Color superPeakColor = Color.cyan;

    private SpriteRenderer sr;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (yeti == null)
            yeti = GetComponentInParent<PlayerMovement>();
    }

    private void LateUpdate()
    {
        if (yeti == null || yeti.CurrentState != PlayerMovement.State.Swinging)
        {
            sr.enabled = false;
            return;
        }

        sr.enabled = true;
        float phase = yeti.ReleasePhase; // -1 (down) to +1 (up)

        if (phase <= 0f)
        {
            transform.localScale = Vector3.one * minScale;
            sr.color = backswingColor;
        }
        else
        {
            float scale = Mathf.Lerp(minScale, maxScale, phase);
            transform.localScale = Vector3.one * scale;

            if (yeti.IsInSuperSweetSpot)
                sr.color = superPeakColor;
            else if (phase >= 0.82f)
                sr.color = peakColor;
            else
                sr.color = Color.Lerp(risingColor, peakColor, phase);
        }
    }
}