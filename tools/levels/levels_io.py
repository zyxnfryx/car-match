"""Read/write Assets/_Project/Resources/levels.json in the repo's house style
(indent 1, every array of plain values on one line)."""
import json, re

PATH = 'Assets/_Project/Resources/levels.json'

def load(path=PATH):
    with open(path) as f:
        return json.load(f)

def dumps(data):
    text = json.dumps(data, indent=1, ensure_ascii=False)
    def collapse(m):
        inner = m.group(1)
        items = [s.strip().rstrip(',') for s in inner.split('\n') if s.strip()]
        return '[' + ', '.join(items) + ']'
    return re.sub(r'\[\n([^\[\]{}]*?)\n\s*\]', collapse, text) + '\n'

def save(data, path=PATH):
    with open(path, 'w') as f:
        f.write(dumps(data))
