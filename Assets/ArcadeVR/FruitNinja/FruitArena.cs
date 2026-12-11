using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace ArcadeVR.Fruit
{
    public sealed class FruitArena : MonoBehaviour
    {
        [SerializeField] Transform[] sabres;
        [SerializeField] Canvas hud;
        [SerializeField] Canvas gameOver;
        [SerializeField] Text scoreDisplay;
        [SerializeField] Text bestDisplay;
        [SerializeField] Text comboDisplay;
        [SerializeField] Text countdownDisplay;
        [SerializeField] Text fruitResult;
        [SerializeField] Text scoreResult;
        [SerializeField] Text bestResult;
        [SerializeField] Image[] lifeMarks;
        [SerializeField] Material juiceMaterial;

        const float PieceGravity = 5.4f;
        const int StartingLives = 3;
        const int MissesPerLife = 5;
        const float GraceDuration = 30f;
        const float CountdownDuration = 3f;
        const float GoDuration = .42f;
        const float FruitScale = .78f;
        const float FloorHeight = 0f;
        const string BestKey = "ArcadeVR.FruitNinja.BestFruitScore.v2";
        enum Session { Starting, Countdown, Playing, Finished, Leaving }
        readonly List<FlyingFruit> fruit = new List<FlyingFruit>();
        readonly List<FruitPiece> pieces = new List<FruitPiece>();
        readonly List<Object> generatedAssets = new List<Object>();
        FruitAppearance[] appearances;
        Vector3[] previousTips;
        Vector3[] previousGuards;
        TrailRenderer[] trails;
        FruitMenuButton[] buttons;
        XRInteractorLineVisual[] pointers;
        Camera view;
        ParticleSystem juice;
        AudioSource sliceAudio;
        AudioClip sliceClip;
        float nextVolley;
        float penaltiesStart;
        int missedSinceLife;
        float countdownEnds;
        float comboUntil;
        float comboStarted;
        float finishAt;
        float lastCut;
        int comboCuts;
        int volley;
        int nextFruitKind;
        int score;
        int cutCount;
        int record;
        int lives;
        Session session;

        void Start()
        {
            view = Camera.main;
            if (view == null || sabres == null || sabres.Length != 2 ||
                System.Array.Exists(sabres, sabre => sabre == null) ||
                hud == null || gameOver == null || scoreDisplay == null || bestDisplay == null ||
                comboDisplay == null || countdownDisplay == null || fruitResult == null ||
                scoreResult == null || bestResult == null || lifeMarks == null || lifeMarks.Length != StartingLives ||
                System.Array.Exists(lifeMarks, mark => mark == null) || juiceMaterial == null)
            {
                Debug.LogError("Fruit Arena: check the XR camera, two sabres, HUD, results and juice material.", this);
                enabled = false;
                return;
            }
            appearances = FruitAppearance.Create(generatedAssets);
            previousTips = new Vector3[sabres.Length];
            previousGuards = new Vector3[sabres.Length];
            trails = new TrailRenderer[sabres.Length];
            for (int i = 0; i < sabres.Length; i++)
            {
                previousTips[i] = Tip(sabres[i]);
                previousGuards[i] = Guard(sabres[i]);
                trails[i] = sabres[i].GetComponentInChildren<TrailRenderer>();
            }
            juice = CreateJuice();
            sliceAudio = gameObject.AddComponent<AudioSource>();
            sliceAudio.playOnAwake = false;
            sliceAudio.volume = .42f;
            sliceClip = CreateSliceClip();
            record = PlayerPrefs.GetInt(BestKey, 0);
            buttons = GetComponentsInChildren<FruitMenuButton>(true);
            pointers = System.Array.FindAll(FindObjectsOfType<XRInteractorLineVisual>(true), line =>
                line.TryGetComponent(out XRRayInteractor ray) && ray.lineType == XRRayInteractor.LineType.StraightLine);
            hud.transform.SetParent(view.transform, true);
            hud.transform.localPosition = new Vector3(0f, .06f, 1.30f);
            hud.transform.localRotation = Quaternion.identity;
            hud.transform.localScale *= 1.30f / 2.65f;
            Play();
        }

        public void Play()
        {
            if (juice == null || (session != Session.Starting && session != Session.Finished))
                return;
            ClearField();
            lives = StartingLives;
            missedSinceLife = 0;
            score = 0;
            cutCount = 0;
            volley = 0;
            nextFruitKind = 0;
            finishAt = 0f;
            lastCut = float.NegativeInfinity;
            comboCuts = 0;
            for (int i = 0; i < sabres.Length; i++)
            {
                previousTips[i] = Tip(sabres[i]);
                previousGuards[i] = Guard(sabres[i]);
            }
            comboDisplay.gameObject.SetActive(false);
            countdownEnds = Time.time + CountdownDuration;
            RefreshHud();
            countdownDisplay.text = "3";
            Show(Session.Countdown);
        }

        public void ReturnToHub()
        {
            if (session != Session.Finished)
                return;
            Show(Session.Leaving);
            StartCoroutine(LoadHub());
        }

        IEnumerator LoadHub()
        {
            PlayerPrefs.Save();
            yield return null;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var modality in root.GetComponentsInChildren<XRInputModalityManager>())
                    modality.enabled = false;
            }
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var simulator in root.GetComponentsInChildren<XRDeviceSimulator>())
                    simulator.gameObject.SetActive(false);
            }
            SceneManager.LoadSceneAsync("Assets/ArcadeVR/ArcadeHub.unity");
        }

        void Show(Session next)
        {
            session = next;
            hud.gameObject.SetActive(next == Session.Countdown || next == Session.Playing);
            countdownDisplay.gameObject.SetActive(next == Session.Countdown);
            gameOver.gameObject.SetActive(next == Session.Finished);
            bool showPointers = next == Session.Finished;
            foreach (var sabre in sabres)
            {
                foreach (var modelPart in sabre.GetComponentsInChildren<MeshRenderer>(true))
                    modelPart.enabled = next == Session.Countdown || next == Session.Playing;
            }
            foreach (var pointer in pointers)
            {
                if (pointer.TryGetComponent(out LineRenderer line))
                    line.enabled = showPointers;
                pointer.enabled = showPointers;
            }
            foreach (var trail in trails)
            {
                if (trail != null)
                    trail.emitting = false;
            }
            foreach (var button in buttons)
                button.ResetVisual();
        }

        void RefreshHud()
        {
            scoreDisplay.text = cutCount.ToString();
            bestDisplay.text = "RECORD  " + record;
            for (int i = 0; i < lifeMarks.Length; i++)
                lifeMarks[i].color = i < lives ? new Color(.22f, .72f, 1f) : new Color(.32f, .29f, .27f, .68f);
        }

        void Finish()
        {
            PlayerPrefs.Save();
            fruitResult.text = cutCount.ToString();
            scoreResult.text = score.ToString();
            bestResult.text = record.ToString();
            ClearField();
            Show(Session.Finished);
        }

        void ClearField()
        {
            foreach (var item in fruit)
                Destroy(item.Root.gameObject);
            foreach (var item in pieces)
                Destroy(item.Root.gameObject);
            fruit.Clear();
            pieces.Clear();
            juice.Clear();
            foreach (var trail in trails)
            {
                if (trail != null)
                    trail.Clear();
            }
        }

        void LateUpdate()
        {
            if (session == Session.Countdown)
            {
                float remaining = countdownEnds - Time.time;
                if (remaining > 0f)
                {
                    countdownDisplay.text = Mathf.CeilToInt(remaining).ToString();
                    return;
                }
                if (remaining > -GoDuration)
                {
                    countdownDisplay.text = "GO";
                    return;
                }

                // Take a fresh pose so movement during the countdown cannot count as a cut.
                for (int i = 0; i < sabres.Length; i++)
                {
                    previousTips[i] = Tip(sabres[i]);
                    previousGuards[i] = Guard(sabres[i]);
                }
                nextVolley = Time.time;
                penaltiesStart = Time.time + GraceDuration;
                Show(Session.Playing);
            }

            if (session != Session.Playing)
            {
                if (Application.isEditor && view != null && Mouse.current?.leftButton.wasPressedThisFrame == true &&
                    Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 8f) &&
                    hit.collider.TryGetComponent(out FruitMenuButton button))
                    button.Press();
                return;
            }
            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;

            if (lives == 0)
            {
                if (Time.time >= finishAt)
                    Finish();
                return;
            }

            if (Time.time >= nextVolley)
            {
                float difficulty = Mathf.Clamp01(volley / 45f);
                var player = view.transform.position;
                bool facesArena = view.transform.forward.z > .35f;
                bool insideLaunchArea = Mathf.Abs(player.x) <= 2.8f && player.z <= 2.8f && player.z >= -6f;
                if (facesArena && insideLaunchArea)
                {
                    LaunchVolley(difficulty);
                    nextVolley = Time.time + Mathf.Lerp(3.25f, 2.05f, difficulty);
                }
            }

            int missed = 0;
            for (int i = fruit.Count - 1; i >= 0; i--)
            {
                var item = fruit[i];
                if (Time.time < item.LaunchAt)
                    continue;
                if (!item.Root.gameObject.activeSelf)
                    item.Root.gameObject.SetActive(true);
                float elapsed = Time.time - item.LaunchAt;
                float flightTime = Mathf.Min(elapsed, item.FlightDuration);
                item.PreviousCenter = item.Root.position;
                float fromApex = flightTime - item.AscentDuration;
                float gravity = fromApex < 0f ? item.AscentGravity : item.DescentGravity;
                var position = item.Peak + item.HorizontalVelocity * fromApex;
                position.y -= .5f * gravity * fromApex * fromApex;
                item.Root.position = position;
                item.Velocity = item.HorizontalVelocity + Vector3.down * (gravity * fromApex);
                item.Root.Rotate(item.Spin * delta, Space.World);
                item.ReachedPlayArea |= IsReachable(item.Root.position);
                if (elapsed < item.FlightDuration)
                    continue;
                Destroy(item.Root.gameObject);
                fruit.RemoveAt(i);
                if (item.ReachedPlayArea && item.LaunchAt + item.FlightDuration >= penaltiesStart)
                    missed++;
            }

            for (int hand = 0; hand < sabres.Length; hand++)
            {
                var tip = Tip(sabres[hand]);
                var guard = Guard(sabres[hand]);
                var sweep = tip - previousTips[hand];
                float movement = Mathf.Max(sweep.magnitude, Vector3.Distance(guard, previousGuards[hand]));
                bool swinging = movement > delta * .75f && movement < .75f;
                if (trails[hand] != null)
                    trails[hand].emitting = swinging;
                if (swinging)
                {
                    var direction = (sweep.sqrMagnitude > .00001f ? sweep : guard - previousGuards[hand]).normalized;
                    for (int i = fruit.Count - 1; i >= 0; i--)
                    {
                        if (!fruit[i].Root.gameObject.activeSelf ||
                            !TouchesFruit(fruit[i], previousGuards[hand], previousTips[hand], guard, tip))
                            continue;
                        var item = fruit[i];
                        fruit.RemoveAt(i);
                        Slice(item, direction);
                        CountCut();
                    }
                }
                previousTips[hand] = tip;
                previousGuards[hand] = guard;
            }

            missedSinceLife += missed;
            int lostLives = missedSinceLife / MissesPerLife;
            if (lostLives > 0)
            {
                missedSinceLife %= MissesPerLife;
                lives = Mathf.Max(0, lives - lostLives);
                RefreshHud();
                if (lives == 0)
                {
                    finishAt = Time.time + .65f;
                    foreach (var trail in trails)
                        if (trail != null)
                            trail.emitting = false;
                    return;
                }
            }

            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                var piece = pieces[i];
                piece.Velocity += Vector3.down * PieceGravity * delta;
                piece.Root.position += piece.Velocity * delta;
                piece.Root.Rotate(piece.Spin * delta, Space.World);
                if (piece.Root.position.y >= FloorHeight && Time.time < piece.Despawn)
                    continue;
                Destroy(piece.Root.gameObject);
                pieces.RemoveAt(i);
            }

            float pulse = Mathf.Clamp01((comboUntil - Time.time) / 0.22f);
            if (comboDisplay.gameObject.activeSelf)
            {
                float bounce = 1f + .14f * Mathf.Clamp01(1f - (Time.time - comboStarted) / .14f);
                comboDisplay.transform.localScale = Vector3.one * Mathf.Lerp(.94f, bounce, pulse);
                if (pulse <= 0f)
                    comboDisplay.gameObject.SetActive(false);
            }

        }

        void LaunchVolley(float difficulty)
        {
            int count = volley < 3 ? 2 : volley < 15 ? 3 : volley < 32 ? 4 : 5;
            var player = view.transform.position;
            float headHeight = Mathf.Clamp(player.y, .9f, 2.15f);
            // Lanes stay aligned with the arena. Looking sideways cannot rotate a wave behind the player.
            float centerX = player.x;
            float centerZ = player.z;
            for (int i = 0; i < count; i++)
            {
                float lane = Mathf.Lerp(-1f, 1f, i / (float)(count - 1));
                var appearance = appearances[nextFruitKind++ % appearances.Length];
                float launchHeight = FloorHeight + appearance.Radius * FruitScale;
                float timeToApex = Random.Range(1.45f, 1.65f);
                float descent = Random.Range(3.05f, 3.40f);
                float apex = headHeight + Random.Range(.07f, .15f);
                float rise = apex - launchHeight;
                var peak = new Vector3(centerX + lane * .36f + Random.Range(-.025f, .025f),
                    apex, centerZ + Random.Range(.62f, .72f));
                var position = peak + new Vector3(lane * .06f, -rise, Random.Range(.08f, .11f));
                var velocity = (peak - position) / timeToApex;
                velocity.y = 0f;
                var item = new FlyingFruit
                {
                    Root = new GameObject(appearance.Name).transform,
                    Appearance = appearance,
                    AscentDuration = timeToApex,
                    AscentGravity = 2f * rise / (timeToApex * timeToApex),
                    DescentGravity = 2f * rise / (descent * descent),
                    FlightDuration = timeToApex + descent,
                    LaunchAt = Time.time + i * Mathf.Lerp(.22f, .11f, difficulty),
                    Peak = peak,
                    HorizontalVelocity = velocity,
                    Spin = new Vector3(Random.Range(25f, 70f), Random.Range(-96f, 96f), lane * 54f)
                };
                item.Root.SetParent(transform);
                item.Root.SetPositionAndRotation(position, Quaternion.Euler(i * 17f, volley * 31f, lane * 19f));
                item.Root.localScale = Vector3.one * FruitScale;
                item.Root.gameObject.SetActive(false);
                item.Top = appearance.MakeHalf(item.Root, true);
                item.Bottom = appearance.MakeHalf(item.Root, false);
                fruit.Add(item);
            }
            volley++;
        }

        bool IsReachable(Vector3 position)
        {
            Vector3 offset = position - view.transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
            if (offset.y < -.40f || offset.y > .17f || Vector3.Dot(offset, forward) < .40f)
                return false;
            Vector3 projected = view.WorldToViewportPoint(position);
            if (projected.x < .06f || projected.x > .94f || projected.y < .08f || projected.y > .95f)
                return false;
            // Shoulder height and lateral offset approximate the two hand workspaces.
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            offset -= right * Mathf.Clamp(Vector3.Dot(offset, right), -.20f, .20f);
            offset.y += .20f;
            return offset.sqrMagnitude <= 1.04f * 1.04f;
        }

        static Vector3 Tip(Transform sabre) => sabre.TransformPoint(new Vector3(0f, .075f, .67f));
        static Vector3 Guard(Transform sabre) => sabre.TransformPoint(new Vector3(0f, 0f, .071f));

        static bool TouchesFruit(FlyingFruit item, Vector3 oldGuard, Vector3 oldTip, Vector3 guard, Vector3 tip)
        {
            var center = item.Root.position;
            float radius = item.Appearance.Radius * FruitScale;
            Vector3 travel = center - item.PreviousCenter;
            float sweepDistance = Mathf.Max((tip - oldTip - travel).magnitude, (guard - oldGuard - travel).magnitude);
            int steps = Mathf.Clamp(Mathf.CeilToInt(sweepDistance / (radius * .35f)), 1, 24);
            for (int i = 0; i <= steps; i++)
            {
                float blend = i / (float)steps;
                Vector3 fruitCenter = Vector3.Lerp(item.PreviousCenter, center, blend);
                Vector3 start = Vector3.Lerp(oldGuard, guard, blend);
                Vector3 segment = Vector3.Lerp(oldTip, tip, blend) - start;
                float onSegment = Mathf.Clamp01(Vector3.Dot(fruitCenter - start, segment) / Mathf.Max(.00001f, segment.sqrMagnitude));
                if ((fruitCenter - (start + segment * onSegment)).sqrMagnitude <= radius * radius)
                    return true;
            }
            return false;
        }

        void Slice(FlyingFruit item, Vector3 direction)
        {
            Vector3 position = item.Root.position;
            Vector3 axis = item.Root.up;
            Release(item.Top, item.Velocity * 0.2f + axis * 0.67f + direction * .38f, new Vector3(190, 50, 120));
            Release(item.Bottom, item.Velocity * 0.2f - axis * 0.67f + direction * .26f, new Vector3(-169, 90, -130));
            Destroy(item.Root.gameObject);
            sliceAudio.pitch = Random.Range(.92f, 1.10f);
            sliceAudio.PlayOneShot(sliceClip);
            for (int i = 0; i < 24; i++)
            {
                var drop = new ParticleSystem.EmitParams
                {
                    position = position + Random.insideUnitSphere * .045f,
                    velocity = direction * Random.Range(.35f, 1.25f) + Random.insideUnitSphere * 1.7f,
                    startColor = Color.Lerp(item.Appearance.Juice, Color.white, Random.Range(0f, .25f)),
                    startSize = Random.Range(.009f, .033f),
                    startLifetime = Random.Range(.29f, .68f)
                };
                juice.Emit(drop, 1);
            }

        }

        void CountCut()
        {
            cutCount++;
            comboCuts = Time.time - lastCut <= .38f ? comboCuts + 1 : 1;
            lastCut = Time.time;
            score += comboCuts >= 2 ? 2 : 1;
            if (score > record)
            {
                record = score;
                PlayerPrefs.SetInt(BestKey, record);
            }
            RefreshHud();
            if (comboCuts >= 2)
            {
                comboDisplay.text = comboCuts + " FRUIT COMBO  +" + (comboCuts - 1);
                comboStarted = Time.time;
                comboUntil = Time.time + 1.05f;
                comboDisplay.gameObject.SetActive(true);
            }
        }

        void Release(Transform half, Vector3 velocity, Vector3 spin)
        {
            half.SetParent(transform, true);
            pieces.Add(new FruitPiece { Root = half, Velocity = velocity, Spin = spin, Despawn = Time.time + 1.05f });
        }

        ParticleSystem CreateJuice()
        {
            var system = new GameObject("Éclaboussures de jus").AddComponent<ParticleSystem>();
            system.transform.SetParent(transform, false);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 180;
            main.gravityModifier = 0.48f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.enabled = false;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = juiceMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.15f;
            renderer.velocityScale = 0.027f;
            return system;
        }

        void OnDestroy()
        {
            foreach (var asset in generatedAssets)
                Destroy(asset);
        }

        AudioClip CreateSliceClip()
        {
            const int sampleRate = 24000;
            var samples = new float[3840];
            var noise = new System.Random(19);
            float smoothNoise = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float raw = (float)noise.NextDouble() * 2f - 1f;
                smoothNoise = Mathf.Lerp(smoothNoise, raw, .27f);
                float attack = Mathf.Clamp01(t / .003f);
                float air = (raw - smoothNoise) * .32f * Mathf.Exp(-31f * t);
                float pulp = Mathf.Sin(2f * Mathf.PI * (270f * t - 455f * t * t)) * .46f * Mathf.Exp(-42f * t);
                samples[i] = (air + pulp) * attack * (1f - i / (float)samples.Length);
            }
            var clip = AudioClip.Create("Fruit slice", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            generatedAssets.Add(clip);
            return clip;
        }

        sealed class FlyingFruit
        {
            internal Transform Root, Top, Bottom;
            internal FruitAppearance Appearance;
            internal Vector3 Peak, HorizontalVelocity, PreviousCenter, Velocity, Spin;
            internal float AscentGravity, DescentGravity, AscentDuration, LaunchAt, FlightDuration;
            internal bool ReachedPlayArea;
        }

        sealed class FruitPiece
        {
            internal Transform Root;
            internal Vector3 Velocity, Spin;
            internal float Despawn;
        }

    }
}
