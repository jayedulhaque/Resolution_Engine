# AI-Driven PoE Validator

This project contains two services:

- `AI_Engine`: Python FastAPI service using Google Cloud Vision.
- `.NET_Client`: .NET 10 Web API client that forwards uploaded images to `AI_Engine`.

## Prerequisites

- Docker Desktop with Compose enabled.
- A Google Cloud service account key JSON file with Vision API permissions.

## Project Structure

- `AI_Engine/main.py`: `/analyze-poe` endpoint and decision logic.
- `.NET_Client/Services/AIEngineService.cs`: outbound multipart request to Python.
- `.NET_Client/Controllers/PoEController.cs`: `/poe/analyze` upload endpoint.
- `docker-compose.yml`: local orchestration for both services.

## Architecture and request flow

The **.NET client is a gateway**: it accepts uploads and forwards them to **AI_Engine**. Only **AI_Engine** calls **Google Cloud Vision** (label detection). In Docker, the .NET app is configured with `AIEngine__BaseUrl` pointing at the Python container (`http://ai_engine:8000`).

```mermaid
flowchart LR
  User[Client]
  Net[".NET :8080 POST /poe/analyze"]
  Py["AI_Engine :8000 POST /analyze-poe"]
  Vision[Google Cloud Vision]
  User -->|multipart file| Net
  Net -->|forwards file| Py
  Py -->|image bytes| Vision
  Vision -->|labels| Py
  Py -->|JSON| Net
  Net -->|JSON| User
```

1. Client **POST**s an image to `http://localhost:8080/poe/analyze` (form field `file`).
2. **`PoEController`** streams the file to **`AIEngineService`**, which **POST**s the same payload to **`/analyze-poe`** on the Python service.
3. **`AI_Engine/main.py`** runs Vision **label detection**, computes **`score`** and **`decision`**, and returns JSON. The .NET app deserializes it and returns it unchanged.

## Response semantics

**`labels`** — Each item is a tag from Vision’s **label detection** (`description` + Vision’s confidence as `score`). These are general-purpose image labels, not a custom spoilage model. Tags like “Food spoilage” appear only if Vision associates the image with that label alongside others (e.g. “Food”, “Fruit”).

**`score` (top-level)** — Not a dedicated “spoilage percentage.” It is the **average of the confidence values of the first five labels** Vision returned (`label_annotations[:5]`), clamped to 0–1 and rounded. High values mean Vision was confident on average about those top tags—not necessarily that a specific business rule (e.g. spoilage) was satisfied.

**`decision`** — Derived only from that averaged score using the thresholds in **Test End-to-End**. There is no extra spoilage-specific logic in code today.

## Code map

| Piece | Role |
|--------|------|
| `docker-compose.yml` | Runs both services; mounts credentials into Python; sets `AIEngine__BaseUrl` for .NET. |
| `.NET_Client/Controllers/PoEController.cs` | `POST /poe/analyze` — accepts upload, forwards to Python. |
| `.NET_Client/Services/AIEngineService.cs` | HTTP client: `POST /analyze-poe` with multipart body. |
| `.NET_Client/Models/AnalyzePoeResponse.cs` | JSON shape (`Score`, `Decision`, `Labels`). |
| `AI_Engine/main.py` | Vision call, label list, **score** = mean of top 5 labels, **decision** from thresholds. |

## Google Credentials Setup

1. Create a folder named `credentials` in the project root:
   - Windows (PowerShell): `mkdir credentials`
   - macOS/Linux: `mkdir -p credentials`
2. Place your Google credentials file at:
   - `credentials/google-credentials.json`
3. The compose file mounts this into `AI_Engine` and sets:
   - `GOOGLE_APPLICATION_CREDENTIALS=/app/credentials/google-credentials.json`
4. Do not commit credential files (keep `credentials/google-credentials.json` out of git).

## Run with Docker

From project root:

```bash
docker compose up --build
```

Services:

- Python AI Engine: `http://localhost:8000`
- .NET Client API: `http://localhost:8080`

## Test End-to-End

Send an image to the .NET endpoint:

```bash
curl -X POST "http://localhost:8080/poe/analyze" \
  -H "accept: application/json" \
  -H "Content-Type: multipart/form-data" \
  -F "file=@/path/to/your-image.jpg"
```

Expected response shape:

```json
{
  "score": 0.85,
  "decision": "RESOLVE",
  "labels": [
    { "description": "Receipt", "score": 0.93 }
  ]
}
```

Decision thresholds (see **Response semantics** for how `score` is computed):

- `score > 0.8` => `RESOLVE`
- `0.5 <= score <= 0.8` => `NEXT_LEVEL`
- `score < 0.5` => `ESCALATE`

## PowerShell Quick Test (Windows)

Use the helper script:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\upload-test.ps1 -ImagePath "C:\path\to\your-image.jpg"
```

Optional custom endpoint:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\upload-test.ps1 -ImagePath "C:\path\to\your-image.jpg" -ApiUrl "http://localhost:8080/poe/analyze"
```
