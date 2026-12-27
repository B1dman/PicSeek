"""Local Chinese-CLIP retrieval. No network access or sidecar files."""
from pathlib import Path
import unicodedata
import numpy as np
import onnxruntime as ort
from PIL import Image


class Encoder:
    def __init__(self, folder):
        root = Path(folder)
        # U+2028 is a token in this vocabulary. Only LF separates entries.
        self.vocab = {t: i for i, t in enumerate((root / 'vocab.txt').read_text('utf8').rstrip('\n').split('\n'))}
        if self.vocab.get("一") != 671: raise ValueError("wrong vocabulary")
        cfg = ort.SessionOptions()
        cfg.log_severity_level = 3
        cfg.intra_op_num_threads = 2
        cfg.inter_op_num_threads = 1
        self.session = ort.InferenceSession(str(root / 'model_quantized.onnx'), cfg,
                                            providers=['CPUExecutionProvider'])
        self.options = ort.RunOptions()
        self.options.only_execute_path_to_fetches = True
        self.blank = np.zeros((1, 3, 224, 224), dtype=np.float32)

    def tokens(self, text):
        # Basic Chinese token boundaries followed by greedy WordPiece.
        cleaned = []
        for c in unicodedata.normalize("NFD", text.lower()):
            if c.isspace():
                cleaned.append(' ')
            elif unicodedata.category(c) in ('Mn', 'Cf', 'Cc'):
                continue
            elif '\u3400' <= c <= '\u9fff' or unicodedata.category(c).startswith('P') or (c.isascii() and not c.isalnum()):
                cleaned.extend((' ', c, ' '))
            else:
                cleaned.append(c)
        ids = []
        v = self.vocab
        for word in ''.join(cleaned).split():
            pos = 0
            parts = []
            while pos < len(word):
                for end in range(len(word), pos, -1):
                    token = ('' if not pos else '##') + word[pos:end]
                    if token in v:
                        parts.append(v[token])
                        pos = end
                        break
                else:
                    parts = [v['[UNK]']]
                    break
            ids.extend(parts)
        if not any(i != v['[UNK]'] for i in ids):
            raise ValueError("empty query")
        return [v['[CLS]']] + ids[:50] + [v['[SEP]']]

    def encode(self, output, ids, pixels):
        tokens = np.array([ids], dtype=np.int64)
        inputs = {'input_ids': tokens, 'attention_mask': np.ones_like(tokens), 'pixel_values': pixels}
        vector = self.session.run([output], inputs, self.options)[0][0]
        norm = np.linalg.norm(vector)
        if not np.isfinite(norm) or norm < 1e-8 or vector.size != 512:
            raise ValueError("bad embedding")
        return (vector / norm).astype('<f4')

    def image(self, im):
        x = np.asarray(im.resize((224, 224), Image.Resampling.BICUBIC), dtype=np.float32) / 255
        x -= np.array([.48145466, .4578275, .40821073], dtype=np.float32)
        x /= np.array([.26862954, .26130258, .27577711], dtype=np.float32)
        return self.encode('image_embeds', [101, 102], x.transpose(2, 0, 1)[None].copy())

    def text(self, text):
        return self.encode('text_embeds', self.tokens(text), self.blank)
