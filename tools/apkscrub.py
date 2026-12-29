#!/usr/bin/env python3
"""Takes folder names of this computer out of an Android package and signs it again:   tools/apkscrub.py <file.apk> <build-tools folder> <keystore> <alias>   (password in KIT_KEYPASS)
Same length, so nothing inside moves. The rest of the package stays as it is."""
import os, re, subprocess, sys, zipfile
A, B, K, N = sys.argv[1:5]; home = os.path.expanduser('~').encode() + b'/'; path = re.compile(re.escape(home) + rb'(?:[^\0-\x1f"\'<>|]*?/)?(?=Assets/|Packages/|Library/)'); hit = 0
z = zipfile.ZipFile(A); raw = {i.filename: z.read(i) for i in z.infolist()}; T = A + '.new'
with zipfile.ZipFile(T, 'w') as o:
    for i in z.infolist():
        if re.match(r'META-INF/[^/]+\.(SF|RSA|EC|DSA|MF)$', i.filename): continue
        b = raw[i.filename]
        if home in b:
            n = path.sub(lambda m: (b'/game' + b'/' * len(m[0]))[:len(m[0])], b); n = n.replace(home, b'/' + b'x' * (len(home) - 2) + b'/'); assert len(n) == len(b) and home not in n; b = n; hit += 1; print('cleaned', i.filename)
        e = zipfile.ZipInfo(i.filename, (1981, 1, 1, 1, 1, 2)); e.compress_type = i.compress_type; e.external_attr = i.external_attr; o.writestr(e, b, compresslevel=9)
if not hit: os.remove(T); sys.exit(0)
subprocess.run([B + '/zipalign', '-f', '-P', '16', '4', T, A], check=True); os.remove(T)
subprocess.run([B + '/apksigner', 'sign', '--ks', K, '--ks-key-alias', N, '--ks-pass', 'env:KIT_KEYPASS', '--v4-signing-enabled', 'false', A], check=True)
