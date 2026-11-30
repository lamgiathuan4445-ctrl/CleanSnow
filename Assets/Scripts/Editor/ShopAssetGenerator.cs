using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CleanSnow.Core;
using CleanSnow.UI;
using CleanSnow.Upgrades;

/// <summary>
/// Generates crisp 9-slice Tactile UI sprites, captures 256x256 transparent 3D studio icons
/// from Blender FBX models, creates stylized 2D stat icons, wires ToolData / UpgradeConfig,
/// and rebuilds the UpgradePanel hierarchy inside MainHUDCanvas.prefab.
/// </summary>
public static class ShopAssetGenerator
{
    private const string SpritesDir = "Assets/UI/Sprites";
    private const string IconsDir = "Assets/UI/Icons";
    private const string HudPrefabPath = "Assets/Prefabs/UI/MainHUDCanvas.prefab";
    private const string ScenePath = "Assets/Scenes/MainGame.unity";

    private static readonly Color ColCreamFrame = Hex("#FAF6EE");
    private static readonly Color ColCreamBtn = Hex("#FFFDF8");
    private static readonly Color ColStripCream = Hex("#F0E9DC");
    private static readonly Color ColCardIce = Hex("#E6F0F8");
    private static readonly Color ColCardHoverIce = Hex("#EFF7FD");
    private static readonly Color ColCardLocked = Hex("#DCE5EF");
    private static readonly Color ColBtnLocked = Hex("#CBD5E1");
    private static readonly Color ColNavy = Hex("#1B3B6F");
    private static readonly Color ColMutedNavy = Hex("#4A628A");
    private static readonly Color ColGold = Hex("#F5B82E");
    private static readonly Color ColGoldShadow = Hex("#B88114");
    private static readonly Color ColGreenEquipped = Hex("#15803D");

    [MenuItem("CleanSnow/Shop/Generate Tactile Shop Assets & Rebuild UI")]
    public static void MenuGenerateAll()
    {
        GenerateAllAndRebuildShop();
    }

    public static string GenerateAllAndRebuildShop()
    {
        Directory.CreateDirectory(SpritesDir);
        Directory.CreateDirectory(IconsDir);

        GenerateNineSliceSprites();
        GenerateVector2DIcons();
        CaptureAll3DModelIcons();

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureAllTextureImporters();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        UpdateToolDataAssets();
        UpdateUpgradeConfigAsset();
        RebuildUpgradePanelInHudPrefab();
        VerifySceneLinks();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "SHOP_ASSETS_REBUILT_OK";
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }

