using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Draws the effects to picture files as the player sees them in the game, but without the game. Each line of the file in EFFECT_SHOTS is one
/// picture: "name lane=Deep notes=Storm power=Fire time=3.2 streak=0.5 on=0.4". EFFECT_MESHES can be a folder with the real shapes of the
/// highway. They belong to the game, so they are not in here, and without them there are plain ones.
/// </summary>
public static class Preview
{
    private static int Width = 1920, Height = 1080;
    private static float Speed = 15; // units a second
    private const float Beats = 2; // a second
    private const int Open = 5;
    private static readonly float[] Song = { 0, 2, 1, 3, 4, 2, 0, 1, 3, 2, 4, 3, 1, 2, 0, 3 };
    private static readonly string[] Frets = { "Green", "Red", "Yellow", "Blue", "Orange" };
    private static readonly Color[] Colors = { new(0, .5f, .06f), new(.75f, .02f, .03f), new(.95f, .9f, 0), new(0, .45f, .85f), new(.85f, .25f, .01f) };
    private static readonly string Meshes = Environment.GetEnvironmentVariable("EFFECT_MESHES");
    private static readonly List<UnityEngine.Object> Made = new();

    public static void Run()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        foreach (var line in File.ReadAllLines(Environment.GetEnvironmentVariable("EFFECT_SHOTS")!))
        {
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0 || words[0].StartsWith("#")) continue;
            try { Shoot(words[0], words.Skip(1).Select(word => word.Split('=')).ToDictionary(pair => pair[0], pair => pair[1])); }
            catch (Exception error) { Debug.Log($"EFFECT {words[0]} failed: {error}"); }
            foreach (var made in Made) UnityEngine.Object.DestroyImmediate(made);
            Made.Clear();
        }

        EditorApplication.Exit(0);
    }

    private static void Shoot(string file, Dictionary<string, string> asked)
    {
        float Number(string key, float usual) => asked.TryGetValue(key, out var text) ? float.Parse(text, CultureInfo.InvariantCulture) : usual;
        var time = Number("time", 5);
        var on = Number("on", -1);
        Speed = Number("speed", 15);
        var shop = asked.ContainsKey("shop") || asked.ContainsKey("guitar"); // the window of the shop, see LookStage in the mod
        if (shop && !asked.ContainsKey("notes")) asked["notes"] = "Plain";
        (Width, Height) = shop ? (1280, 900) : (1920, 1080);
        var picture = Keep(new RenderTexture(Width, Height, 32, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear));
        var camera = Keep(new GameObject("Camera")).AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(new Vector3(0, 5.075f, -11.58f), new Quaternion(0.10114f, 0, 0, 0.99487f));
        (camera.fieldOfView, camera.nearClipPlane, camera.farClipPlane, camera.allowHDR, camera.targetTexture) = (35, 0.3f, 100, true, picture);
        camera.rect = new Rect(0, 0, 1, 0.92f);
        if (shop)
        {
            camera.transform.rotation = Quaternion.Euler(!asked.ContainsKey("power") ? 17.9f : 12.0f, 0, 0);
            (camera.rect, camera.fieldOfView) = (new Rect(0, 0, 1, 1), !asked.ContainsKey("power") ? 23.2f : 34f);
        }

        if (asked.TryGetValue("cam", out var from)) // up, ahead, how far it looks down, and its angle
        {
            var c = from.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray();
            camera.transform.SetPositionAndRotation(new Vector3(0, c[0], c[1]), Quaternion.Euler(c[2], 0, 0));
            camera.fieldOfView = c[3];
        }

        (camera.clearFlags, camera.backgroundColor) = (CameraClearFlags.SolidColor, new Color(0.012f, 0.012f, 0.016f, 0));

        // the same as the mod does, see StageMood
        var beat = time * Beats / 2; // one pulse for two beats, as in the mod for a song this fast
        var calm = asked.ContainsKey("calm");
        void Set(string name, float value) => Shader.SetGlobalFloat("_StageHero" + name, value);
        Set("Scroll", time * Speed);
        Set("Clock", calm ? time * 0.5f : time);
        Set("Pulses", beat);
        Set("Pulse", calm ? 0 : Number("pulse", Mathf.Exp(-3.2f * (beat - Mathf.Floor(beat)))));
        Set("Streak", Number("streak", 0.5f));
        Set("Power", on >= 0 ? Mathf.Clamp01(on / 0.15f) : 0);
        Set("Since", calm ? 60 + on : Mathf.Max(on, 0));
        Set("Calm", calm ? 1 : 0);
        Set("Simple", Number("simple", 0));
        Set("Dark", Number("dark", 0));
        Set("Hole", asked.TryGetValue("lane", out var worn) && worn == "Horizon" ? 1 : 0);
        if (asked.ContainsKey("stage")) camera.backgroundColor = new Color(0.16f, 0.06f, 0.14f, 0); // a stage with light on it
        var hits = new Vector4[8];
        if (!asked.ContainsKey("nohits"))
        {
            for (int i = 0, at = Mathf.FloorToInt(time / 0.3f); i < 8 && at - i >= 0; i++) hits[i] = new Vector4(FretAt(at - i) - 2, time - (at - i) * 0.3f, on >= 0 ? 5 : FretAt(at - i), 1);
        }

        Shader.SetGlobalVectorArray("_StageHeroHits", hits);
        Shader.SetGlobalVectorArray("_StageHeroHitScrolls", hits.Select(hit => new Vector4((time - hit.y) * Speed, 0, 0, 0)).ToArray());

        // the last fret is held, and "held=013" is a chord that is. See StreakFire
        Set("Heat", Number("heat", 0));
        Shader.SetGlobalVectorArray("_StageHeroFingers", Enumerable.Range(0, 5).Select(fret =>
        {
            var last = hits.Where(hit => hit.w > 0 && hit.x == fret - 2).Select(hit => hit.y).DefaultIfEmpty(9).Min();
            var held = asked.TryGetValue("held", out var chord) ? chord.Contains((char)('0' + fret)) : last < 0.3f;
            return new Vector4(held ? 1 : Mathf.Min(1, Mathf.Exp(-(last - 0.3f) * 9)), Mathf.Exp(-last * 7), 0, 0);
        }).ToArray());

        if (asked.TryGetValue("guitar", out var boss))
        {
            PutGuitar(boss, camera, Number("turn", 0), Number("zoom", 1), Number("x", 0), asked.ContainsKey("grid"));
            Develop(camera, picture, file);
            return;
        }

        if (shop)
        {
            Put(MeshOf("Shop/Backdrop"), Keep(new Material(Need("Shop/Backdrop"))));
            var highway = Keep(new Material(Need("Shop/Highway")));
            highway.SetFloat("_Plain", asked.ContainsKey("lane") ? 0 : 1);
            Put(MeshOf("Shop/Highway"), highway);
        }

        var things = Shader.Find("Preview/Things");
        Material Plain(Color tint, int order, float shade = 1) { var m = Keep(new Material(things)); m.SetColor("_Tint", tint); m.SetFloat("_Shade", shade); m.renderQueue = order; return m; }

        // the game's own things
        if (!shop) DrawHighway();
        void DrawHighway() {
        var lane = Plain(new Color(0.011f, 0.010f, 0.010f), 1995, 0);
        (lane.mainTexture, _) = (Texture2D.whiteTexture, 0);
        lane.SetFloat("_Mark", 1); lane.SetFloat("_Comp", 6);
        Put(Box(new Vector3(-2.51f, -0.05f, -8), new Vector3(2.51f, 0, 40)), lane);
        var metal = Plain(new Color(0.05f, 0.052f, 0.056f), 2000);
        foreach (var side in new[] { -1, 1 }) Put(Read(side < 0 ? "left" : "right") ?? Box(new Vector3(side * 2.74f - 0.24f, -0.1f, -8), new Vector3(side * 2.74f + 0.24f, 0.1f, 40)), metal);
        for (var i = 0; i < 5; i++)
        {
            var mark = Plain(Color.black, 1990); mark.SetFloat("_Mark", 1); mark.SetFloat("_Op", 2); mark.SetFloat("_Mask", 0); mark.SetFloat("_Write", 0);
            if (Read($"{Frets[i]}-Stencil") is { } hole) Put(hole, mark, i - 2);
            Put(Read($"{Frets[i]}-Outer") ?? Box(new Vector3(-0.45f, 0, -0.4f), new Vector3(0.45f, 0.02f, 0.4f)), Plain(Color.Lerp(new Color(.3f, .3f, .3f), Colors[i], .35f), 2000), i - 2);
            if (Read($"{Frets[i]}-Inner") is { } inner) Put(inner, Plain(new Color(0.012f, 0.012f, 0.012f), 2000), i - 2);
        }
        }

        using var ourNotes = new CommandBuffer();
        camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, ourNotes);
        if (!asked.ContainsKey("nonotes"))
        {
            if (!shop) for (var z = -Mathf.Repeat(time * Speed, 7.5f); z < 24; z += 7.5f) Put(Box(new Vector3(-2.5f, 0.007f, z - 0.05f), new Vector3(2.5f, 0.02f, z + 0.05f)), Plain(new Color(0.004f, 0.004f, 0.004f), 2000));
            var atlas = Meshes is null ? null : Keep(new Texture2D(2, 2));
            if (atlas != null) atlas.LoadImage(File.ReadAllBytes(Path.Combine(Meshes, "tex563.png")));
            var kinds = new[] { "Default", "HOPO", "Default", "Tap" };
            // "put=2:HOPO:013;6:Tap:o" is a chord 2 ahead of the frets and an open note 6 ahead. Without it there is a song
            if (asked.TryGetValue("put", out var placed))
            {
                foreach (var row in placed.Split(';').Select(row => row.Split(':'))) foreach (var fret in row[2]) DrawNote(fret == 'o' ? Open : fret - '0', float.Parse(row[0], CultureInfo.InvariantCulture), row[1]);
            }
            else for (var i = Mathf.FloorToInt(time / 0.3f) + 1; (i * 0.3f - time) * Speed <= 24; i++) DrawNote((int)FretAt(i), (i * 0.3f - time) * Speed, asked.TryGetValue("kind", out var only) ? only : kinds[i % 4]);

            void DrawNote(int fret, float z, string kind)
            {
                var (isOpen, number) = (fret == Open, kind == "Tap" ? 2 : kind == "HOPO" ? 1 : 0);
                if (asked.TryGetValue("notes", out var notes))
                {
                    var look = Keep(new Material(Need(notes == "Plain" ? "Shop/Note" : "Notes/" + notes)));
                    look.SetFloat("_Color", on >= 0 ? 5 : !isOpen ? fret : asked.ContainsKey("phrase") ? 7 : 6);
                    look.SetFloat("_Kind", number);
                    look.SetFloat("_Open", isOpen ? 1 : 0);
                    look.EnableKeyword("ONE_BY_ONE");
                    // each with the light around it first, as in the game
                    var ours = MeshOf(notes == "Plain" ? "Shop/Note" : "Notes/" + notes, number, isOpen);
                    for (var pass = 0; pass < look.passCount; pass++) ourNotes.DrawMesh(ours, Matrix4x4.Translate(new Vector3(isOpen ? 0 : fret - 2, isOpen ? 0.042f : 0.1f, z)), look, 0, pass);
                    return;
                }

                var shape = Read("note-" + (isOpen ? on >= 0 ? "Kick_Octane" : asked.ContainsKey("phrase") ? "Kick_SP" : "Kick_Default" : on >= 0 ? kind == "Tap" ? "Octane_Tap_Default" : $"Octane_{kind}" : $"{Frets[fret]}_{kind}"));
                var usual = Plain(shape is null ? Colors[isOpen ? 0 : fret] : Color.white, 2000, 0.25f);
                if (atlas != null) usual.mainTexture = atlas;
                Put(shape ?? Box(new Vector3(isOpen ? -2 : -0.4f, 0, -0.36f), new Vector3(isOpen ? 2 : 0.4f, 0.12f, 0.36f)), usual, isOpen ? 0 : fret - 2, z, 0.05f);
            }
        }

        using var fire = new CommandBuffer(); // its pass is for the game's own kind of camera, and this one is older
        camera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, fire);
        foreach (var kind in new[] { "lane", "power", "hits", "fire" })
        {
            if (!asked.TryGetValue(kind, out var name)) continue;
            var parts = kind == "lane" ? new[] { "Lanes/" + name } : ShaderNames((kind switch { "power" => "Power/", "fire" => "Fire/", _ => "Hits/" }) + name);
            foreach (var part in parts)
            {
                var look = Keep(new Material(Need(part)));
                var shape = MeshOf(part);
                if (kind == "fire") fire.DrawMesh(shape, Matrix4x4.identity, look, 0, 0);
                else Put(shape, look);
                if (asked.ContainsKey("cost")) Debug.Log($"EFFECT {Path.GetFileName(file)}: {part} takes {CostOf(camera, look, shape):0.000} ms on {SystemInfo.graphicsDeviceName}");
            }
        }

        Develop(camera, picture, file);
    }

    /// <summary>One of the guitars that EFFECT_GUITARS has: its points, and its pictures. They lie as in the game, with the head to the left of the performer.</summary>
    private static void PutGuitar(string boss, Camera camera, float turn, float zoom, float x, bool grid)
    {
        var start = Path.Combine(Environment.GetEnvironmentVariable("EFFECT_GUITARS")!, boss);
        using var from = new BinaryReader(File.OpenRead(start + ".bin"));
        var (points, corners) = (from.ReadInt32(), from.ReadInt32());
        Vector3 Read3() => new(from.ReadSingle(), from.ReadSingle(), from.ReadSingle());
        T[] Of<T>(int count, Func<T> read) => Enumerable.Range(0, count).Select(_ => read()).ToArray();
        var shape = Keep(new Mesh { vertices = Of(points, Read3), normals = Of(points, Read3), uv = Of(points, () => new Vector2(from.ReadSingle(), from.ReadSingle())), triangles = Of(corners, from.ReadInt32) });
        Texture2D Picture(string kind) { var picture = Keep(new Texture2D(2, 2)); picture.LoadImage(File.ReadAllBytes($"{start}.{kind}.jpg")); return picture; }

        var holder = Keep(new GameObject()).transform;
        holder.rotation = Quaternion.Euler(0, 0, grid ? 0 : -10) * Quaternion.Euler(turn, 0, 0);
        holder.position = -(holder.rotation * shape.bounds.center);
        void Hang(Mesh mesh, Material look) { Put(mesh, look); var thing = ((GameObject)Made[^1]).transform; thing.SetParent(holder, false); }
        var body = Keep(new Material(Need("Guitars/Body")));
        body.SetTexture("_Main", Picture("color"));
        body.SetTexture("_Glow", Picture("glow"));
        Hang(shape, body);
        if (grid)
        {
            for (var i = -13; i <= 5; i++) Hang(Box(new Vector3(i * 0.1f - 0.001f, -0.35f, 0.15f), new Vector3(i * 0.1f + (i % 5 == 0 ? 0.004f : 0.001f), 0.35f, 0.151f)), Line());
            for (var i = -3; i <= 3; i++) Hang(Box(new Vector3(-1.3f, i * 0.1f - 0.001f, 0.15f), new Vector3(0.5f, i * 0.1f + (i == 0 ? 0.003f : 0.001f), 0.151f)), Line());
            Material Line() { var line = Keep(new Material(Shader.Find("Preview/Things"))); line.SetColor("_Tint", Color.magenta); line.SetFloat("_Shade", 0); line.mainTexture = Texture2D.whiteTexture; return line; }
        }
        else
        {
            foreach (var part in new[] { "Guitars/Skin", "Guitars/Air" })
            {
                if (Shader.Find("StageHero/" + part) is not { } shader) continue;
                var look = Keep(new Material(shader));
                look.SetFloat("_Boss", StageHero.Looks.EffectShape.GuitarNumber(boss));
                if (part == "Guitars/Skin") look.SetTexture("_Main", body.GetTexture("_Main"));
                Hang(part == "Guitars/Skin" ? shape : MeshOf(part), look);
            }
        }

        camera.transform.SetPositionAndRotation(new Vector3(x, 0, 3), Quaternion.Euler(0, 180, 0));
        (camera.rect, camera.fieldOfView, camera.orthographic, camera.orthographicSize) = (new Rect(0, 0, 1, 1), 22 / zoom, grid, 0.58f / zoom);
    }

    private static void Develop(Camera camera, RenderTexture picture, string file)
    {
        camera.Render();
        var bytes = Keep(new Texture2D(Width, Height, TextureFormat.RGBAHalf, false, true));
        RenderTexture.active = picture;
        bytes.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = null;
        var pixels = bytes.GetPixels();
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(pixels[i].r)), Mathf.LinearToGammaSpace(Mathf.Clamp01(pixels[i].g)), Mathf.LinearToGammaSpace(Mathf.Clamp01(pixels[i].b)), 1);
        }

        var shown = Keep(new Texture2D(Width, Height, TextureFormat.RGB24, false));
        shown.SetPixels(pixels);
        File.WriteAllBytes(file, shown.EncodeToPNG());
        Debug.Log($"EFFECT {Path.GetFileName(file)} is drawn");
    }

    /// <summary>How long the graphics card needs for an effect in one frame, in milliseconds. It is drawn many times, so that waiting for the card does not count.</summary>
    private static double CostOf(Camera camera, Material look, Mesh shape)
    {
        double Time(int times)
        {
            var target = Keep(new RenderTexture(Width, Height, 32, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear));
            using var work = new CommandBuffer();
            work.SetRenderTarget(target);
            work.ClearRenderTarget(true, true, Color.clear);
            work.SetViewProjectionMatrices(camera.worldToCameraMatrix, camera.projectionMatrix);
            work.SetGlobalVector("_WorldSpaceCameraPos", camera.transform.position);
            work.SetViewport(new Rect(0, 0, Width, Height * 0.92f));
            for (var i = 0; i < times; i++) for (var pass = 0; pass < look.passCount; pass++) work.DrawMesh(shape, Matrix4x4.identity, look, 0, pass);
            var point = Keep(new Texture2D(1, 1, TextureFormat.RGBAHalf, false, true));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Graphics.ExecuteCommandBuffer(work);
            RenderTexture.active = target;
            point.ReadPixels(new Rect(900, 300, 1, 1), 0, 0);
            RenderTexture.active = null;
            return watch.Elapsed.TotalMilliseconds;
        }

        Time(20);
        return Enumerable.Range(0, 5).Select(_ => (Time(220) - Time(20)) / 200).OrderBy(time => time).ElementAt(2);
    }

    private static string[] ShaderNames(string start) => AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }).Select(id => AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(id)).name)
        .Where(name => name.StartsWith($"StageHero/{start}")).Select(name => name.Substring("StageHero/".Length)).ToArray();

    private static Shader Need(string name) => Shader.Find("StageHero/" + name) ?? throw new Exception($"There is no '{name}'.");

    private static float FretAt(int note) => Song[note % Song.Length];

    private static T Keep<T>(T made) where T : UnityEngine.Object { Made.Add(made); return made; }

    private static void Put(Mesh mesh, Material material, float x = 0, float z = 0, float y = 0)
    {
        var thing = Keep(new GameObject());
        thing.transform.position = new Vector3(x, y, z);
        thing.AddComponent<MeshFilter>().sharedMesh = mesh;
        thing.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Mesh MeshOf(string effect, int kind = 0, bool isOpen = false)
    {
        var shape = StageHero.Looks.EffectShape.For(effect, kind, isOpen);
        var (places, normals, extras) = (shape.Places, shape.Normals, shape.Extras);
        var points = Enumerable.Range(0, places.Length / 3).ToArray();
        return Keep(new Mesh
        {
            vertices = points.Select(i => new Vector3(places[i * 3], places[i * 3 + 1], places[i * 3 + 2])).ToArray(),
            normals = points.Select(i => new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2])).ToArray(),
            tangents = points.Select(i => new Vector4(extras[i * 4], extras[i * 4 + 1], extras[i * 4 + 2], extras[i * 4 + 3])).ToArray(),
            triangles = shape.Corners,
            bounds = new Bounds(new Vector3(0, 0, 12), Vector3.one * 60),
        });
    }

    private static Mesh Box(Vector3 least, Vector3 most)
    {
        var thing = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var mesh = Keep(UnityEngine.Object.Instantiate(thing.GetComponent<MeshFilter>().sharedMesh));
        UnityEngine.Object.DestroyImmediate(thing);
        mesh.vertices = mesh.vertices.Select(v => new Vector3(Mathf.Lerp(least.x, most.x, v.x + 0.5f), Mathf.Lerp(least.y, most.y, v.y + 0.5f), Mathf.Lerp(least.z, most.z, v.z + 0.5f))).ToArray();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh Read(string name)
    {
        var file = Meshes is null ? null : Path.Combine(Meshes, name + ".bin");
        if (!File.Exists(file)) return null;
        using var from = new BinaryReader(File.OpenRead(file));
        var (count, corners) = (from.ReadInt32(), from.ReadInt32());
        var (at, normals, uv) = (new Vector3[count], new Vector3[count], new Vector2[count]);
        for (var i = 0; i < count; i++)
        {
            at[i] = new Vector3(from.ReadSingle(), from.ReadSingle(), from.ReadSingle());
            normals[i] = new Vector3(from.ReadSingle(), from.ReadSingle(), from.ReadSingle());
            uv[i] = new Vector2(from.ReadSingle(), from.ReadSingle());
        }

        return Keep(new Mesh { vertices = at, normals = normals, uv = uv, triangles = Enumerable.Range(0, corners).Select(_ => from.ReadInt32()).ToArray() });
    }
}

