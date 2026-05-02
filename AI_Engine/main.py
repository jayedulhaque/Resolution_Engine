import os
from typing import Any

from dotenv import load_dotenv
from fastapi import FastAPI, File, HTTPException, UploadFile
from google.cloud import vision

load_dotenv()

app = FastAPI(title="AI Engine PoE Validator")


def _decision_from_score(score: float) -> str:
    if score > 0.8:
        return "RESOLVE"
    if score >= 0.5:
        return "NEXT_LEVEL"
    return "ESCALATE"


def _clamp_score(value: float) -> float:
    return max(0.0, min(1.0, value))


@app.get("/health")
async def health() -> dict[str, str]:
    return {"status": "ok"}


@app.post("/analyze-poe")
async def analyze_poe(file: UploadFile = File(...)) -> dict[str, Any]:
    if not file.filename:
        raise HTTPException(status_code=400, detail="Missing file name.")

    image_bytes = await file.read()
    if not image_bytes:
        raise HTTPException(status_code=400, detail="Empty file uploaded.")

    creds_path = os.getenv("GOOGLE_APPLICATION_CREDENTIALS")
    if not creds_path:
        raise HTTPException(
            status_code=500,
            detail="GOOGLE_APPLICATION_CREDENTIALS is not configured.",
        )

    if not os.path.exists(creds_path):
        raise HTTPException(
            status_code=500,
            detail="Google credentials file not found at configured path.",
        )

    try:
        client = vision.ImageAnnotatorClient()
        image = vision.Image(content=image_bytes)
        response = client.label_detection(image=image)
    except Exception as exc:
        raise HTTPException(status_code=502, detail=f"Vision API call failed: {exc}") from exc

    if response.error.message:
        raise HTTPException(
            status_code=502,
            detail=f"Vision API error: {response.error.message}",
        )

    labels = [
        {
            "description": label.description,
            "score": round(_clamp_score(float(label.score)), 4),
        }
        for label in response.label_annotations
    ]

    top_label_scores = [float(label.score) for label in response.label_annotations[:5]]
    raw_score = sum(top_label_scores) / len(top_label_scores) if top_label_scores else 0.0
    score = round(_clamp_score(raw_score), 4)
    decision = _decision_from_score(score)

    return {"score": score, "decision": decision, "labels": labels}
