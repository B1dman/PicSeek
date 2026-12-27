import base64
import sys
from io import BytesIO
from pathlib import Path

from PIL import Image

ocr = None


def first_frame(img):
    # Use the same pixels for OCR and preview, including transparent areas.
    img.seek(0)
    if "A" in img.getbands():
        rgb = Image.new("RGB", img.size, "white")
        rgb.paste(img, mask=img.getchannel("A"))
        return rgb
    return img.convert("RGB")


def process(line):
    global ocr
    preview = line.startswith("PREVIEW ")
    path = Path(base64.b64decode(line[8:] if preview else line).decode("utf8"))
    if path.stat().st_size > 67108864:
        raise ValueError("file too large")
    with Image.open(path) as img:
        if img.width * img.height > 40000000:
            raise ValueError("too many pixels")
        if path.suffix.lower() == ".webp":
            if img.format != "WEBP":
                raise ValueError("invalid WebP")
            source = first_frame(img)
        else:
            source = str(path)
        if preview:
            source.thumbnail((1064, 536), Image.Resampling.LANCZOS)
            buf = BytesIO()
            source.save(buf, format="PNG", compress_level=1)
            print("IMAGE", img.width, img.height, base64.b64encode(buf.getvalue()).decode())
            return
    if ocr is None:
        from rapidocr_onnxruntime import RapidOCR
        ocr = RapidOCR(intra_op_num_threads=2, inter_op_num_threads=1)
    result, _ = ocr(source)
    for box, txt, score in result or []:
        x, y = zip(*box)
        print(int(min(x)), int(min(y)), int(max(x)-min(x)), int(max(y)-min(y)),
              base64.b64encode(txt.encode()).decode())


for line in sys.stdin:
    try:
        process(line)
        print("END", flush=True)
    except Exception:
        print("ERROR", flush=True)

