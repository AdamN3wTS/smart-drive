"""Wyciąganie tekstu z plików biurowych. Każdy z nich to ZIP z plikami XML w środku."""
import io
import re
import zipfile
import xml.etree.ElementTree as ET

DOCX = "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
XLSX = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
PPTX = "application/vnd.openxmlformats-officedocument.presentationml.presentation"
ODT = "application/vnd.oasis.opendocument.text"
OFFICE_TYPES = (DOCX, XLSX, PPTX, ODT)

# zabezpieczenie przed małym ZIP-em, który po rozpakowaniu zajmuje gigabajty
MAX_XML_SIZE = 50 * 1024 * 1024

def _name(element):
    # "{http://...}p" -> "p"
    return element.tag.rsplit("}", 1)[-1]

def _read_xml(archive, path):
    if archive.getinfo(path).file_size > MAX_XML_SIZE:
        raise ValueError(f"Plik {path} jest za duży")
    return ET.fromstring(archive.read(path))

def _numbered(archive, pattern):
    # slide2 ma być przed slide10, więc sortujemy po numerze
    found = [(int(m.group(1)), n) for n in archive.namelist() if (m := re.fullmatch(pattern, n))]
    return [n for _, n in sorted(found)]

def _paragraphs(root):
    """Tekst z akapitów w DOCX i PPTX."""
    lines = []
    for p in root.iter():
        if _name(p) != "p":
            continue
        parts = []
        for el in p.iter():
            if _name(el) == "t":
                parts.append(el.text or "")
            elif _name(el) in ("tab", "br"):
                parts.append(" ")
        line = "".join(parts).strip()
        if line:
            lines.append(line)
    return "\n".join(lines)

def _sheets(archive):
    # Excel trzyma teksty w osobnym pliku, a w komórkach tylko ich numery
    shared = []
    if "xl/sharedStrings.xml" in archive.namelist():
        for item in _read_xml(archive, "xl/sharedStrings.xml"):
            shared.append("".join(t.text or "" for t in item.iter() if _name(t) == "t"))
    pages = []
    for path in _numbered(archive, r"xl/worksheets/sheet(\d+)\.xml"):
        rows = []
        for row in _read_xml(archive, path).iter():
            if _name(row) != "row":
                continue
            cells = []
            for cell in row:
                if cell.get("t") == "inlineStr":
                    value = "".join(t.text or "" for t in cell.iter() if _name(t) == "t")
                else:
                    value = next((v.text or "" for v in cell if _name(v) == "v"), "")
                    if value and cell.get("t") == "s":
                        value = shared[int(value)]
                if value:
                    cells.append(value)
            if cells:
                rows.append(" | ".join(cells))
        pages.append("\n".join(rows))
    return pages

def extract_pages(data, content_type):
    """Zwraca listę tekstów: jeden na slajd lub arkusz, a dla dokumentów jeden na cały plik."""
    with zipfile.ZipFile(io.BytesIO(data)) as archive:
        if content_type == DOCX:
            return [_paragraphs(_read_xml(archive, "word/document.xml"))]
        if content_type == PPTX:
            return [_paragraphs(_read_xml(archive, path))
                    for path in _numbered(archive, r"ppt/slides/slide(\d+)\.xml")]
        if content_type == XLSX:
            return _sheets(archive)
        if content_type == ODT:
            root = _read_xml(archive, "content.xml")
            lines = ("".join(el.itertext()).strip() for el in root.iter() if _name(el) in ("p", "h"))
            return ["\n".join(line for line in lines if line)]
    return []
