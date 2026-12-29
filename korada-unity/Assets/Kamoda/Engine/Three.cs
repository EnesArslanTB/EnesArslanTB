// The small part of a 3D library the game needs: vectors, matrices, a scene of meshes, geometry, textures and materials.
// Nothing in here knows Unity. What the graphics card has to do goes through IGpu (see Renderer.cs).
using System;
using System.Collections.Generic;

namespace Korada.Three
{
    /// <summary>Marks classes that are filled from a list of named options.</summary>
    [AttributeUsage(AttributeTargets.Class)] public sealed class OptsAttribute : Attribute { }

    public sealed class Vector2
    {
        public double x, y; public Vector2(double x = 0, double y = 0) { this.x = x; this.y = y; }
        public Vector2 set(double x, double y) { this.x = x; this.y = y; return this; }
        public Vector2 copy(Vector2 v) { x = v.x; y = v.y; return this; }
        public Vector2 clone() => new Vector2(x, y);
    }

    public sealed class Vector3
    {
        public double x, y, z; public Vector3(double x = 0, double y = 0, double z = 0) { this.x = x; this.y = y; this.z = z; }
        public Vector3 set(double x, double y, double z) { this.x = x; this.y = y; this.z = z; return this; }
        public Vector3 copy(Vector3 v) { x = v.x; y = v.y; z = v.z; return this; }
        public Vector3 clone() => new Vector3(x, y, z);
        public Vector3 add(Vector3 v) { x += v.x; y += v.y; z += v.z; return this; }
        public Vector3 sub(Vector3 v) { x -= v.x; y -= v.y; z -= v.z; return this; }
        public Vector3 subVectors(Vector3 a, Vector3 b) { x = a.x - b.x; y = a.y - b.y; z = a.z - b.z; return this; }
        public Vector3 addScaledVector(Vector3 v, double s) { x += v.x * s; y += v.y * s; z += v.z * s; return this; }
        public Vector3 multiplyScalar(double s) { x *= s; y *= s; z *= s; return this; }
        public double dot(Vector3 v) => x * v.x + y * v.y + z * v.z;
        public double lengthSq() => x * x + y * y + z * z;
        public double length() => Math.Sqrt(lengthSq());
        public Vector3 normalize() { double l = length(); if (l == 0) l = 1; return multiplyScalar(1 / l); }
        public double distanceToSquared(Vector3 v) { double a = x - v.x, b = y - v.y, c = z - v.z; return a * a + b * b + c * c; }
        public double distanceTo(Vector3 v) => Math.Sqrt(distanceToSquared(v));
        public Vector3 cross(Vector3 v) { double a = y * v.z - z * v.y, b = z * v.x - x * v.z, c = x * v.y - y * v.x; return set(a, b, c); }
        public Vector3 lerp(Vector3 v, double t) { x += (v.x - x) * t; y += (v.y - y) * t; z += (v.z - z) * t; return this; }
        public Vector3 min(Vector3 v) { x = Math.Min(x, v.x); y = Math.Min(y, v.y); z = Math.Min(z, v.z); return this; }
        public Vector3 max(Vector3 v) { x = Math.Max(x, v.x); y = Math.Max(y, v.y); z = Math.Max(z, v.z); return this; }
        public Vector3 applyMatrix4(Matrix4 m) { var e = m.elements; double w = 1 / (e[3] * x + e[7] * y + e[11] * z + e[15]); return set((e[0] * x + e[4] * y + e[8] * z + e[12]) * w, (e[1] * x + e[5] * y + e[9] * z + e[13]) * w, (e[2] * x + e[6] * y + e[10] * z + e[14]) * w); }
        public Vector3 setFromMatrixPosition(Matrix4 m) => set(m.elements[12], m.elements[13], m.elements[14]);
        public Vector3 project(Camera c) => applyMatrix4(c.matrixWorldInverse).applyMatrix4(c.projectionMatrix);
        public double[] toArray() => new[] { x, y, z };
    }

    public sealed class Vector4
    {
        public double x, y, z, w; public Vector4(double x = 0, double y = 0, double z = 0, double w = 1) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public Vector4 set(double x, double y, double z, double w) { this.x = x; this.y = y; this.z = z; this.w = w; return this; }
        public Vector4 copy(Vector4 v) { x = v.x; y = v.y; z = v.z; w = v.w; return this; }
        public Vector4 clone() => new Vector4(x, y, z, w);
    }

