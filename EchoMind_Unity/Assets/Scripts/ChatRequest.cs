[System.Serializable]
public class ChatRequest
{
    public string action;      // player's typed action
    public PlayerState state;  // serialized player state
    public string lastAIsay;   // last AI narration (optional)
}