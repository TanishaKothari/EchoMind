from flask import Flask, request, jsonify
import json
from gpt4all import GPT4All   # uses local models

app = Flask(__name__)

# Choose a small model name (gpt4all or other gguf). If not present, GPT4All will download.
MODEL_NAME = "Phi-3-mini-4k-instruct.Q4_0.gguf"  # a permissively-licensed local model available in GPT4All gallery

print("Loading model:", MODEL_NAME)
model = GPT4All(MODEL_NAME)

def build_prompt(req_json):
    # We create a compact, structured system prompt that requests JSON output.
    player = req_json.get("state", {})
    personality = {
        "mood": player.get("mood", 0),
        "hostility": player.get("hostility", 0),
        "curiosity": player.get("curiosity", 0)
    }
    action = req_json.get("action", "")
    last = req_json.get("lastAIsay", "")

    system = (
        "You are EchoMind, a sentient dungeon. Respond ONLY with valid JSON inside triple backticks. "
        "JSON keys: narration, event_text, health_delta, sanity_delta, inventory_add, "
        "mood_delta, hostility_delta, curiosity_delta. "
        "Keep narration under 80 words, moody and mysterious.\n\n"
    )

    state_block = f"Personality: {json.dumps(personality)}\nPlayerState: health={player.get('health',100)}, sanity={player.get('sanity',100)}, inventory={player.get('inventory','')}\n"
    prompt = system + state_block + f"LastAI: {last}\nPlayerAction: {action}\n\nRespond now with the required JSON."
    return prompt

@app.route("/chat", methods=["POST"])
def chat():
    data = request.get_json(force=True)
    prompt = build_prompt(data)

    try:
        with model.chat_session() as session:
            resp_text = session.generate(prompt, max_tokens=300, temp=0.7)
    except Exception as e:
        return jsonify({"narration": f"LLM error: {e}", "event_text": "", "health_delta":0, "sanity_delta":0,
                        "inventory_add":"", "mood_delta":0, "hostility_delta":0, "curiosity_delta":0})

    import re, json
    match = re.search(r'```(?:json)?\s*(\{.*\})\s*```', resp_text, re.DOTALL)
    if match:
        resp_text = match.group(1)

    try:
        parsed = json.loads(resp_text.strip())
    except Exception:
        parsed = {"narration": resp_text.strip(), "event_text":"", "health_delta":0, "sanity_delta":0,
                  "inventory_add":"", "mood_delta":0, "hostility_delta":0, "curiosity_delta":0}

    return jsonify(parsed)


if __name__ == "__main__":
    app.run(host="127.0.0.1", port=5000)