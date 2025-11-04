[System.Serializable]
public class ChatResponse
{
    public string narration;
    public string event_text;
    public int health_delta;
    public int sanity_delta;
    public string inventory_add; // comma-separated
    public int mood_delta;
    public int hostility_delta;
    public int curiosity_delta;
}