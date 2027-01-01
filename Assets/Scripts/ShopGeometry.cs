using System.Collections.Generic;
using UnityEngine;

public sealed class ShopGeometry
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<int> triangles = new List<int>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<Vector3> hull = new List<Vector3>();
    readonly List<int> hullFaces = new List<int>();
    public int VertexCount => vertices.Count;
    Vector3 origin, across, outward;
    float depth;
    static readonly Color32 Iron = new Color32(47,56,61,255);
    static readonly Color32 Glass = new Color32(60,94,105,255);
    static readonly Color32 Trim = new Color32(248,225,181,255);
    static readonly Color32[] Signs = {
        new Color32(172,48,43,255), new Color32(28,123,116,255),
        new Color32(49,79,150,255), new Color32(206,118,33,255)
    };

    public UnityEngine.Mesh Mesh(bool collision)
    {
        var points = collision ? hull : vertices;
        var result = new UnityEngine.Mesh();
        if (points.Count > 65535) result.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        result.SetVertices(points);
        result.SetTriangles(collision ? hullFaces : triangles,0);
        if (!collision)
        {
            result.SetColors(colors);
            result.RecalculateNormals();
        }
        return result;
    }

    public void Build(ShopStreet.Plan plan)
    {
        int seed = 17;
        foreach (char c in plan.id) seed = unchecked(seed*31+c);
        var random = new System.Random(seed);
        float height = plan.height > 0 ? plan.height : 6.5f + (float)random.NextDouble()*7;
        Color32 plaster = Color.HSVToRGB((float)random.NextDouble(),.15f+.32f*(float)random.NextDouble(),
                                         .65f+.3f*(float)random.NextDouble());
        var points = new ValleyMap.Point[plan.ring.Length/2];
        for (int i=0;i<points.Length;i++)
            points[i] = new ValleyMap.Point { x=plan.ring[2*i], y=plan.y, z=plan.ring[2*i+1] };
        if (!Walls(points,height,plaster) || plan.edge < 0) return;
        origin = points[plan.edge].V;
        var side = points[(plan.edge+1)%points.Length].V-origin;
        across = side.normalized;
        outward = Vector3.Cross(Vector3.up,across);
        depth = plan.depth;
        int bays = Mathf.Clamp(Mathf.RoundToInt(side.magnitude/(3.1f+(float)random.NextDouble()*1.8f)),1,10);
        float span = side.magnitude/bays;
        int floors = Mathf.Clamp(Mathf.FloorToInt(height/3),1,7);
        var sign = Signs[random.Next(Signs.Length)];
        for (int i=0;i<bays;i++)
        {
            float center = (i+.5f)*span;
            float width = span*(.74f+.2f*(float)random.NextDouble());
            if (plan.shop && height>=3)
            {
                Shutter(center,width,random.Next(3));
                Signboard(center,width,sign,random.Next(3));
                Awning(center,width,sign);
            }
            else Window(center,1.5f,width*.7f);
            for (int floor=1;floor<floors;floor++)
            {
                float baseY = floor*height/floors;
                Window(center,baseY+1.55f,Mathf.Min(width*.72f,2.2f));
                if (floor==1 || random.Next(3)==0) Balcony(center,baseY+.22f,width);
            }
        }
        if (height>4) Wires(side.magnitude,Mathf.Min(height-.25f,5.7f),random.Next(1,4));
    }

    bool Walls(ValleyMap.Point[] points,float height,Color32 paint)
    {
        int start = hull.Count;
        int firstFace = hullFaces.Count;
        int offset = vertices.Count-start;
        if (!BuildingMesh.Append(points,height,hull,hullFaces)) return false;
        for (int i=start;i<hull.Count;i++)
        {
            vertices.Add(hull[i]);
            colors.Add(paint);
        }
        for (int i=firstFace;i<hullFaces.Count;i++) triangles.Add(hullFaces[i]+offset);
        return true;
    }

    Vector3 At(float x,float y,float z) => origin+across*x+Vector3.up*y+outward*z;

    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint)
    {
        int k=vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        for(int i=0;i<4;i++) colors.Add(tint);
        triangles.Add(k); triangles.Add(k+1); triangles.Add(k+2);
        triangles.Add(k); triangles.Add(k+2); triangles.Add(k+3);
    }

    void Panel(float x,float y,float w,float h,float z,Color32 tint)
    {
        var a=At(x-w/2,y-h/2,z);
        var u=across*w;
        var v=Vector3.up*h;
        Quad(a,a+v,a+v+u,a+u,tint);
    }

    void Window(float x,float y,float width)
    {
        Panel(x,y,width,1.52f,.018f,Trim);
        Panel(x,y,width-.12f,1.38f,.028f,Glass);
        Panel(x,y,.055f,1.42f,.04f,Iron);
        Panel(x,y+.32f,width-.1f,.055f,.04f,Iron);
    }

    void Shutter(float x,float w,int style)
    {
        Panel(x,1.13f,w,2.26f,.012f,Iron);
        Panel(x,1.14f,w-.12f,2.13f,.022f,Glass);
        float top = 2.2f, drop = .55f+style*.78f;
        Panel(x,top-drop/2,w-.1f,drop,.032f,new Color32(140,151,148,255));
        for (float y=.12f;y<drop;y+=.15f) Panel(x,top-y,w-.1f,.024f,.045f,Iron);
    }

    void Signboard(float x,float w,Color32 color,int style)
    {
        Panel(x,2.68f,w,.56f,.035f,Trim);
        Panel(x,2.68f,w-.06f,.5f,.045f,color);
        // Distinct graphic shop emblems: cross, bars or stepped mountain.
        for(int i=-1;i<=1;i++)
        {
            float h = style==0 ? (i==0?.34f:.105f) : style==1 ? .13f+(i+1)*.085f : .31f-.12f*Mathf.Abs(i);
            Panel(x-w*.3f+i*.095f,2.68f,.092f,h,.055f,Trim);
        }
        Panel(x+w*.1f,2.74f,w*.48f,.075f,.055f,Trim);
        Panel(x+w*.05f,2.61f,w*.38f,.04f,.055f,Trim);
    }

    void Awning(float x,float w,Color32 color)
    {
        for(int i=0;i<7;i++)
        {
            float a=x-w/2+w*i/7, b=x-w/2+w*(i+1)/7;
            var stripe=i%2==0?color:Trim;
            Quad(At(a,2.39f,.055f),At(b,2.39f,.055f),At(b,2.15f,depth),At(a,2.15f,depth),stripe);
            Panel((a+b)/2,2.09f,b-a,.12f,depth,stripe);
        }
    }

    void Balcony(float x,float y,float w)
    {
        float a=x-w/2,b=x+w/2;
        Quad(At(a,y,0),At(b,y,0),At(b,y,depth),At(a,y,depth),Trim);
        Panel(x,y-.07f,w,.14f,depth,Trim);
        Panel(x,y+.88f,w,.055f,depth,Iron);
        for(int i=0;i<=6;i++) Panel(a+w*i/6,y+.44f,.036f,.88f,depth,Iron);
        foreach(float end in new[]{a,b})
            Quad(At(end,y+.85f,0),At(end,y+.9f,0),At(end,y+.9f,depth),At(end,y+.85f,depth),Iron);
    }

    void Wires(float width,float y,int count)
    {
        for(int line=0;line<count;line++)
        {
            float top=y-line*.12f;
            var previous=At(0,top,depth+.02f);
            for(int j=1;j<=10;j++)
            {
                float t=j*.1f;
                var next=At(width*t,top-4*t*(1-t)*Mathf.Min(.85f,width*.055f),depth+.02f);
                var thickness=Vector3.up*.025f;
                Quad(previous,previous+thickness,next+thickness,next,Iron);
                previous=next;
            }
        }
    }
}
