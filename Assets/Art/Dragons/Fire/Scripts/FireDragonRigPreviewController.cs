using System;
using System.Collections.Generic;
using DragonIslandReborn.Contracts;
using UnityEngine;

namespace DragonIslandReborn.Art.FireDragon
{
    /// <summary>
    /// Interactive Play Mode inspection & QA harness for FireDragonRigPreview.unity (FIRE-RIG-001).
    /// Allows testing Adult & Baby rigs across all approved states, Left/Right facing,
    /// Expressive Attack with visual fireball launch from MouthSocket, Baby combat rejection,
    /// slow-motion 0.25x inspection, contrasting backgrounds, and 6-9 multi-dragon scenes.
    /// </summary>
    public sealed class FireDragonRigPreviewController : MonoBehaviour
    {
        sealed class MockFireball
        {
            public Transform Transform;
            public Vector3 Velocity;
            public float Remaining;
            public SpriteRenderer Sprite;
            public float Age;
            public bool Impact;
        }

        [SerializeField] FireDragonRigPresenter adultPresenter;
        [SerializeField] FireDragonRigPresenter babyPresenter;
        [SerializeField] GameObject adultPrefab;
        [SerializeField] GameObject babyPrefab;
        [SerializeField] Material fireballMaterial;
        [SerializeField] Mesh fireballMesh;

        readonly List<FireDragonRigPresenter> swarmDragons = new List<FireDragonRigPresenter>();
        readonly Dictionary<FireDragonRigPresenter, Guid> swarmIds = new Dictionary<FireDragonRigPresenter, Guid>();
        readonly List<MockFireball> activeFireballs = new List<MockFireball>();

        DragonVisualState selectedState = DragonVisualState.Idle;
        DragonFacing selectedFacing = DragonFacing.Left;
        long revision = 1;
        int opCounter = 1;
        bool slowMotion;
        int backgroundMode;
        bool swarmVisible;
        bool recoveryPreview;
        bool smoothMotionEnabled = true;
        string statusBanner = "FIRE-RIG-001 Preview sẵn sàng · Adult (1.50) & Baby (0.96)";

        static readonly Color[] BackgroundColors =
        {
            new Color(0.11f, 0.24f, 0.32f, 1f), // Dark Teal (high-contrast joint QA)
            new Color(0.55f, 0.78f, 0.92f, 1f), // Island Daylight Sky
            new Color(0.95f, 0.95f, 0.96f, 1f), // Bright White (outline check)
            new Color(0.08f, 0.08f, 0.10f, 1f), // Night contrast
        };

        public void ConfigurePreview(
            FireDragonRigPresenter adult,
            FireDragonRigPresenter baby,
            GameObject adultAsset,
            GameObject babyAsset,
            Material orbMaterial,
            Mesh orbMesh)
        {
            adultPresenter = adult;
            babyPresenter = baby;
            adultPrefab = adultAsset;
            babyPrefab = babyAsset;
            fireballMaterial = orbMaterial;
            fireballMesh = orbMesh;
        }

        void OnEnable()
        {
            recoveryPreview = adultPresenter != null && adultPresenter.GetComponent<FireMotionRecoveryVisual>() != null;
            if (adultPresenter != null)
                adultPresenter.OnRigVisualEvent += HandleRigEvent;
            if (babyPresenter != null)
                babyPresenter.OnRigVisualEvent += HandleRigEvent;

            ApplyBackground();
            ApplySmoothMotionMode();
            PushSnapshots();
        }

