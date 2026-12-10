from fastembed import TextEmbedding
import httpx
import uuid
import io
import pymupdf
import base64
import re
from llm import get_image_description
from office import OFFICE_TYPES, extract_pages

from qdrant_client.models import  PointStruct

model = TextEmbedding(model_name="google/embeddinggemma-300m",threads=1,cache_dir="./fastembed_cache")
def get_file_pdf(url):
    r = httpx.get(url,timeout=60)
    r.raise_for_status()
    data=r.content
    doc = pymupdf.open(stream=data, filetype="pdf")
    return doc
def get_file_image(url):
    r = httpx.get(url,timeout=60)
    r.raise_for_status()
    image_b64 = base64.b64encode(r.content).decode("utf-8")
    return image_b64

def clean_pdf_text(text):
    # skleja słowa przeniesione do nowej linii: "progra-\nmowanie" -> "programowanie"
    text = re.sub(r"(\w)-\n(\w)", r"\1\2", text)
    # łamanie linii w PDF to tylko układ strony, nie koniec zdania
    return " ".join(text.split())

def split_text(text, chunk_size=1000, overlap=200):
    text = text.replace("\r\n", "\n").strip()
    chunks = []
    start = 0
    while start < len(text):
        end = min(start + chunk_size, len(text))
        if end < len(text):
            # tniemy na końcu akapitu, linii, zdania albo słowa, a nie w środku wyrazu
            for separator in ("\n\n", "\n", ". ", " "):
                cut = text.rfind(separator, start + chunk_size // 2, end)
                if cut != -1:
                    end = cut + len(separator)
                    break
        chunk = text[start:end].strip()
        if chunk:
            chunks.append(chunk)
        if end >= len(text):
            break
        # następny kawałek zachodzi na poprzedni i zaczyna się od całego słowa
        space = text.find(" ", end - overlap, end)
        start = space + 1 if space != -1 else end - overlap
    return chunks

def get_chunks(file, file_id):
    chunks = []
    for i, page in enumerate(file):
        # bloki to w przybliżeniu akapity, typ 0 oznacza tekst
        blocks = [clean_pdf_text(b[4]) for b in page.get_text("blocks") if b[6] == 0]
        text = "\n\n".join(b for b in blocks if b)
        for chunk in split_text(text):
            chunks.append({"text": chunk, "page": i, "source": file_id})
    return chunks

def get_file_text(url):
    r = httpx.get(url, timeout=60)
    r.raise_for_status()
    try:
        return r.content.decode("utf-8-sig")
    except UnicodeDecodeError:
        # starsze pliki z Windowsa z polskimi znakami
        return r.content.decode("cp1250", errors="replace")

def chunks_to_points(chunks, file_id):
    if not chunks:
        return []
    docs = [f"title: none | text: {c['text']}" for c in chunks]
    vectors = model.embed(docs, batch_size=8)
    return [
        PointStruct(
            # to samo id przy ponownym dodaniu pliku, więc nie powstają duplikaty
            id=str(uuid.uuid5(uuid.NAMESPACE_URL, f"{file_id}:{n}")),
            vector=vector.tolist(),
            payload=chunk
        )
        for n, (chunk, vector) in enumerate(zip(chunks, vectors))
    ]

def file_embedding(url,id,content_type:str):
    if content_type == "application/pdf":
        return file_embedding_pdf(url,id)
    if content_type.startswith("image/"):
        return file_embedding_image(url,id,content_type)
    if content_type.startswith("text/") or content_type == "application/json":
        return file_embedding_text(url,id)
    if content_type in OFFICE_TYPES:
        return file_embedding_office(url,id,content_type)
    return []

def file_embedding_image(url,id,content_type):
    print("Mamy juz base64")
    file_base64 = get_file_image(url)
    print("zaczynam text gemini: ")

    text = get_image_description(file_base64,content_type)
    doc = f"title: none | text: {text}"
    print("mamy juz text z gemini: ",text)
    vector = list(model.embed([doc]))[0]
    points =[]
    
    # zdjęcie to jeden punkt, więc ma to samo id co plik w backendzie
    payload = {"text":text,"page":0,"source":id}
    points.append(PointStruct(
        id=id,
        vector=vector.tolist(),
        payload=payload
    ))
    return points
def file_embedding_pdf(url,id):
    with get_file_pdf(url) as file:
        chunks = get_chunks(file,id)
    return chunks_to_points(chunks,id)
def file_embedding_text(url,id):
    text = get_file_text(url)
    chunks = [{"text": c, "page": 0, "source": id} for c in split_text(text)]
    return chunks_to_points(chunks,id)
def file_embedding_office(url,id,content_type):
    r = httpx.get(url,timeout=60)
    r.raise_for_status()
    chunks = [
        {"text": c, "page": i, "source": id}
        for i, text in enumerate(extract_pages(r.content, content_type))
        for c in split_text(text)
    ]
    return chunks_to_points(chunks,id)
def vectorize_query(query):
    text = f"task: search result | query: {query}"
    return list(model.embed([text]))[0].tolist()

    

        

