using UnityEngine;

public class PlacementPreview : MonoBehaviour
{
    [SerializeField] private Renderer _footprintRenderer;
    [SerializeField] private Color _validColor = new Color(0.2f, 1f, 0.2f, 0.5f);
    [SerializeField] private Color _invalidColor = new Color(1f, 0.2f, 0.2f, 0.5f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private MaterialPropertyBlock _block;

    public void Show(Vector3 center, Vector2 worldSize, bool valid)
    {
        gameObject.SetActive(true);
        transform.position= center;
        transform.localScale = new Vector3(worldSize.x, 1f, worldSize.y);

        if(_footprintRenderer == null)
        {
            Debug.LogError("PlacementPreview: Not assigned Footprint Renderer.", this);
            return;
        }

        _block ??= new MaterialPropertyBlock();
        Color color = valid ? _validColor : _invalidColor;
        _footprintRenderer.GetPropertyBlock(_block);
        _block.SetColor(BaseColorId, color);
        _block.SetColor(ColorId, color);
        _footprintRenderer.SetPropertyBlock(_block);
    }

    public void Hide() => gameObject.SetActive(false);
}
