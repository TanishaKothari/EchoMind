using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.UI;

public class ChatManager : MonoBehaviour
{
    [Header("UI References")]
    public InputField playerInput;
    public Text logText;
    public Text healthText;
    public Text sanityText;
    public Text inventoryText;
    public InputAction submitAction;

    public TypeWriter typeWriter;
    
    [Header("Networking")]
    public string serverUrl = "http://127.0.0.1:5000/chat";

    public PlayerState playerState = new PlayerState();
    private string lastAi = "";
    
    void Start() {
        RefreshHUD();
        AppendLog("<color=#9DD3FF>EchoMind awakens. Type to speak.</color>");
        if (playerInput != null) playerInput.ActivateInputField();
    }
    
    public void OnSendButton() {
        if (playerInput == null) return;
        var text = playerInput.text.Trim();
        if (string.IsNullOrEmpty(text)) return;
        AppendLog("> " + text);
        playerInput.text = "";
        StartCoroutine(SendAction(text));
        playerInput.ActivateInputField();
    }
    
    void OnEnable() {
        submitAction = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/enter");
        submitAction.Enable();
        submitAction.performed += OnSubmit;
        
        // Add left-padding to input field text
        if (playerInput != null && playerInput.textComponent != null) {
            var rt = playerInput.textComponent.rectTransform;
            rt.offsetMin = new Vector2(5f, rt.offsetMin.y); // 10px left padding
        }
    }

    void OnDisable() {
        submitAction.performed -= OnSubmit;
        submitAction.Disable();
    }

    void OnSubmit(InputAction.CallbackContext ctx) {
        if (playerInput != null && playerInput.isFocused) OnSendButton();
    }
    
    IEnumerator SendAction(string action) {
        var req = new ChatRequest { action = action, state = playerState, lastAIsay = lastAi };
        string json = JsonUtility.ToJson(req);
        
        var uwr = new UnityWebRequest(serverUrl, "POST");
        byte[] body = Encoding.UTF8.GetBytes(json);
        uwr.uploadHandler = new UploadHandlerRaw(body);
        uwr.downloadHandler = new DownloadHandlerBuffer();
        uwr.SetRequestHeader("Content-Type", "application/json");
        
        yield return uwr.SendWebRequest();

        if (uwr.result != UnityWebRequest.Result.Success) {
            AppendLog("<color=#FFB3B3>[ERROR] Can't reach LLM server: " + uwr.error + "</color>");
            var fallback = FallbackDM(action);
            ApplyResponse(fallback);
            yield break;
        }
        
        var respJson = uwr.downloadHandler.text;
        respJson = CleanJson(respJson); // sanitize text before parsing

        ChatResponse resp = null;
        try {
            resp = JsonUtility.FromJson<ChatResponse>(respJson);
        }
        catch (System.Exception) {
            AppendLog("<color=#FFB3B3>[WARN] Server returned malformed JSON, using fallback.</color>");
            resp = new ChatResponse { narration = respJson }; // just show text if nothing parses
        }

        ApplyResponse(resp);
    }
    
    string CleanJson(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "{}";

        // Trim whitespace and try to extract JSON object only
        int start = raw.IndexOf('{');
        int end = raw.LastIndexOf('}');
        if (start >= 0 && end > start)
            raw = raw.Substring(start, end - start + 1);

        // Remove trailing commas before closing braces/brackets
        raw = System.Text.RegularExpressions.Regex.Replace(raw, @",(\s*[}\]])", "$1");

        // Replace inventory arrays ["torch"] with a string "torch"
        raw = System.Text.RegularExpressions.Regex.Replace(raw, @"""inventory_add""\s*:\s*\[[^\]]*\]", m => {
            string inner = m.Value;
            int q1 = inner.IndexOf('[');
            int q2 = inner.IndexOf(']');
            if (q1 >= 0 && q2 > q1)
                return "\"inventory_add\":\"" + inner.Substring(q1 + 1, q2 - q1 - 1).Replace("\"", "").Trim() + "\"";
            return "\"inventory_add\":\"\"";
        });

        return raw;
    }
    
    void ApplyResponse(ChatResponse r) {
        if (!string.IsNullOrEmpty(r.narration)) AppendLog($"<color=#9DD3FF>{r.narration}</color>");
        if (!string.IsNullOrEmpty(r.event_text)) AppendLog($"<color=#CCCCCC><i>{r.event_text}</i></color>");
        
        playerState.health = Mathf.Clamp(playerState.health + r.health_delta, 0, 999);
        playerState.sanity = Mathf.Clamp(playerState.sanity + r.sanity_delta, 0, 999);

        if (!string.IsNullOrEmpty(r.inventory_add)) {
            if (string.IsNullOrEmpty(playerState.inventory)) playerState.inventory = r.inventory_add;
            else playerState.inventory += "," + r.inventory_add;
        }
        
        playerState.mood = Mathf.Clamp(playerState.mood + r.mood_delta, -100, 100);
        playerState.hostility = Mathf.Clamp(playerState.hostility + r.hostility_delta, -100, 100);
        playerState.curiosity = Mathf.Clamp(playerState.curiosity + r.curiosity_delta, -100, 100);
        
        lastAi = r.narration;
        RefreshHUD();
    }
    
    ChatResponse FallbackDM(string action) {
    // Minimal deterministic fallback
        var rr = new ChatResponse();
        rr.narration = "The dungeon hums in a low voice. Nothing obvious happens.";
        rr.event_text = "You feel a faint breeze.";
        rr.health_delta = 0;
        rr.sanity_delta = 0;
        rr.inventory_add = "";
        rr.mood_delta = 0;
        rr.hostility_delta = 0;
        rr.curiosity_delta = 0;

        // Very small rule-based personality nudges
        var a = action.ToLower();
        if (a.Contains("attack") || a.Contains("burn") || a.Contains("shout")) {
            rr.narration = "The stone whispers harshly — your hostility is noted.";
            rr.hostility_delta = 6;
            rr.sanity_delta = -2;
        } else if (a.Contains("please") || a.Contains("help") || a.Contains("careful")) {
            rr.narration = "A softer echo returns, like a door letting out a sigh.";
            rr.mood_delta = 4;
            rr.curiosity_delta = 2;
        } else if (a.Contains("listen") || a.Contains("whisper") || a.Contains("ask")) {
            rr.narration = "You think you hear a voice folding itself into words.";
            rr.curiosity_delta = 5;
            rr.sanity_delta = 1;
        }
        return rr;
    }
    
    void AppendLog(string line) {
        if (typeWriter != null) {
            if (line.StartsWith("> ")) {
                typeWriter.EnqueueLine(line, true);
            }
            else {
                typeWriter.EnqueueLine(line, false);
            }
        } else {
            logText.text += "\n" + line;
            // try to force scroll if a ScrollRect is present on the logText parent
            var scrollRect = logText.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 0f;
                Canvas.ForceUpdateCanvases();
            }
        }
    }
    
    void RefreshHUD() {
        if (healthText != null) healthText.text = "Health: " + playerState.health;
        if (sanityText != null) sanityText.text = "Sanity: " + playerState.sanity;
        if (inventoryText != null) inventoryText.text = "Inventory: " + (string.IsNullOrEmpty(playerState.inventory) ? "(empty)" : playerState.inventory);
    }
}