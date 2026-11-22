using UnityEngine;

namespace DragonIslandReborn.Art.FireDragon
{
    /// <summary>
    /// Reusable zero-GC subdivided single-pose mesh renderer for authored dragon pose sheets.
    /// Renders exactly ONE crisp authored sprite via Unity's standard Sprites/Default shader
    /// (zero optical-flow warping, zero cross-frame ghosting) while applying smooth 60fps
    /// ground-locked breathing, momentum shear, volume-preserving squash-and-stretch, and
    /// subtle aerial tail-lag flex.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DragonPoseMeshRenderer : MonoBehaviour
    {
        public const int GridColumns = 8;
        public const int GridRows = 8;
        const int VertexCount = (GridColumns + 1) * (GridRows + 1);
        const int TriangleIndexCount = GridColumns * GridRows * 6;

        static readonly int MainTexPropId = Shader.PropertyToID("_MainTex");
        static readonly int ColorPropId = Shader.PropertyToID("_Color");

        static Material sharedSpriteMaterial;

        MeshFilter meshFilter;
        MeshRenderer meshRenderer;
        Mesh mesh;
        MaterialPropertyBlock propertyBlock;

        readonly Vector3[] vertices = new Vector3[VertexCount];
        readonly Vector2[] uvs = new Vector2[VertexCount];
        readonly Color[] colors = new Color[VertexCount];

        Sprite currentSprite;
        Color currentTint = Color.white;
        PoseMotionSample lastMotion = PoseMotionSample.Identity(true);
        Vector2 spriteMin;
        Vector2 spriteSize;
        bool initialized;

        public Sprite CurrentSprite => currentSprite;
        public MeshRenderer Renderer => meshRenderer;
        public Material SharedMaterial => meshRenderer != null ? meshRenderer.sharedMaterial : null;
        public PoseMotionSample LastAppliedMotion => lastMotion;

        public void Initialize(int sortingOrder)
        {
            if (initialized) return;

            meshFilter = GetComponent<MeshFilter>();
            if (meshFilter == null) meshFilter = gameObject.AddComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null) meshRenderer = gameObject.AddComponent<MeshRenderer>();

            if (sharedSpriteMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                sharedSpriteMaterial = new Material(shader)
                {
                    name = "Mat_DragonPoseSmoothSprite",
                    hideFlags = HideFlags.DontUnloadUnusedAsset
                };
            }

            meshRenderer.sharedMaterial = sharedSpriteMaterial;
            meshRenderer.sortingOrder = sortingOrder;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            mesh = new Mesh { name = "DragonPoseSmoothGrid" };
            mesh.MarkDynamic();

            int[] triangles = new int[TriangleIndexCount];
            int t = 0;
            for (int r = 0; r < GridRows; r++)
            {
                for (int c = 0; c < GridColumns; c++)
                {
                    int v00 = r * (GridColumns + 1) + c;
                    int v10 = v00 + 1;
                    int v01 = v00 + (GridColumns + 1);
                    int v11 = v01 + 1;

                    triangles[t++] = v00;
                    triangles[t++] = v01;
                    triangles[t++] = v11;
                    triangles[t++] = v00;
                    triangles[t++] = v11;
                    triangles[t++] = v10;
                }
            }

            for (int i = 0; i < VertexCount; i++)
                colors[i] = Color.white;

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(new Vector3(0f, 0.55f, 0f), new Vector3(3.2f, 3.2f, 0.5f));
            meshFilter.sharedMesh = mesh;

            propertyBlock = new MaterialPropertyBlock();
            initialized = true;
        }

