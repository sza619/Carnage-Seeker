using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Death screen: shows the result of the run, asks for a name on a top-10 score,
/// and restarts or goes home.</summary>
public class GameOver : MonoBehaviour
{
    const int MaxNameLength = 12;

    public TMP_Text scoreText;
    public TMP_Text timeText;

    GameObject prompt;
    TMP_InputField nameField;

    void Start()
    {
        var run = GameSettings.LastRun;
        if (run == null) return; // opened directly in the editor
        string best = GameSettings.LastAssisted
            ? "  <color=#3CF2C8>BOT ASSISTED</color>"
            : GameSettings.LastWasRecord
                ? "  <color=#FFAC00>NEW BEST!</color>"
                : "  <color=#AAAAAA>Best: " + GameSettings.HighScore + "</color>";
        scoreText.text = "Score: " + run.score + best;
        timeText.enableAutoSizing = true;
        timeText.fontSizeMax = timeText.fontSize;
        string tail = GameSettings.LastAssisted ? "   <color=#AAAAAA>|   not saved</color>"
            : GameSettings.LastRank > 0 && !GameSettings.LastWasRecord ? $"   <color=#AAAAAA>|</color>   #{GameSettings.LastRank}" : "";
        timeText.text = $"Level {run.level}   <color=#AAAAAA>|</color>   {run.seconds / 60}:{run.seconds % 60:00}   "
            + $"<color=#AAAAAA>|</color>   <color=#FFD84D>+{GameSettings.LastCoins} coins</color>" + tail;

        if (GameSettings.LastRank > 0) AskForName(GameSettings.LastRank, GameSettings.LastWasRecord);
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return; // Escape is also the Android back button
        if (prompt != null) SaveName();
        else Home();
    }

    void AskForName(int rank, bool best)
    {
        var canvas = UIKit.NewCanvas("NamePrompt", 20);
        prompt = canvas.gameObject;
        var dim = UIKit.Dim(canvas.transform, 0.7f);
        var panel = UIKit.Panel("Panel", dim.transform, new Vector2(560, 300)).transform;

        UIKit.Text("Title", panel, best ? "NEW HIGH SCORE!" : "TOP 10!", 38, UIKit.Orange).rectTransform
            .Place(new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(540, 48));
        UIKit.Text("Sub", panel, $"#{rank} on the leaderboard. What's your name?", 20, Color.white, TextAlignmentOptions.Center, false)
            .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(540, 30));

        nameField = NameField(panel, GameSettings.PlayerName);
        UIKit.Button("Save", panel, "SAVE", Vector2.zero, new Vector2(180, 50), SaveName)
            .GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(180, 50));
        nameField.Select();
        nameField.ActivateInputField(); // opens the phone keyboard straight away
    }

    TMP_InputField NameField(Transform parent, string current)
    {
        var box = UIKit.Image("NameBox", parent, Art.RoundedRect, new Color(0f, 0f, 0f, 0.55f), true);
        box.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(380, 58));
        box.gameObject.SetActive(false); // wire everything up before the input field wakes

        var area = UIKit.Rect("TextArea", box.transform).Stretch();
        area.offsetMin = new Vector2(16, 6);
        area.offsetMax = new Vector2(-16, -6);
        area.gameObject.AddComponent<RectMask2D>();
        var placeholder = UIKit.Text("Placeholder", area, "YOUR NAME", 28, new Color(1f, 1f, 1f, 0.3f));
        placeholder.rectTransform.Stretch();
        var text = UIKit.Text("Text", area, "", 28, Color.white);
        text.rectTransform.Stretch();

        var field = box.gameObject.AddComponent<TMP_InputField>();
        field.textViewport = area;
        field.textComponent = text;
        field.placeholder = placeholder;
        field.characterLimit = MaxNameLength;
        field.contentType = TMP_InputField.ContentType.Standard;
        field.caretColor = UIKit.Accent;
        field.customCaretColor = true;
        field.onFocusSelectAll = true;
        field.text = current;
        field.onSubmit.AddListener(_ => SaveName());
        box.gameObject.SetActive(true);
        return field;
    }

    void SaveName()
    {
        if (prompt == null) return;
        string name = nameField.text.Trim();
        if (name.Length == 0) name = "PLAYER";
        GameSettings.NameLastRun(name.ToUpperInvariant());
        SFX.Play(SFX.Pickup, 0.6f);
        Destroy(prompt);
        prompt = null;
    }

    public void Restart()
    {
        PlayerStats.reset();
        SceneManager.LoadScene("SampleScene");
    }

    public void Home()
    {
        SceneManager.LoadScene("Main Menu");
    }
}
