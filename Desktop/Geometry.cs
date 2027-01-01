using System;

namespace Lulu
{
    internal static class Mathx
    {
        public const float Pi = (float)Math.PI, Tau = 2 * Pi, Rad = Pi / 180;
        public static float Sin(float a) { return (float)Math.Sin(a); }
        public static float Cos(float a) { return (float)Math.Cos(a); }
        public static float Lerp(float a, float b, float f) { return a + (b - a) * f; }
        public static float Sat(float a) { return a < 0 ? 0 : a > 1 ? 1 : a; }
        public static float Smooth(float a, float b, float t)
        {
            float f = Sat((t - a) / (b - a));
            return f * f * (3 - 2 * f);
        }
        public static float Pow(float a, float b) { return (float)Math.Pow(a, b); }
        public static float Bell(float x, float y) { return (float)Math.Exp(-x*x-y*y); }
        public static float SignedPow(float x, float exponent) { return Math.Sign(x) * Pow(Math.Abs(x), exponent); }
    }

    // Right handed coordinates. The camera looks down -Z, soles are at Y = 0.
    internal struct V
    {
        public float X, Y, Z;
        public V(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static V operator +(V a, V b) { return new V(a.X+b.X,a.Y+b.Y,a.Z+b.Z); }
        public static V operator -(V a, V b) { return new V(a.X-b.X,a.Y-b.Y,a.Z-b.Z); }
        public static V operator *(V a, float f) { return new V(a.X*f,a.Y*f,a.Z*f); }
        public static V Cross(V a, V b) { return new V(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X); }
        public static float Dot(V a, V b) { return a.X*b.X+a.Y*b.Y+a.Z*b.Z; }
        public V Unit() { float n=Dot(this,this); return n<1e-15f?new V(0,1,0):this*(float)(1/Math.Sqrt(n)); }
        public static V Mix(V a, V b, float f) { return a+(b-a)*f; }
        public static V RGB(int c) { return new V((c>>16)&255,(c>>8)&255,c&255); }
    }

    // Column basis. Local rotations and offsets compose from left to right.
    internal struct Frame
    {
        public V O, X, Y, Z;
        public static readonly Frame I = new Frame{ X=new V(1,0,0),Y=new V(0,1,0),Z=new V(0,0,1) };
        public V Direction(V v) { return X*v.X + Y*v.Y + Z*v.Z; }
        public V Point(V p) { return O+Direction(p); }
        public Frame Transform(Frame local)
        {
            return new Frame{O=Point(local.O),X=Direction(local.X),Y=Direction(local.Y),Z=Direction(local.Z)};
        }
        public Frame Move(float x, float y, float z)
        {
            Frame f=this;
            f.O += X*x + Y*y + Z*z;
            return f;
        }
        public Frame Size(float x, float y, float z)
        {
            Frame f=this;
            f.X=X*x; f.Y=Y*y; f.Z=Z*z;
            return f;
        }
        public Frame Size(float s) { return Size(s,s,s); }
        public Frame RX(float a)
        {
            float c=Mathx.Cos(a*Mathx.Rad),s=Mathx.Sin(a*Mathx.Rad);
            Frame f=this; f.Y=Y*c+Z*s; f.Z=Z*c-Y*s; return f;
        }
        public Frame RY(float a)
        {
            float c=Mathx.Cos(a*Mathx.Rad),s=Mathx.Sin(a*Mathx.Rad);
            Frame f=this; f.X=X*c-Z*s; f.Z=Z*c+X*s; return f;
        }
        public Frame RZ(float a)
        {
            float c=Mathx.Cos(a*Mathx.Rad),s=Mathx.Sin(a*Mathx.Rad);
            Frame f=this; f.X=X*c+Y*s; f.Y=Y*c-X*s; return f;
        }
    }

    internal struct Vertex
    {
        public V P, Tint;
    }

    internal sealed class Mesh
    {
        public readonly int Across, Rows;
        public readonly Vertex[] Vertices;
        public Print Print;

        // Allocate a writable surface once for a jointed part.
        public Mesh(Mesh source)
        {
            Across=source.Across;
            Rows=source.Rows;
            Vertices=(Vertex[])source.Vertices.Clone();
        }

        // Surface generators include their endpoints, including the
        // duplicate seam needed to wrap the fabric print.
        public Mesh(int across, int rows, Func<float,float,V> surface, Func<V,V> paint)
        {
            Across=across;
            Rows=rows;
            Vertices=new Vertex[(across+1)*(rows+1)];
            for(int j=0;j<=rows;j++)
            for(int i=0;i<=across;i++)
            {
                float u=(float)i/across, v=(float)j/rows;
                V p=surface(u,v);
                Vertices[j*(across+1)+i]=new Vertex { P=p, Tint=paint==null?new V(1,1,1):paint(p) };
            }
        }

        // Print colours in the pattern coordinates of the cut fabric.
        // They stay attached to the same points as each part moves.
        public void Pattern(Func<float,float,V> dye)
        {
            for(int j=0;j<=Rows;j++)
            for(int i=0;i<=Across;i++)
                Vertices[j*(Across+1)+i].Tint=dye(i/(float)Across,j/(float)Rows);
        }

        public static Mesh Globe(int across,int rows,Func<V,V> warp,Func<V,V> paint)
        {
            return new Mesh(across,rows,delegate(float u,float v) {
                float lat=(v-.5f)*Mathx.Pi, a=u*Mathx.Tau;
                float r=Mathx.Cos(lat);
                V p=new V(r*Mathx.Sin(a),Mathx.Sin(lat),r*Mathx.Cos(a));
                return warp==null?p:warp(p);
            },paint);
        }

        // Cubic interpolation through hand-shaped horizontal sections.
        public static float Curve(float[,] rows, int col, float t)
        {
            int end=rows.GetLength(0)-1;
            t=Mathx.Sat(t)*end;
            int i=Math.Min(end-1,(int)t);
            float f=t-i;
            float p=rows[Math.Max(0,i-1),col], q=rows[i,col], r=rows[i+1,col], s=rows[Math.Min(i+2,end),col];
            return q+.5f*f*((r-p)+f*((2*p-5*q+4*r-s)+f*(3*(q-r)+s-p)));
        }
        public static Mesh Lathe(float[,] rows,int sides,int rings,Func<V,V> paint,Func<V,V> bend=null)
        {
            return new Mesh(sides,rings,delegate(float u,float v){
                float a=u*Mathx.Tau;
                V point=new V(Curve(rows,1,v)*Mathx.Sin(a),Curve(rows,0,v),
                    Curve(rows,2,v)*Mathx.Cos(a)+(rows.GetLength(1)>3?Curve(rows,3,v):0));
                return bend==null?point:bend(point);
            },paint);
        }
    }
}