        void OnDisable()
        {
            if (adultPresenter != null)
                adultPresenter.OnRigVisualEvent -= HandleRigEvent;
            if (babyPresenter != null)
                babyPresenter.OnRigVisualEvent -= HandleRigEvent;
            foreach (MockFireball fireball in activeFireballs)
                if (fireball.Transform != null) Destroy(fireball.Transform.gameObject);
            activeFireballs.Clear();
            Time.timeScale = 1f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = activeFireballs.Count - 1; i >= 0; i--)
            {
                MockFireball fb = activeFireballs[i];
                float step = Mathf.Min(dt, fb.Remaining);
                fb.Remaining -= step;
                fb.Age += step;
                if (fb.Transform != null)
                    fb.Transform.position += fb.Velocity * step;

                if (fb.Sprite != null)
                {
                    FireMotionProjectileVisual.Present(fb.Sprite, fb.Transform.position, fb.Velocity, fb.Age, fb.Impact);
                    if (!fb.Impact && fb.Remaining <= 0f)
                    {
                        fb.Impact = true;
                        fb.Age = 0f;
                        fb.Remaining = .48f;
                        fb.Velocity = Vector3.zero;
                        FireMotionProjectileVisual.Present(fb.Sprite, fb.Transform.position, Vector2.zero, 0f, true);
                    }
                }

                if (fb.Remaining <= 0f)
                {
                    if (fb.Transform != null)
                        Destroy(fb.Transform.gameObject);
                    activeFireballs.RemoveAt(i);
                }
            }
        }

        void HandleRigEvent(DragonRigEvent rigEvent)
        {
            if (rigEvent.Kind == DragonRigEventKind.AttackLaunchMarker)
            {
                SpawnPreviewFireball(rigEvent.SocketWorldPosition, rigEvent.SocketForward);
                statusBanner = $"Adult AttackLaunch @ MouthSocket ({rigEvent.SocketWorldPosition.x:F2}, {rigEvent.SocketWorldPosition.y:F2}) · dir=({rigEvent.SocketForward.x:F2}, {rigEvent.SocketForward.y:F2})";
            }
            else if (rigEvent.Kind == DragonRigEventKind.CueRejectedStageRule)
            {
                statusBanner = "GDB §5.1/§9.5 PASS: Baby từ chối lệnh Combat Attack/Death an toàn.";
            }
        }

        void SpawnPreviewFireball(Vector3 worldPos, Vector2 forward)
        {
            var firstFrame = recoveryPreview ? FireMotionSheet.Sample("fx_bolt", 0f) : null;
            if (firstFrame == null && (fireballMesh == null || fireballMaterial == null)) return;
            var go = new GameObject("PreviewFireball");
            go.transform.position = worldPos + new Vector3(0f, 0f, -0.08f);
            go.transform.localScale = new Vector3(0.68f, 0.36f, 1f);
            float angleDeg = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg - 180f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            SpriteRenderer sprite = null;
            if (firstFrame != null)
            {
                go.transform.localScale = Vector3.one;
                sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = firstFrame;
                sprite.sortingOrder = 60;
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = fireballMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = fireballMaterial;
                renderer.sortingOrder = 60;
            }

            activeFireballs.Add(new MockFireball
            {
                Transform = go.transform,
                Velocity = new Vector3(forward.x, forward.y, 0f) * 4.8f,
                Remaining = firstFrame != null ? .45f : .85f,
                Sprite = sprite
            });
        }

        void PushSnapshots()
        {
            revision++;
            bool grounded = selectedState != DragonVisualState.Fly
                && selectedState != DragonVisualState.CombatFly
                && selectedState != DragonVisualState.CombatAttack;
            float speed = selectedState == DragonVisualState.Walk ? 1f : 0f;

            if (adultPresenter != null)
            {
                adultPresenter.ApplySnapshot(new DragonPresentationSnapshot(
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    FireDragonSpeciesContract.SpeciesId,
                    FireDragonSpeciesContract.ElementId,
                    DragonVisualStage.Adult,
                    selectedState,
                    selectedFacing,
                    DragonExpression.Neutral,
                    speed,
                    grounded,
                    revision));
            }

            if (babyPresenter != null)
            {
                babyPresenter.ApplySnapshot(new DragonPresentationSnapshot(
                    Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    FireDragonSpeciesContract.SpeciesId,
                    FireDragonSpeciesContract.ElementId,
                    DragonVisualStage.Baby,
                    selectedState,
                    selectedFacing,
                    DragonExpression.Neutral,
                    speed,
                    grounded,
                    revision));
            }

            for (int i = 0; i < swarmDragons.Count; i++)
            {
                if (swarmDragons[i] == null) continue;
                DragonFacing f = (i % 2 == 0) ? DragonFacing.Left : DragonFacing.Right;
                swarmDragons[i].ApplySnapshot(new DragonPresentationSnapshot(
                    swarmIds[swarmDragons[i]],
                    FireDragonSpeciesContract.SpeciesId,
                    FireDragonSpeciesContract.ElementId,
                    swarmDragons[i].Stage,
                    selectedState,
                    f,
                    DragonExpression.Neutral,
                    speed,
                    grounded,
                    revision));
            }
        }

