[System.Serializable]
public class PlayerState
{
    public int health = 100;
    public int sanity = 100;
    public string inventory = ""; // comma-separated list
    
    // Personality values [-100 .. 100]
    public int mood = 0;        // - = angry, + = kind
    public int hostility = 0;   // - = calm, + = aggressive
    public int curiosity = 0;   // - = closed, + = inquisitive
}