    public sealed class Matrix4
    {
        public readonly double[] elements = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 }; // column by column
        public Matrix4 set(double a, double b, double c, double d, double e, double f, double g, double h, double i, double j, double k, double l, double m, double n, double o, double p) { var t = elements; t[0] = a; t[4] = b; t[8] = c; t[12] = d; t[1] = e; t[5] = f; t[9] = g; t[13] = h; t[2] = i; t[6] = j; t[10] = k; t[14] = l; t[3] = m; t[7] = n; t[11] = o; t[15] = p; return this; }
        public Matrix4 identity() => set(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
        public Matrix4 copy(Matrix4 m) { Array.Copy(m.elements, elements, 16); return this; }
        public Matrix4 clone() => new Matrix4().copy(this);
        public Matrix4 multiplyScalar(double s) { for (int i = 0; i < 16; i++) elements[i] *= s; return this; }
        public Matrix4 multiply(Matrix4 m) => multiplyMatrices(this, m);
        public Matrix4 premultiply(Matrix4 m) => multiplyMatrices(m, this);
        public Matrix4 multiplyMatrices(Matrix4 a, Matrix4 b)
        {
            var p = a.elements; var q = b.elements; double a0 = p[0], a1 = p[1], a2 = p[2], a3 = p[3], a4 = p[4], a5 = p[5], a6 = p[6], a7 = p[7], a8 = p[8], a9 = p[9], a10 = p[10], a11 = p[11], a12 = p[12], a13 = p[13], a14 = p[14], a15 = p[15];
            double b0 = q[0], b1 = q[1], b2 = q[2], b3 = q[3], b4 = q[4], b5 = q[5], b6 = q[6], b7 = q[7], b8 = q[8], b9 = q[9], b10 = q[10], b11 = q[11], b12 = q[12], b13 = q[13], b14 = q[14], b15 = q[15]; var t = elements;
            t[0] = a0 * b0 + a4 * b1 + a8 * b2 + a12 * b3; t[4] = a0 * b4 + a4 * b5 + a8 * b6 + a12 * b7; t[8] = a0 * b8 + a4 * b9 + a8 * b10 + a12 * b11; t[12] = a0 * b12 + a4 * b13 + a8 * b14 + a12 * b15;
            t[1] = a1 * b0 + a5 * b1 + a9 * b2 + a13 * b3; t[5] = a1 * b4 + a5 * b5 + a9 * b6 + a13 * b7; t[9] = a1 * b8 + a5 * b9 + a9 * b10 + a13 * b11; t[13] = a1 * b12 + a5 * b13 + a9 * b14 + a13 * b15;
            t[2] = a2 * b0 + a6 * b1 + a10 * b2 + a14 * b3; t[6] = a2 * b4 + a6 * b5 + a10 * b6 + a14 * b7; t[10] = a2 * b8 + a6 * b9 + a10 * b10 + a14 * b11; t[14] = a2 * b12 + a6 * b13 + a10 * b14 + a14 * b15;
            t[3] = a3 * b0 + a7 * b1 + a11 * b2 + a15 * b3; t[7] = a3 * b4 + a7 * b5 + a11 * b6 + a15 * b7; t[11] = a3 * b8 + a7 * b9 + a11 * b10 + a15 * b11; t[15] = a3 * b12 + a7 * b13 + a11 * b14 + a15 * b15; return this;
        }
        public Matrix4 invert()
        {
            var t = elements; double n11 = t[0], n21 = t[1], n31 = t[2], n41 = t[3], n12 = t[4], n22 = t[5], n32 = t[6], n42 = t[7], n13 = t[8], n23 = t[9], n33 = t[10], n43 = t[11], n14 = t[12], n24 = t[13], n34 = t[14], n44 = t[15];
            double t11 = n23 * n34 * n42 - n24 * n33 * n42 + n24 * n32 * n43 - n22 * n34 * n43 - n23 * n32 * n44 + n22 * n33 * n44, t12 = n14 * n33 * n42 - n13 * n34 * n42 - n14 * n32 * n43 + n12 * n34 * n43 + n13 * n32 * n44 - n12 * n33 * n44, t13 = n13 * n24 * n42 - n14 * n23 * n42 + n14 * n22 * n43 - n12 * n24 * n43 - n13 * n22 * n44 + n12 * n23 * n44, t14 = n14 * n23 * n32 - n13 * n24 * n32 - n14 * n22 * n33 + n12 * n24 * n33 + n13 * n22 * n34 - n12 * n23 * n34;
            double det = n11 * t11 + n21 * t12 + n31 * t13 + n41 * t14; if (det == 0) { for (int i = 0; i < 16; i++) t[i] = 0; return this; } double d = 1 / det;
            t[0] = t11 * d; t[1] = (n24 * n33 * n41 - n23 * n34 * n41 - n24 * n31 * n43 + n21 * n34 * n43 + n23 * n31 * n44 - n21 * n33 * n44) * d; t[2] = (n22 * n34 * n41 - n24 * n32 * n41 + n24 * n31 * n42 - n21 * n34 * n42 - n22 * n31 * n44 + n21 * n32 * n44) * d; t[3] = (n23 * n32 * n41 - n22 * n33 * n41 - n23 * n31 * n42 + n21 * n33 * n42 + n22 * n31 * n43 - n21 * n32 * n43) * d;
            t[4] = t12 * d; t[5] = (n13 * n34 * n41 - n14 * n33 * n41 + n14 * n31 * n43 - n11 * n34 * n43 - n13 * n31 * n44 + n11 * n33 * n44) * d; t[6] = (n14 * n32 * n41 - n12 * n34 * n41 - n14 * n31 * n42 + n11 * n34 * n42 + n12 * n31 * n44 - n11 * n32 * n44) * d; t[7] = (n12 * n33 * n41 - n13 * n32 * n41 + n13 * n31 * n42 - n11 * n33 * n42 - n12 * n31 * n43 + n11 * n32 * n43) * d;
            t[8] = t13 * d; t[9] = (n14 * n23 * n41 - n13 * n24 * n41 - n14 * n21 * n43 + n11 * n24 * n43 + n13 * n21 * n44 - n11 * n23 * n44) * d; t[10] = (n12 * n24 * n41 - n14 * n22 * n41 + n14 * n21 * n42 - n11 * n24 * n42 - n12 * n21 * n44 + n11 * n22 * n44) * d; t[11] = (n13 * n22 * n41 - n12 * n23 * n41 - n13 * n21 * n42 + n11 * n23 * n42 + n12 * n21 * n43 - n11 * n22 * n43) * d;
            t[12] = t14 * d; t[13] = (n13 * n24 * n31 - n14 * n23 * n31 + n14 * n21 * n33 - n11 * n24 * n33 - n13 * n21 * n34 + n11 * n23 * n34) * d; t[14] = (n14 * n22 * n31 - n12 * n24 * n31 - n14 * n21 * n32 + n11 * n24 * n32 + n12 * n21 * n34 - n11 * n22 * n34) * d; t[15] = (n12 * n23 * n31 - n13 * n22 * n31 + n13 * n21 * n32 - n11 * n23 * n32 - n12 * n21 * n33 + n11 * n22 * n33) * d; return this;
        }
        public Matrix4 compose(Vector3 p, Quaternion q, Vector3 s)
        {
            double x = q.x, y = q.y, z = q.z, w = q.w, x2 = x + x, y2 = y + y, z2 = z + z, xx = x * x2, xy = x * y2, xz = x * z2, yy = y * y2, yz = y * z2, zz = z * z2, wx = w * x2, wy = w * y2, wz = w * z2; var t = elements;
            t[0] = (1 - (yy + zz)) * s.x; t[1] = (xy + wz) * s.x; t[2] = (xz - wy) * s.x; t[3] = 0; t[4] = (xy - wz) * s.y; t[5] = (1 - (xx + zz)) * s.y; t[6] = (yz + wx) * s.y; t[7] = 0; t[8] = (xz + wy) * s.z; t[9] = (yz - wx) * s.z; t[10] = (1 - (xx + yy)) * s.z; t[11] = 0; t[12] = p.x; t[13] = p.y; t[14] = p.z; t[15] = 1; return this;
        }
        public Matrix4 makePerspective(double l, double r, double t, double b, double n, double f) { double x = 2 * n / (r - l), y = 2 * n / (t - b), a = (r + l) / (r - l), c = (t + b) / (t - b), d = -(f + n) / (f - n), e = -2 * f * n / (f - n); return set(x, 0, a, 0, 0, y, c, 0, 0, 0, d, e, 0, 0, -1, 0); }
        public Matrix4 makeOrthographic(double l, double r, double t, double b, double n, double f) { double w = 1 / (r - l), h = 1 / (t - b), p = 1 / (f - n); return set(2 * w, 0, 0, -(r + l) * w, 0, 2 * h, 0, -(t + b) * h, 0, 0, -2 * p, -(f + n) * p, 0, 0, 0, 1); }
    }