    // -------------------------------------------------------------------------
    // 1. 9-SLICE TACTILE SPRITES
    // -------------------------------------------------------------------------
    private static void GenerateNineSliceSprites()
    {
        SaveRoundedBox($"{SpritesDir}/UI_ShopFrame.png", 96, 96, 14f, 4f, 7f, ColCreamFrame, ColNavy, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_CardNormal.png", 80, 80, 10f, 3f, 6f, ColCardIce, ColNavy, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_CardHover.png", 80, 80, 10f, 4f, 6f, ColCardHoverIce, ColGold, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_CardLocked.png", 80, 80, 10f, 3f, 5f, ColCardLocked, ColMutedNavy, ColMutedNavy);

        SaveRoundedBox($"{SpritesDir}/UI_ButtonCream.png", 64, 64, 8f, 3f, 5f, ColCreamBtn, ColNavy, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_ButtonGold.png", 64, 64, 8f, 3f, 5f, ColGold, ColNavy, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_ButtonLocked.png", 64, 64, 8f, 3f, 4f, ColBtnLocked, ColMutedNavy, ColMutedNavy);
        SaveRoundedBox($"{SpritesDir}/UI_ButtonEquipped.png", 64, 64, 8f, 3f, 5f, ColGreenEquipped, ColNavy, ColNavy);

        SaveRoundedBox($"{SpritesDir}/UI_NavyBar.png", 64, 64, 8f, 0f, 0f, ColNavy, ColNavy, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_QuickSellStrip.png", 64, 64, 8f, 3f, 0f, ColStripCream, ColNavy, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_CoinPill.png", 64, 48, 8f, 3f, 4f, ColCreamBtn, ColGold, ColGoldShadow);
        SaveRoundedBox($"{SpritesDir}/UI_SpeechBubble.png", 80, 64, 12f, 3f, 5f, ColCreamBtn, ColNavy, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_BadgeNavy.png", 48, 28, 6f, 0f, 0f, ColNavy, ColNavy, ColNavy);

        SaveRoundedBox($"{SpritesDir}/UI_PipEmpty.png", 28, 28, 4f, 3f, 0f, Color.white, ColNavy, ColNavy);
        SaveRoundedBox($"{SpritesDir}/UI_PipFilled.png", 28, 28, 4f, 3f, 0f, ColNavy, ColNavy, ColNavy);

        GenerateCoinIcon($"{SpritesDir}/UI_IconCoin.png", 64);
        GenerateLockIcon($"{SpritesDir}/UI_IconLock.png", 64);
        GenerateCloseXIcon($"{SpritesDir}/UI_IconCloseX.png", 64);
    }

    private static float RoundedBoxSdf(Vector2 p, Vector2 halfSize, float radius)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
        return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
    }

    private static void SaveRoundedBox(
        string path, int w, int h, float radius, float borderThickness, float bottomLedge,
        Color fillColor, Color borderColor, Color ledgeColor)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
        Color[] pixels = new Color[w * h];

        float totalW = w - 2f;
        float totalH = h - 2f;
        Vector2 outerCenter = new Vector2(w * 0.5f, h * 0.5f);
        Vector2 outerHalf = new Vector2(totalW * 0.5f, totalH * 0.5f);

        Vector2 faceCenter = new Vector2(w * 0.5f, h * 0.5f + bottomLedge * 0.5f);
        Vector2 faceHalf = new Vector2(totalW * 0.5f, (totalH - bottomLedge) * 0.5f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector2 pt = new Vector2(x + 0.5f, y + 0.5f);
                float outerDist = RoundedBoxSdf(pt - outerCenter, outerHalf, radius);
                float outerAlpha = Mathf.Clamp01(0.5f - outerDist);
                if (outerAlpha <= 0.001f)
                {
                    pixels[y * w + x] = Color.clear;
                    continue;
                }

                float faceDist = RoundedBoxSdf(pt - faceCenter, faceHalf, Mathf.Max(2f, radius - 1f));
                float faceMask = Mathf.Clamp01(0.5f - faceDist);

                Color col;
                if (bottomLedge > 0.5f && faceMask < 0.99f)
                {
                    Color faceCol = borderThickness > 0.1f && faceDist > -borderThickness
                        ? borderColor
                        : fillColor;
                    col = Color.Lerp(ledgeColor, faceCol, faceMask);
                }
                else if (borderThickness > 0.1f)
                {
                    float innerDist = faceDist + borderThickness;
                    float fillMask = Mathf.Clamp01(0.5f - innerDist);
                    col = Color.Lerp(borderColor, fillColor, fillMask);
                }
                else
                {
                    col = fillColor;
                }

                col.a *= outerAlpha;
                pixels[y * w + x] = col;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    // -------------------------------------------------------------------------
    // 2. VECTOR 2D SYMBOLS & STAT ICONS
    // -------------------------------------------------------------------------
    private static void GenerateCoinIcon(string path, int size)
    {
        Color[] buf = NewCanvas(size);
        float c = size * 0.5f;
        DrawCircle(buf, size, c, c, size * 0.44f, ColNavy);
        DrawCircle(buf, size, c, c, size * 0.36f, ColGold);
        DrawCircle(buf, size, c - 2f, c + 2f, size * 0.25f, Hex("#FDE68A"));
        DrawCircle(buf, size, c, c, size * 0.21f, ColGold);
        DrawCapsule(buf, size, new Vector2(c, c - size * 0.14f), new Vector2(c, c + size * 0.14f), size * 0.045f, ColNavy);
        SaveCanvas(path, buf, size);
    }

    private static void GenerateLockIcon(string path, int size)
    {
        Color[] buf = NewCanvas(size);
        float s = size;
        DrawRing(buf, size, s * 0.5f, s * 0.64f, s * 0.22f, s * 0.13f, ColNavy);
        DrawRoundedBox(buf, size, new Vector2(s * 0.5f, s * 0.35f), new Vector2(s * 0.28f, s * 0.22f), s * 0.06f, ColNavy);
        DrawRoundedBox(buf, size, new Vector2(s * 0.5f, s * 0.35f), new Vector2(s * 0.21f, s * 0.15f), s * 0.04f, Hex("#64748B"));
        DrawCircle(buf, size, s * 0.5f, s * 0.36f, s * 0.055f, ColNavy);
        SaveCanvas(path, buf, size);
    }

    private static void GenerateCloseXIcon(string path, int size)
    {
        Color[] buf = NewCanvas(size);
        float pad = size * 0.22f;
        float hi = size - pad;
        float r = size * 0.095f;
        DrawCapsule(buf, size, new Vector2(pad, pad), new Vector2(hi, hi), r, ColNavy);
        DrawCapsule(buf, size, new Vector2(pad, hi), new Vector2(hi, pad), r, ColNavy);
        SaveCanvas(path, buf, size);
    }

    private static void GenerateVector2DIcons()
    {
        // 1) Dig Power: Impact lightning bolt in sky-blue energy burst
        {
            const int S = 256;
            Color[] buf = NewCanvas(S);
            DrawCircle(buf, S, 128, 128, 96, ColNavy);
            DrawCircle(buf, S, 128, 128, 86, Hex("#E0F2FE"));
            DrawCircle(buf, S, 128, 128, 66, Hex("#38BDF8"));

            Vector2[] bolt =
            {
                new Vector2(142, 206), new Vector2(82, 122), new Vector2(124, 122),
                new Vector2(106, 52), new Vector2(174, 140), new Vector2(130, 140)
            };
            DrawPolygonWithOutline(buf, S, bolt, 7f, ColGold, ColNavy);
            SaveCanvas($"{IconsDir}/Icon_DigPower.png", buf, S);
        }

        // 2) Clearing Radius: Concentric cyan target rings + horizontal expansion arrows
        {
            const int S = 256;
            Color[] buf = NewCanvas(S);
            DrawRing(buf, S, 128, 128, 98, 82, ColNavy);
            DrawRing(buf, S, 128, 128, 92, 86, Hex("#38BDF8"));
            DrawRing(buf, S, 128, 128, 66, 50, ColNavy);
            DrawRing(buf, S, 128, 128, 61, 55, Hex("#7DD3FC"));
            DrawCircle(buf, S, 128, 128, 24, ColNavy);
            DrawCircle(buf, S, 128, 128, 16, ColGold);

            DrawCapsule(buf, S, new Vector2(46, 128), new Vector2(210, 128), 10f, ColNavy);
            DrawCapsule(buf, S, new Vector2(52, 128), new Vector2(204, 128), 5f, Color.white);
            DrawPolygonWithOutline(buf, S, new[] { new Vector2(30, 128), new Vector2(64, 152), new Vector2(64, 104) }, 5f, ColGold, ColNavy);
            DrawPolygonWithOutline(buf, S, new[] { new Vector2(226, 128), new Vector2(192, 152), new Vector2(192, 104) }, 5f, ColGold, ColNavy);
            SaveCanvas($"{IconsDir}/Icon_ClearingRadius.png", buf, S);
        }

        // 3) Bag Capacity: Cozy winter backpack filled with snow
        {
            const int S = 256;
            Color[] buf = NewCanvas(S);
            DrawRing(buf, S, 128, 198, 34, 18, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(128, 118), new Vector2(74, 82), 26f, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(128, 118), new Vector2(66, 74), 22f, Hex("#D97706"));
            DrawRoundedBox(buf, S, new Vector2(128, 148), new Vector2(66, 42), 20f, Hex("#F59E0B"));
            // Front pocket
            DrawRoundedBox(buf, S, new Vector2(128, 86), new Vector2(50, 34), 12f, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(128, 86), new Vector2(43, 27), 9f, Hex("#FDE68A"));
            // Gold buckle
            DrawRoundedBox(buf, S, new Vector2(128, 124), new Vector2(18, 14), 4f, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(128, 124), new Vector2(12, 8), 2f, ColGold);
            // Snow puff on top
            DrawCircle(buf, S, 104, 188, 22, ColNavy);
            DrawCircle(buf, S, 148, 188, 22, ColNavy);
            DrawCircle(buf, S, 126, 196, 26, ColNavy);
            DrawCircle(buf, S, 104, 188, 16, Color.white);
            DrawCircle(buf, S, 148, 188, 16, Color.white);
            DrawCircle(buf, S, 126, 196, 20, Hex("#E0F2FE"));
            SaveCanvas($"{IconsDir}/Icon_BagCapacity.png", buf, S);
        }

        // 4) Move Speed: Golden winged Arctic boot (matching reference!)
        {
            const int S = 256;
            Color[] buf = NewCanvas(S);
            // Wing behind boot
            DrawPolygonWithOutline(buf, S, new[] {
                new Vector2(72, 134), new Vector2(36, 186), new Vector2(96, 166), new Vector2(106, 126)
            }, 6f, Color.white, ColNavy);
            // Boot shaft & sole
            DrawRoundedBox(buf, S, new Vector2(118, 136), new Vector2(40, 62), 14f, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(118, 136), new Vector2(33, 55), 11f, ColGold);
            DrawRoundedBox(buf, S, new Vector2(142, 82), new Vector2(64, 30), 16f, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(142, 82), new Vector2(56, 23), 13f, ColGold);
            // Fur cuff & dark sole
            DrawRoundedBox(buf, S, new Vector2(118, 190), new Vector2(44, 18), 9f, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(118, 190), new Vector2(37, 11), 6f, Color.white);
            DrawRoundedBox(buf, S, new Vector2(142, 58), new Vector2(66, 13), 6f, ColNavy);
            SaveCanvas($"{IconsDir}/Icon_MoveSpeed.png", buf, S);
        }

        // 5) Thermal Suit: Cozy red-orange parka / warm core badge
        {
            const int S = 256;
            Color[] buf = NewCanvas(S);
            DrawRoundedBox(buf, S, new Vector2(128, 118), new Vector2(72, 80), 28f, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(128, 118), new Vector2(64, 72), 24f, Hex("#EA580C"));
            // Collar fur
            DrawRoundedBox(buf, S, new Vector2(128, 182), new Vector2(48, 22), 11f, ColNavy);
            DrawRoundedBox(buf, S, new Vector2(128, 182), new Vector2(41, 15), 8f, Hex("#FEF3C7"));
            // Center zipper & warm flame core
            DrawCapsule(buf, S, new Vector2(128, 56), new Vector2(128, 168), 5f, ColNavy);
            DrawCircle(buf, S, 128, 118, 30, ColNavy);
            DrawCircle(buf, S, 128, 118, 23, ColGold);
            DrawCircle(buf, S, 128, 114, 12, Color.white);
            SaveCanvas($"{IconsDir}/Icon_ThermalSuit.png", buf, S);
        }

        // 6) Robot Upgrade: Cyan gear + golden up arrow
        {
            const int S = 256;
            Color[] buf = NewCanvas(S);
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI * 0.25f;
                Vector2 p = new Vector2(128, 124) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 78f;
                DrawCircle(buf, S, p.x, p.y, 24, ColNavy);
                DrawCircle(buf, S, p.x, p.y, 17, Hex("#38BDF8"));
            }
            DrawCircle(buf, S, 128, 124, 72, ColNavy);
            DrawCircle(buf, S, 128, 124, 63, Hex("#38BDF8"));
            DrawCircle(buf, S, 128, 124, 30, ColNavy);
            DrawCircle(buf, S, 128, 124, 22, ColCreamFrame);

            // Bold upward arrow
            DrawPolygonWithOutline(buf, S, new[] {
                new Vector2(128, 220), new Vector2(174, 170), new Vector2(146, 170),
                new Vector2(146, 108), new Vector2(110, 108), new Vector2(110, 170), new Vector2(82, 170)
            }, 6f, ColGold, ColNavy);
            SaveCanvas($"{IconsDir}/Icon_RobotUpgrade.png", buf, S);
        }

        // 7) Coming Soon: Navy mystery shield + gold question mark
        {
            const int S = 256;
            Color[] buf = NewCanvas(S);
            DrawCircle(buf, S, 128, 128, 92, ColNavy);
            DrawCircle(buf, S, 128, 128, 80, Hex("#475569"));
            for (int y = 90; y <= 210; y++)
            for (int x = 70; x <= 186; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - new Vector2(128, 152);
                float dist = p.magnitude;
                float ang = Mathf.Atan2(p.y, p.x);
                bool inArc = ang >= -0.35f || ang <= -2.75f; // top + right + left hook
                if (dist >= 16f && dist <= 34f && (p.y >= -4f || p.x >= 0f || inArc))
                {
                    float aOut = Mathf.Clamp01(0.5f - (dist - 34f));
                    float aIn = Mathf.Clamp01(0.5f - (16f - dist));
                    BlendPixel(buf, S, x, y, ColGold, aOut * aIn);
                }
            }
            DrawCapsule(buf, S, new Vector2(128, 108), new Vector2(128, 128), 9f, ColGold);
            DrawCircle(buf, S, 128, 80, 11, ColGold);
            SaveCanvas($"{IconsDir}/Icon_ComingSoon.png", buf, S);
        }
    }

    // -------------------------------------------------------------------------
    // 3. 3D STUDIO TRANSPARENT ICON CAPTURE FROM BLENDER FBX
    // -------------------------------------------------------------------------
    private static void CaptureAll3DModelIcons()
    {
        Dictionary<string, Material> mats = LoadAllProjectMaterials();

        CaptureModelIcon("Assets/Models/WinterGlove.fbx", $"{IconsDir}/Icon_WinterGlove.png", mats, new Vector3(-0.6f, 0.55f, -0.9f), 0.94f);
        CaptureModelIcon("Assets/Models/SnowShovel.fbx", $"{IconsDir}/Icon_SnowShovel.png", mats, new Vector3(-0.85f, 0.5f, -0.85f), 0.88f);
        CaptureModelIcon("Assets/Models/WideSnowPusher.fbx", $"{IconsDir}/Icon_WideSnowPusher.png", mats, new Vector3(-0.85f, 0.5f, -0.85f), 0.88f);
        CaptureModelIcon("Assets/Models/SnowBlower.fbx", $"{IconsDir}/Icon_SnowBlower.png", mats, new Vector3(-0.85f, 0.42f, 0.78f), 0.96f);
        CaptureModelIcon("Assets/Models/ThermalMelter.fbx", $"{IconsDir}/Icon_ThermalMelter.png", mats, new Vector3(-0.85f, 0.42f, 0.78f), 0.95f);
        CaptureModelIcon("Assets/Models/SnowBot.fbx", $"{IconsDir}/Icon_SnowBot.png", mats, new Vector3(0.75f, 0.50f, 0.92f), 0.96f);
        CaptureModelIcon("Assets/Models/HeatBeacon.fbx", $"{IconsDir}/Icon_HeatBeacon.png", mats, new Vector3(0.70f, 0.36f, 0.95f), 0.96f);
        CaptureModelIcon("Assets/Models/SnowPlowTruck.fbx", $"{IconsDir}/Icon_SnowTruck.png", mats, new Vector3(0.85f, 0.45f, 0.85f), 0.96f);
    }

    private static Dictionary<string, Material> LoadAllProjectMaterials()
    {
        var map = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" });
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m != null && !map.ContainsKey(m.name))
                map[m.name] = m;
        }
        return map;
    }

    private static void CaptureModelIcon(
        string fbxPath, string outPngPath, Dictionary<string, Material> mats, Vector3 viewDir, float paddingScale)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            Debug.LogWarning($"[ShopAssetGenerator] Missing FBX at {fbxPath}");
            return;
        }

        const int res = 256;
        const int previewLayer = 30;
        Vector3 stageOrigin = new Vector3(5000f, 5000f, 5000f);

        bool prevFog = RenderSettings.fog;
        RenderSettings.fog = false;

        GameObject stage = new GameObject("__IconCaptureStage");
        RenderTexture rt = RenderTexture.GetTemporary(res, res, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture prevRt = RenderTexture.active;

        Texture2D texBlack = new Texture2D(res, res, TextureFormat.RGBA32, false, false);
        Texture2D texWhite = new Texture2D(res, res, TextureFormat.RGBA32, false, false);
        Texture2D texOut = new Texture2D(res, res, TextureFormat.RGBA32, false, false);

        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, stage.transform);
            model.transform.position = stageOrigin;
            model.transform.rotation = Quaternion.identity;

            foreach (MeshRenderer mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.gameObject.layer = previewLayer;
                Material[] shared = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    int dot = shared[i].name.IndexOf('.');
                    string clean = dot > 0 ? shared[i].name.Substring(0, dot) : shared[i].name;
                    if (mats.TryGetValue(clean, out Material mapped))
                    {
                        shared[i] = mapped;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = shared;
            }

            Bounds bounds = ComputeRendererBounds(model);
            Vector3 center = bounds.center;
            float radius = Mathf.Max(0.25f, bounds.extents.magnitude);

            GameObject keyLightGo = new GameObject("KeyLight");
            keyLightGo.transform.SetParent(stage.transform, false);
            keyLightGo.transform.rotation = Quaternion.Euler(36f, -35f, 0f);
            Light keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.65f;
            keyLight.color = new Color(1.0f, 0.98f, 0.94f, 1f);
            keyLight.cullingMask = 1 << previewLayer;

            GameObject fillLightGo = new GameObject("FillLight");
            fillLightGo.transform.SetParent(stage.transform, false);
            fillLightGo.transform.rotation = Quaternion.Euler(-20f, 135f, 0f);
            Light fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.85f;
            fillLight.color = new Color(0.80f, 0.90f, 1.0f, 1f);
            fillLight.cullingMask = 1 << previewLayer;

            GameObject camGo = new GameObject("IconCam");
            camGo.transform.SetParent(stage.transform, false);
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.cullingMask = 1 << previewLayer;
            cam.orthographic = true;
            cam.orthographicSize = ComputeOrthoSize(bounds, viewDir.normalized) * paddingScale;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;
            cam.targetTexture = rt;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;
            urpCam.antialiasing = AntialiasingMode.None;

            Vector3 dir = viewDir.normalized;
            camGo.transform.position = center + dir * (radius * 4f + 2f);
            camGo.transform.LookAt(center, Vector3.up);

            // Two-pass black/white difference matting for clean URP alpha transparency
            cam.backgroundColor = Color.black;
            cam.Render();
            RenderTexture.active = rt;
            texBlack.ReadPixels(new Rect(0, 0, res, res), 0, 0);
            texBlack.Apply();

            cam.backgroundColor = Color.white;
            cam.Render();
            RenderTexture.active = rt;
            texWhite.ReadPixels(new Rect(0, 0, res, res), 0, 0);
            texWhite.Apply();

            Color[] bPx = texBlack.GetPixels();
            Color[] wPx = texWhite.GetPixels();
            Color[] oPx = new Color[bPx.Length];
            for (int i = 0; i < bPx.Length; i++)
            {
                Color b = bPx[i];
                Color w = wPx[i];
                float diff = ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / 3f;
                float alpha = Mathf.Clamp01(1f - diff);
                if (alpha <= 0.015f)
                {
                    oPx[i] = Color.clear;
                }
                else
                {
                    oPx[i] = new Color(
                        Mathf.Clamp01(b.r / alpha),
                        Mathf.Clamp01(b.g / alpha),
                        Mathf.Clamp01(b.b / alpha),
                        alpha);
                }
            }
            texOut.SetPixels(oPx);
            texOut.Apply();
            File.WriteAllBytes(outPngPath, texOut.EncodeToPNG());
        }
        finally
        {
            RenderSettings.fog = prevFog;
            RenderTexture.active = prevRt;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(texBlack);
            UnityEngine.Object.DestroyImmediate(texWhite);
            UnityEngine.Object.DestroyImmediate(texOut);
            UnityEngine.Object.DestroyImmediate(stage);
        }
    }

    private static Bounds ComputeRendererBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(root.transform.position, Vector3.one);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    private static float ComputeOrthoSize(Bounds b, Vector3 viewDir)
    {
        Quaternion rot = Quaternion.LookRotation(-viewDir, Vector3.up);
        Quaternion inv = Quaternion.Inverse(rot);

        Vector3 min = b.min;
        Vector3 max = b.max;
        float maxExtent = 0.2f;

        for (int ix = 0; ix < 2; ix++)
        for (int iy = 0; iy < 2; iy++)
        for (int iz = 0; iz < 2; iz++)
        {
            Vector3 corner = new Vector3(
                ix == 0 ? min.x : max.x,
                iy == 0 ? min.y : max.y,
                iz == 0 ? min.z : max.z) - b.center;
            Vector3 local = inv * corner;
            maxExtent = Mathf.Max(maxExtent, Mathf.Abs(local.x), Mathf.Abs(local.y));
        }
        return maxExtent;
    }

    // -------------------------------------------------------------------------
    // 4. TEXTURE IMPORTERS
    // -------------------------------------------------------------------------
    private static void ConfigureAllTextureImporters()
    {
        var borders = new Dictionary<string, Vector4>
        {
            { "UI_ShopFrame.png", new Vector4(20, 22, 20, 20) },
            { "UI_CardNormal.png", new Vector4(16, 18, 16, 16) },
            { "UI_CardHover.png", new Vector4(16, 18, 16, 16) },
            { "UI_CardLocked.png", new Vector4(16, 18, 16, 16) },
            { "UI_ButtonCream.png", new Vector4(14, 16, 14, 14) },
            { "UI_ButtonGold.png", new Vector4(14, 16, 14, 14) },
            { "UI_ButtonLocked.png", new Vector4(14, 16, 14, 14) },
            { "UI_ButtonEquipped.png", new Vector4(14, 16, 14, 14) },
            { "UI_NavyBar.png", new Vector4(14, 14, 14, 14) },
            { "UI_QuickSellStrip.png", new Vector4(14, 14, 14, 14) },
            { "UI_CoinPill.png", new Vector4(14, 14, 14, 14) },
            { "UI_SpeechBubble.png", new Vector4(16, 16, 16, 16) },
            { "UI_BadgeNavy.png", new Vector4(8, 8, 8, 8) },
            { "UI_PipEmpty.png", new Vector4(7, 7, 7, 7) },
            { "UI_PipFilled.png", new Vector4(7, 7, 7, 7) }
        };

        foreach (string file in Directory.GetFiles(SpritesDir, "*.png"))
        {
            string assetPath = file.Replace('\\', '/');
            string fileName = Path.GetFileName(assetPath);
            Vector4 border = borders.TryGetValue(fileName, out Vector4 b) ? b : Vector4.zero;
            ConfigureSpriteImporter(assetPath, border);
        }

        foreach (string file in Directory.GetFiles(IconsDir, "*.png"))
        {
            string assetPath = file.Replace('\\', '/');
            ConfigureSpriteImporter(assetPath, Vector4.zero);
        }
    }

    private static void ConfigureSpriteImporter(string assetPath, Vector4 border)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (ti == null) return;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spriteBorder = border;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
    }

    // -------------------------------------------------------------------------
    // 5. UPDATE TOOL DATA & UPGRADE CONFIG
    // -------------------------------------------------------------------------
    private static void UpdateToolDataAssets()
    {
        SetToolMeta("Assets/ScriptableObjects/Tools/Tool_BareHands.asset",
            $"{IconsDir}/Icon_WinterGlove.png",
            "Găng tay ấm cơ bản: Bán kính 0.75m, tầm với 2.8m. Dùng để gom tuyết khởi đầu trước khi mua xẻng.");
        SetToolMeta("Assets/ScriptableObjects/Tools/Tool_SnowShovel.asset",
            $"{IconsDir}/Icon_SnowShovel.png",
            "Tăng bán kính đào lên 1.45m và tốc độ đào gấp 3 lần tay không (tầm với 3.5m).");
        SetToolMeta("Assets/ScriptableObjects/Tools/Tool_WidePusher.asset",
            $"{IconsDir}/Icon_WideSnowPusher.png",
            "Lưỡi cào bản rộng 2.35m đẩy tuyết nhanh gấp đôi xẻng thường (tầm với 4.0m).");
        SetToolMeta("Assets/ScriptableObjects/Tools/Tool_SnowBlower.asset",
            $"{IconsDir}/Icon_SnowBlower.png",
            "Phun luồng gió thổi nón cực mạnh rộng 3.40m (tầm với 4.8m), phá sườn đồi nhanh.");
        SetToolMeta("Assets/ScriptableObjects/Tools/Tool_ThermalMelter.asset",
            $"{IconsDir}/Icon_ThermalMelter.png",
            "Súng khò plasma tầm xa 6.0m, tan băng tuyết siêu tốc phạm vi 4.80m hình nón!");
    }

    private static void SetToolMeta(string assetPath, string iconPath, string descVi)
    {
        ToolData td = AssetDatabase.LoadAssetAtPath<ToolData>(assetPath);
        if (td == null) return;
        td.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        td.descriptionVi = descVi;
        EditorUtility.SetDirty(td);
    }

    private static void UpdateUpgradeConfigAsset()
    {
        UpgradeConfig cfg = AssetDatabase.LoadAssetAtPath<UpgradeConfig>("Assets/ScriptableObjects/Upgrades/UpgradeConfig.asset");
        if (cfg == null) return;

        cfg.baseBagCapacity = 28f;
        cfg.baseMoveSpeed = 7.0f;

        cfg.digPowerSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.DigPower,
            displayNameVi = "Lực & Tốc độ đào",
            unitSuffix = "%",
            maxLevel = 8,
            baseCost = 25,
            costIncreasePerLevel = 30,
            bonusPerLevel = 15f
        };

        cfg.radiusSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ClearingRadius,
            displayNameVi = "Phạm vi phụ trợ",
            unitSuffix = "%",
            maxLevel = 8,
            baseCost = 30,
            costIncreasePerLevel = 35,
            bonusPerLevel = 10f
        };

        cfg.capacitySpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.BagCapacity,
            displayNameVi = "Sức chứa túi",
            unitSuffix = "",
            maxLevel = 8,
            baseCost = 15,
            costIncreasePerLevel = 22,
            bonusPerLevel = 36f
        };

        cfg.speedSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.MoveSpeed,
            displayNameVi = "Tốc độ chạy",
            unitSuffix = "m/s",
            maxLevel = 8,
            baseCost = 20,
            costIncreasePerLevel = 24,
            bonusPerLevel = 1.0f
        };

        cfg.thermalSuitSpec = new StatUpgradeSpec
        {
            type = StatUpgradeType.ThermalSuit,
            displayNameVi = "Áo giữ nhiệt",
            unitSuffix = "% giảm lạnh",
            maxLevel = 8,
            baseCost = 22,
            costIncreasePerLevel = 24,
            bonusPerLevel = 16f
        };

        EditorUtility.SetDirty(cfg);
    }

    // -------------------------------------------------------------------------
    // 6. REBUILD TACTILE CARD SHOP INSIDE MainHUDCanvas.prefab
    // -------------------------------------------------------------------------
    private static void RebuildUpgradePanelInHudPrefab()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Vietnamese_SDF.asset");

        Sprite sprFrame = LoadSprite($"{SpritesDir}/UI_ShopFrame.png");
        Sprite sprCardNormal = LoadSprite($"{SpritesDir}/UI_CardNormal.png");
        Sprite sprCardHover = LoadSprite($"{SpritesDir}/UI_CardHover.png");
        Sprite sprCardLocked = LoadSprite($"{SpritesDir}/UI_CardLocked.png");
        Sprite sprBtnCream = LoadSprite($"{SpritesDir}/UI_ButtonCream.png");
        Sprite sprBtnGold = LoadSprite($"{SpritesDir}/UI_ButtonGold.png");
        Sprite sprBtnLocked = LoadSprite($"{SpritesDir}/UI_ButtonLocked.png");
        Sprite sprBtnEquipped = LoadSprite($"{SpritesDir}/UI_ButtonEquipped.png");
        Sprite sprNavyBar = LoadSprite($"{SpritesDir}/UI_NavyBar.png");
        Sprite sprQuickStrip = LoadSprite($"{SpritesDir}/UI_QuickSellStrip.png");
        Sprite sprCoinPill = LoadSprite($"{SpritesDir}/UI_CoinPill.png");
        Sprite sprSpeechBubble = LoadSprite($"{SpritesDir}/UI_SpeechBubble.png");
        Sprite sprBadgeNavy = LoadSprite($"{SpritesDir}/UI_BadgeNavy.png");
        Sprite sprPipEmpty = LoadSprite($"{SpritesDir}/UI_PipEmpty.png");
        Sprite sprPipFilled = LoadSprite($"{SpritesDir}/UI_PipFilled.png");
        Sprite sprIconCoin = LoadSprite($"{SpritesDir}/UI_IconCoin.png");
        Sprite sprIconLock = LoadSprite($"{SpritesDir}/UI_IconLock.png");
        Sprite sprIconCloseX = LoadSprite($"{SpritesDir}/UI_IconCloseX.png");

        using (var scope = new PrefabUtility.EditPrefabContentsScope(HudPrefabPath))
        {
            GameObject root = scope.prefabContentsRoot;
            UpgradePanelUI shopUi = root.GetComponentInChildren<UpgradePanelUI>(true);
            Transform upgradePanelT = root.transform.Find("UpgradePanel");
            if (shopUi == null || upgradePanelT == null)
                throw new InvalidOperationException("UpgradePanel or UpgradePanelUI missing in MainHUDCanvas.prefab");

            // Ensure UpgradePanel does NOT have a fullscreen dim backdrop Image
            Image panelBgImg = upgradePanelT.GetComponent<Image>();
            if (panelBgImg != null)
                UnityEngine.Object.DestroyImmediate(panelBgImg);

            RectTransform upRt = upgradePanelT.GetComponent<RectTransform>();
            upRt.anchorMin = Vector2.zero;
            upRt.anchorMax = Vector2.one;
            upRt.offsetMin = Vector2.zero;
            upRt.offsetMax = Vector2.zero;

            for (int i = upgradePanelT.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(upgradePanelT.GetChild(i).gameObject);

            // ShopFrame anchored to right half (48.75% width, 24px top/bottom/right margins)
            GameObject frameGo = CreateUiImage(upgradePanelT, "ShopFrame", sprFrame, Color.white);
            RectTransform frameRt = frameGo.GetComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(1f, 0f);
            frameRt.anchorMax = new Vector2(1f, 1f);
            frameRt.pivot = new Vector2(1f, 0.5f);
            frameRt.offsetMin = new Vector2(-960f, 24f);
            frameRt.offsetMax = new Vector2(-24f, -24f);

            // 1) HEADER BAR (top: -18, height: 68)
            GameObject headerBar = CreateUiImage(frameRt, "HeaderTitleBg", sprNavyBar, Color.white);
            SetRect(headerBar.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(536f, 66f));
            TMP_Text headerText = CreateTmp(headerBar.transform, "HeaderTitleText", "TRẠM NÂNG CẤP", font, 33f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            SetStretch(headerText.rectTransform, 22f, 6f, 18f, 6f);

            GameObject coinPill = CreateUiImage(frameRt, "CoinPill", sprCoinPill, Color.white);
            RectTransform coinPillRt = coinPill.GetComponent<RectTransform>();
            SetRect(coinPillRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-96f, -18f), new Vector2(252f, 66f));

            GameObject coinIconGo = CreateSimpleImage(coinPillRt, "CoinIcon", sprIconCoin);
            SetRect(coinIconGo.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(40f, 40f));

            TMP_Text coinsText = CreateTmp(coinPillRt, "ShopCoinsText", "$0", font, 29f, ColNavy, TextAlignmentOptions.Right, FontStyles.Bold);
            SetStretch(coinsText.rectTransform, 60f, 4f, 18f, 8f);

            (Button closeBtn, _, _) = CreateUiButton(frameRt, "CloseButton", "", sprBtnCream, Color.white, font, 20f);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -18f), new Vector2(66f, 66f));
            GameObject closeXGo = CreateSimpleImage(closeBtn.transform, "CloseXIcon", sprIconCloseX);
            SetRect(closeXGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(28f, 28f));

            // 2) QUICK-SELL BAG STRIP (top: -96, height: 82)
            GameObject stripGo = CreateUiImage(frameRt, "QuickSellStrip", sprQuickStrip, Color.white);
            RectTransform stripRt = stripGo.GetComponent<RectTransform>();
            SetRect(stripRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(-44f, 82f));

            TMP_Text bagStatusText = CreateTmp(stripRt, "BagStatusText", "TÚI TUYẾT: 0 / 28", font, 23f, ColNavy, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(bagStatusText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -11f), new Vector2(560f, 30f));

            TMP_Text bagHintText = CreateTmp(stripRt, "BagHintText", "Quy đổi tuyết thành tiền ngay tại trạm để nâng cấp", font, 16.5f, ColMutedNavy, TextAlignmentOptions.Left, FontStyles.Normal);
            SetRect(bagHintText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 11f), new Vector2(580f, 24f));

            (Button sellBtn, Image sellBtnBg, TMP_Text sellLbl) = CreateUiButton(stripRt, "SellAllButton", "BÁN TẤT CẢ", sprBtnCream, Color.white, font, 19f);
            SetRect(sellBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(262f, 56f));
            sellLbl.color = ColNavy;

            // 3) 3 HORIZONTAL TABS (top: -190, height: 56)
            (Button tab0Btn, Image tab0Bg, TMP_Text tab0Lbl) = CreateUiButton(frameRt, "Tab_Tools", "DỤNG CỤ ĐÀO", sprBtnGold, Color.white, font, 21f);
            SetRect(tab0Btn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -190f), new Vector2(288f, 56f));
            tab0Lbl.color = ColNavy;

            (Button tab1Btn, Image tab1Bg, TMP_Text tab1Lbl) = CreateUiButton(frameRt, "Tab_Upgrades", "NÂNG CẤP", sprBtnCream, Color.white, font, 21f);
            SetRect(tab1Btn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(288f, 56f));
            tab1Lbl.color = ColNavy;

            (Button tab2Btn, Image tab2Bg, TMP_Text tab2Lbl) = CreateUiButton(frameRt, "Tab_Automation", "TỰ ĐỘNG HÓA", sprBtnCream, Color.white, font, 21f);
            SetRect(tab2Btn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -190f), new Vector2(288f, 56f));
            tab2Lbl.color = ColNavy;

            // 4) 3-COLUMN CARD GRID WITH SCROLLRECT (top: -256, bottom: 112 -> height 664)
            GameObject scrollGo = new GameObject("GridScrollView", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(frameRt, false);
            RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(22f, 112f);
            scrollRt.offsetMax = new Vector2(-22f, -256f);

            GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            viewportGo.transform.SetParent(scrollRt, false);
            Image vpImg = viewportGo.GetComponent<Image>();
            vpImg.color = new Color(1f, 1f, 1f, 0.001f);
            RectTransform vpRt = viewportGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;

            GameObject contentGo = new GameObject("GridContent", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            RectTransform contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 640f);

            GridLayoutGroup glg = contentGo.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(284f, 296f);
            glg.spacing = new Vector2(14f, 14f);
            glg.padding = new RectOffset(6, 6, 8, 8);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.childAlignment = TextAnchor.UpperLeft;

            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt;
            sr.content = contentRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 32f;

            // Pre-build 6 reusable ShopItemCard objects in GridContent
            ShopItemCard[] pool = new ShopItemCard[6];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = CreateShopItemCard(
                    contentRt, i, font,
                    sprCardNormal, sprCardHover, sprCardLocked,
                    sprBtnCream, sprBtnGold, sprBtnLocked, sprBtnEquipped,
                    sprBadgeNavy, sprPipEmpty, sprPipFilled, sprIconLock);
            }

            // 5) FOOTER DESCRIPTION BAR (bottom: +18, height: 84)
            GameObject footerGo = CreateUiImage(frameRt, "FooterBar", sprNavyBar, Color.white);
            RectTransform footerRt = footerGo.GetComponent<RectTransform>();
            SetRect(footerRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-44f, 84f));

            GameObject footerIconGo = CreateSimpleImage(footerRt, "FooterIcon", null);
            SetRect(footerIconGo.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(58f, 58f));

            TMP_Text footerTitle = CreateTmp(footerRt, "FooterTitleText", "TRẠM NÂNG CẤP", font, 20f, ColGold, TextAlignmentOptions.Left, FontStyles.Bold);
            SetRect(footerTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(88f, -10f), new Vector2(-104f, 26f));

            TMP_Text footerDesc = CreateTmp(footerRt, "FooterDescText", "Rê chuột vào một thẻ để xem chi tiết.", font, 16.5f, ColCreamFrame, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            SetRect(footerDesc.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(88f, -38f), new Vector2(-104f, 40f));

            // 6) COMIC SPEECH BUBBLE ON LEFT EDGE OF SHOPFRAME
            GameObject bubbleGo = CreateUiImage(frameRt, "ComicSpeechBubble", sprSpeechBubble, Color.white);
            RectTransform bubbleRt = bubbleGo.GetComponent<RectTransform>();
            SetRect(bubbleRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(-20f, 154f), new Vector2(372f, 96f));
            TMP_Text bubbleText = CreateTmp(bubbleRt, "BubbleText", "Chưa đủ tiền rồi, ra xúc thêm tuyết nhé!", font, 19f, ColNavy, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(bubbleText.rectTransform, 18f, 10f, 18f, 14f);
            bubbleGo.SetActive(false);

            // Wire UpgradePanelUI serialized fields cleanly
            SerializedObject so = new SerializedObject(shopUi);
            so.FindProperty("panelRoot").objectReferenceValue = upgradePanelT.gameObject;
            so.FindProperty("shopFrame").objectReferenceValue = frameRt;
            so.FindProperty("currentCoinsText").objectReferenceValue = coinsText;
            so.FindProperty("coinPillTransform").objectReferenceValue = coinPillRt;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;

            so.FindProperty("bagStatusText").objectReferenceValue = bagStatusText;
            so.FindProperty("bagHintText").objectReferenceValue = bagHintText;
            so.FindProperty("sellAllButton").objectReferenceValue = sellBtn;
            so.FindProperty("sellAllButtonBg").objectReferenceValue = sellBtnBg;
            so.FindProperty("sellAllLabelText").objectReferenceValue = sellLbl;

            so.FindProperty("tabToolsButton").objectReferenceValue = tab0Btn;
            so.FindProperty("tabUpgradesButton").objectReferenceValue = tab1Btn;
            so.FindProperty("tabAutomationButton").objectReferenceValue = tab2Btn;
            so.FindProperty("tabToolsBg").objectReferenceValue = tab0Bg;
            so.FindProperty("tabUpgradesBg").objectReferenceValue = tab1Bg;
            so.FindProperty("tabAutomationBg").objectReferenceValue = tab2Bg;
            so.FindProperty("tabActiveSprite").objectReferenceValue = sprBtnGold;
            so.FindProperty("tabInactiveSprite").objectReferenceValue = sprBtnCream;
            so.FindProperty("sellReadySprite").objectReferenceValue = sprBtnGold;
            so.FindProperty("sellEmptySprite").objectReferenceValue = sprBtnCream;

            so.FindProperty("gridScrollRect").objectReferenceValue = sr;
            SerializedProperty poolProp = so.FindProperty("cardPool");
            poolProp.arraySize = pool.Length;
            for (int i = 0; i < pool.Length; i++)
                poolProp.GetArrayElementAtIndex(i).objectReferenceValue = pool[i];

            so.FindProperty("footerIconImage").objectReferenceValue = footerIconGo.GetComponent<Image>();
            so.FindProperty("footerTitleText").objectReferenceValue = footerTitle;
            so.FindProperty("footerDescText").objectReferenceValue = footerDesc;

            so.FindProperty("speechBubbleRoot").objectReferenceValue = bubbleRt;
            so.FindProperty("speechBubbleText").objectReferenceValue = bubbleText;

            so.FindProperty("iconDigPower").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_DigPower.png");
            so.FindProperty("iconClearingRadius").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_ClearingRadius.png");
            so.FindProperty("iconBagCapacity").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_BagCapacity.png");
            so.FindProperty("iconMoveSpeed").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_MoveSpeed.png");
            so.FindProperty("iconThermalSuit").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_ThermalSuit.png");
            so.FindProperty("iconSnowBot").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_SnowBot.png");
            so.FindProperty("iconRobotUpgrade").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_RobotUpgrade.png");
            so.FindProperty("iconHeatBeacon").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_HeatBeacon.png");
            so.FindProperty("iconSnowTruck").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_SnowTruck.png");
            so.FindProperty("iconComingSoon").objectReferenceValue = LoadSprite($"{IconsDir}/Icon_ComingSoon.png");

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static ShopItemCard CreateShopItemCard(
        Transform parent, int index, TMP_FontAsset font,
        Sprite sprCardNormal, Sprite sprCardHover, Sprite sprCardLocked,
        Sprite sprBtnCream, Sprite sprBtnGold, Sprite sprBtnLocked, Sprite sprBtnEquipped,
        Sprite sprBadgeNavy, Sprite sprPipEmpty, Sprite sprPipFilled, Sprite sprIconLock)
    {
        GameObject cardGo = new GameObject($"ShopItemCard_{index}", typeof(RectTransform));
        cardGo.transform.SetParent(parent, false);

        GameObject visualGo = CreateUiImage(cardGo.transform, "VisualRoot", sprCardNormal, Color.white);
        RectTransform visRt = visualGo.GetComponent<RectTransform>();
        visRt.anchorMin = Vector2.zero;
        visRt.anchorMax = Vector2.one;
        visRt.offsetMin = Vector2.zero;
        visRt.offsetMax = Vector2.zero;
        Image cardBg = visualGo.GetComponent<Image>();

        // Badge top-right
        GameObject badgeGo = CreateUiImage(visRt, "BadgeRoot", sprBadgeNavy, Color.white);
        SetRect(badgeGo.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -8f), new Vector2(108f, 26f));
        TMP_Text badgeTxt = CreateTmp(badgeGo.transform, "BadgeText", "ĐỀ XUẤT", font, 14.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        SetStretch(badgeTxt.rectTransform, 4f, 2f, 4f, 2f);
        badgeGo.SetActive(false);

        // Centered icon (112x112)
        GameObject iconGo = CreateSimpleImage(visRt, "ItemIcon", null);
        SetRect(iconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(112f, 112f));
        Image iconImg = iconGo.GetComponent<Image>();

        // Item Title
        TMP_Text titleTxt = CreateTmp(visRt, "TitleText", $"Vật phẩm {index}", font, 20f, ColNavy, TextAlignmentOptions.Center, FontStyles.Bold);
        titleTxt.enableAutoSizing = true;
        titleTxt.fontSizeMin = 15f;
        titleTxt.fontSizeMax = 20f;
        SetRect(titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(256f, 32f));

        // Horizontal Pips Container (up to 8 pips, 18x18 each)
        GameObject pipsGo = new GameObject("PipsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        pipsGo.transform.SetParent(visRt, false);
        SetRect(pipsGo.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -176f), new Vector2(246f, 24f));
        HorizontalLayoutGroup hlg = pipsGo.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        Image[] pipImgs = new Image[8];
        for (int p = 0; p < 8; p++)
        {
            GameObject pipObj = CreateUiImage(pipsGo.transform, $"Pip_{p}", sprPipEmpty, Color.white);
            pipObj.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
            Image pipImg = pipObj.GetComponent<Image>();
            pipImg.type = Image.Type.Sliced;
            pipImgs[p] = pipImg;
        }

        // Bottom Action Button
        (Button btn, Image btnBg, TMP_Text btnLbl) = CreateUiButton(visRt, "ActionButton", "$0", sprBtnCream, Color.white, font, 21f);
        SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(246f, 60f));

        GameObject lockGo = CreateSimpleImage(btn.transform, "LockIcon", sprIconLock);
        SetRect(lockGo.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 2f), new Vector2(22f, 22f));
        lockGo.SetActive(false);

        ShopItemCard card = cardGo.AddComponent<ShopItemCard>();
        SerializedObject cardSo = new SerializedObject(card);
        cardSo.FindProperty("visualRoot").objectReferenceValue = visRt;
        cardSo.FindProperty("cardBackground").objectReferenceValue = cardBg;
        cardSo.FindProperty("badgeRoot").objectReferenceValue = badgeGo;
        cardSo.FindProperty("badgeText").objectReferenceValue = badgeTxt;
        cardSo.FindProperty("iconImage").objectReferenceValue = iconImg;
        cardSo.FindProperty("titleText").objectReferenceValue = titleTxt;
        cardSo.FindProperty("pipsContainer").objectReferenceValue = pipsGo.transform;

        SerializedProperty pipsProp = cardSo.FindProperty("pipImages");
        pipsProp.arraySize = pipImgs.Length;
        for (int p = 0; p < pipImgs.Length; p++)
            pipsProp.GetArrayElementAtIndex(p).objectReferenceValue = pipImgs[p];

        cardSo.FindProperty("actionButton").objectReferenceValue = btn;
        cardSo.FindProperty("actionButtonBg").objectReferenceValue = btnBg;
        cardSo.FindProperty("lockIconImage").objectReferenceValue = lockGo.GetComponent<Image>();
        cardSo.FindProperty("actionLabelText").objectReferenceValue = btnLbl;

        cardSo.FindProperty("cardNormalSprite").objectReferenceValue = sprCardNormal;
        cardSo.FindProperty("cardHoverSprite").objectReferenceValue = sprCardHover;
        cardSo.FindProperty("cardLockedSprite").objectReferenceValue = sprCardLocked;
        cardSo.FindProperty("btnCreamSprite").objectReferenceValue = sprBtnCream;
        cardSo.FindProperty("btnGoldSprite").objectReferenceValue = sprBtnGold;
        cardSo.FindProperty("btnLockedSprite").objectReferenceValue = sprBtnLocked;
        cardSo.FindProperty("btnEquippedSprite").objectReferenceValue = sprBtnEquipped;
        cardSo.FindProperty("pipEmptySprite").objectReferenceValue = sprPipEmpty;
        cardSo.FindProperty("pipFilledSprite").objectReferenceValue = sprPipFilled;
        cardSo.ApplyModifiedPropertiesWithoutUndo();

        return card;
    }

    private static void VerifySceneLinks()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        UpgradePanelUI shopUi = UnityEngine.Object.FindFirstObjectByType<UpgradePanelUI>(FindObjectsInactive.Include);
        if (shopUi != null && PrefabUtility.IsPartOfPrefabInstance(shopUi))
        {
            PrefabUtility.RevertObjectOverride(shopUi, InteractionMode.AutomatedAction);
            PrefabUtility.RevertObjectOverride(shopUi.GetComponent<RectTransform>(), InteractionMode.AutomatedAction);
        }

        GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        if (gm != null && shopUi != null)
        {
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("upgradePanelUI").objectReferenceValue = shopUi;
            gmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gm);
        }

        int missing = 0;
        foreach (GameObject r in scene.GetRootGameObjects())
            missing += CountMissingScriptsRecursive(r);
        if (missing > 0)
            throw new InvalidOperationException($"Missing scripts detected in scene: {missing}");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static int CountMissingScriptsRecursive(GameObject go)
    {
        int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        for (int i = 0; i < go.transform.childCount; i++)
            count += CountMissingScriptsRecursive(go.transform.GetChild(i).gameObject);
        return count;
    }

    // -------------------------------------------------------------------------
    // HELPERS: CANVAS RASTERIZATION + UI OBJECT FACTORY
    // -------------------------------------------------------------------------
    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    private static Color[] NewCanvas(int size) => new Color[size * size];

    private static void SaveCanvas(string path, Color[] buf, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        tex.SetPixels(buf);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void BlendPixel(Color[] buf, int size, int x, int y, Color col, float alpha)
    {
        if (x < 0 || x >= size || y < 0 || y >= size || alpha <= 0.001f)
            return;

        int idx = y * size + x;
        float srcA = Mathf.Clamp01(col.a * alpha);
        Color dst = buf[idx];
        float outA = srcA + dst.a * (1f - srcA);
        if (outA <= 0.0001f)
        {
            buf[idx] = Color.clear;
            return;
        }
        buf[idx] = new Color(
            (col.r * srcA + dst.r * dst.a * (1f - srcA)) / outA,
            (col.g * srcA + dst.g * dst.a * (1f - srcA)) / outA,
            (col.b * srcA + dst.b * dst.a * (1f - srcA)) / outA,
            outA);
    }

    private static void DrawCircle(Color[] buf, int size, float cx, float cy, float r, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r - 2));
        int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + r + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r - 2));
        int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + r + 2));
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r;
            BlendPixel(buf, size, x, y, col, Mathf.Clamp01(0.5f - d));
        }
    }

    private static void DrawRing(Color[] buf, int size, float cx, float cy, float outerR, float innerR, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - outerR - 2));
        int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + outerR + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - outerR - 2));
        int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + outerR + 2));
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            float aOut = Mathf.Clamp01(0.5f - (dist - outerR));
            float aIn = Mathf.Clamp01(0.5f - (innerR - dist));
            BlendPixel(buf, size, x, y, col, aOut * aIn);
        }
    }

    private static void DrawRoundedBox(Color[] buf, int size, Vector2 center, Vector2 halfSize, float radius, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - halfSize.x - 2));
        int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(center.x + halfSize.x + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(center.y - halfSize.y - 2));
        int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(center.y + halfSize.y + 2));
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            float d = RoundedBoxSdf(new Vector2(x + 0.5f, y + 0.5f) - center, halfSize, radius);
            BlendPixel(buf, size, x, y, col, Mathf.Clamp01(0.5f - d));
        }
    }

    private static void DrawCapsule(Color[] buf, int size, Vector2 a, Vector2 b, float r, Color col)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 2));
        int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 2));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 2));
        int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 2));
        Vector2 ab = b - a;
        float denom = Mathf.Max(0.0001f, Vector2.Dot(ab, ab));
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
            float h = Mathf.Clamp01(Vector2.Dot(p - a, ab) / denom);
            float d = (p - (a + ab * h)).magnitude - r;
            BlendPixel(buf, size, x, y, col, Mathf.Clamp01(0.5f - d));
        }
    }

    private static void DrawPolygonWithOutline(Color[] buf, int size, Vector2[] pts, float outlineRadius, Color fill, Color outline)
    {
        for (int i = 0; i < pts.Length; i++)
            DrawCapsule(buf, size, pts[i], pts[(i + 1) % pts.Length], outlineRadius, outline);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            if (IsPointInPolygon(new Vector2(x + 0.5f, y + 0.5f), pts))
                BlendPixel(buf, size, x, y, fill, 1f);
        }
    }

    private static bool IsPointInPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
            {
                inside = !inside;
            }
        }
        return inside;
    }

    private static GameObject CreateUiImage(Transform parent, string name, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        return go;
    }

    private static GameObject CreateSimpleImage(Transform parent, string name, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = sprite != null;
        return go;
    }

    private static TMP_Text CreateTmp(
        Transform parent, string name, string text, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions align, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    private static (Button, Image, TMP_Text) CreateUiButton(
        Transform parent, string name, string label, Sprite sprite, Color bgColor, TMP_FontAsset font, float fontSize)
    {
        GameObject go = CreateUiImage(parent, name, sprite, bgColor);
        Image bg = go.GetComponent<Image>();
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = bg;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f);
        cb.pressedColor = new Color(0.90f, 0.90f, 0.90f, 1f);
        cb.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.90f);
        btn.colors = cb;

        TMP_Text txt = CreateTmp(go.transform, "Label", label, font, fontSize, ColNavy, TextAlignmentOptions.Center, FontStyles.Bold);
        SetStretch(txt.rectTransform, 10f, 4f, 10f, 8f);
        return (btn, bg, txt);
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void SetStretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }
}
