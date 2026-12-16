#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// =============================================================================
//  A CRIPTA DO CAVALEIRO  —  construtor completo da fase 2.5D
//  Menu: Cripta do Cavaleiro > Montar Jogo Completo (apaga a cena)
//
//  Monta tudo por código e salva em Assets/Scenes/Fase01.unity:
//  - cenário 3D (malhas com UV em escala de mundo + materiais compartilhados)
//  - Grid + Tilemaps em Sorting Layers ("Fundo" e "Frente") + Tile Palette pronta
//  - iluminação de tochas, névoa e pós-processamento (bloom, vinheta, cor)
//  - cavaleiro com "game feel", itens, moedas, perigos, checkpoints e abismo
//  - HUD (corações, moedas, tempo, inventário), pausa, telas de fim e sons
// =============================================================================
public static class LevelBuilder
{
    private const string PastaTiles = "Assets/Art/Tiles";
    private const string PastaMat = "Assets/Materials/Gerados";
    private const string PastaPaleta = "Assets/Palettes";
    private const string CenaPath = "Assets/Scenes/Fase01.unity";

    private static int camadaChao;
    private static readonly Dictionary<string, Mesh> malhas = new Dictionary<string, Mesh>();

    private static Material mPedra, mParede, mPedraEscura, mBronze, mOuro, mFerro, mMadeira, mCaixa;
    private static Material mChama, mRuna, mBandeiraApagada, mBandeiraAcesa, mTrono, mPartAlfa, mPartAditivo;
    private static Sprite sCavaleiro, sGlow, sCoracaoCheio, sCoracaoVazio, sMoeda, sMoldura;
    private static Tile[,] tPedra;
    private static Tile tBronze, tBandTopo, tBandBase;

    // =========================================================================
    //  MENU
    // =========================================================================

