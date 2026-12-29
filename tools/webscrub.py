#!/usr/bin/env python3
"""Takes folder names of this computer out of a packed web build:   tools/webscrub.py <folder with index.html and Build/>
The compiler writes the path of a source file into the code when the engine asks who called ([CallerFilePath]). Same length, so nothing inside moves. Exit 1 if any is left."""
import glob, gzip, hashlib, os, re, sys, zlib
D = sys.argv[1]; index = os.path.join(D, 'index.html'); page = open(index, encoding='utf-8').read(); home = os.path.expanduser('~').encode() + b'/'
path = re.compile(re.escape(home) + rb'(?:[^\0-\x1f"\'<>|]*?/)?(?=Assets/|Packages/|Library/)'); bad = 0
for f in sorted(glob.glob(D + '/Build/*')):
    b = open(f, 'rb').read(); packed = f.endswith('.gzp'); d = zlib.decompressobj(47).decompress(b) if packed else b
    if home not in d: continue
    n = path.sub(lambda m: (b'/game' + b'/' * len(m[0]))[:len(m[0])], d); n = n.replace(home, (b'/' + b'x' * len(home))[:len(home) - 1] + b'/')
    assert len(n) == len(d) and home not in n
    if not packed: open(f, 'wb').write(n); print('cleaned', os.path.basename(f)); continue
    z = gzip.compress(n, 9, mtime=0); old = os.path.basename(f); new = hashlib.sha256(z).hexdigest()[:16] + '.gzp'
    was = '"%s",%d,' % (old, len(b)); assert was in page, 'the list in index.html looks different now'
    page = page.replace(was, '"%s",%d,' % (new, len(z))); assert old not in page; open(os.path.join(D, 'Build', new), 'wb').write(z); os.remove(f); print('cleaned', old, '->', new)
open(index, 'w', encoding='utf-8').write(page)
