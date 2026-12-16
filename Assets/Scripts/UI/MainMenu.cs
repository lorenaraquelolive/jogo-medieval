using UnityEngine;
using UnityEngine.SceneManagement;

// Menu Inicial de "A Cripta do Cavaleiro".
// Controla os botões Jogar, Opções e Sair, além de volume e tela cheia.
// Coloque este script em um objeto vazio da cena de menu (ex.: "MenuManager")
// e ligue os métodos públicos aos eventos OnClick() dos botões no Inspector.
public class MainMenu : MonoBehaviour
{
    [Header("Cenas")]
    [Tooltip("Nome EXATO da cena do jogo (precisa estar no Build Settings)")]
    [SerializeField] private string nomeCenaJogo = "Fase01";

    [Header("Painéis")]
    [SerializeField] private GameObject painelMenu;    // painel com Jogar/Opções/Sair
    [SerializeField] private GameObject painelOpcoes;  // painel de opções (começa desativado)

    private void Start()
    {
        // Garante o estado inicial correto ao abrir o menu
        MostrarMenu();
    }

    // ---------- Botões principais ----------

    // Botão JOGAR -> carrega a cena do jogo
    public void Jogar()
    {
        SceneManager.LoadScene(nomeCenaJogo);
    }

    // Botão OPÇÕES -> mostra o painel de opções
    public void AbrirOpcoes()
    {
        if (painelMenu != null) painelMenu.SetActive(false);
        if (painelOpcoes != null) painelOpcoes.SetActive(true);
    }

    // Botão VOLTAR (dentro de opções) -> volta ao menu principal
    public void MostrarMenu()
    {
        if (painelOpcoes != null) painelOpcoes.SetActive(false);
        if (painelMenu != null) painelMenu.SetActive(true);
    }

    // Botão SAIR -> fecha o jogo
    public void Sair()
    {
        Debug.Log("Saindo do jogo...");
        Application.Quit();

        // No Editor, o Application.Quit() não faz nada; isto para o Play:
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ---------- Opções ----------

    // Ligue ao evento OnValueChanged de um Slider (0 a 1)
    public void DefinirVolume(float volume)
    {
        AudioListener.volume = volume;
    }

    // Ligue ao evento OnValueChanged de um Toggle (tela cheia)
    public void DefinirTelaCheia(bool telaCheia)
    {
        Screen.fullScreen = telaCheia;
    }
}
