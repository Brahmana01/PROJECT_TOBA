using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Procedural polygon graphic untuk atap rumah adat dan siluet pegunungan.
/// Tidak membutuhkan Sprite, Texture, atau file gambar eksternal.
/// </summary>
public class TobaPolygonGraphic : MaskableGraphic
{
    public Vector2[] points;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (points == null || points.Length < 3)
            return;

        // Fan triangulation dari titik tengah; polygon yang digunakan
        // pada SettingScreen dibentuk sebagai polygon convex.
        vh.AddVert(Vector3.zero, color, Vector2.zero);

        for (int i = 0; i < points.Length; i++)
            vh.AddVert(points[i], color, Vector2.zero);

        for (int i = 0; i < points.Length; i++)
        {
            int next = ((i + 1) % points.Length) + 1;
            vh.AddTriangle(0, i + 1, next);
        }
    }
}