        public void Apply(Sprite sprite, Color tint, in PoseMotionSample motion)
        {
            if (!initialized) Initialize(0);
            if (sprite == null || sprite.texture == null)
            {
                if (meshRenderer != null) meshRenderer.enabled = false;
                return;
            }

            meshRenderer.enabled = true;
            lastMotion = motion;

            bool spriteChanged = sprite != currentSprite;
            if (spriteChanged)
            {
                currentSprite = sprite;
                UpdateSpriteGeometryMetrics(sprite);
            }

            UpdateDeformedVertices(motion);

            if (spriteChanged || tint != currentTint)
            {
                currentTint = tint;
                propertyBlock.Clear();
                propertyBlock.SetTexture(MainTexPropId, sprite.texture);
                propertyBlock.SetColor(ColorPropId, tint);
                meshRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        /// <summary>
        /// Evaluates the exact deformed local position of an authored sprite pixel coordinate
        /// so MouthSocket and charge VFX remain pixel-locked to the jaws on every frame.
        /// </summary>
        public Vector3 EvaluateDeformedLocalPoint(Vector2 spritePixel, int clipWidth, int clipHeight, int anchorX, int anchorY, float ppu)
        {
            float baseX = (spritePixel.x - anchorX) / ppu;
            float baseY = (anchorY - spritePixel.y) / ppu;
            float u = Mathf.Clamp01(spritePixel.x / Mathf.Max(1f, clipWidth));
            float v = Mathf.Clamp01(1f - spritePixel.y / Mathf.Max(1f, clipHeight));
            Vector2 deformed = DeformPoint(baseX, baseY, u, v, lastMotion);
            return new Vector3(deformed.x, deformed.y, 0f);
        }

        void UpdateSpriteGeometryMetrics(Sprite sprite)
        {
            Rect rect = sprite.rect;
            float ppu = Mathf.Max(1f, sprite.pixelsPerUnit);
            Vector2 pivot = sprite.pivot;

            spriteMin = new Vector2(-pivot.x / ppu, -pivot.y / ppu);
            spriteSize = new Vector2(rect.width / ppu, rect.height / ppu);

            Texture2D tex = sprite.texture;
            float invW = 1f / Mathf.Max(1f, tex.width);
            float invH = 1f / Mathf.Max(1f, tex.height);
            float uMin = rect.x * invW;
            float uMax = (rect.x + rect.width) * invW;
            float vMin = rect.y * invH;
            float vMax = (rect.y + rect.height) * invH;

            int idx = 0;
            for (int r = 0; r <= GridRows; r++)
            {
                float vf = r / (float)GridRows;
                float uvY = Mathf.Lerp(vMin, vMax, vf);
                for (int c = 0; c <= GridColumns; c++)
                {
                    float uf = c / (float)GridColumns;
                    uvs[idx++] = new Vector2(Mathf.Lerp(uMin, uMax, uf), uvY);
                }
            }

            mesh.uv = uvs;
        }

        void UpdateDeformedVertices(in PoseMotionSample motion)
        {
            int idx = 0;
            for (int r = 0; r <= GridRows; r++)
            {
                float v = r / (float)GridRows;
                float baseY = spriteMin.y + spriteSize.y * v;
                for (int c = 0; c <= GridColumns; c++)
                {
                    float u = c / (float)GridColumns;
                    float baseX = spriteMin.x + spriteSize.x * u;
                    Vector2 p = DeformPoint(baseX, baseY, u, v, motion);
                    vertices[idx++] = new Vector3(p.x, p.y, 0f);
                }
            }

            mesh.vertices = vertices;
        }

        Vector2 DeformPoint(float baseX, float baseY, float u, float v, in PoseMotionSample m)
        {
            float x = baseX;
            float y = baseY;

            if (m.GroundLocked)
            {
                // Keep bottom paws/claws (v <= 0.08) 100% anchored to the ground with zero sliding.
                float upperWeight = SmoothStep01(0.08f, 0.78f, v);
                float chestBell = Mathf.Sin(Mathf.Clamp01((v - 0.08f) / 0.92f) * Mathf.PI);
                float rearWeight = SmoothStep01(0.45f, 1.0f, u) * upperWeight;

                // Volume-preserving scale anchored to the ground plane (y = 0)
                float sx = Mathf.Lerp(1f, m.Scale.x, upperWeight);
                float sy = Mathf.Lerp(1f, m.Scale.y, upperWeight);
                x *= sx;
                y *= sy;

                // Chest expansion & soft breathing rise
                x += (u - 0.5f) * m.BreathX * chestBell;
                y += m.BreathY * upperWeight;

                // Upper-body momentum shear (lean forward/back without moving feet)
                x += m.ShearX * upperWeight;

                // Subtle tail-end follow-through wave
                y += m.TailWaveY * rearWeight;
            }
            else
            {
                // Aerial flight/combat: pivot smoothly around chest center with aerodynamic tail lag
                float centerY = spriteMin.y + spriteSize.y * 0.46f;
                float dx = x;
                float dy = y - centerY;

                dx *= m.Scale.x;
                dy *= m.Scale.y;

                // Subtle chest breath
                float chestBell = Mathf.Sin(v * Mathf.PI);
                dx += (u - 0.5f) * m.BreathX * chestBell;
                dy += (v - 0.46f) * m.BreathY;

                // Gentle forward/back aerodynamic shear
                dx += m.ShearX * (v - 0.35f);

                // Smooth traveling wave from front (u=0) to tail tip (u=1)
                float tailLag = SmoothStep01(0.32f, 1.0f, u);
                dy += m.TailWaveY * tailLag;

                x = dx;
                y = centerY + dy;
            }

            return new Vector2(x, y);
        }

        static float SmoothStep01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