    [MenuItem("Cripta do Cavaleiro/Montar Jogo Completo (apaga a cena)", false, 0)]
    public static void Montar()
    {
        if (!EditorUtility.DisplayDialog("Montar Jogo Completo",
                "Isto APAGA todos os objetos da cena aberta e monta a fase completa do zero.\n\nContinuar?",
                "Montar", "Cancelar"))
        {
            return;
        }

        try
        {
            Progresso("Preparando assets...", 0.05f);
            malhas.Clear();
            Pastas();
            Etiquetas();
            PrepararAssets();

            Progresso("Tiles e Tile Palette...", 0.25f);
            CriarTilesEPaleta();
            ItemData[] itens = CriarItens();
            VolumeProfile perfil = CriarPerfilPos();

            Progresso("Limpando a cena...", 0.35f);
            LimparCena();

            GameObject amb = new GameObject("== AMBIENTE ==");
            GameObject cen = new GameObject("== CENARIO ==");
            GameObject jog = new GameObject("== GAMEPLAY ==");
            GameObject sis = new GameObject("== SISTEMAS ==");

            Progresso("Luzes, câmera e pós-processamento...", 0.4f);
            Camera cam = Ambiente(amb.transform, perfil);

            Progresso("Construindo a cripta...", 0.5f);
            Cenario(cen.transform);
            CamadasTilemap(cen.transform);

            Progresso("Cavaleiro, itens e perigos...", 0.7f);
            PlayerHealth vida;
            GameObject jogador = Gameplay(jog.transform, cen.transform, itens, out vida);

            CameraFollow follow = cam.gameObject.AddComponent<CameraFollow>();
            SetRef(follow, "target", jogador.transform);

            Progresso("HUD e sistemas...", 0.85f);
            Sistemas(sis.transform, vida);

            Progresso("Salvando a cena Fase01...", 0.95f);
            Salvar();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Debug.Log("<b>[Cripta do Cavaleiro]</b> Fase montada e salva em " + CenaPath +
                  ". Aperte Play! (A/D mover, Espaço pular, Shift dash, 1-4 itens, E portão, P pausa)");
    }

    [MenuItem("Cripta do Cavaleiro/Abrir Tile Palette", false, 20)]
    public static void AbrirPaleta()
    {
        EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
    }

    private static void Progresso(string msg, float p)
    {
        EditorUtility.DisplayProgressBar("A Cripta do Cavaleiro", msg, p);
    }

    // =========================================================================
    //  PROJETO: pastas, layers e sorting layers
    // =========================================================================

    private static void Pastas()
    {
        Garantir(PastaMat);
        Garantir("Assets/Materials/Fisica");
        Garantir(PastaTiles + "/TileAssets");
        Garantir(PastaPaleta);
        Garantir("Assets/Scenes");
        Garantir("Assets/Items");
        Garantir("Assets/Settings");
    }

    private static void Garantir(string caminho)
    {
        string[] partes = caminho.Split('/');
        string atual = partes[0];
        for (int i = 1; i < partes.Length; i++)
        {
            string prox = atual + "/" + partes[i];
            if (!AssetDatabase.IsValidFolder(prox))
            {
                AssetDatabase.CreateFolder(atual, partes[i]);
            }

            atual = prox;
        }
    }

    private static void Etiquetas()
    {
        Object[] tm = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tm == null || tm.Length == 0)
        {
            camadaChao = 0;
            return;
        }

        SerializedObject so = new SerializedObject(tm[0]);

        // Layer "Ground" (o PlayerController detecta o chão por ela)
        camadaChao = LayerMask.NameToLayer("Ground");
        if (camadaChao < 0)
        {
            SerializedProperty layers = so.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty sp = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(sp.stringValue))
                {
                    sp.stringValue = "Ground";
                    camadaChao = i;
                    break;
                }
            }
        }

        // Sorting Layers: "Fundo" (atrás de tudo) e "Frente" (na frente de tudo)
        SerializedProperty sl = so.FindProperty("m_SortingLayers");
        if (sl != null)
        {
            AdicionarSortingLayer(sl, "Fundo", true);
            AdicionarSortingLayer(sl, "Frente", false);
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        if (camadaChao < 0)
        {
            camadaChao = 0;
        }
    }

    private static void AdicionarSortingLayer(SerializedProperty sl, string nome, bool antesDoDefault)
    {
        for (int i = 0; i < sl.arraySize; i++)
        {
            if (sl.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == nome)
            {
                return;
            }
        }

        int idx = antesDoDefault ? 0 : sl.arraySize;
        sl.InsertArrayElementAtIndex(idx);
        SerializedProperty e = sl.GetArrayElementAtIndex(idx);
        e.FindPropertyRelative("name").stringValue = nome;
        int id = (nome.GetHashCode() & 0x7FFFFFFF) | 1;
        e.FindPropertyRelative("uniqueID").intValue = id;
        SerializedProperty locked = e.FindPropertyRelative("locked");
        if (locked != null)
        {
            locked.intValue = 0;
        }
    }

    // =========================================================================
    //  ASSETS: texturas, sprites, materiais
    // =========================================================================

    private static void PrepararAssets()
    {
        Texture2D texPedra = Textura("Assets/Textures/StoneBricks.png");
        Texture2D texBronze = Textura("Assets/Textures/BronzeWorn.png");
        Texture2D texMadeira = Textura("Assets/Art/Texturas/Madeira.png");
        Texture2D texCaixa = Textura("Assets/Art/Texturas/Caixa.png");

        mPedra = Mat("M_Pedra", new Color(0.86f, 0.8f, 0.72f), texPedra, 0.18f, 0f, null);
        mParede = Mat("M_Parede", new Color(0.6f, 0.55f, 0.5f), texPedra, 0.1f, 0f, null);
        mPedraEscura = Mat("M_PedraEscura", new Color(0.42f, 0.38f, 0.36f), texPedra, 0.12f, 0f, null);
        mBronze = Mat("M_Bronze", new Color(1f, 0.92f, 0.8f), texBronze, 0.55f, 0.4f, null);
        mOuro = Mat("M_Ouro", new Color(1f, 0.78f, 0.25f), null, 0.75f, 0.6f, new Color(1.6f, 1.0f, 0.25f));
        mFerro = Mat("M_Ferro", new Color(0.3f, 0.3f, 0.33f), null, 0.5f, 0.5f, null);
        mMadeira = Mat("M_Madeira", Color.white, texMadeira, 0.2f, 0f, null);
        mCaixa = Mat("M_Caixa", Color.white, texCaixa, 0.2f, 0f, null);
        mChama = Mat("M_Chama", new Color(1f, 0.6f, 0.2f), null, 0f, 0f, new Color(6f, 2.4f, 0.5f));
        mRuna = Mat("M_Runa", new Color(0.3f, 0.85f, 1f), null, 0.6f, 0f, new Color(0.6f, 2.6f, 4f));
        mBandeiraApagada = Mat("M_BandeiraApagada", new Color(0.35f, 0.33f, 0.33f), null, 0.1f, 0f, null);
        mBandeiraAcesa = Mat("M_BandeiraAcesa", new Color(0.85f, 0.12f, 0.12f), null, 0.2f, 0f, new Color(1.4f, 0.3f, 0.1f));
        mTrono = Mat("M_Trono", new Color(1f, 0.8f, 0.35f), null, 0.8f, 0.6f, new Color(0.9f, 0.6f, 0.15f));
        mPartAlfa = MatParticula("M_Particula", false);
        mPartAditivo = MatParticula("M_ParticulaBrilho", true);

        sCavaleiro = SpriteDe("Assets/Sprites/Cavaleiro.png", 100f, SpriteAlignment.BottomCenter, false, Vector4.zero);
        sGlow = SpriteDe("Assets/Art/UI/Glow.png", 128f, SpriteAlignment.Center, false, Vector4.zero);
        sCoracaoCheio = SpriteDe("Assets/Art/UI/Coracao_Cheio.png", 100f, SpriteAlignment.Center, false, Vector4.zero);
        sCoracaoVazio = SpriteDe("Assets/Art/UI/Coracao_Vazio.png", 100f, SpriteAlignment.Center, false, Vector4.zero);
        sMoeda = SpriteDe("Assets/Art/UI/Moeda_Icone.png", 100f, SpriteAlignment.Center, false, Vector4.zero);
        sMoldura = SpriteDe("Assets/Art/UI/Slot_Moldura.png", 100f, SpriteAlignment.Center, false, new Vector4(32f, 32f, 32f, 32f));
    }

    private static Texture2D Textura(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            bool mudou = false;
            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; mudou = true; }
            if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; mudou = true; }
            if (imp.anisoLevel < 4) { imp.anisoLevel = 4; mudou = true; }
            if (mudou) imp.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Sprite SpriteDe(string path, float ppu, SpriteAlignment alinhamento, bool mipmap, Vector4 borda)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            imp.mipmapEnabled = mipmap;
            imp.alphaIsTransparency = true;
            imp.spriteBorder = borda;

            TextureImporterSettings st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)alinhamento;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Shader ShaderLit()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        return s != null ? s : Shader.Find("Standard");
    }

    private static Material Mat(string nome, Color cor, Texture2D tex, float suavidade, float metal, Color? emissao)
    {
        string path = PastaMat + "/" + nome + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(ShaderLit());
            AssetDatabase.CreateAsset(m, path);
        }
        else
        {
            m.shader = ShaderLit();
        }

        m.SetColor("_BaseColor", cor);
        m.SetColor("_Color", cor);
        m.SetTexture("_BaseMap", tex);
        m.SetTexture("_MainTex", tex);
        m.SetFloat("_Smoothness", suavidade);
        m.SetFloat("_Metallic", metal);

        if (emissao.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissao.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material MatParticula(string nome, bool aditivo)
    {
        string path = PastaMat + "/" + nome + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Material fonte = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
            m = fonte != null ? new Material(fonte) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }

        if (aditivo)
        {
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    private static PhysicsMaterial2D Fisica(string nome, float atrito)
    {
        string path = "Assets/Materials/Fisica/" + nome + ".physicsMaterial2D";
        PhysicsMaterial2D m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (m == null)
        {
            m = new PhysicsMaterial2D(nome);
            AssetDatabase.CreateAsset(m, path);
        }

        m.friction = atrito;
        m.bounciness = 0f;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static AudioClip Clip(string nome)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + nome + ".wav");
    }

    // =========================================================================
    //  TILES + TILE PALETTE
    // =========================================================================

    private static void CriarTilesEPaleta()
    {
        tPedra = new Tile[2, 2];
        for (int x = 0; x < 2; x++)
        {
            for (int y = 0; y < 2; y++)
            {
                string n = "Pedra_" + x + y;
                tPedra[x, y] = CriarTile(n, SpriteDe(PastaTiles + "/" + n + ".png", 256f, SpriteAlignment.Center, true, Vector4.zero));
            }
        }

        tBronze = CriarTile("Bronze", SpriteDe(PastaTiles + "/Bronze.png", 256f, SpriteAlignment.Center, true, Vector4.zero));
        tBandTopo = CriarTile("Estandarte_Topo", SpriteDe(PastaTiles + "/Estandarte_Topo.png", 128f, SpriteAlignment.Center, true, Vector4.zero));
        tBandBase = CriarTile("Estandarte_Base", SpriteDe(PastaTiles + "/Estandarte_Base.png", 128f, SpriteAlignment.Center, true, Vector4.zero));

        // Tile Palette pronta (Window > 2D > Tile Palette > "Paleta_Cripta")
        string caminho = PastaPaleta + "/Paleta_Cripta.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(caminho) != null)
        {
            AssetDatabase.DeleteAsset(caminho);
        }

        GameObject paleta = GridPaletteUtility.CreateNewPalette(PastaPaleta, "Paleta_Cripta",
            GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
        if (paleta == null)
        {
            return;
        }

        string path = AssetDatabase.GetAssetPath(paleta);
        GameObject conteudo = PrefabUtility.LoadPrefabContents(path);
        Tilemap tm = conteudo.GetComponentInChildren<Tilemap>();
        if (tm != null)
        {
            tm.SetTile(new Vector3Int(0, 1, 0), tPedra[0, 1]);
            tm.SetTile(new Vector3Int(1, 1, 0), tPedra[1, 1]);
            tm.SetTile(new Vector3Int(0, 0, 0), tPedra[0, 0]);
            tm.SetTile(new Vector3Int(1, 0, 0), tPedra[1, 0]);
            tm.SetTile(new Vector3Int(3, 0, 0), tBronze);
            tm.SetTile(new Vector3Int(5, 1, 0), tBandTopo);
            tm.SetTile(new Vector3Int(5, 0, 0), tBandBase);
        }

        PrefabUtility.SaveAsPrefabAsset(conteudo, path);
        PrefabUtility.UnloadPrefabContents(conteudo);
    }

    private static Tile CriarTile(string nome, Sprite sprite)
    {
        string path = PastaTiles + "/TileAssets/T_" + nome + ".asset";
        Tile t = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (t == null)
        {
            t = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(t, path);
        }

        t.sprite = sprite;
        t.color = Color.white;
        t.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(t);
        return t;
    }

    private static TileBase Pedra(int x, int y)
    {
        return tPedra[((x % 2) + 2) % 2, ((y % 2) + 2) % 2];
    }

    // =========================================================================
    //  ITENS (ScriptableObjects) e PÓS-PROCESSAMENTO
    // =========================================================================

    private static ItemData[] CriarItens()
    {
        return new[]
        {
            Item("PocaoDeVida", "Poção de Vida", ItemType.HealthPotion, 2f, 0f, "Icon_Pocao"),
            Item("BotasAgilidade", "Botas de Agilidade", ItemType.SpeedBoots, 1.6f, 6f, "Icon_Botas"),
            Item("EscudoRunico", "Escudo Rúnico", ItemType.RuneShield, 1f, 8f, "Icon_Escudo"),
            Item("ChaveReal", "Chave Real", ItemType.RoyalKey, 1f, 0f, "Icon_Chave"),
        };
    }

    private static ItemData Item(string arquivo, string nome, ItemType tipo, float efeito, float duracao, string icone)
    {
        string path = "Assets/Items/" + arquivo + ".asset";
        ItemData d = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (d == null)
        {
            d = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(d, path);
        }

        d.itemName = nome;
        d.itemType = tipo;
        d.effectValue = efeito;
        d.duration = duracao;
        d.consumable = true;
        d.icon = SpriteDe("Assets/Sprites/Items/" + icone + ".png", 100f, SpriteAlignment.Center, false, Vector4.zero);
        EditorUtility.SetDirty(d);
        return d;
    }

    private static VolumeProfile CriarPerfilPos()
    {
        string path = "Assets/Settings/Cripta_PosProcessamento.asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null)
        {
            AssetDatabase.DeleteAsset(path);
        }

        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(perfil, path);

        Bloom bloom = perfil.Add<Bloom>(true);
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(1.1f);
        bloom.scatter.Override(0.68f);
        bloom.tint.Override(new Color(1f, 0.86f, 0.7f));

        Vignette vinheta = perfil.Add<Vignette>(true);
        vinheta.intensity.Override(0.42f);
        vinheta.smoothness.Override(0.45f);
        vinheta.color.Override(Color.black);

        ColorAdjustments cor = perfil.Add<ColorAdjustments>(true);
        cor.postExposure.Override(0.1f);
        cor.contrast.Override(16f);
        cor.saturation.Override(6f);
        cor.colorFilter.Override(new Color(1f, 0.95f, 0.88f));

        Tonemapping tone = perfil.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.Neutral);

        foreach (VolumeComponent c in perfil.components)
        {
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, perfil);
        }

        EditorUtility.SetDirty(perfil);
        AssetDatabase.SaveAssets();
        return perfil;
    }

    // =========================================================================
    //  CENA
    // =========================================================================

    private static void LimparCena()
    {
        Scene cena = SceneManager.GetActiveScene();
        foreach (GameObject go in cena.GetRootGameObjects())
        {
            Object.DestroyImmediate(go);
        }
    }

    private static Camera Ambiente(Transform pai, VolumeProfile perfil)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.13f, 0.11f, 0.16f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.035f, 0.03f, 0.045f);
        RenderSettings.fogStartDistance = 20f;
        RenderSettings.fogEndDistance = 50f;
        RenderSettings.reflectionIntensity = 0.4f;

        // Luar fraco e frio: dá forma ao cenário e projeta sombras
        GameObject lua = new GameObject("Luz_Luar");
        lua.transform.SetParent(pai, false);
        lua.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
        Light dl = lua.AddComponent<Light>();
        dl.type = LightType.Directional;
        dl.color = new Color(0.55f, 0.63f, 0.95f);
        dl.intensity = 0.35f;
        dl.shadows = LightShadows.Soft;
        dl.shadowStrength = 0.65f;

        // Câmera em perspectiva (2.5D com paralaxe)
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = 42f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 150f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.018f, 0.03f);
        cam.allowHDR = true;
        camGo.transform.position = new Vector3(-10f, 4f, -16f);
        camGo.transform.rotation = Quaternion.Euler(5f, 0f, 0f);
        camGo.AddComponent<AudioListener>();
        UniversalAdditionalCameraData dados = cam.GetUniversalAdditionalCameraData();
        dados.renderPostProcessing = true;
        dados.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        PoeiraNoAr(camGo.transform);

        GameObject vol = new GameObject("Pos_Processamento");
        vol.transform.SetParent(pai, false);
        Volume v = vol.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 1f;
        v.sharedProfile = perfil;

        return cam;
    }

    private static void PoeiraNoAr(Transform camera)
    {
        GameObject go = new GameObject("Poeira_No_Ar");
        go.transform.SetParent(camera, false);
        go.transform.localPosition = new Vector3(0f, 0f, 16f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 10f;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new Color(1f, 0.88f, 0.7f, 0.5f);
        main.maxParticles = 350;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 32f;

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(40f, 22f, 12f);

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.25f;
        noise.frequency = 0.25f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Gradiente(0f, 0.8f, 0f));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mPartAlfa;
        r.sortingOrder = 25;
    }

    // -------------------------------------------------------------------------
    //  Cenário 3D
    // -------------------------------------------------------------------------

    private static void Cenario(Transform pai)
    {
        // Parede do fundo (recebe a luz das tochas), teto e paredes laterais
        Bloco("Parede_Fundo", pai, new Vector3(43f, -0.5f, 7f), new Vector3(140f, 27f, 2f), mParede, false, 0, true, 4f);
        Bloco("Teto", pai, new Vector3(43f, 13f, 2f), new Vector3(136f, 4f, 10f), mPedraEscura, true, 0, true, 4f);
        Bloco("Parede_Esquerda", pai, new Vector3(-20f, 0f, 2f), new Vector3(4f, 30f, 10f), mPedraEscura, true, 0, true, 4f);
        Bloco("Parede_Direita", pai, new Vector3(108f, 0f, 2f), new Vector3(4f, 30f, 10f), mPedraEscura, true, 0, true, 4f);

        // Pisos (layer Ground) — o topo de cada piso fica em y = 0
        Piso(pai, "Piso_Entrada", -22f, 14f);
        Piso(pai, "Piso_Salao", 23f, 44f);
        Piso(pai, "Piso_Trono", 62f, 110f);

        // Plataformas
        Plataforma(pai, "Plataforma_Alta", 30f, 36.5f, 5.5f, true);
        Plataforma(pai, "Plataforma_Caixa", 41f, 43.5f, 3.4f, false);
        Plataforma(pai, "Degrau_1", 46f, 49f, 1f, true);
        Plataforma(pai, "Degrau_2", 51f, 54f, 2.5f, true);
        Plataforma(pai, "Degrau_3", 56f, 59f, 4f, true);
        Plataforma(pai, "Plataforma_Chave", 74f, 82f, 6f, true);

        // Fundo dos abismos: espinhos e brilho vermelho ameaçador
        Bloco("Fundo_Abismo_1", pai, new Vector3(18.5f, -6.5f, 2f), new Vector3(9f, 1f, 8f), mPedraEscura, false, 0, true, 4f);
        Bloco("Fundo_Abismo_2", pai, new Vector3(53f, -6.5f, 2f), new Vector3(18f, 1f, 8f), mPedraEscura, false, 0, true, 4f);
        Espinhos(pai, 14.5f, 22.5f, -6f, false);
        Espinhos(pai, 44.5f, 61.5f, -6f, false);
        Luz(pai, new Vector3(18.5f, -4.6f, 0f), new Color(1f, 0.15f, 0.1f), 9f, 2.2f, "Luz_Abismo_1");
        Luz(pai, new Vector3(53f, -4.6f, 0f), new Color(1f, 0.15f, 0.1f), 12f, 2.6f, "Luz_Abismo_2");

        // Colunas com tochas
        float[] colunas = { -14f, -4f, 6f, 16f, 26f, 36f, 46f, 56f, 66f, 76f, 86f };
        foreach (float x in colunas)
        {
            Coluna(pai, x);
            Tocha(pai, new Vector3(x, 3.8f, 2.6f));
        }

        // Estalactites de pedra no teto
        foreach (float x in new[] { 2f, 22f, 61f, 88f })
        {
            Bloco("Estalactite", pai, new Vector3(x, 10.2f, 2f), new Vector3(1.3f, 1.8f, 1.3f), mPedraEscura, false, 0, true, 2f);
        }

        // Correntes decorativas
        Corrente(pai, new Vector3(17f, 11f, 2f), 5f);
        Corrente(pai, new Vector3(20.5f, 11f, 1.8f), 3.5f);
        Corrente(pai, new Vector3(89f, 11f, 2.2f), 4f);
        Corrente(pai, new Vector3(99.5f, 11f, 2.4f), 3f);

        // Caixas decorativas junto à parede
        CaixaDecor(pai, new Vector3(-11f, 0.6f, 4.4f), 1.2f);
        CaixaDecor(pai, new Vector3(-9.8f, 0.55f, 4.7f), 1.1f);
        CaixaDecor(pai, new Vector3(-10.4f, 1.7f, 4.5f), 1.0f);
        CaixaDecor(pai, new Vector3(9.5f, 0.6f, 4.5f), 1.2f);
        CaixaDecor(pai, new Vector3(69.5f, 0.6f, 4.4f), 1.2f);
        CaixaDecor(pai, new Vector3(70.6f, 0.55f, 4.6f), 1.1f);
        CaixaDecor(pai, new Vector3(84.5f, 0.6f, 4.5f), 1.2f);
    }

    private static void Piso(Transform pai, string nome, float x0, float x1)
    {
        Bloco(nome, pai, new Vector3((x0 + x1) * 0.5f, -1.5f, 2f), new Vector3(x1 - x0, 3f, 8f), mPedra, true, camadaChao, true, 4f);
    }

    private static void Plataforma(Transform pai, string nome, float x0, float x1, float topo, bool correntes)
    {
        Bloco(nome, pai, new Vector3((x0 + x1) * 0.5f, topo - 0.4f, 0f), new Vector3(x1 - x0, 0.8f, 3f), mPedra, true, camadaChao, true, 4f);
        if (correntes)
        {
            Corrente(pai, new Vector3(x0 + 0.4f, 11f, 1.3f), 11f - topo);
            Corrente(pai, new Vector3(x1 - 0.4f, 11f, 1.3f), 11f - topo);
        }
    }

    private static void Coluna(Transform pai, float x)
    {
        Bloco("Coluna", pai, new Vector3(x, -1.5f, 3.6f), new Vector3(1.4f, 25f, 1.4f), mPedraEscura, false, 0, true, 2f);
        Bloco("Capitel", pai, new Vector3(x, 10.65f, 3.6f), new Vector3(2.1f, 0.7f, 2.1f), mPedra, false, 0, true, 2f);
        Bloco("Base", pai, new Vector3(x, 0.35f, 3.6f), new Vector3(2.0f, 0.7f, 2.0f), mPedra, false, 0, true, 2f);
    }

    private static void Tocha(Transform pai, Vector3 pos)
    {
        GameObject t = new GameObject("Tocha");
        t.transform.SetParent(pai, false);
        t.transform.position = pos;

        BlocoLocal("Suporte", t.transform, new Vector3(0f, -0.25f, 0.2f), new Vector3(0.14f, 0.14f, 0.5f), mFerro, false, 0, true, 1f, false);
        BlocoLocal("Haste", t.transform, new Vector3(0f, -0.15f, 0f), new Vector3(0.12f, 0.5f, 0.12f), mMadeira, false, 0, true, 1f, false);
        BlocoLocal("Cuia", t.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.42f, 0.2f, 0.42f), mFerro, false, 0, true, 1f, false);

        GameObject chama = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        chama.name = "Chama";
        Object.DestroyImmediate(chama.GetComponent<Collider>());
        chama.transform.SetParent(t.transform, false);
        chama.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        chama.transform.localScale = new Vector3(0.3f, 0.48f, 0.3f);
        MeshRenderer cr = chama.GetComponent<MeshRenderer>();
        cr.sharedMaterial = mChama;
        cr.shadowCastingMode = ShadowCastingMode.Off;

        Light l = Luz(t.transform, new Vector3(0f, 0.7f, -0.5f), new Color(1f, 0.58f, 0.26f), 11f, 3.2f, "Luz_Tocha");
        Faiscas(t.transform, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.62f, 0.2f), 5f, "Brasas", 0.9f);

        TorchFlicker tf = t.AddComponent<TorchFlicker>();
        SetRef(tf, "luz", l);
        SetRef(tf, "chama", chama.transform);
        SetFloat(tf, "intensidadeBase", 3.2f);
        SetFloat(tf, "variacao", 0.9f);
    }

    private static void Corrente(Transform pai, Vector3 topo, float comprimento)
    {
        GameObject c = new GameObject("Corrente");
        c.transform.SetParent(pai, false);
        c.transform.position = topo;
        int n = Mathf.Max(2, Mathf.RoundToInt(comprimento / 0.36f));
        for (int i = 0; i < n; i++)
        {
            GameObject elo = BlocoLocal("Elo", c.transform, new Vector3(0f, -0.18f - i * 0.36f, 0f),
                new Vector3(0.18f, 0.4f, 0.07f), mFerro, false, 0, true, 1f, false);
            if (i % 2 == 1)
            {
                elo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
        }
    }

    private static void CaixaDecor(Transform pai, Vector3 pos, float tamanho)
    {
        GameObject c = BlocoLocal("Caixa_Decor", pai, Vector3.zero, Vector3.one * tamanho, mCaixa, false, 0, false, 1f, true);
        c.transform.position = pos;
        c.transform.rotation = Quaternion.Euler(0f, Mathf.Repeat(pos.x * 37f, 30f) - 15f, 0f);
        GameObjectUtility.SetStaticEditorFlags(c, StaticEditorFlags.BatchingStatic);
    }

    private static void Espinhos(Transform pai, float x0, float x1, float y, bool perigo)
    {
        GameObject e = new GameObject(perigo ? "Espinhos" : "Espinhos_Decor");
        e.transform.SetParent(pai, false);
        e.transform.position = new Vector3((x0 + x1) * 0.5f, y, 0f);

        float largura = x1 - x0;
        if (perigo)
        {
            BoxCollider2D bc = e.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(largura, 0.6f);
            bc.offset = new Vector2(0f, 0.3f);
            e.AddComponent<SpikeHazard>();
        }

        int n = Mathf.Max(1, Mathf.RoundToInt(largura / 0.5f));
        float passo = largura / n;
        for (int i = 0; i < n; i++)
        {
            float lx = -largura * 0.5f + passo * 0.5f + i * passo;
            foreach (float z in new[] { -0.55f, 0.55f })
            {
                GameObject dente = new GameObject("Dente");
                dente.transform.SetParent(e.transform, false);
                dente.transform.localPosition = new Vector3(lx, 0f, z);
                dente.transform.localScale = new Vector3(1f, 2.2f, 1f);
                GameObject ponta = BlocoLocal("Ponta", dente.transform, Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), mFerro, false, 0, true, 1f, false);
                ponta.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
        }
    }

    // -------------------------------------------------------------------------
    //  Tilemaps (Grid + Sorting Layers)
    // -------------------------------------------------------------------------

    private static void CamadasTilemap(Transform pai)
    {
        GameObject gridGo = new GameObject("Grid_Tilemaps");
        gridGo.transform.SetParent(pai, false);
        Grid grid = gridGo.AddComponent<Grid>();
        grid.cellSize = new Vector3(2f, 2f, 0f);

        // 1) Friso de bronze no alto da parede (Sorting Layer "Fundo")
        Tilemap friso = NovoTilemap(gridGo.transform, "Tilemap_Friso_Bronze", 5.85f, "Fundo", 0, new Color(0.5f, 0.42f, 0.32f));
        for (int x = -12; x <= 54; x++)
        {
            friso.SetTile(new Vector3Int(x, 4, 0), tBronze);
        }

        // 2) Estandartes entre as colunas e ao lado do Portão
        Tilemap est = NovoTilemap(gridGo.transform, "Tilemap_Estandartes", 5.8f, "Fundo", 2, new Color(0.6f, 0.55f, 0.55f));
        foreach (float meio in new[] { -9f, 1f, 11f, 21f, 31f, 41f, 51f, 61f, 71f, 81f })
        {
            int cx = Mathf.FloorToInt(meio / 2f);
            est.SetTile(new Vector3Int(cx, 2, 0), tBandTopo);
            est.SetTile(new Vector3Int(cx, 1, 0), tBandBase);
        }

        foreach (int cx in new[] { 44, 49 })
        {
            est.SetTile(new Vector3Int(cx, 3, 0), tBandTopo);
            est.SetTile(new Vector3Int(cx, 2, 0), tBandBase);
        }

        // 3) Escombros: blocos de pedra empilhados junto à parede
        Tilemap esc = NovoTilemap(gridGo.transform, "Tilemap_Escombros", 4.6f, "Fundo", 4, new Color(0.36f, 0.33f, 0.31f));
        int[,] pilhas = { { -7, 2 }, { -6, 1 }, { 5, 1 }, { 12, 2 }, { 19, 1 }, { 33, 2 }, { 34, 1 }, { 41, 1 }, { 51, 2 } };
        for (int i = 0; i < pilhas.GetLength(0); i++)
        {
            for (int h = 0; h < pilhas[i, 1]; h++)
            {
                esc.SetTile(new Vector3Int(pilhas[i, 0], h, 0), Pedra(pilhas[i, 0], h));
            }
        }

        // 4) Silhuetas de colunas em primeiro plano (Sorting Layer "Frente") — paralaxe
        Tilemap sil = NovoTilemap(gridGo.transform, "Tilemap_Silhuetas_Frente", -6f, "Frente", 0, new Color(0.05f, 0.045f, 0.05f, 0.92f));
        foreach (int cx in new[] { 2, 15, 27, 40 })
        {
            for (int y = -4; y <= 8; y++)
            {
                sil.SetTile(new Vector3Int(cx, y, 0), Pedra(cx, y));
            }
        }
    }

    private static Tilemap NovoTilemap(Transform grid, string nome, float z, string sortingLayer, int ordem, Color cor)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(grid, false);
        go.transform.localPosition = new Vector3(0f, 0f, z);
        Tilemap tm = go.AddComponent<Tilemap>();
        TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
        tr.sortingLayerName = sortingLayer;
        tr.sortingOrder = ordem;
        tm.color = cor;
        return tm;
    }

    // -------------------------------------------------------------------------
    //  Gameplay
    // -------------------------------------------------------------------------

    private static GameObject Gameplay(Transform pai, Transform cenario, ItemData[] itens, out PlayerHealth vida)
    {
        Vector3 inicio = new Vector3(-12f, 1.2f, 0f);

        // Ponto inicial (primeiro checkpoint)
        GameObject spawn = new GameObject("Ponto_Inicial");
        spawn.transform.SetParent(pai, false);
        spawn.transform.position = inicio;
        BoxCollider2D sc = spawn.AddComponent<BoxCollider2D>();
        sc.isTrigger = true;
        sc.size = new Vector2(0.5f, 0.5f);
        Checkpoint cp0 = spawn.AddComponent<Checkpoint>();
        SetBool(cp0, "pontoInicial", true);

        GameObject jogador = Cavaleiro(inicio, out vida);

        foreach (float x in new[] { 25.5f, 39.6f, 64.5f })
        {
            CheckpointBandeira(pai, x);
        }

        // Moedas
        float[,] moedas =
        {
            { -8f, 1.3f }, { -7f, 1.3f }, { -6f, 1.3f },
            { 0f, 1.4f }, { 1.2f, 2.2f }, { 2.4f, 2.8f }, { 3.6f, 3.0f }, { 4.8f, 2.8f }, { 6f, 2.2f }, { 7.2f, 1.4f },
            { 15.6f, 2.2f }, { 17f, 3.2f }, { 18.5f, 3.6f }, { 20f, 3.2f }, { 21.4f, 2.2f },
            { 26.5f, 1.3f }, { 27.5f, 1.3f },
            { 31f, 6.7f }, { 32f, 6.9f }, { 33f, 7f }, { 36f, 6.7f },
            { 33.4f, 2.8f }, { 34.5f, 3.4f }, { 35.6f, 2.8f },
            { 41.6f, 4.6f }, { 42.4f, 4.8f }, { 43.2f, 4.6f },
            { 45.6f, 2.6f }, { 47.5f, 2.4f }, { 50f, 3.9f }, { 52.5f, 3.9f }, { 55f, 5.4f }, { 59.8f, 5.2f }, { 61f, 3.6f },
            { 66f, 1.3f }, { 67f, 1.3f }, { 69f, 2.9f }, { 76f, 2.9f },
            { 75.5f, 7.3f }, { 77f, 7.5f }, { 78.5f, 7.5f },
            { 85f, 1.3f }, { 86f, 1.3f }, { 87f, 1.3f }, { 88f, 1.3f },
        };
        GameObject grupoMoedas = new GameObject("Moedas");
        grupoMoedas.transform.SetParent(pai, false);
        for (int i = 0; i < moedas.GetLength(0); i++)
        {
            Moeda(grupoMoedas.transform, new Vector3(moedas[i, 0], moedas[i, 1], 0f));
        }

        // Itens
        ItemColetavel(pai, itens[0], new Vector3(9.5f, 1.5f, 0f), new Color(1f, 0.35f, 0.35f));
        ItemColetavel(pai, itens[1], new Vector3(34.2f, 6.9f, 0f), new Color(0.55f, 1f, 0.6f));
        ItemColetavel(pai, itens[2], new Vector3(57.5f, 5.4f, 0f), new Color(0.45f, 0.75f, 1f));
        ItemColetavel(pai, itens[3], new Vector3(80.5f, 7.4f, 0f), new Color(1f, 0.85f, 0.35f));

        // Perigos e mecanismos
        Espinhos(pai, 33f, 36f, 0f, true);
        Espinhos(pai, 68f, 70f, 0f, true);
        Espinhos(pai, 75f, 77f, 0f, true);
        RunaDeSalto(pai, 29f);
        RunaDeSalto(pai, 72.5f);
        PonteQueCai(pai, 18.5f);
        CaixaEmpurravel(pai, new Vector3(37.6f, 0.7f, 0f));

        GameObject abismo = new GameObject("Abismo_KillZone");
        abismo.transform.SetParent(pai, false);
        abismo.transform.position = new Vector3(43f, -7.5f, 0f);
        BoxCollider2D ac = abismo.AddComponent<BoxCollider2D>();
        ac.isTrigger = true;
        ac.size = new Vector2(150f, 3f);
        abismo.AddComponent<KillZone>();

        PortaoDoTrono(pai, cenario, 94f);

        return jogador;
    }

    private static GameObject Cavaleiro(Vector3 pos, out PlayerHealth vida)
    {
        GameObject p = new GameObject("Player");
        p.tag = "Player";
        p.transform.position = pos;
        p.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);

        Rigidbody2D rb = p.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        CapsuleCollider2D cap = p.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Vertical;
        cap.size = new Vector2(2.0f, 3.4f);
        cap.sharedMaterial = Fisica("SemAtrito", 0f);

        GameObject gc = new GameObject("GroundCheck");
        gc.transform.SetParent(p.transform, false);
        gc.transform.localPosition = new Vector3(0f, -1.75f, 0f);

        PlayerController pc = p.AddComponent<PlayerController>();
        vida = p.AddComponent<PlayerHealth>();
        InventorySystem inv = p.AddComponent<InventorySystem>();
        SetRef(pc, "groundCheck", gc.transform);
        SetMask(pc, "groundLayer", 1 << camadaChao);
        SetFloat(pc, "groundCheckRadius", 0.35f);
        SetInt(vida, "maxHealth", 5);
        SetInt(inv, "slotCount", 4);

        // Visual com pivô nos pés (para o squash & stretch)
        GameObject vis = new GameObject("Visual");
        vis.transform.SetParent(p.transform, false);
        vis.transform.localPosition = new Vector3(0f, -1.7f, 0f);
        SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = sCavaleiro;
        sr.sortingOrder = 10;

        // Bolha do Escudo Rúnico (ligada pelo PlayerHealth)
        GameObject escudo = new GameObject("Escudo_Visual");
        escudo.transform.SetParent(p.transform, false);
        escudo.transform.localScale = new Vector3(4.2f, 4.2f, 1f);
        SpriteRenderer er = escudo.AddComponent<SpriteRenderer>();
        er.sprite = sGlow;
        er.color = new Color(0.35f, 0.75f, 1f, 0.55f);
        er.sortingOrder = 11;
        escudo.SetActive(false);
        SetRef(vida, "shieldVisual", escudo);

        // Sombra no chão
        GameObject sombra = new GameObject("Sombra_Jogador");
        SpriteRenderer so = sombra.AddComponent<SpriteRenderer>();
        so.sprite = sGlow;
        so.color = new Color(0f, 0f, 0f, 0.6f);
        so.sortingOrder = 9;
        sombra.transform.position = pos + Vector3.down;

        PlayerVisualFX fx = vis.AddComponent<PlayerVisualFX>();
        SetRef(fx, "body", rb);
        SetRef(fx, "sprite", sr);
        SetRef(fx, "groundCheck", gc.transform);
        SetMask(fx, "groundLayer", 1 << camadaChao);
        SetRef(fx, "sombra", so);

        return p;
    }

    private static void CheckpointBandeira(Transform pai, float x)
    {
        GameObject c = new GameObject("Checkpoint");
        c.transform.SetParent(pai, false);
        c.transform.position = new Vector3(x, 0f, 0f);
        BoxCollider2D bc = c.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(1.6f, 4f);
        bc.offset = new Vector2(0f, 2f);

        BlocoLocal("Mastro", c.transform, new Vector3(0f, 1.9f, 0.7f), new Vector3(0.14f, 3.8f, 0.14f), mFerro, false, 0, true, 1f, false);
        BlocoLocal("Ponta", c.transform, new Vector3(0f, 3.85f, 0.7f), new Vector3(0.26f, 0.26f, 0.26f), mOuro, false, 0, true, 1f, false);
        GameObject bandeira = BlocoLocal("Bandeira", c.transform, new Vector3(0.62f, 3.3f, 0.7f), new Vector3(1.1f, 0.75f, 0.06f), mBandeiraApagada, false, 0, false, 1f, false);
        Light luz = Luz(c.transform, new Vector3(0.4f, 3.2f, -0.3f), new Color(1f, 0.65f, 0.3f), 7f, 2.6f, "Luz_Checkpoint");

        Checkpoint cp = c.AddComponent<Checkpoint>();
        SetRef(cp, "bandeira", bandeira.GetComponent<MeshRenderer>());
        SetRef(cp, "materialAtivo", mBandeiraAcesa);
        SetRef(cp, "luz", luz);
    }

    private static void Moeda(Transform pai, Vector3 pos)
    {
        GameObject m = new GameObject("Moeda");
        m.transform.SetParent(pai, false);
        m.transform.position = pos;
        CircleCollider2D c = m.AddComponent<CircleCollider2D>();
        c.isTrigger = true;
        c.radius = 0.45f;
        RingCollectible rc = m.AddComponent<RingCollectible>();
        SetFloat(rc, "rotateSpeed", 220f);
        PickupFX fx = m.AddComponent<PickupFX>();
        SetEnum(fx, "tipo", 0);
        SetColor(fx, "cor", new Color(1f, 0.82f, 0.3f));

        GameObject v = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        v.name = "Visual";
        Object.DestroyImmediate(v.GetComponent<Collider>());
        v.transform.SetParent(m.transform, false);
        v.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        v.transform.localScale = new Vector3(0.62f, 0.05f, 0.62f);
        MeshRenderer mr = v.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mOuro;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void ItemColetavel(Transform pai, ItemData dado, Vector3 pos, Color cor)
    {
        GameObject it = new GameObject("Item_" + dado.itemType);
        it.transform.SetParent(pai, false);
        it.transform.position = pos;
        CircleCollider2D c = it.AddComponent<CircleCollider2D>();
        c.isTrigger = true;
        c.radius = 0.6f;
        CollectibleItem ci = it.AddComponent<CollectibleItem>();
        SetRef(ci, "itemData", dado);
        SetInt(ci, "amount", 1);
        PickupFX fx = it.AddComponent<PickupFX>();
        SetEnum(fx, "tipo", 1);
        SetColor(fx, "cor", cor);
        RotatingProp rp = it.AddComponent<RotatingProp>();
        SetVec3(rp, "rotationSpeed", Vector3.zero);
        SetFloat(rp, "bobAmplitude", 0.18f);
        SetFloat(rp, "bobFrequency", 2.4f);

        GameObject halo = new GameObject("Brilho");
        halo.transform.SetParent(it.transform, false);
        halo.transform.localScale = new Vector3(2.6f, 2.6f, 1f);
        SpriteRenderer hr = halo.AddComponent<SpriteRenderer>();
        hr.sprite = sGlow;
        hr.color = new Color(cor.r, cor.g, cor.b, 0.55f);
        hr.sortingOrder = 5;

        GameObject icone = new GameObject("Icone");
        icone.transform.SetParent(it.transform, false);
        icone.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
        SpriteRenderer ir = icone.AddComponent<SpriteRenderer>();
        ir.sprite = dado.icon;
        ir.sortingOrder = 6;

        Luz(it.transform, new Vector3(0f, 0f, -0.6f), cor, 4f, 1.4f, "Luz_Item");
    }

    private static void RunaDeSalto(Transform pai, float x)
    {
        GameObject r = new GameObject("Runa_De_Salto");
        r.transform.SetParent(pai, false);
        r.transform.position = new Vector3(x, 0f, 0f);
        BoxCollider2D bc = r.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(1.5f, 0.8f);
        bc.offset = new Vector2(0f, 0.4f);
        SpringPad sp = r.AddComponent<SpringPad>();
        SetVec2(sp, "launchForce", new Vector2(0f, 20f));

        BlocoLocal("Base", r.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.9f, 0.24f, 1.9f), mPedraEscura, false, 0, true, 1f, false);

        GameObject disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disco.name = "Disco_Runico";
        Object.DestroyImmediate(disco.GetComponent<Collider>());
        disco.transform.SetParent(r.transform, false);
        disco.transform.localPosition = new Vector3(0f, 0.27f, 0f);
        disco.transform.localScale = new Vector3(1.4f, 0.03f, 1.4f);
        disco.GetComponent<MeshRenderer>().sharedMaterial = mRuna;
        RotatingProp rp = disco.AddComponent<RotatingProp>();
        SetVec3(rp, "rotationSpeed", new Vector3(0f, 70f, 0f));
        SetFloat(rp, "bobAmplitude", 0f);

        Luz(r.transform, new Vector3(0f, 1f, -0.5f), new Color(0.3f, 0.8f, 1f), 5f, 2.5f, "Luz_Runa");
        Faiscas(r.transform, new Vector3(0f, 0.3f, 0f), new Color(0.4f, 0.9f, 1f), 10f, "Faiscas_Runa", 1.4f);
    }

    private static void PonteQueCai(Transform pai, float cx)
    {
        GameObject p = new GameObject("Ponte_Que_Cai");
        p.transform.SetParent(pai, false);
        p.transform.position = new Vector3(cx, -0.2f, 0f);
        p.layer = camadaChao;
        Rigidbody2D rb = p.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        BoxCollider2D bc = p.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(3.6f, 0.4f);
        FallingBridge fb = p.AddComponent<FallingBridge>();
        SetFloat(fb, "fallDelay", 0.45f);
        SetFloat(fb, "respawnDelay", 3f);

        for (int i = 0; i < 7; i++)
        {
            BlocoLocal("Tabua", p.transform, new Vector3(-1.56f + i * 0.52f, 0.11f, 0f), new Vector3(0.46f, 0.18f, 2.4f), mMadeira, false, 0, false, 1f, false);
        }

        foreach (float z in new[] { -1.15f, 1.15f })
        {
            BlocoLocal("Viga", p.transform, new Vector3(0f, -0.05f, z), new Vector3(3.8f, 0.14f, 0.14f), mMadeira, false, 0, false, 1f, false);
        }
    }

    private static void CaixaEmpurravel(Transform pai, Vector3 pos)
    {
        GameObject c = BlocoLocal("Caixa_Empurravel", pai, Vector3.zero, new Vector3(1.4f, 1.4f, 1.4f), mCaixa, false, camadaChao, false, 1f, true);
        c.transform.position = pos;
        Rigidbody2D rb = c.AddComponent<Rigidbody2D>();
        rb.mass = 2f;
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        BoxCollider2D bc = c.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(1.4f, 1.4f);
        bc.sharedMaterial = Fisica("Atrito", 0.5f);
    }

    private static void PortaoDoTrono(Transform pai, Transform cenario, float x)
    {
        // Moldura de pedra (atrás do plano de jogo) e cabeceira (na frente, esconde a grade erguida)
        Bloco("Portal_Coluna_E", cenario, new Vector3(x - 2f, 3.6f, 1.3f), new Vector3(1.2f, 7.2f, 1.4f), mPedraEscura, false, 0, true, 4f);
        Bloco("Portal_Coluna_D", cenario, new Vector3(x + 2f, 3.6f, 1.3f), new Vector3(1.2f, 7.2f, 1.4f), mPedraEscura, false, 0, true, 4f);
        Bloco("Portal_Cabeceira", cenario, new Vector3(x, 9f, -0.5f), new Vector3(5.6f, 4f, 1f), mPedraEscura, false, 0, true, 4f);
        Bloco("Portal_Friso_Ouro", cenario, new Vector3(x, 7.1f, -1.05f), new Vector3(5.2f, 0.22f, 0.12f), mOuro, false, 0, true, 1f);
        Tocha(cenario, new Vector3(x - 2f, 4.4f, 0.4f));
        Tocha(cenario, new Vector3(x + 2f, 4.4f, 0.4f));

        // Sala do trono (revelada quando o portão abre)
        float tx = x + 7f;
        Bloco("Trono_Degrau", cenario, new Vector3(tx, 0.3f, 2.6f), new Vector3(3.4f, 0.6f, 2.6f), mPedraEscura, false, 0, true, 2f);
        Bloco("Trono_Assento", cenario, new Vector3(tx, 1.1f, 2.5f), new Vector3(1.8f, 1f, 1.4f), mTrono, false, 0, true, 1f);
        Bloco("Trono_Encosto", cenario, new Vector3(tx, 2.7f, 3.1f), new Vector3(1.8f, 3.2f, 0.3f), mTrono, false, 0, true, 1f);
        Bloco("Trono_Braco_E", cenario, new Vector3(tx - 0.95f, 1.8f, 2.5f), new Vector3(0.25f, 0.9f, 1.4f), mTrono, false, 0, true, 1f);
        Bloco("Trono_Braco_D", cenario, new Vector3(tx + 0.95f, 1.8f, 2.5f), new Vector3(0.25f, 0.9f, 1.4f), mTrono, false, 0, true, 1f);
        Bloco("Trono_Coroa", cenario, new Vector3(tx, 4.5f, 3.1f), new Vector3(0.9f, 0.5f, 0.3f), mOuro, false, 0, true, 1f);
        Light luzTrono = Luz(cenario, new Vector3(tx - 1f, 4f, 0.5f), new Color(1f, 0.8f, 0.4f), 14f, 0f, "Luz_Trono");

        // Portão (grade de bronze sólida que sobe ao usar a Chave Real)
        GameObject g = new GameObject("Portao_Real");
        g.transform.SetParent(pai, false);
        g.transform.position = new Vector3(x, 0f, 0f);
        BoxCollider2D trig = g.AddComponent<BoxCollider2D>();
        trig.isTrigger = true;
        trig.size = new Vector2(5f, 5f);
        trig.offset = new Vector2(-1.4f, 2.5f);

        GameObject grade = new GameObject("Grade");
        grade.transform.SetParent(g.transform, false);
        grade.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        BoxCollider2D solido = grade.AddComponent<BoxCollider2D>();
        solido.size = new Vector2(2.8f, 5.2f);
        for (int i = 0; i < 7; i++)
        {
            float bx = -1.32f + i * 0.44f;
            BlocoLocal("Barra", grade.transform, new Vector3(bx, 0f, 0f), new Vector3(0.2f, 5.2f, 0.2f), mBronze, false, 0, false, 1f, false);
            BlocoLocal("Ponta", grade.transform, new Vector3(bx, -2.75f, 0f), new Vector3(0.14f, 0.3f, 0.14f), mBronze, false, 0, false, 1f, false);
        }

        foreach (float y in new[] { -1.7f, 0f, 1.7f })
        {
            BlocoLocal("Travessa", grade.transform, new Vector3(0f, y, -0.05f), new Vector3(3f, 0.22f, 0.22f), mBronze, false, 0, false, 1f, false);
        }

        RoyalGate rg = g.AddComponent<RoyalGate>();
        SetRef(rg, "gateVisual", grade.transform);
        SetVec3(rg, "openOffset", new Vector3(0f, 6f, 0f));
        SetFloat(rg, "openDuration", 1.6f);

        // Dica flutuante (texto 3D)
        GameObject dica = new GameObject("Dica_Portao");
        dica.transform.SetParent(g.transform, false);
        dica.transform.localPosition = new Vector3(-1.4f, 5.9f, -0.4f);
        TextMeshPro tmp = dica.AddComponent<TextMeshPro>();
        tmp.text = "[E] Usar a Chave Real";
        tmp.fontSize = 4.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.86f, 0.45f);
        tmp.rectTransform.sizeDelta = new Vector2(14f, 2f);
        MeshRenderer tmr = dica.GetComponent<MeshRenderer>();
        if (tmr != null)
        {
            tmr.sortingOrder = 40;
        }

        GatePrompt gp = g.AddComponent<GatePrompt>();
        SetRef(gp, "portao", rg);
        SetRef(gp, "texto", tmp);
        SetRef(gp, "luzTrono", luzTrono);
    }

    // -------------------------------------------------------------------------
    //  Sistemas + HUD
    // -------------------------------------------------------------------------

    private static void Sistemas(Transform pai, PlayerHealth vida)
    {
        GameObject gmGo = new GameObject("GameManager");
        gmGo.transform.SetParent(pai, false);
        GameManager gm = gmGo.AddComponent<GameManager>();

        GameObject fxGo = new GameObject("FX");
        fxGo.transform.SetParent(pai, false);
        FXLibrary fx = fxGo.AddComponent<FXLibrary>();
        fx.pulo = Clip("sfx_pulo");
        fx.runa = Clip("sfx_runa");
        fx.aterrissagem = Clip("sfx_aterrissagem");
        fx.dash = Clip("sfx_dash");
        fx.moeda = Clip("sfx_moeda");
        fx.item = Clip("sfx_item");
        fx.dano = Clip("sfx_dano");
        fx.cura = Clip("sfx_cura");
        fx.escudo = Clip("sfx_escudo");
        fx.checkpoint = Clip("sfx_checkpoint");
        fx.portao = Clip("sfx_portao");
        fx.vitoria = Clip("sfx_vitoria");
        fx.gameOver = Clip("sfx_gameover");
        fx.ambiente = Clip("amb_cripta");
        fx.materialParticula = mPartAlfa;
        fx.materialBrilho = mPartAditivo;
        EditorUtility.SetDirty(fx);

        GameObject es = new GameObject("EventSystem");
        es.transform.SetParent(pai, false);
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        GameObject sisGo = new GameObject("Sistemas_De_Jogo");
        sisGo.transform.SetParent(pai, false);
        EndScreen fim = sisGo.AddComponent<EndScreen>();

        // ---- Canvas ----
        GameObject canvasGo = new GameObject("HUD_Canvas", typeof(RectTransform));
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Transform c = canvasGo.transform;

        Vector2 topoEsq = new Vector2(0f, 1f);
        Vector2 topoMeio = new Vector2(0.5f, 1f);
        Vector2 centro = new Vector2(0.5f, 0.5f);

        // Corações
        RectTransform coracoes = UI("Coracoes", c, topoEsq, new Vector2(36f, -30f), new Vector2(420f, 70f), topoEsq);
        Image[] hearts = new Image[5];
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i] = Imagem(coracoes, "Coracao_" + (i + 1), sCoracaoCheio, Color.white, topoEsq, new Vector2(i * 74f, 0f), new Vector2(64f, 64f));
        }

        HeartsUI hu = coracoes.gameObject.AddComponent<HeartsUI>();
        SetRef(hu, "playerHealth", vida);
        SetRefs(hu, "coracoes", hearts);
        SetRef(hu, "cheio", sCoracaoCheio);
        SetRef(hu, "vazio", sCoracaoVazio);

        // Moedas, tempo e status
        Imagem(c, "Moeda_Icone", sMoeda, Color.white, topoEsq, new Vector2(40f, -108f), new Vector2(56f, 56f));
        TextMeshProUGUI moedas = Texto(c, "Moedas", "0", 46f, Color.white, TextAlignmentOptions.MidlineLeft, topoEsq, new Vector2(108f, -106f), new Vector2(300f, 60f), true);
        TextMeshProUGUI tempo = Texto(c, "Tempo", "00:00.00", 44f, new Color(1f, 0.93f, 0.8f), TextAlignmentOptions.Center, topoMeio, new Vector2(0f, -30f), new Vector2(420f, 60f), true);
        TextMeshProUGUI status = Texto(c, "Status", "", 30f, new Color(0.55f, 0.85f, 1f), TextAlignmentOptions.Center, topoMeio, new Vector2(0f, -88f), new Vector2(600f, 46f), false);

        // Dicas de controle (canto superior direito)
        RectTransform dicas = UI("Dicas_Controle", c, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(780f, 90f), new Vector2(1f, 1f));
        CanvasGroup dicasCg = dicas.gameObject.AddComponent<CanvasGroup>();
        dicasCg.blocksRaycasts = false;
        Texto(dicas, "Texto", "A/D mover  •  Espaço pular  •  Shift dash\n1-4 usar item  •  E abrir portão  •  P pausar",
            26f, new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.TopRight, new Vector2(1f, 1f), Vector2.zero, new Vector2(780f, 90f), false);

        // Inventário (4 slots)
        RectTransform inventario = UI("Inventario", c, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(520f, 116f), new Vector2(0.5f, 0f));
        InventorySlotUI[] slots = new InventorySlotUI[4];
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = Slot(inventario, i, new Vector2(-186f + i * 124f, 0f));
        }

        GameObject hudGo = new GameObject("GameHUD");
        hudGo.transform.SetParent(pai, false);
        GameHUD hud = hudGo.AddComponent<GameHUD>();
        SetRef(hud, "ringsText", moedas);
        SetRef(hud, "timerText", tempo);
        SetRef(hud, "statusText", status);
        SetRefs(hud, "slotUIs", slots);
        SetRef(hud, "playerHealth", vida);
        SetRef(hud, "inventory", vida.GetComponent<InventorySystem>());

        // Título da abertura
        RectTransform titulo = Esticar("Titulo", c);
        CanvasGroup tituloCg = titulo.gameObject.AddComponent<CanvasGroup>();
        tituloCg.blocksRaycasts = false;
        tituloCg.interactable = false;
        Texto(titulo, "Sombra", "A CRIPTA DO CAVALEIRO", 104f, new Color(0f, 0f, 0f, 0.7f), TextAlignmentOptions.Center, centro, new Vector2(6f, 54f), new Vector2(1700f, 140f), true);
        Texto(titulo, "Nome", "A CRIPTA DO CAVALEIRO", 104f, new Color(1f, 0.82f, 0.4f), TextAlignmentOptions.Center, centro, new Vector2(0f, 60f), new Vector2(1700f, 140f), true);
        Texto(titulo, "Subtitulo", "Encontre a Chave Real e abra o Portão do Trono", 40f, new Color(1f, 0.95f, 0.88f), TextAlignmentOptions.Center, centro, new Vector2(0f, -30f), new Vector2(1400f, 60f), false);

        // Flash de dano
        RectTransform flashRt = Esticar("Flash_Tela", c);
        Image flash = flashRt.gameObject.AddComponent<Image>();
        flash.color = new Color(1f, 0f, 0f, 0f);
        flash.raycastTarget = false;

        // Pausa
        RectTransform pausa = Esticar("Painel_Pausa", c);
        Image pausaImg = pausa.gameObject.AddComponent<Image>();
        pausaImg.color = new Color(0f, 0f, 0f, 0.62f);
        Texto(pausa, "Titulo", "PAUSADO", 110f, new Color(1f, 0.82f, 0.4f), TextAlignmentOptions.Center, centro, new Vector2(0f, 40f), new Vector2(1200f, 140f), true);
        Texto(pausa, "Sub", "Pressione P para continuar", 40f, Color.white, TextAlignmentOptions.Center, centro, new Vector2(0f, -50f), new Vector2(1200f, 60f), false);
        pausa.gameObject.SetActive(false);

        // Vitória
        RectTransform vit = Esticar("Painel_Vitoria", c);
        Image vitImg = vit.gameObject.AddComponent<Image>();
        vitImg.color = new Color(0.05f, 0.035f, 0.01f, 0.84f);
        Texto(vit, "Titulo", "VITÓRIA!", 130f, new Color(1f, 0.82f, 0.35f), TextAlignmentOptions.Center, centro, new Vector2(0f, 200f), new Vector2(1400f, 170f), true);
        Texto(vit, "Sub", "O Portão do Trono foi aberto!", 44f, new Color(1f, 0.95f, 0.88f), TextAlignmentOptions.Center, centro, new Vector2(0f, 95f), new Vector2(1400f, 70f), false);
        TextMeshProUGUI statsV = Texto(vit, "Estatisticas", "", 46f, Color.white, TextAlignmentOptions.Center, centro, new Vector2(0f, -10f), new Vector2(1000f, 140f), false);
        Botao(vit, "Jogar de novo", new Vector2(-200f, -170f), fim.Reiniciar);
        Botao(vit, "Menu", new Vector2(200f, -170f), fim.IrParaMenu);
        vit.gameObject.SetActive(false);

        // Game Over
        RectTransform der = Esticar("Painel_GameOver", c);
        Image derImg = der.gameObject.AddComponent<Image>();
        derImg.color = new Color(0.12f, 0f, 0f, 0.86f);
        Texto(der, "Titulo", "GAME OVER", 130f, new Color(1f, 0.32f, 0.26f), TextAlignmentOptions.Center, centro, new Vector2(0f, 170f), new Vector2(1400f, 170f), true);
        TextMeshProUGUI statsD = Texto(der, "Estatisticas", "", 42f, Color.white, TextAlignmentOptions.Center, centro, new Vector2(0f, 10f), new Vector2(1200f, 140f), false);
        Botao(der, "Tentar de novo", new Vector2(-200f, -170f), fim.Reiniciar);
        Botao(der, "Menu", new Vector2(200f, -170f), fim.IrParaMenu);
        der.gameObject.SetActive(false);

        // Tela preta da abertura (por cima de tudo)
        RectTransform preta = Esticar("Tela_Preta", c);
        Image pretaImg = preta.gameObject.AddComponent<Image>();
        pretaImg.color = Color.black;
        pretaImg.raycastTarget = false;
        CanvasGroup pretaCg = preta.gameObject.AddComponent<CanvasGroup>();
        pretaCg.blocksRaycasts = false;
        pretaCg.interactable = false;

        // Ligações dos sistemas
        SetRef(gm, "victoryPanel", vit.gameObject);
        SetRef(gm, "gameOverPanel", der.gameObject);
        SetRef(fim, "estatisticasVitoria", statsV);
        SetRef(fim, "estatisticasDerrota", statsD);

        LevelIntro intro = sisGo.AddComponent<LevelIntro>();
        SetRef(intro, "telaPreta", pretaCg);
        SetRef(intro, "titulo", tituloCg);
        SetRef(intro, "controles", dicasCg);

        PauseMenu pm = sisGo.AddComponent<PauseMenu>();
        SetRef(pm, "painel", pausa.gameObject);

        GameFeedback fb = sisGo.AddComponent<GameFeedback>();
        SetRef(fb, "playerHealth", vida);
        SetRef(fb, "flashTela", flash);
    }

    private static InventorySlotUI Slot(Transform pai, int i, Vector2 pos)
    {
        RectTransform rt = UI("Slot_" + (i + 1), pai, new Vector2(0.5f, 0f), pos, new Vector2(110f, 110f), new Vector2(0.5f, 0f));
        Image moldura = rt.gameObject.AddComponent<Image>();
        moldura.sprite = sMoldura;
        moldura.type = Image.Type.Sliced;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = moldura;

        RectTransform iconeRt = Esticar("Icone", rt);
        iconeRt.offsetMin = new Vector2(16f, 16f);
        iconeRt.offsetMax = new Vector2(-16f, -16f);
        Image icone = iconeRt.gameObject.AddComponent<Image>();
        icone.preserveAspect = true;
        icone.raycastTarget = false;
        icone.enabled = false;

        RectTransform qtdRt = Esticar("Quantidade", rt);
        qtdRt.offsetMax = new Vector2(-10f, 0f);
        TextMeshProUGUI qtd = qtdRt.gameObject.AddComponent<TextMeshProUGUI>();
        qtd.text = "";
        qtd.fontSize = 26f;
        qtd.alignment = TextAlignmentOptions.BottomRight;
        qtd.raycastTarget = false;

        RectTransform teclaRt = Esticar("Tecla", rt);
        teclaRt.offsetMin = new Vector2(12f, 0f);
        teclaRt.offsetMax = new Vector2(0f, -6f);
        TextMeshProUGUI tecla = teclaRt.gameObject.AddComponent<TextMeshProUGUI>();
        tecla.text = (i + 1).ToString();
        tecla.fontSize = 24f;
        tecla.fontStyle = FontStyles.Bold;
        tecla.color = new Color(1f, 0.82f, 0.4f);
        tecla.alignment = TextAlignmentOptions.TopLeft;
        tecla.raycastTarget = false;

        InventorySlotUI ui = rt.gameObject.AddComponent<InventorySlotUI>();
        SetRef(ui, "iconImage", icone);
        SetRef(ui, "quantityText", qtd);
        SetRef(ui, "keyLabelText", tecla);
        SetRef(ui, "button", b);
        return ui;
    }

    private static void Botao(Transform pai, string rotulo, Vector2 pos, UnityAction acao)
    {
        RectTransform rt = UI("Botao_" + rotulo, pai, new Vector2(0.5f, 0.5f), pos, new Vector2(340f, 88f), new Vector2(0.5f, 0.5f));
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sMoldura;
        img.type = Image.Type.Sliced;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1f, 0.9f, 0.6f);
        cb.pressedColor = new Color(0.8f, 0.7f, 0.5f);
        b.colors = cb;
        UnityEventTools.AddPersistentListener(b.onClick, acao);

        RectTransform lbl = Esticar("Rotulo", rt);
        TextMeshProUGUI t = lbl.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = rotulo;
        t.fontSize = 36f;
        t.fontStyle = FontStyles.Bold;
        t.color = new Color(1f, 0.85f, 0.5f);
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
    }

    // =========================================================================
    //  SALVAR
    // =========================================================================

    private static void Salvar()
    {
        Scene cena = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena, CenaPath);

        List<EditorBuildSettingsScene> lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!lista.Exists(s => s.path == CenaPath))
        {
            lista.Add(new EditorBuildSettingsScene(CenaPath, true));
        }

        EditorBuildSettings.scenes = lista.ToArray();
        AssetDatabase.SaveAssets();
    }

    // =========================================================================
    //  HELPERS: malhas, blocos, luzes, partículas
    // =========================================================================

    private static GameObject BlocoLocal(string nome, Transform pai, Vector3 posLocal, Vector3 tamanho, Material mat,
        bool colisor, int layer, bool estatico, float escalaUV, bool uvPorFace)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.localPosition = posLocal;
        go.AddComponent<MeshFilter>().sharedMesh = MalhaCaixa(tamanho, escalaUV, uvPorFace);
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        if (colisor)
        {
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(tamanho.x, tamanho.y);
        }

        go.layer = layer;
        if (estatico)
        {
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        return go;
    }

    private static GameObject Bloco(string nome, Transform pai, Vector3 centroMundo, Vector3 tamanho, Material mat,
        bool colisor, int layer, bool estatico, float escalaUV)
    {
        GameObject go = BlocoLocal(nome, pai, Vector3.zero, tamanho, mat, colisor, layer, estatico, escalaUV, false);
        go.transform.position = centroMundo;
        return go;
    }

    // Caixa com UV proporcional ao tamanho (textura não estica) — um único material serve para todos os blocos.
    private static Mesh MalhaCaixa(Vector3 t, float escalaUV, bool uvPorFace)
    {
        string chave = t.x + "x" + t.y + "x" + t.z + "_" + escalaUV + (uvPorFace ? "F" : "W");
        Mesh m;
        if (malhas.TryGetValue(chave, out m) && m != null)
        {
            return m;
        }

        List<Vector3> v = new List<Vector3>(24);
        List<Vector3> n = new List<Vector3>(24);
        List<Vector2> uv = new List<Vector2>(24);
        List<int> tri = new List<int>(36);
        Vector3 h = t * 0.5f;

        Face(v, n, uv, tri, new Vector3(0f, 0f, -h.z), Vector3.right, Vector3.up, Vector3.back, t.x, t.y, escalaUV, uvPorFace);
        Face(v, n, uv, tri, new Vector3(0f, 0f, h.z), Vector3.left, Vector3.up, Vector3.forward, t.x, t.y, escalaUV, uvPorFace);
        Face(v, n, uv, tri, new Vector3(h.x, 0f, 0f), Vector3.forward, Vector3.up, Vector3.right, t.z, t.y, escalaUV, uvPorFace);
        Face(v, n, uv, tri, new Vector3(-h.x, 0f, 0f), Vector3.back, Vector3.up, Vector3.left, t.z, t.y, escalaUV, uvPorFace);
        Face(v, n, uv, tri, new Vector3(0f, h.y, 0f), Vector3.right, Vector3.forward, Vector3.up, t.x, t.z, escalaUV, uvPorFace);
        Face(v, n, uv, tri, new Vector3(0f, -h.y, 0f), Vector3.right, Vector3.back, Vector3.down, t.x, t.z, escalaUV, uvPorFace);

        m = new Mesh();
        m.name = "Bloco_" + chave;
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        m.RecalculateBounds();
        m.RecalculateTangents();
        malhas[chave] = m;
        return m;
    }

    private static void Face(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tri, Vector3 c,
        Vector3 direita, Vector3 cima, Vector3 normal, float w, float h, float escalaUV, bool uvPorFace)
    {
        int i = v.Count;
        Vector3 r = direita * (w * 0.5f);
        Vector3 u = cima * (h * 0.5f);
        v.Add(c - r - u);
        v.Add(c + r - u);
        v.Add(c + r + u);
        v.Add(c - r + u);
        for (int k = 0; k < 4; k++)
        {
            n.Add(normal);
        }

        float uu = uvPorFace ? 1f : w / escalaUV;
        float vv = uvPorFace ? 1f : h / escalaUV;
        uv.Add(new Vector2(0f, 0f));
        uv.Add(new Vector2(uu, 0f));
        uv.Add(new Vector2(uu, vv));
        uv.Add(new Vector2(0f, vv));
        tri.Add(i);
        tri.Add(i + 2);
        tri.Add(i + 1);
        tri.Add(i);
        tri.Add(i + 3);
        tri.Add(i + 2);
    }

    private static Light Luz(Transform pai, Vector3 posLocal, Color cor, float alcance, float intensidade, string nome)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.localPosition = posLocal;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = cor;
        l.range = alcance;
        l.intensity = intensidade;
        l.shadows = LightShadows.None;
        return l;
    }

    private static void Faiscas(Transform pai, Vector3 posLocal, Color cor, float taxa, string nome, float subida)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.localPosition = posLocal;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.duration = 2f;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(subida * 0.5f, subida);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = cor;
        main.gravityModifier = -0.12f;
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = taxa;

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 12f;
        sh.radius = 0.12f;
        sh.rotation = new Vector3(-90f, 0f, 0f);

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 1.2f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Gradiente(1f, 1f, 0f));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mPartAditivo;
        r.sortingOrder = 26;
    }

    private static Gradient Gradiente(float a0, float aMeio, float a1)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(a0, 0f), new GradientAlphaKey(aMeio, 0.4f), new GradientAlphaKey(a1, 1f) });
        return g;
    }

    // =========================================================================
    //  HELPERS: UI
    // =========================================================================

    private static RectTransform UI(string nome, Transform pai, Vector2 ancora, Vector2 pos, Vector2 tamanho, Vector2 pivo)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = ancora;
        rt.anchorMax = ancora;
        rt.pivot = pivo;
        rt.sizeDelta = tamanho;
        rt.anchoredPosition = pos;
        return rt;
    }

    private static RectTransform Esticar(string nome, Transform pai)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static Image Imagem(Transform pai, string nome, Sprite sprite, Color cor, Vector2 ancora, Vector2 pos, Vector2 tamanho)
    {
        RectTransform rt = UI(nome, pai, ancora, pos, tamanho, ancora);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = cor;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI Texto(Transform pai, string nome, string conteudo, float tamanhoFonte, Color cor,
        TextAlignmentOptions alinhamento, Vector2 ancora, Vector2 pos, Vector2 tamanho, bool negrito)
    {
        RectTransform rt = UI(nome, pai, ancora, pos, tamanho, ancora);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = conteudo;
        t.fontSize = tamanhoFonte;
        t.color = cor;
        t.alignment = alinhamento;
        t.raycastTarget = false;
        if (negrito)
        {
            t.fontStyle = FontStyles.Bold;
        }

        return t;
    }

    // =========================================================================
    //  HELPERS: campos privados [SerializeField] via SerializedObject
    // =========================================================================

    private static SerializedProperty Prop(SerializedObject so, Object alvo, string campo)
    {
        SerializedProperty p = so.FindProperty(campo);
        if (p == null)
        {
            Debug.LogWarning("[LevelBuilder] Campo '" + campo + "' não encontrado em " + alvo.GetType().Name);
        }

        return p;
    }

    private static void SetRef(Object alvo, string campo, Object valor)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRefs(Object alvo, string campo, Object[] valores)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.arraySize = valores.Length;
        for (int i = 0; i < valores.Length; i++)
        {
            p.GetArrayElementAtIndex(i).objectReferenceValue = valores[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(Object alvo, string campo, float valor)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.floatValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetInt(Object alvo, string campo, int valor)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.intValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetMask(Object alvo, string campo, int mascara)
    {
        SetInt(alvo, campo, mascara);
    }

    private static void SetBool(Object alvo, string campo, bool valor)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.boolValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetEnum(Object alvo, string campo, int indice)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.enumValueIndex = indice;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetVec2(Object alvo, string campo, Vector2 valor)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.vector2Value = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetVec3(Object alvo, string campo, Vector3 valor)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.vector3Value = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetColor(Object alvo, string campo, Color valor)
    {
        SerializedObject so = new SerializedObject(alvo);
        SerializedProperty p = Prop(so, alvo, campo);
        if (p == null) return;
        p.colorValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
