using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]

public class UIGradientGenerator : MaskableGraphic
{
    [SerializeField, Range(0f, 1f)]
    private float _leftAlpha = 1f;

    [SerializeField, Range(0f, 1f)]
    private float _rightAlpha = 0f;

    [SerializeField, Range(2, 64)]
    private int _segments = 32;

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();

        if (rect.width <= 0 || rect.height <= 0)
            return;

        int segments = Mathf.Max(2, _segments);

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;

            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float alpha = Mathf.Lerp(
                _leftAlpha,
                _rightAlpha,
                smoothT
            );

            Color vertexColor =
                new Color(0f, 0f, 0f, alpha) * color;

            float x = Mathf.Lerp(
                rect.xMin,
                rect.xMax,
                t
            );

            UIVertex bottom = UIVertex.simpleVert;
            bottom.position = new Vector3(x, rect.yMin);
            bottom.color = vertexColor;

            UIVertex top = UIVertex.simpleVert;
            top.position = new Vector3(x, rect.yMax);
            top.color = vertexColor;

            int index = vh.currentVertCount;

            vh.AddVert(bottom);
            vh.AddVert(top);

            if (i < segments)
            {
                vh.AddTriangle(index, index + 1, index + 3);
                vh.AddTriangle(index + 3, index + 2, index);
            }
        }
    }

    protected override void OnValidate()
    {
        base.OnValidate();

        _segments = Mathf.Clamp(_segments, 2, 64);

        SetVerticesDirty();
    }
}