        void ToggleSwarm()
        {
            if (swarmVisible)
            {
                foreach (FireDragonRigPresenter p in swarmDragons)
                    if (p != null) Destroy(p.gameObject);
                swarmDragons.Clear();
                swarmIds.Clear();
                swarmVisible = false;
                statusBanner = "Đã ẩn đàn thử.";
                return;
            }

            if (adultPrefab == null || babyPrefab == null) return;
            Vector3[] offsets =
            {
                new Vector3(-4.2f,  1.65f, 0f),
                new Vector3(-1.4f,  1.90f, 0f),
                new Vector3( 1.5f,  1.80f, 0f),
                new Vector3( 4.1f,  1.60f, 0f),
                new Vector3(-4.4f, -1.65f, 0f),
                new Vector3( 4.3f, -1.65f, 0f),
                new Vector3( 0.1f, -1.45f, 0f),
            };
            int count = recoveryPreview ? offsets.Length : offsets.Length - 1;

            for (int i = 0; i < count; i++)
            {
                bool isAdult = i % 2 == 0;
                GameObject instance = Instantiate(isAdult ? adultPrefab : babyPrefab, offsets[i], Quaternion.identity);
                instance.name = isAdult ? $"SwarmAdult_{i}" : $"SwarmBaby_{i}";
                var presenter = instance.GetComponent<FireDragonRigPresenter>();
                if (presenter != null)
                {
                    presenter.OnRigVisualEvent += HandleRigEvent;
                    swarmDragons.Add(presenter);
                    swarmIds.Add(presenter, Guid.NewGuid());
                }
            }
            swarmVisible = true;
            ApplySmoothMotionMode();
            PushSnapshots();
            statusBanner = $"Đang hiển thị {count + 2} Rồng Lửa ở cả hai hướng.";
        }

        void ApplySmoothMotionMode()
        {
            SetPresenterSmooth(adultPresenter, smoothMotionEnabled);
            SetPresenterSmooth(babyPresenter, smoothMotionEnabled);
            for (int i = 0; i < swarmDragons.Count; i++)
                SetPresenterSmooth(swarmDragons[i], smoothMotionEnabled);
        }

        static void SetPresenterSmooth(FireDragonRigPresenter presenter, bool enabled)
        {
            if (presenter == null) return;
            var vis = presenter.GetComponent<FireMotionRecoveryVisual>();
            if (vis != null) vis.SmoothMotionEnabled = enabled;
        }

        void ApplyBackground()
        {
            Camera cam = Camera.main;
            if (cam != null)
                cam.backgroundColor = BackgroundColors[backgroundMode % BackgroundColors.Length];
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(14, 14, 1252, 132), GUI.skin.box);
            GUILayout.Label($"<b>FIRE-RIG-001 · Kiểm thử Rig Rồng Lửa (Unity 6.3 LTS)</b>  |  {statusBanner}");

            GUILayout.BeginHorizontal();
            StateButton("Idle", DragonVisualState.Idle);
            StateButton("Walk", DragonVisualState.Walk);
            StateButton("Fly", DragonVisualState.Fly);
            StateButton("Hungry", DragonVisualState.Hungry);
            StateButton("Eat", DragonVisualState.Eat);
            StateButton("Rest", DragonVisualState.Rest);
            StateButton("Sleep", DragonVisualState.Sleep);
            StateButton("CombatFly", DragonVisualState.CombatFly);

