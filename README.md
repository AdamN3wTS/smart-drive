# Smart Drive

A learning project: a file drive where you find files by describing them.

Upload photos, PDFs, Office documents or text files, then search in plain words, like "a house with a red roof".

## How it works

| Part | Tech | Folder |
|---|---|---|
| Web app | Next.js, Tailwind | `web/` |
| API | .NET 10, PostgreSQL, Cloudflare R2 | `backend/api/` |
| AI service | FastAPI, Gemini, Qdrant | `ai/` |

Files go straight from the browser to R2. The API then puts them in a background queue, and the AI service turns their content into embeddings stored in Qdrant.

## What you need

- .NET 10 SDK, Node.js 22, Python 3.13
- A PostgreSQL database
- A Cloudflare R2 bucket named `smart-drive`
- A Qdrant instance
- A Gemini API key

## Run it locally

1. Copy each `.env.example` to `.env` (in `ai/`, `backend/api/` and `web/`) and fill it in.
2. Create the database tables:
   ```
   cd backend/api
   dotnet ef database update --connection "<your connection string>"
   ```
3. Add a CORS policy to the R2 bucket:
   ```json
   [{ "AllowedOrigins": ["http://localhost:3000"], "AllowedMethods": ["GET", "PUT"], "AllowedHeaders": ["Content-Type"] }]
   ```
4. Start the three parts, each in its own terminal:
   ```
   cd ai && python -m venv .venv && .venv/Scripts/pip install -r requirements.txt
   cd src && ../.venv/Scripts/python -m uvicorn main:app --reload --port 8000
   ```
   ```
   cd backend/api && dotnet run
   ```
   ```
   cd web && npm install && npm run dev
   ```

Open http://localhost:3000. For a trial account with sample files, open http://localhost:3000/?testuser=true.

## Deploying

`docker compose up --build` starts all three parts. Before going public:

- Serve the web app and the API over HTTPS, on the same domain (for example `example.com` and `api.example.com`). Login cookies require it.
- Set `NEXT_PUBLIC_API_URL` to the public API address when building the web app.
- Set `CORS_ORIGINS` to the public web address, and add that address to the R2 CORS policy.
- Set `TRUST_PROXY=true` if the API is behind a reverse proxy, and make sure the API is reachable only through it.
- Use new, long random values for `JWT_KEY` and `AI_API_KEY`.
- Do not expose the AI service to the internet.

## Limits

- Files up to 20 MB, 100 files per user.
- Trial accounts: 5 sample files plus 5 uploads of up to 5 MB.
- The AI queue is kept in memory, so waiting jobs are lost when the API restarts.
