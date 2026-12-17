using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private Transform player;
    [SerializeField] private CinemachineConfiner2D confiner;
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private float fadeTime = 0.25f;
    [SerializeField] private string firstScene = "SampleScene";
    [SerializeField] private string firstGateId = "start";

    private bool transitioning;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);   // hráč, kamera i fade musí být children tohoto objektu
    }

    private IEnumerator Start()
    {
        yield return Transition(firstScene, firstGateId);
    }

    public void GoTo(string scene, string gateId)
    {
        if (transitioning) return;
        StartCoroutine(Transition(scene, gateId));
    }

    private IEnumerator Transition(string scene, string gateId)
    {
        transitioning = true;
        yield return Fade(1f);

        yield return SceneManager.LoadSceneAsync(scene);

        // postavit hráče na cílovou bránu
        foreach (var gate in FindObjectsByType<RoomGate>())
        {
            if (gate.Id != gateId) continue;
            player.position = gate.SpawnPosition;
            break;
        }
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        // nastavit hranice kamery
        var bounds = FindAnyObjectByType<RoomBounds>();
        if (bounds != null)
        {
            confiner.BoundingShape2D = bounds.Shape;
            confiner.InvalidateBoundingShapeCache();
        }

        yield return Fade(0f);
        transitioning = false;
    }

    private IEnumerator Fade(float target)
    {
        float start = fade.alpha;
        for (float t = 0; t < fadeTime; t += Time.deltaTime)
        {
            fade.alpha = Mathf.Lerp(start, target, t / fadeTime);
            yield return null;
        }
        fade.alpha = target;
    }
}