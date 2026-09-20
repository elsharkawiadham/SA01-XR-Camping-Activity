using UnityEngine;
using UnityEngine.UI;

// Resolution-independent rounded UI, with no texture or downloaded artwork.
[RequireComponent(typeof(CanvasRenderer))]
public class GuideRoundedPanel : MaskableGraphic
{
    public float radius=24;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); var r=rectTransform.rect;
        float corner=Mathf.Min(radius,Mathf.Min(r.width,r.height)*0.5f);
        vh.AddVert(r.center,color,Vector2.zero);
        for(int c=0;c<4;c++)
        {
            var centre=new Vector2(c==0 || c==3 ? r.xMax-corner : r.xMin+corner,c<2 ? r.yMax-corner : r.yMin+corner);
            for(int i=0;i<=8;i++)
            {
                float angle=(c*90+i*90f/8)*Mathf.Deg2Rad;
                vh.AddVert(centre+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*corner,color,Vector2.zero);
            }
        }
        for(int i=1;i<=36;i++) vh.AddTriangle(0,i,i==36?1:i+1);
    }
}