    public sealed class Quaternion
    {
        public double x, y, z, w = 1; internal Action changed;
        public Quaternion(double x = 0, double y = 0, double z = 0, double w = 1) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public Quaternion set(double x, double y, double z, double w) { this.x = x; this.y = y; this.z = z; this.w = w; return this; }
        public Quaternion copy(Quaternion q) => set(q.x, q.y, q.z, q.w);
        public Quaternion clone() => new Quaternion(x, y, z, w);
        internal void From(Euler e)
        {
            double c1 = Math.Cos(e.x / 2), c2 = Math.Cos(e.y / 2), c3 = Math.Cos(e.z / 2), s1 = Math.Sin(e.x / 2), s2 = Math.Sin(e.y / 2), s3 = Math.Sin(e.z / 2);
            if (e.order == "YXZ") { x = s1 * c2 * c3 + c1 * s2 * s3; y = c1 * s2 * c3 - s1 * c2 * s3; z = c1 * c2 * s3 - s1 * s2 * c3; w = c1 * c2 * c3 + s1 * s2 * s3; } else if (e.order == "XYZ") { x = s1 * c2 * c3 + c1 * s2 * s3; y = c1 * s2 * c3 - s1 * c2 * s3; z = c1 * c2 * s3 + s1 * s2 * c3; w = c1 * c2 * c3 - s1 * s2 * s3; } else throw new Exception("Euler order " + e.order);
        }
    }

    public sealed class Euler
    {
        readonly Quaternion q; public double x, y, z; public string order = "XYZ"; internal Euler(Quaternion q) { this.q = q; }
        public Euler set(double x, double y, double z, string order = null) { this.x = x; this.y = y; this.z = z; if (order != null) this.order = order; q.From(this); return this; }
    }

    public sealed class Sphere
    {
        public Vector3 center; public double radius; public Sphere(Vector3 c = null, double r = -1) { center = c ?? new Vector3(); radius = r; }
        public Sphere clone() => new Sphere(center.clone(), radius);
        public Sphere set(Vector3 c, double r) { center.copy(c); radius = r; return this; }
    }
    public sealed class Box3
    {
        public Vector3 min, max; public Box3(Vector3 a = null, Vector3 b = null) { min = a ?? new Vector3(1e300, 1e300, 1e300); max = b ?? new Vector3(-1e300, -1e300, -1e300); }
        public Box3 clone() => new Box3(min.clone(), max.clone());
        public Vector3 getSize(Vector3 o) => o.set(max.x - min.x, max.y - min.y, max.z - min.z);
        public Vector3 getCenter(Vector3 o) => o.set((max.x + min.x) / 2, (max.y + min.y) / 2, (max.z + min.z) / 2);
    }
    public sealed class Plane { public Vector3 normal = new Vector3(1, 0, 0); public double constant; internal void Set(double a, double b, double c, double d) { double l = 1 / Math.Sqrt(a * a + b * b + c * c); normal.set(a * l, b * l, c * l); constant = d * l; } }
    public sealed class Frustum
    {
        public readonly Plane[] planes = { new Plane(), new Plane(), new Plane(), new Plane(), new Plane(), new Plane() };
        public Frustum setFromProjectionMatrix(Matrix4 m) { var e = m.elements; planes[0].Set(e[3] - e[0], e[7] - e[4], e[11] - e[8], e[15] - e[12]); planes[1].Set(e[3] + e[0], e[7] + e[4], e[11] + e[8], e[15] + e[12]); planes[2].Set(e[3] + e[1], e[7] + e[5], e[11] + e[9], e[15] + e[13]); planes[3].Set(e[3] - e[1], e[7] - e[5], e[11] - e[9], e[15] - e[13]); planes[4].Set(e[3] - e[2], e[7] - e[6], e[11] - e[10], e[15] - e[14]); planes[5].Set(e[3] + e[2], e[7] + e[6], e[11] + e[10], e[15] + e[14]); return this; }
        public bool intersectsSphere(Sphere s) { var c = s.center; foreach (var p in planes) if (p.normal.x * c.x + p.normal.y * c.y + p.normal.z * c.z + p.constant < -s.radius) return false; return true; }
        public bool intersectsBox(Box3 b) { foreach (var p in planes) { var n = p.normal; if (n.x * (n.x > 0 ? b.max.x : b.min.x) + n.y * (n.y > 0 ? b.max.y : b.min.y) + n.z * (n.z > 0 ? b.max.z : b.min.z) + p.constant < 0) return false; } return true; }
    }

