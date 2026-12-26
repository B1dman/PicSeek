import sys,base64
from PIL import Image
from rapidocr_onnxruntime import RapidOCR
ocr=RapidOCR(intra_op_num_threads=2,inter_op_num_threads=1)
for line in sys.stdin:
    try:
        path=base64.b64decode(line).decode('utf8')
        with Image.open(path) as img:
            if img.width*img.height > 40000000: raise ValueError()
        result,_=ocr(path)
        for box,txt,score in result or []:
            x,y=zip(*box)
            print(int(min(x)),int(min(y)),int(max(x)-min(x)),int(max(y)-min(y)),base64.b64encode(txt.encode()).decode())
        print('END',flush=True)
    except Exception:
        print('ERROR',flush=True)