            if (GUILayout.Button("Expressive Attack (Adult)", GUILayout.Height(28)))
            {
                string op = $"preview-atk-{opCounter++}";
                Vector2 aim = selectedFacing == DragonFacing.Left ? new Vector2(-1f, -0.08f) : new Vector2(1f, -0.08f);
                if (adultPresenter != null)
                    adultPresenter.TryDispatchCue(new DragonPresentationCue(adultPresenter.DragonId, op, DragonCueKind.AttackStart, revision, aim));
                if (babyPresenter != null)
                    babyPresenter.TryDispatchCue(new DragonPresentationCue(babyPresenter.DragonId, op + "-baby", DragonCueKind.AttackStart, revision, aim));
            }
            if (GUILayout.Button("Death Smoke (Adult)", GUILayout.Height(28)))
            {
                string op = $"preview-die-{opCounter++}";
                if (adultPresenter != null)
                    adultPresenter.TryDispatchCue(new DragonPresentationCue(adultPresenter.DragonId, op, DragonCueKind.DeathStart, revision));
                if (babyPresenter != null)
                    babyPresenter.TryDispatchCue(new DragonPresentationCue(babyPresenter.DragonId, op + "-baby", DragonCueKind.DeathStart, revision));
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Hướng: {(selectedFacing == DragonFacing.Left ? "Trái (Left)" : "Phải (Right)")}", GUILayout.Height(26)))
            {
                selectedFacing = selectedFacing == DragonFacing.Left ? DragonFacing.Right : DragonFacing.Left;
                PushSnapshots();
            }
            if (GUILayout.Button("Chớp mắt (Blink)", GUILayout.Height(26)))
            {
                if (adultPresenter != null) adultPresenter.TriggerBlinkNow();
                if (babyPresenter != null) babyPresenter.TriggerBlinkNow();
            }
            string slowLabel = recoveryPreview ? "Tốc độ: 0.35x (Chậm)" : "Tốc độ: 0.25x (Chậm)";
            if (GUILayout.Button(slowMotion ? slowLabel : "Tốc độ: 1.0x (Thật)", GUILayout.Height(26)))
            {
                slowMotion = !slowMotion;
                Time.timeScale = slowMotion ? (recoveryPreview ? 0.35f : 0.25f) : 1.0f;
            }
            if (GUILayout.Button("Đổi nền tương phản", GUILayout.Height(26)))
            {
                backgroundMode = (backgroundMode + 1) % BackgroundColors.Length;
                ApplyBackground();
            }
            string swarmLabel = recoveryPreview ? "Thử nhiều rồng (9)" : "Thử nhiều rồng (8)";
            if (GUILayout.Button(swarmVisible ? "Ẩn đàn rồng" : swarmLabel, GUILayout.Height(26)))
            {
                ToggleSwarm();
            }
            if (recoveryPreview && GUILayout.Button(smoothMotionEnabled ? "Mượt 60fps: BẬT (Mẫu mới)" : "Mượt 60fps: TẮT (Gốc PR#27)", GUILayout.Height(26)))
            {
                smoothMotionEnabled = !smoothMotionEnabled;
                ApplySmoothMotionMode();
                statusBanner = smoothMotionEnabled
                    ? "Đã BẬT lớp chuyển động mượt 60fps (ground-lock, wingbeat lift, squash/stretch & spring)."
                    : "Đã TẮT lớp mượt — đang xem bản gốc PR #27 (so sánh A/B trực tiếp).";
            }
            if (GUILayout.Button("Test Disable/Enable", GUILayout.Height(26)))
            {
                if (adultPresenter != null) { adultPresenter.gameObject.SetActive(false); adultPresenter.gameObject.SetActive(true); }
                if (babyPresenter != null) { babyPresenter.gameObject.SetActive(false); babyPresenter.gameObject.SetActive(true); }
                statusBanner = "Disable → Enable hoàn tất: khôi phục pose & snapshot sạch sẽ.";
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void StateButton(string label, DragonVisualState state)
        {
            if (GUILayout.Button(selectedState == state ? $"[{label}]" : label, GUILayout.Height(28)))
            {
                selectedState = state;
                PushSnapshots();
            }
        }
    }
}
