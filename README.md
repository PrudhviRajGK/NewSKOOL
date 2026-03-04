<div align="center">

```
███╗   ██╗███████╗██╗    ██╗███████╗██╗  ██╗ ██████╗  ██████╗ ██╗     
████╗  ██║██╔════╝██║    ██║██╔════╝██║ ██╔╝██╔═══██╗██╔═══██╗██║     
██╔██╗ ██║█████╗  ██║ █╗ ██║███████╗█████╔╝ ██║   ██║██║   ██║██║     
██║╚██╗██║██╔══╝  ██║███╗██║╚════██║██╔═██╗ ██║   ██║██║   ██║██║     
██║ ╚████║███████╗╚███╔███╔╝███████║██║  ██╗╚██████╔╝╚██████╔╝███████╗
╚═╝  ╚═══╝╚══════╝ ╚══╝╚══╝ ╚══════╝╚═╝  ╚═╝ ╚═════╝  ╚═════╝╚══════╝
```

### 🏆 Amazon Nova AI Hackathon 2025 — Team CheatCode

**"Learning in a New Dimension"**

[![Amazon Nova](https://img.shields.io/badge/Powered%20by-Amazon%20Nova%202%20Lite-FF9900?style=for-the-badge&logo=amazon-aws&logoColor=white)](https://nova.amazon.com)
[![Meta Quest](https://img.shields.io/badge/Platform-Meta%20Quest-0064E0?style=for-the-badge&logo=meta&logoColor=white)](https://www.meta.com/quest/)
[![Unity](https://img.shields.io/badge/Engine-Unity-000000?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com)
[![Meshy AI](https://img.shields.io/badge/3D-Meshy%20AI-7C3AED?style=for-the-badge)](https://meshy.ai)
[![Category](https://img.shields.io/badge/Category-Multimodal%20Understanding-00C853?style=for-the-badge)](https://devpost.com)
[![Hackathon](https://img.shields.io/badge/%23AmazonNova-Hackathon-FF9900?style=for-the-badge)](https://devpost.com)

<br/>

> **The world's first context-aware AR tutor that sees what you see,**  
> **speaks your language, and brings your imagination to life in 3D.**

<br/>

---

</div>

## 📖 Table of Contents

- [The Problem](#-the-problem)
- [The Solution](#-the-solution)
- [Core Features](#-core-features)
- [How It Works](#-how-it-works)
- [Amazon Nova Integration](#-amazon-nova-integration)
- [Tech Stack](#-tech-stack)
- [Architecture](#-architecture)
- [Getting Started](#-getting-started)
- [Project Structure](#-project-structure)
- [Team](#-team)

---

## 🎯 The Problem

Education is **flat** in a world that isn't.

Every student learns differently — yet classrooms deliver the same content, the same way, to everyone. Traditional AI tutors answer questions about *text*. They cannot see the equation on your worksheet, the diagram on your textbook, or the sketch you just drew.

> 📊 Students retain **65% more** information through immersive and visual learning  
> 📊 XR technologies drive up to **400% increase** in engagement vs. traditional methods

**What if your AI tutor could see what you see?**

---

## 💡 The Solution

**NewSKOOL** is a mixed reality educational assistant running natively on **Meta Quest**, powered by **Amazon Nova 2 Lite**. Put on the headset, look at anything in your real world — a textbook page, a chemistry diagram, a physics problem — press a button, ask a question out loud, and your AI tutor **Hazel** answers in spoken audio, fully aware of your physical environment.

Your classroom is now everywhere. Your tutor never sleeps.

---

## ✨ Core Features

### 1. 🧠 Hazel AI — Context-Aware Vision Tutor
The flagship feature. Amazon Nova 2 Lite receives your voice command **and** a live passthrough camera frame of your real-world environment simultaneously — understanding both together, not separately.

```
Student: "What does this chemical formula mean?"
        [Camera sees: H₂SO₄ written on a worksheet]

Hazel:  "That's sulphuric acid — a strong acid used in car batteries 
         and industrial manufacturing. The two hydrogen atoms, one 
         sulphur atom and four oxygen atoms combine to form..."
```

- ✅ Responds in **50+ languages** natively
- ✅ Understands **handwritten text, printed diagrams, 3D objects**
- ✅ Sub-2-second response latency on-device
- ✅ Fully spoken audio response via neural TTS

---

### 2. 🎬 AI Video Generator
Say *"show me a video on Newton's second law"* and an educational video spawns as a large **mixed reality screen** floating in your AR space.

$$\vec{F} = m\vec{a}$$

Acts as a bridge between static slides and expensive video content — at a fraction of the cost of alternatives.

---

### 3. 🧊 2D Sketch → 3D Conversion
Draw a 2D sketch with your hand. **Meshy AI** converts it into a fully rendered 3D model that appears floating in your AR environment in real time.

```
✏️ Student draws a sketch  →  🔄 Meshy AI processes  →  🧊 3D model spawns in AR
```

Abstract concepts become tangible objects you can physically walk around.

---

### 4. 🧑‍🏫 3D Avatar Personal Tutor
A personalised AI tutor with a face and voice — fully aware of the student's surroundings end-to-end via the passthrough API. AI finally feels human, present, and immersive.

---

## 🔬 How It Works

### The Nova Vision Pipeline

Every Hazel AI interaction follows this flow:

```
┌─────────────────────────────────────────────────────────────┐
│                    HAZEL AI PIPELINE                        │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  🎤 Microphone                                              │
│       ↓                                                     │
│  📝 STT (Speech-to-Text)                                    │
│       ↓                                                     │
│  💬 Transcription ─────────────────────┐                   │
│                                        ↓                   │
│  📷 Passthrough Camera          Amazon Nova 2 Lite         │
│       ↓                         ┌──────────────────┐       │
│  🖼️  Base64 JPEG (512×512) ───→  │  Voice Command   │       │
│                                 │  + Visual Frame  │       │
│                                 │  = Context-Aware │       │
│                                 │    Response      │       │
│                                 └──────────────────┘       │
│                                        ↓                   │
│                              🔊 Neural TTS                  │
│                                        ↓                   │
│                              👓 Spoken AR Response          │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

### The Meshy 3D Pipeline

```
✏️ Student Sketch (Passthrough Frame)
           ↓
   Meshy Image-to-3D API
           ↓
   ⏳ Async Polling (non-blocking coroutine)
           ↓
   📦 Download GLB / OBJ Model
           ↓
   🌍 Instantiate in AR World Space
   (correct head-pose relative position)
```

---

## ☁️ Amazon Nova Integration

This project uses Amazon Nova as its **core AI brain** — not a supplementary feature.

### Nova API Request Structure

```json
{
  "model": "nova-2-lite-v1",
  "messages": [{
    "role": "user",
    "content": [
      {
        "type": "text",
        "text": "What is this formula and how does it work?"
      },
      {
        "type": "image_url",
        "image_url": {
          "url": "data:image/jpeg;base64,<live_passthrough_frame>"
        }
      }
    ]
  }],
  "max_tokens": 1024,
  "temperature": 0.7
}
```

### Why Nova 2 Lite?

| Requirement | Why Nova 2 Lite Wins |
|---|---|
| **On-device latency** | Fastest inference in the Nova family |
| **Multimodal** | Native vision + language in one call |
| **50+ languages** | Students worldwide, not just English |
| **Cost** | Education is price-sensitive — Nova's price-performance is unmatched |
| **Image understanding** | Correctly reads handwriting, diagrams, formulas from compressed frames |

### Nova Features Used

- ✅ `nova-2-lite-v1` — Core multimodal vision + language model
- ✅ Base64 image input via `image_url` content type
- ✅ Multi-part content array (text + image in single request)
- ✅ OpenAI-compatible chat completions API
- ✅ 50+ language response capability
- ✅ Real-time scene analysis from passthrough camera frames

---

## 🛠️ Tech Stack

| Layer | Technology |
|---|---|
| **Core AI** | Amazon Nova 2 Lite (Vision + Language) |
| **3D Generation** | Meshy AI (Image to 3D) |
| **Headset** | Meta Quest (Passthrough Camera API) |
| **Engine** | Unity + Meta XR SDK |
| **Voice Input** | Whisper STT |
| **Voice Output** | Neural TTS + AudioPlayer |
| **Language** | C# |
| **Networking** | Unity UnityWebRequest (coroutine-based async) |
| **Audio** | Unity Microphone API → SaveWav → PCM pipeline |
| **JSON** | OVRSimpleJSON + RFC 8259-compliant serialiser |
| **Video** | Unity VideoPlayer + SimpleMRVideoPlayer |

---

## 🏗️ Architecture

```
QuestCameraKit.OpenAI/
├── 🧠 ImageNovaConnector.cs     — Nova API integration (vision + language)
│     ├── Base64 image encoding
│     ├── RFC 8259 JSON serialisation
│     ├── Multimodal payload builder
│     └── Response parsing + error handling
│
├── 🎤 SttManager.cs             — Voice capture + transcription
│     ├── Quest microphone recording
│     ├── WAV serialisation
│     └── Whisper STT API
│
├── 🔊 TtsManager.cs             — Neural text-to-speech
│     ├── TTS API integration
│     └── MP3 response handling
│
├── 🎧 AudioPlayer.cs            — Quest audio playback
│     ├── MP3 → AudioClip loading
│     └── Quest-specific one-frame yield fix
│
├── 🎮 VoiceCommandHandler.cs    — Central command router
│     ├── Video trigger detection
│     ├── Vision pipeline orchestration
│     └── Passthrough frame capture
│
├── 📹 SimpleMRVideoPlayer.cs    — AR video screen
│     ├── World-space screen placement
│     └── VideoPlayer MaterialOverride
│
└── 💾 SaveWav.cs                — PCM audio serialisation
      └── RFC WAV header writer
```

---

## 🚀 Getting Started

### Prerequisites

- Meta Quest 2 / 3 / Pro
- Unity 2022.3 LTS or later
- Meta XR SDK
- Active Amazon Nova API key
- Active Meshy AI API key

### Installation

```bash
# 1. Clone the repository
git clone https://github.com/your-repo/newskool.git

# 2. Open in Unity 2022.3+
# File → Open Project → select folder

# 3. Install Meta XR SDK via Package Manager

# 4. Open the main scene
# Assets/Samples/5 ImageLLM/Scenes/MainScene.unity
```

### API Key Setup

In the Unity Inspector, configure the following GameObjects:

```
Nova AI Manager
├── ImageNovaConnector
│     └── Nova Api Key: "your-nova-key-here"
├── SttManager  
│     └── Open Ai Api Key: "your-stt-key-here"
└── TtsManager
      └── Open Ai Api Key: "your-tts-key-here"
```

### Build Settings

```
Platform:        Android
Texture Format:  ASTC
Minimum API:     29 (Quest requirement)
XR Plugin:       Oculus
Passthrough:     Enabled in OVRManager
```

### Controls

| Input | Action |
|---|---|
| **Start Button** | Toggle voice recording |
| **Say "show video"** | Trigger AR video playback |
| **Say "show newton"** | Play Newton's Second Law video |
| **Any question** | Hazel AI vision response |

---

## 📁 Project Structure

```
meta-school-vr/
├── Assets/
│   └── Samples/
│       └── 5 ImageLLM/
│           ├── Scripts/
│           │   ├── ImageNovaConnector.cs
│           │   ├── SttManager.cs
│           │   ├── TtsManager.cs
│           │   ├── AudioPlayer.cs
│           │   ├── VoiceCommandHandler.cs
│           │   ├── SimpleMRVideoPlayer.cs
│           │   └── SaveWav.cs
│           ├── Scenes/
│           └── Videos/
├── Packages/
│   └── manifest.json
└── README.md
```

---

## 👥 Team

<div align="center">

### 🏆 Team CheatCode

*Building the future of education, one dimension at a time.*

---

**"The AI war can only be won with collaboration, not domination."**

</div>

---

<div align="center">

## 🌍 Let's Revolutionise How the World Learns

[![#AmazonNova](https://img.shields.io/badge/%23AmazonNova-FF9900?style=for-the-badge&logo=amazon-aws&logoColor=white)](https://nova.amazon.com)
[![Devpost](https://img.shields.io/badge/Devpost-Submission-003E54?style=for-the-badge&logo=devpost&logoColor=white)](https://devpost.com)

```
GEN-AI  +  MR  =  THE FUTURE OF EDUCATION
```

*Built with ❤️ at the Amazon Nova AI Hackathon 2025 — **NewSKOOL by Team CheatCode***

</div>
