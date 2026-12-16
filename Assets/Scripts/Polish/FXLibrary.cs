using System.Collections;
using UnityEngine;

// Biblioteca central de efeitos do jogo: sons (com um pool de AudioSources),
// som ambiente em loop, explosões de partículas e rastros (afterimage).
// Fica no objeto "FX" da cena e é acessada por FXLibrary.Instance.
public class FXLibrary : MonoBehaviour
{
    public static FXLibrary Instance { get; private set; }

    [Header("Sons")]
    public AudioClip pulo;
    public AudioClip runa;
    public AudioClip aterrissagem;
    public AudioClip dash;
    public AudioClip moeda;
    public AudioClip item;
    public AudioClip dano;
    public AudioClip cura;
    public AudioClip escudo;
    public AudioClip checkpoint;
    public AudioClip portao;
    public AudioClip vitoria;
    public AudioClip gameOver;
    public AudioClip ambiente;

    [Header("Volumes")]
    [Range(0f, 1f)] public float volumeEfeitos = 0.8f;
    [Range(0f, 1f)] public float volumeAmbiente = 0.45f;

    [Header("Partículas")]
    public Material materialParticula; // mistura alfa (poeira)
    public Material materialBrilho;    // aditivo (faíscas)

    private AudioSource[] pool;
    private int proximo;
    private AudioSource fonteAmbiente;
    private float ultimaMoeda = -10f;
    private int comboMoeda;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Application.targetFrameRate = 60;

        pool = new AudioSource[8];
        for (int i = 0; i < pool.Length; i++)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            pool[i] = s;
        }

        fonteAmbiente = gameObject.AddComponent<AudioSource>();
        fonteAmbiente.playOnAwake = false;
        fonteAmbiente.loop = true;
        fonteAmbiente.spatialBlend = 0f;
        fonteAmbiente.clip = ambiente;
        fonteAmbiente.volume = volumeAmbiente;
        if (ambiente != null)
        {
            fonteAmbiente.Play();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // ---------------- Som ----------------

    public static void Tocar(AudioClip clip, float volume = 1f, float variacaoPitch = 0.06f, float pitchBase = 1f)
    {
        if (Instance == null || clip == null)
        {
            return;
        }

        AudioSource s = Instance.pool[Instance.proximo];
        Instance.proximo = (Instance.proximo + 1) % Instance.pool.Length;
        s.pitch = pitchBase + Random.Range(-variacaoPitch, variacaoPitch);
        s.PlayOneShot(clip, volume * Instance.volumeEfeitos);
    }

    // Moedas pegas em sequência sobem de tom (efeito "combo").
    public static void TocarMoeda()
    {
        if (Instance == null)
        {
            return;
        }

        if (Time.time - Instance.ultimaMoeda < 0.7f)
        {
            Instance.comboMoeda = Mathf.Min(Instance.comboMoeda + 1, 12);
        }
        else
        {
            Instance.comboMoeda = 0;
        }

        Instance.ultimaMoeda = Time.time;
        float pitch = Mathf.Pow(2f, Instance.comboMoeda / 12f);
        Tocar(Instance.moeda, 0.8f, 0f, pitch);
    }

    public static void AbaixarAmbiente(float alvo, float duracao)
    {
        if (Instance == null || Instance.fonteAmbiente == null)
        {
            return;
        }

        Instance.StartCoroutine(Instance.FadeAmbiente(alvo, duracao));
    }

    private IEnumerator FadeAmbiente(float alvo, float duracao)
    {
        float inicio = fonteAmbiente.volume;
        float t = 0f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            fonteAmbiente.volume = Mathf.Lerp(inicio, alvo, t / duracao);
            yield return null;
        }

        fonteAmbiente.volume = alvo;
    }

    // ---------------- Partículas ----------------

    public static void Explosao(Vector3 pos, Color cor, int quantidade = 14, float velocidade = 4f,
        float tamanho = 0.22f, float vida = 0.6f, float gravidade = 0.6f, bool brilho = true)
    {
        if (Instance == null)
        {
            return;
        }

        GameObject go = new GameObject("FX_Particulas");
        go.SetActive(false);
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.6f, vida);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidade * 0.4f, velocidade);
        main.startSize = new ParticleSystem.MinMaxCurve(tamanho * 0.5f, tamanho);
        main.startColor = cor;
        main.gravityModifier = gravidade;
        main.maxParticles = Mathf.Max(1, quantidade);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, quantidade)) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);

        ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = brilho ? Instance.materialBrilho : Instance.materialParticula;
        r.sortingOrder = 30;

        go.SetActive(true);
        ps.Play();
    }

    // ---------------- Rastro (afterimage) ----------------

    public static void Rastro(SpriteRenderer origem, Color cor, float duracao = 0.25f)
    {
        if (Instance == null || origem == null || origem.sprite == null)
        {
            return;
        }

        GameObject go = new GameObject("FX_Rastro");
        go.transform.SetPositionAndRotation(origem.transform.position, origem.transform.rotation);
        go.transform.localScale = origem.transform.lossyScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = origem.sprite;
        sr.flipX = origem.flipX;
        sr.color = cor;
        sr.sortingLayerID = origem.sortingLayerID;
        sr.sortingOrder = origem.sortingOrder - 1;

        Instance.StartCoroutine(Instance.SumirSprite(sr, cor, duracao));
    }

    private IEnumerator SumirSprite(SpriteRenderer sr, Color cor, float duracao)
    {
        float t = 0f;
        while (t < duracao && sr != null)
        {
            t += Time.deltaTime;
            Color c = cor;
            c.a = cor.a * (1f - t / duracao);
            sr.color = c;
            yield return null;
        }

        if (sr != null)
        {
            Destroy(sr.gameObject);
        }
    }
}
