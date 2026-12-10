<div align="center">

# 🗂️ Smart Drive

**A drive where you don't need to remember file names.**<br>
Upload your files, then find them by describing them.

![Next.js](https://img.shields.io/badge/Next.js-000000?style=for-the-badge&logo=nextdotjs&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![FastAPI](https://img.shields.io/badge/FastAPI-009688?style=for-the-badge&logo=fastapi&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1?style=for-the-badge&logo=postgresql&logoColor=white)
![Gemini](https://img.shields.io/badge/Gemini-8E75B2?style=for-the-badge&logo=googlegemini&logoColor=white)

## 👉 [**Try the live demo**](https://shimmering-integrity-production-a8ddd1d9.up.railway.app/?testuser=true) 👈

One click, no sign-up. You get 5 sample files and can add 5 of your own.

</div>

---

## ✨ What can it do?

| | |
|---|---|
| 🔍 **Search in plain words** | Type `a house with a red roof` or `red planet` and get the right file |
| 🖼️ **Understands images** | AI looks at your photos and describes them, so you can search them too |
| 📄 **Reads documents** | PDF, DOCX, XLSX, PPTX, ODT, TXT, MD, CSV, JSON |
| ⚡ **No waiting** | Files are processed in the background |
| 🧪 **Test account** | Try everything without signing up |

## 🧠 How it works

```mermaid
flowchart LR
    B([🌐 Browser]) --> W[Web app<br>Next.js]
    W --> A[API<br>.NET]
    B -- uploads file --> R[(Cloudflare R2)]
    A --> P[(PostgreSQL)]
    A -- background queue --> AI[AI service<br>FastAPI]
    AI -- reads file --> R
    AI <--> G{{Gemini}}
    AI <--> Q[(Qdrant)]
```

1. **Upload:** the browser sends the file straight to R2.
2. **Queue:** the API adds a job for the AI service.
3. **Understand:** the AI service reads the file and turns its content into *embeddings* (numbers that describe meaning).
4. **Search:** your words become embeddings too, and the closest files win.

## 🛠️ Tech stack

| Part | Tech | Folder |
|---|---|---|
| Web app | Next.js, React, Tailwind CSS | [`web/`](web) |
| API | .NET 10, Entity Framework, PostgreSQL, Cloudflare R2 | [`backend/api/`](backend/api) |
| AI service | Python, FastAPI, Gemini, Qdrant | [`ai/`](ai) |

## 🚀 Run it locally

You need the .NET 10 SDK, Node.js 22, Python 3.13, PostgreSQL, Qdrant, a Cloudflare R2 bucket named `smart-drive` and a Gemini API key.

**1. Settings.** Copy each `.env.example` to `.env` (in `ai/`, `backend/api/` and `web/`) and fill it in.

**2. Database.** Create the tables:

```bash
dotnet tool install --global dotnet-ef
cd backend/api
dotnet ef database update --connection "<your connection string>"
```

**3. Storage.** Add a CORS policy to the R2 bucket:

```json
[{ "AllowedOrigins": ["http://localhost:3000"], "AllowedMethods": ["GET", "PUT"], "AllowedHeaders": ["Content-Type"] }]
```

**4. Start** the three parts, each in its own terminal:

```bash
# AI service
cd ai
python -m venv .venv
.venv/Scripts/pip install -r requirements.txt    # macOS/Linux: .venv/bin/pip
cd src
../.venv/Scripts/python -m uvicorn main:app --reload --port 8000
```

```bash
# API
cd backend/api
dotnet run
```

```bash
# Web app
cd web
npm install
npm run dev
```

<details>
<summary><h2>☁️ Deploying</h2></summary>

Each of the three parts has its own Dockerfile. `docker-compose.yml` runs them together.

- Set `NEXT_PUBLIC_API_URL` to the API address when building the web app. The web app forwards `/api` requests there.
- Set `CORS_ORIGINS` to the web app address, and add that address to the R2 CORS policy.
- Set `AI_URL` to the AI service address. Use `https://` if it is a public address.
- Use the same long random `AI_API_KEY` for the API and the AI service.
- Set `TRUST_PROXY=true` if the API is behind a reverse proxy.

</details>

## 📏 Limits

- Files up to **20 MB**, **100 files** per user
- Test accounts: 5 sample files + 5 uploads of up to 5 MB
- The AI queue is kept in memory, so waiting jobs are lost when the API restarts

---

<div align="center">

⚠️ This is a learning project. Please don't upload anything important or private.

Made by a student from Warsaw 🇵🇱

</div>
