from fastapi import FastAPI
from pydantic import BaseModel
from sentence_transformers import SentenceTransformer
from typing import List

app = FastAPI()
model = SentenceTransformer("all-MiniLM-L6-v2")


# ----- Request / Response Schemas -----

class EmbedRequest(BaseModel):
    texts: List[str]


class EmbedResponse(BaseModel):
    embeddings: List[List[float]]


# ----- Endpoint -----

@app.post("/embed", response_model=EmbedResponse)
def embed(req: EmbedRequest):
    embeddings = model.encode(
        req.texts,
        convert_to_numpy=True,
        batch_size=64,
        show_progress_bar=False
    )

    # CRITICAL: convert numpy → pure Python
    return EmbedResponse(
        embeddings=embeddings.tolist()
    )