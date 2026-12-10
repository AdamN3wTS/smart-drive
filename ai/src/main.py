import os
import secrets

from dotenv import load_dotenv
load_dotenv()

from fastapi import Depends, FastAPI, Header, HTTPException
from embedding import file_embedding,vectorize_query
from db import add_db,search as serach_db

API_KEY = os.getenv("AI_API_KEY")
if not API_KEY:
    raise RuntimeError("AI_API_KEY is not set")

def check_api_key(x_api_key: str = Header(default="")):
    if not secrets.compare_digest(x_api_key.encode(), API_KEY.encode()):
        raise HTTPException(status_code=401, detail="Invalid API key")

app = FastAPI(title="smart-drive-ai", docs_url=None, redoc_url=None, openapi_url=None)

@app.get("/health")
def health():
    return {"status":"ok"}
@app.get("/search", dependencies=[Depends(check_api_key)])
def search(query:str,col:str):
    query_vector = vectorize_query(query)
    output = serach_db(query_vector,col)
    return {"status":"ok",
            "data":output}
@app.post("/add", dependencies=[Depends(check_api_key)])
def add(file_url:str,file_id:str,col:str,content_type:str):
    points = file_embedding(file_url,file_id,content_type)
    if points:
        add_db(points=points,collection=col)
    return {"status":"ok"}