    public class Object3D
    {
        static int ids; public readonly int id = ++ids; public string name = ""; public Object3D parent; public readonly Arr<Object3D> children = new Arr<Object3D>();
        public readonly Vector3 position = new Vector3(), scale = new Vector3(1, 1, 1); public readonly Quaternion quaternion = new Quaternion(); public readonly Euler rotation; public readonly Matrix4 matrix = new Matrix4(), matrixWorld = new Matrix4();
        public bool matrixAutoUpdate = true, matrixWorldAutoUpdate = true, visible = true, frustumCulled = true; public double renderOrder; public object userData;
        public Object3D() { rotation = new Euler(quaternion); }
        public Object3D add(params Object3D[] l) { foreach (var o in l) { o.parent?.remove(o); o.parent = this; children.push(o); } return this; }
        public Object3D remove(params Object3D[] l) { foreach (var o in l) { int i = children.indexOf(o); if (i >= 0) { children.splice(i, 1); o.parent = null; } } return this; }
        public void updateMatrix() => matrix.compose(position, quaternion, scale);
        public virtual void updateMatrixWorld(bool force = false) { if (matrixAutoUpdate) updateMatrix(); if (matrixWorldAutoUpdate) { if (parent == null) matrixWorld.copy(matrix); else matrixWorld.multiplyMatrices(parent.matrixWorld, matrix); } foreach (var c in children) c.updateMatrixWorld(force); }
        public Vector3 getWorldDirection(Vector3 o) { updateMatrixWorld(); var e = matrixWorld.elements; int s = this is Camera ? -1 : 1; return o.set(e[8] * s, e[9] * s, e[10] * s).normalize(); }
        /// <summary>Turns to a point; a camera looks along its negative z axis, everything else along the positive one.</summary>
        public void lookAt(double x, double y, double z)
        {
            double a = position.x - x, b = position.y - y, c = position.z - z; if (!(this is Camera)) { a = -a; b = -b; c = -c; } double l = Math.Sqrt(a * a + b * b + c * c); if (l == 0) { c = 1; l = 1; } a /= l; b /= l; c /= l;
            double e = c, g = -a, h = Math.Sqrt(e * e + g * g); if (h < 1e-9) { c += 1e-4; l = Math.Sqrt(a * a + b * b + c * c); a /= l; b /= l; c /= l; e = c; g = -a; h = Math.Sqrt(e * e + g * g); } e /= h; g /= h; // to the right: (e, 0, g)
            double m = b * g, n = c * e - a * g, o = -b * e, t = e + n + c; // upwards: (m, n, o)
            if (t > 0) { double s = 0.5 / Math.Sqrt(t + 1); quaternion.set((o - b) * s, (a - g) * s, (0 - m) * s, 0.25 / s); }
            else if (e > n && e > c) { double s = 2 * Math.Sqrt(1 + e - n - c); quaternion.set(0.25 * s, (m + 0) / s, (a + g) / s, (o - b) / s); }
            else if (n > c) { double s = 2 * Math.Sqrt(1 + n - e - c); quaternion.set((m + 0) / s, 0.25 * s, (b + o) / s, (a - g) / s); }
            else { double s = 2 * Math.Sqrt(1 + c - e - n); quaternion.set((a + g) / s, (b + o) / s, 0.25 * s, (0 - m) / s); }
        }
        public void traverse(Action<Object3D> f) { f(this); foreach (var c in children) c.traverse(f); }
    }
    public sealed class Scene : Object3D { }
    public sealed class Mesh : Object3D
    {
        public BufferGeometry geometry; public Material material; public Uniforms own; // own: for the owner's use
        public Mesh(BufferGeometry g = null, Material m = null) { geometry = g ?? new BufferGeometry(); material = m; }
    }
    public class Camera : Object3D
    {
        public readonly Matrix4 projectionMatrix = new Matrix4(), projectionMatrixInverse = new Matrix4(), matrixWorldInverse = new Matrix4();
        public override void updateMatrixWorld(bool force = false) { base.updateMatrixWorld(force); matrixWorldInverse.copy(matrixWorld).invert(); }
        public virtual void updateProjectionMatrix() { }
    }
    public sealed class PerspectiveCamera : Camera
    {
        public double fov, aspect, near, far, zoom = 1;
        public PerspectiveCamera(double fov = 50, double aspect = 1, double near = 0.1, double far = 2000) { this.fov = fov; this.aspect = aspect; this.near = near; this.far = far; updateProjectionMatrix(); }
        public override void updateProjectionMatrix() { double t = near * Math.Tan(Math.PI / 180 * 0.5 * fov) / zoom, h = 2 * t, w = aspect * h, l = -0.5 * w; projectionMatrix.makePerspective(l, l + w, t, t - h, near, far); projectionMatrixInverse.copy(projectionMatrix).invert(); }
    }
    public sealed class OrthographicCamera : Camera
    {
        public double left, right, top, bottom, near, far;
        public OrthographicCamera(double left = -1, double right = 1, double top = 1, double bottom = -1, double near = 0.1, double far = 2000) { this.left = left; this.right = right; this.top = top; this.bottom = bottom; this.near = near; this.far = far; updateProjectionMatrix(); }
        public override void updateProjectionMatrix() { projectionMatrix.makeOrthographic(left, right, top, bottom, near, far); projectionMatrixInverse.copy(projectionMatrix).invert(); }
    }

