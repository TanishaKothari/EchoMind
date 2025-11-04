# EchoMind 🧠💀

A text-driven dungeon AI experience built in **Unity 6.2** powered by a **local LLM backend**.

---

## 🕹️ Game Overview
EchoMind is an evolving dungeon experience where the AI reacts dynamically to your personality and actions.<br>
Built in Unity (C#), with Python providing narrative intelligence.

---

## Project Structure
- EchoMind_Unity/ – Core game (C#, UI, systems)
- LLMServer/ – Local LLM backend (Python)


---

## 🧰 How to Run

### 🤖 LLM Server
```bash
cd LLMServer
python -m venv venv
source venv/bin/activate  # Windows: venv\Scripts\activate
pip install -r requirements.txt
python server.py
```
Server runs at http://localhost:5000/chat.

### 🎮 Game
1. Open `EchoMind_Unity/` in Unity 6.2 or later.
2. Press Play.