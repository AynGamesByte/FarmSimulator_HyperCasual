from pathlib import Path
import shutil, json, re
ROOT=Path.cwd()
BACKUP=ROOT/'tmp/save-refactor-before'
MANIFEST=ROOT/'tmp/save-refactor-changes.json'

def backup(rel):
    p=ROOT/rel
    b=BACKUP/rel
    if p.exists() and not b.exists():
        b.parent.mkdir(parents=True,exist_ok=True)
        shutil.copy2(p,b)
    return p

def record(rel):
    paths=json.loads(MANIFEST.read_text()) if MANIFEST.exists() else []
    if rel not in paths:
        paths.append(rel)
        MANIFEST.write_text(json.dumps(paths,indent=2),encoding='utf-8')

def read(rel):
    return (ROOT/rel).read_text(encoding='utf-8-sig')

def write(rel, text):
    p=backup(rel)
    newline='\r\n' if p.exists() and b'\r\n' in p.read_bytes() else '\n'
    p.parent.mkdir(parents=True,exist_ok=True)
    p.write_bytes(text.replace('\r\n','\n').replace('\n',newline).encode('utf-8'))
    record(rel)

def edit(rel, changes):
    s=read(rel)
    for old,new in changes:
        if s.count(old)!=1:
            raise RuntimeError(f'Expected one match in {rel}: {old[:100]!r}, found {s.count(old)}')
        s=s.replace(old,new,1)
    write(rel,s)

def method(s, declaration):
    start=s.index(declaration)
    opening=s.index('{',start)
    depth=1;i=opening+1
    # These targeted existing methods do not contain brace characters in string literals.
    while depth:
        depth+=(s[i]=='{')-(s[i]=='}');i+=1
    return s[start:i]

def replace_method(rel, declaration, replacement):
    s=read(rel); old=method(s,declaration); write(rel,s.replace(old,replacement,1))