    // ---- geometry
    /// <summary>A block of numbers that lives on the graphics card too.</summary>
    public class GpuArray
    {
        public Array array; public int version = 1, usage = THREE.StaticDrawUsage; public object gpu; public int from = 0, upto = -1; // range to send, all if upto < 0
        public bool needsUpdate { set { if (value) version++; } }
        public void setUsage(int u) => usage = u;
        public void clearUpdateRanges() { from = 0; upto = -1; }
        public void addUpdateRange(double start, double count) { int s = (int)start, e = s + (int)count; if (upto < 0) { from = s; upto = e; } else { from = Math.Min(from, s); upto = Math.Max(upto, e); } }
    }
    public class BufferAttribute : GpuArray
    {
        public int itemSize; public bool normalized; public InterleavedBuffer data; public int offset, divisor; int fixedCount = -1;
        public BufferAttribute(Array array, double itemSize, bool normalized = false) { this.array = array; this.itemSize = (int)itemSize; this.normalized = normalized; }
        public int count => fixedCount >= 0 ? fixedCount : data != null ? data.array.Length / data.stride : array.Length / itemSize;
        /// <summary>The block that holds the numbers: its own or a shared one.</summary>
        public GpuArray Store => data ?? (GpuArray)this;
        public BufferAttribute clone() => new BufferAttribute((Array)array.Clone(), itemSize, normalized) { divisor = divisor };
    }
    public sealed class Float32BufferAttribute : BufferAttribute { public Float32BufferAttribute(double[] a, double n) : base(JS.F32(a), n) { } public Float32BufferAttribute(Arr<double> a, double n) : base(JS.F32(a), n) { } public Float32BufferAttribute(float[] a, double n) : base(a, n) { } }
    public sealed class InstancedBufferAttribute : BufferAttribute { public InstancedBufferAttribute(Array a, double n, bool normalized = false, double every = 1) : base(a, n, normalized) { divisor = (int)every; } }
    public class InterleavedBuffer : GpuArray { public int stride, divisor; public InterleavedBuffer(Array a, double stride) { array = a; this.stride = (int)stride; } }
    public sealed class InstancedInterleavedBuffer : InterleavedBuffer { public InstancedInterleavedBuffer(Array a, double stride, double every = 1) : base(a, stride) { divisor = (int)every; } }
    public sealed class InterleavedBufferAttribute : BufferAttribute { public InterleavedBufferAttribute(InterleavedBuffer b, double n, double offset, bool normalized = false) : base(b.array, n, normalized) { data = b; this.offset = (int)offset; divisor = b.divisor; } }
    public sealed class DrawRange { public double start, count = double.PositiveInfinity; }
    public class BufferGeometry
    {
        static int ids; public readonly int id = ++ids; public string name = ""; public readonly Dict<BufferAttribute> attributes = new Dict<BufferAttribute>(); public BufferAttribute index; public Sphere boundingSphere; public Box3 boundingBox; public readonly DrawRange drawRange = new DrawRange(); public double instanceCount = double.PositiveInfinity; public object gpu, userData; public static Action<BufferGeometry> onDispose;
        public BufferGeometry setAttribute(string k, BufferAttribute a) { attributes[k] = a; return this; }
        public BufferAttribute getAttribute(string k) => attributes[k];
        public BufferGeometry setIndex(BufferAttribute a) { index = a; return this; }
        public BufferGeometry setIndex(Arr<double> l) => setIndex(l.arr());
        public BufferGeometry setIndex(double[] l) { double m = 0; foreach (double x in l) if (x > m) m = x; index = m >= 65535 ? new BufferAttribute(JS.U32(l), 1) : new BufferAttribute(JS.U16(l), 1); return this; }
        public void setDrawRange(double s, double n) { drawRange.start = s; drawRange.count = n; }
        public void computeBoundingBox()
        {
            var p = (float[])attributes["position"].array; int n = attributes["position"].itemSize; double a = 1e300, b = 1e300, c = 1e300, d = -1e300, e = -1e300, f = -1e300;
            for (int i = 0; i < p.Length; i += n) { double x = p[i], y = p[i + 1], z = n > 2 ? p[i + 2] : 0; if (x < a) a = x; if (x > d) d = x; if (y < b) b = y; if (y > e) e = y; if (z < c) c = z; if (z > f) f = z; } boundingBox = new Box3(new Vector3(a, b, c), new Vector3(d, e, f));
        }
        public void computeBoundingSphere()
        {
            var p = (float[])attributes["position"].array; int n = attributes["position"].itemSize; if (p.Length == 0) { boundingSphere = new Sphere(new Vector3(), 0); return; } var keep = boundingBox; computeBoundingBox(); var c = boundingBox.getCenter(new Vector3()); boundingBox = keep; double m = 0;
            for (int i = 0; i < p.Length; i += n) { double x = p[i] - c.x, y = p[i + 1] - c.y, z = (n > 2 ? p[i + 2] : 0) - c.z; m = Math.Max(m, x * x + y * y + z * z); } boundingSphere = new Sphere(c, Math.Sqrt(m));
        }
        public void dispose() => onDispose?.Invoke(this);
        public BufferGeometry clone() { var g = new BufferGeometry(); foreach (var kv in attributes) g.setAttribute(kv._0, kv._1.clone()); g.index = index?.clone(); g.boundingSphere = boundingSphere == null ? null : new Sphere(boundingSphere.center.clone(), boundingSphere.radius); g.boundingBox = boundingBox == null ? null : new Box3(boundingBox.min.clone(), boundingBox.max.clone()); g.drawRange.start = drawRange.start; g.drawRange.count = drawRange.count; return g; }
    }
    public sealed class InstancedBufferGeometry : BufferGeometry { }
    /// <summary>Several shapes with the same kinds of numbers joined to one.</summary>
    public static class Geo
    {
        /// <summary>The numbers of an attribute, to read or to change them.</summary>
        public static float[] F(BufferAttribute a) => (float[])a.array;
        public static byte[] U8(BufferAttribute a) => (byte[])a.array;
        public static sbyte[] I8(BufferAttribute a) => (sbyte[])a.array;
        /// <summary>A copy of the corner numbers of a shape, or nothing when it has none.</summary>
        public static uint[] Ix(BufferGeometry g) { if (g.index == null) return null; if (g.index.array is uint[] u) return (uint[])u.Clone(); var s = (ushort[])g.index.array; var r = new uint[s.Length]; for (int i = 0; i < r.Length; i++) r[i] = s[i]; return r; }
        public static Box3 Box(BufferGeometry g) { if (g.boundingBox == null) g.computeBoundingBox(); return g.boundingBox; }
        /// <summary>The same uniforms (not copies) under their names, and some more.</summary>
        public static Uniforms Pick(Uniforms from, string[] names, Uniforms extra) { var o = new Uniforms(); foreach (var k in names) o[k] = from[k]; if (extra != null) o.assign(extra); return o; }
        public static Array Join(IEnumerable<BufferGeometry> l, string k) { int n = 0; Type t = null; foreach (var g in l) { var a = g.attributes[k].array; n += a.Length; t = a.GetType().GetElementType(); } var o = Array.CreateInstance(t, n); n = 0; foreach (var g in l) { var a = g.attributes[k].array; Array.Copy(a, 0, o, n, a.Length); n += a.Length; } return o; }
        public static Array JoinIndex(IEnumerable<BufferGeometry> l) { int nv = 0, ni = 0; foreach (var g in l) { nv += g.attributes["position"].count; ni += g.index.count; } var o = new uint[ni]; ni = 0; nv = 0; foreach (var g in l) { if (g.index.array is ushort[] s) foreach (var x in s) o[ni++] = (uint)(x + nv); else foreach (var x in (uint[])g.index.array) o[ni++] = (uint)(x + nv); nv += g.attributes["position"].count; } return nv > 65535 ? (Array)o : JS.U16(o); }
    }
    [Opts] public sealed class AttrDefaults { public double[] color, layer, uv; }

    // ---- textures
    public class Texture
    {
        static int ids; public readonly int id = ++ids; public string name = ""; public int width, height, depth = 1, format = THREE.RGBAFormat, type = THREE.UnsignedByteType, minFilter = THREE.LinearMipmapLinearFilter, magFilter = THREE.LinearFilter, wrapS = THREE.ClampToEdgeWrapping, wrapT = THREE.ClampToEdgeWrapping, wrapR = THREE.ClampToEdgeWrapping, compareFunction; public double anisotropy = 1; public bool generateMipmaps, flipY; public int version; public object gpu, userData; public RenderTarget target; public Array data; public static Action<Texture> onDispose;
        public bool needsUpdate { set { if (value) version++; } }
        public void dispose() => onDispose?.Invoke(this);
    }
    public sealed class DataTexture : Texture { public DataTexture(Array data, double w, double h, int format = THREE.RGBAFormat, int type = THREE.UnsignedByteType) { this.data = data; width = (int)w; height = (int)h; this.format = format; this.type = type; minFilter = magFilter = THREE.NearestFilter; } }
    public sealed class DepthTexture : Texture { public DepthTexture(double w, double h, int type = THREE.UnsignedIntType) { width = (int)w; height = (int)h; this.type = type; format = THREE.DepthFormat; minFilter = magFilter = THREE.NearestFilter; } }
    /// <summary>Layers of tiles of the same size, block compressed. Filled by the host.</summary>
    public sealed class DataArrayTexture : Texture { public bool srgb; public DataArrayTexture(double w, double h, double layers) { width = (int)w; height = (int)h; depth = (int)layers; } }

    [Opts] public sealed class TargetOpts { public int type = THREE.UnsignedByteType, format = THREE.RGBAFormat, minFilter = THREE.LinearFilter, magFilter = THREE.LinearFilter, wrapS = THREE.ClampToEdgeWrapping, wrapT = THREE.ClampToEdgeWrapping, count = 1; public bool depthBuffer = true, generateMipmaps; public DepthTexture depthTexture; public string colorSpace; }
    public class RenderTarget
    {
        public int width, height, depth = 1; public Texture[] textures; public Texture texture => textures[0]; public DepthTexture depthTexture; public bool depthBuffer; public readonly Vector4 viewport, scissor; public bool scissorTest; public object gpu; public static Action<RenderTarget> onDispose;
        public RenderTarget(double w, double h, TargetOpts o = null) { o ??= new TargetOpts(); width = (int)w; height = (int)h; viewport = new Vector4(0, 0, w, h); scissor = new Vector4(0, 0, w, h); depthBuffer = o.depthBuffer; depthTexture = o.depthTexture; textures = new Texture[o.count]; for (int i = 0; i < o.count; i++) textures[i] = new Texture { width = width, height = height, format = o.format, type = o.type, minFilter = o.minFilter, magFilter = o.magFilter, wrapS = o.wrapS, wrapT = o.wrapT, generateMipmaps = o.generateMipmaps, target = this }; if (depthTexture != null) depthTexture.target = this; }
        public void dispose() => onDispose?.Invoke(this);
    }
    public sealed class WebGLRenderTarget : RenderTarget { public WebGLRenderTarget(double w, double h, TargetOpts o = null) : base(w, h, o) { } }
    public sealed class WebGL3DRenderTarget : RenderTarget { public WebGL3DRenderTarget(double w, double h, double d, TargetOpts o = null) : base(w, h, o) { depth = (int)d; texture.depth = depth; } }

    // ---- materials
    public abstract class Uniform { public abstract object Raw { get; set; } }
    /// <summary>One value a shader reads. Several materials can share it.</summary>
    public sealed class Uniform<T> : Uniform { public T value; public Uniform() { } public Uniform(T v) { value = v; } public override object Raw { get => value; set => this.value = (T)value; } }
    public sealed class Uniforms : JMap<string, Uniform>
    {
        public Uniforms() { } public Uniforms(params Uniforms[] l) { foreach (var u in l) if (u != null) foreach (var p in u) set(p._0, p._1); }
        public Uniform<T> U<T>(string k) { var u = get(k); if (u == null) return null; return u as Uniform<T> ?? throw new InvalidCastException("uniform " + k + " holds " + u.GetType()); }
        public Uniform this[string k] { get => get(k); set => set(k, value); }
        public Uniforms assign(Uniforms o) { if (o != null) foreach (var p in o) set(p._0, p._1); return this; }
        public void Add(string k, Uniform u) => set(k, u);
    }
    [Opts] public sealed class MatOpts
    {
        public string glslVersion, vertexShader = "", fragmentShader = "", name; public Uniforms uniforms; public Dict<string> defines; public int side = THREE.FrontSide, depthFunc = THREE.LessEqualDepth, blending = THREE.NormalBlending, blendSrc = THREE.SrcAlphaFactor, blendDst = THREE.OneMinusSrcAlphaFactor, blendEquation = THREE.AddEquation; public bool transparent, depthTest = true, depthWrite = true, colorWrite = true;
        public MatOpts() { } public MatOpts(MatOpts o) { if (o == null) return; glslVersion = o.glslVersion; vertexShader = o.vertexShader; fragmentShader = o.fragmentShader; name = o.name; uniforms = o.uniforms; defines = o.defines; side = o.side; depthFunc = o.depthFunc; blending = o.blending; blendSrc = o.blendSrc; blendDst = o.blendDst; blendEquation = o.blendEquation; transparent = o.transparent; depthTest = o.depthTest; depthWrite = o.depthWrite; colorWrite = o.colorWrite; }
        static readonly MatOpts plain = new MatOpts();
        /// <summary>The first one, changed by what is set in the second one.</summary>
        public MatOpts(MatOpts a, MatOpts o) : this(a)
        {
            if (o == null) return; glslVersion = o.glslVersion ?? glslVersion; if (o.vertexShader != plain.vertexShader) vertexShader = o.vertexShader; if (o.fragmentShader != plain.fragmentShader) fragmentShader = o.fragmentShader; name = o.name ?? name; uniforms = o.uniforms ?? uniforms; defines = o.defines ?? defines; if (o.side != plain.side) side = o.side; if (o.depthFunc != plain.depthFunc) depthFunc = o.depthFunc; if (o.blending != plain.blending) blending = o.blending; if (o.blendSrc != plain.blendSrc) blendSrc = o.blendSrc; if (o.blendDst != plain.blendDst) blendDst = o.blendDst; if (o.blendEquation != plain.blendEquation) blendEquation = o.blendEquation;
            if (o.transparent) transparent = true; if (!o.depthTest) depthTest = false; if (!o.depthWrite) depthWrite = false; if (!o.colorWrite) colorWrite = false;
        }
    }
    public class Material
    {
        static int ids; public readonly int id = ++ids; public string name = ""; public string vertexShader, fragmentShader; public Uniforms uniforms; public Dict<string> defines; public int side, depthFunc, blending, blendSrc, blendDst, blendEquation; public bool transparent, depthTest, depthWrite, colorWrite, visible = true, uniformsNeedUpdate; public Material depth; public object gpu, userData;
        public AttrDefaults defaultAttributeValues; // what shapes without colour, layer or texture place get
        protected Material(MatOpts o) { name = o.name ?? ""; vertexShader = o.vertexShader; fragmentShader = o.fragmentShader; uniforms = o.uniforms ?? new Uniforms(); defines = o.defines; side = o.side; depthFunc = o.depthFunc; blending = o.blending; blendSrc = o.blendSrc; blendDst = o.blendDst; blendEquation = o.blendEquation; transparent = o.transparent; depthTest = o.depthTest; depthWrite = o.depthWrite; colorWrite = o.colorWrite; }
        public void dispose() { }
    }
    public sealed class RawShaderMaterial : Material { public RawShaderMaterial(MatOpts o) : base(o) { } }

    public static class ShapeUtils
    {
        /// <summary>Cuts a closed outline without holes into triangles.</summary>
        public static int[][] triangulateShape(Vector2[] c, Vector2[][] holes = null) { var t = Earcut.Run(c); var r = new int[t.Count / 3][]; for (int i = 0; i < r.Length; i++) r[i] = new[] { t[i * 3], t[i * 3 + 1], t[i * 3 + 2] }; return r; }
    }

    public static class DataUtils
    {
        public static ushort toHalfFloat(double v) { v = Math.Max(-65504, Math.Min(65504, v)); return Half((float)v); }
        static ushort Half(float f) { int x = BitConverter.ToInt32(BitConverter.GetBytes(f), 0), e = (x >> 23) & 0x1ff; return (ushort)(Base(e) + ((x & 0x007fffff) >> Shift(e))); }
        static int Base(int i) { int s = i >= 256 ? 0x8000 : 0, e = (i & 255) - 127; return e < -27 ? s : e < -14 ? (0x0400 >> (-e - 14)) | s : e <= 15 ? ((e + 15) << 10) | s : 0x7c00 | s; }
        static int Shift(int i) { int e = (i & 255) - 127; return e < -27 ? 24 : e < -14 ? -e - 1 : e <= 15 ? 13 : e < 128 ? 24 : 13; }
    }

    public static class THREE
    {
        public const int NoBlending = 0, NormalBlending = 1, AdditiveBlending = 2, CustomBlending = 5, FrontSide = 0, BackSide = 1, DoubleSide = 2, AddEquation = 100, ZeroFactor = 200, OneFactor = 201, SrcColorFactor = 202, OneMinusSrcColorFactor = 203, SrcAlphaFactor = 204, OneMinusSrcAlphaFactor = 205, DstAlphaFactor = 206, OneMinusDstAlphaFactor = 207, DstColorFactor = 208;
        public const int AlwaysDepth = 1, LessDepth = 2, LessEqualDepth = 3, EqualDepth = 4, GreaterEqualDepth = 5, GreaterDepth = 6, LessEqualCompare = 515, RepeatWrapping = 1000, ClampToEdgeWrapping = 1001, MirroredRepeatWrapping = 1002, NearestFilter = 1003, LinearFilter = 1006, LinearMipmapNearestFilter = 1007, LinearMipmapLinearFilter = 1008;
        public const int UnsignedByteType = 1009, UnsignedIntType = 1014, FloatType = 1015, HalfFloatType = 1016, RGBAFormat = 1023, DepthFormat = 1026, RedFormat = 1028, RGFormat = 1030, StaticDrawUsage = 35044, DynamicDrawUsage = 35048;
        public const int NoToneMapping = 0;
        public const string GLSL3 = "300 es", NoColorSpace = "", LinearSRGBColorSpace = "srgb-linear", SRGBColorSpace = "srgb";
    }

    static class Earcut
    {
        sealed class Node { public int i; public double x, y; public Node prev, next; }
        public static List<int> Run(Vector2[] c)
        {
            var o = new List<int>(); int n = c.Length; if (n < 3) return o; double sum = 0; for (int i = 0, j = n - 1; i < n; j = i++) sum += (c[j].x - c[i].x) * (c[i].y + c[j].y); Node last = null; // clockwise ring as the library builds it
            if (sum > 0) for (int i = 0; i < n; i++) last = Put(i, c[i], last); else for (int i = n - 1; i >= 0; i--) last = Put(i, c[i], last); if (last != null && last.x == last.next.x && last.y == last.next.y) { Cut(last); last = last.next; } Ears(last, o, 0); return o;
        }
        static Node Put(int i, Vector2 p, Node last) { var q = new Node { i = i, x = p.x, y = p.y }; if (last == null) { q.prev = q; q.next = q; } else { q.next = last.next; q.prev = last; last.next.prev = q; last.next = q; } return q; }
        static void Cut(Node p) { p.next.prev = p.prev; p.prev.next = p.next; }
        static double Area(Node p, Node q, Node r) => (q.y - p.y) * (r.x - q.x) - (q.x - p.x) * (r.y - q.y);
        static bool In(double ax, double ay, double bx, double by, double cx, double cy, double px, double py) => (cx - px) * (ay - py) >= (ax - px) * (cy - py) && (ax - px) * (by - py) >= (bx - px) * (ay - py) && (bx - px) * (cy - py) >= (cx - px) * (by - py);
        static bool Ear(Node e) { Node a = e.prev, b = e, c = e.next; if (Area(a, b, c) >= 0) return false; for (var p = c.next; p != a; p = p.next) if (In(a.x, a.y, b.x, b.y, c.x, c.y, p.x, p.y) && !(a.x == p.x && a.y == p.y) && Area(p.prev, p, p.next) >= 0) return false; return true; }
        static Node Filter(Node s, Node e = null) { if (s == null) return s; if (e == null) e = s; var p = s; bool again; do { again = false; if ((p.x == p.next.x && p.y == p.next.y) || Area(p.prev, p, p.next) == 0) { Cut(p); p = e = p.prev; if (p == p.next) break; again = true; } else p = p.next; } while (again || p != e); return e; }
        static void Ears(Node ear, List<int> o, int pass)
        {
            if (ear == null) return; var stop = ear; while (ear.prev != ear.next) { Node p = ear.prev, n = ear.next; if (Ear(ear)) { o.Add(p.i); o.Add(ear.i); o.Add(n.i); Cut(ear); ear = n.next; stop = n.next; continue; } ear = n; if (ear == stop) { if (pass == 0) Ears(Filter(ear), o, 1); else if (pass == 1) { ear = Cure(Filter(ear), o); Ears(ear, o, 2); } else Split(ear, o); break; } }
        }
        static bool Same(Node a, Node b) => a.x == b.x && a.y == b.y; static int Sg(double x) => x > 0 ? 1 : x < 0 ? -1 : 0;
        static bool On(Node p, Node q, Node r) => q.x <= Math.Max(p.x, r.x) && q.x >= Math.Min(p.x, r.x) && q.y <= Math.Max(p.y, r.y) && q.y >= Math.Min(p.y, r.y);
        static bool Hit(Node p1, Node q1, Node p2, Node q2) { int a = Sg(Area(p1, q1, p2)), b = Sg(Area(p1, q1, q2)), c = Sg(Area(p2, q2, p1)), d = Sg(Area(p2, q2, q1)); return (a != b && c != d) || (a == 0 && On(p1, p2, q1)) || (b == 0 && On(p1, q2, q1)) || (c == 0 && On(p2, p1, q2)) || (d == 0 && On(p2, q1, q2)); }
        static bool Inside(Node a, Node b) => Area(a.prev, a, a.next) < 0 ? Area(a, b, a.next) >= 0 && Area(a, a.prev, b) >= 0 : Area(a, b, a.prev) < 0 || Area(a, a.next, b) < 0;
        static Node Cure(Node s, List<int> o) { var p = s; do { Node a = p.prev, b = p.next.next; if (!Same(a, b) && Hit(a, p, p.next, b) && Inside(a, b) && Inside(b, a)) { o.Add(a.i); o.Add(p.i); o.Add(b.i); Cut(p); Cut(p.next); p = s = b; } p = p.next; } while (p != s); return Filter(p); }
        static void Split(Node s, List<int> o)
        {
            var a = s; do { for (var b = a.next.next; b != a.prev; b = b.next) if (a.i != b.i && Valid(a, b)) { var c = Bridge(a, b); a = Filter(a, a.next); c = Filter(c, c.next); Ears(a, o, 0); Ears(c, o, 0); return; } a = a.next; } while (a != s);
        }
        static bool Valid(Node a, Node b) { if (a.next.i == b.i || a.prev.i == b.i) return false; var p = a; do { if (p.i != a.i && p.next.i != a.i && p.i != b.i && p.next.i != b.i && Hit(p, p.next, a, b)) return false; p = p.next; } while (p != a); if (!(Inside(a, b) && Inside(b, a))) return false; p = a; bool ins = false; double px = (a.x + b.x) / 2, py = (a.y + b.y) / 2; do { if ((p.y > py) != (p.next.y > py) && p.next.y != p.y && px < (p.next.x - p.x) * (py - p.y) / (p.next.y - p.y) + p.x) ins = !ins; p = p.next; } while (p != a); return ins; }
        static Node Bridge(Node a, Node b) { var a2 = new Node { i = a.i, x = a.x, y = a.y }; var b2 = new Node { i = b.i, x = b.x, y = b.y }; Node an = a.next, bp = b.prev; a.next = b; b.prev = a; a2.next = an; an.prev = a2; b2.next = a2; a2.prev = b2; bp.next = b2; b2.prev = bp; return b2; }
    }
}
