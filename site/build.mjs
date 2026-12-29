#!/usr/bin/env node
// Fills the page with what exists: node site/build.mjs [--release dist] [--version 1.0.1]
//   build/keyart/*.cut.png + .json   -> site/img/cut/*.webp and site/cut.js (true sizes, for the valley and the shelf)
//   build/keyart/hero.png, herotall  -> site/img/hero*.webp/jpg, share.jpg, press/card.jpg      build/keyart/icon.png -> favicon, touch icon, app icons
//   docs/graphics/NN-name-on.jpg/off -> site/img/graphics/*.webp and the before/after part of the page
//   press/loop.mp4, press/trailer.mp4 or trailer/trailer.mp4 -> site/media     release files (default dist/) -> true sizes in site/downloads.json, the page and press/game.json
// Safe to run again and again. Anything missing is left out of the page, or keeps what it had.
import fs from 'fs'; import path from 'path'; import { execFileSync } from 'child_process'; import { fileURLToPath } from 'url';
const S = path.dirname(fileURLToPath(import.meta.url)), R = path.dirname(S), A = process.argv, opt = (n, d) => { const i = A.indexOf('--' + n); return i < 0 ? d : A[i + 1]; }, V = opt('version', '1.0.1'), D = path.resolve(R, opt('release', 'dist')), K = R + '/build/keyart';
const has = f => fs.existsSync(f), magick = (...a) => execFileSync('magick', a.map(String), { stdio: ['ignore', 'inherit', 'inherit'] }), newer = (a, b) => !has(b) || fs.statSync(a).mtimeMs > fs.statSync(b).mtimeMs, mk = d => fs.mkdirSync(d, { recursive: true }), kb = f => Math.round(fs.statSync(f).size / 1024);
mk(S + '/img/cut'); mk(S + '/img/graphics'); mk(S + '/media'); mk(R + '/press');
let page = fs.readFileSync(S + '/index.html', 'utf8'); const put = (name, html) => { page = page.replace(new RegExp(`(<!-- ${name}:start -->)[\\s\\S]*?([ \\t]*<!-- ${name}:end -->)`), (m, a, b) => a + '\n' + html.trimEnd() + '\n' + b); }, esc = s => s.replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;');

// ---- cut-outs
const big = { barn: 1300, 'dragon-sit': 1000, spoon: 1500 }, cuts = {};
if (has(S + '/cut.js')) Object.assign(cuts, JSON.parse(fs.readFileSync(S + '/cut.js', 'utf8').replace(/^[^{]*/, '').replace(/;\s*$/, '')));
if (has(K)) for (const f of fs.readdirSync(K).filter(f => f.endsWith('.cut.png'))) {
  const n = f.replace('.cut.png', ''), name = n === 'sit' ? 'dragon-sit' : n.replace(/^cut-/, ''), src = `${K}/${f}`, out = `${S}/img/cut/${name}.webp`, j = `${K}/${n}.json`; if (!has(j)) continue; const m = JSON.parse(fs.readFileSync(j)); const [W] = execFileSync('magick', ['identify', '-format', '%w %h', src]).toString().split(' ').map(Number), k0 = W / m.w, cap = big[name] ?? (name.startsWith('flap') ? 520 : 720), k = Math.min(1, cap / Math.max(m.w * k0, m.h * k0)) * k0;
  if (newer(src, out)) magick(src, '-resize', `${(100 * k / k0).toFixed(3)}%`, '-quality', name === 'barn' || name === 'spoon' ? 84 : 80, '-define', 'webp:alpha-quality=90', '-define', 'webp:method=6', out);
  const r = v => Math.round(v * 100) / 100; cuts[name] = { w: Math.round(m.w * k), h: Math.round(m.h * k), ppm: +(m.ppm * k).toPrecision(5), ground: r(m.ground * k), cx: r(m.cx * k), ...(name.startsWith('flap') ? { cy: r(m.ground * k), len: r(m.ppm * k) } : {}) };
}
fs.writeFileSync(S + '/cut.js', '// Made by site/build.mjs: size of each cut-out in pixels, pixels per metre, and where the ground is.\nwindow.BTTB_CUT = ' + JSON.stringify(cuts) + ';\n'); for (const [n, m] of Object.entries(cuts)) page = page.replace(new RegExp(`(src="img/cut/${n}\\.webp" )width="\\d+" height="\\d+"`, 'g'), `$1width="${m.w}" height="${m.h}"`);

// ---- key art
const hero = `${K}/hero.png`, tall = `${K}/herotall.png`, icon = `${K}/icon.png`, one = (src, out, w, h, q) => { if (newer(src, out)) magick(src, '-resize', `${w}x${h}^`, '-gravity', 'center', '-extent', `${w}x${h}`, '-strip', '-quality', q, out); };
if (has(hero)) { for (const [w, h] of [[1280, 720], [1920, 1080], [2560, 1440]]) one(hero, `${S}/img/hero-${w}.webp`, w, h, 80); one(hero, `${S}/img/hero-1280.jpg`, 1280, 720, 82); one(has(`${K}/card.png`) ? `${K}/card.png` : hero, R + '/press/card.jpg', 1600, 900, 90); const sh = has(`${K}/share.png`) ? `${K}/share.png` : hero; one(sh, S + '/img/share.jpg', 1200, 630, 84); }
if (has(tall)) for (const [w, h] of [[900, 1600], [1440, 2560]]) one(tall, `${S}/img/hero-tall-${w}.webp`, w, h, 78);
if (has(icon)) { one(icon, S + '/img/favicon.png', 64, 64, 95); one(icon, S + '/img/touch-icon.png', 180, 180, 95); one(icon, S + '/img/icon-192.png', 192, 192, 95); one(icon, S + '/img/icon-512.png', 512, 512, 95); one(icon, R + '/press/logo.png', 1024, 1024, 95); }

// ---- twelve things light does
const T = [['01', 'noise', 'Procedural noise', 'Nothing in the valley is one flat colour. Paint fades, stone blotches, no two boards agree.'], ['02', 'normal', 'Normal mapping', 'Grain, scales and stitches catch the light without being there.'], ['03', 'roughness', 'Roughness map', 'Handled places shine and forgotten places do not.'], ['04', 'ao', 'Ambient occlusion', 'It gets darker where a duster would not reach.'], ['05', 'shadows', 'Soft shadows', 'The further a shadow falls, the softer its edge. Yours gets very large.'], ['06', 'subsurface', 'Light through wings', 'Fly between somebody and the sun and they can count your bones.'], ['07', 'reflection', 'Planar reflection', 'The lake shows the whole valley the right way up, wrong way up.'], ['08', 'caustics', 'Water caustics', 'Bright nets of light on the bed of the shallows.'], ['09', 'rim', 'Fresnel rim light', 'A thin bright edge, so you can always find yourself.'], ['10', 'fog', 'Volumetric fog', 'Mornings arrive in layers. Church first, then houses.'], ['11', 'bloom', 'Emissive bloom', 'Windows, embers and lanterns glow. Nothing else does.'], ['12', 'aces', 'Filmic tone mapping', 'The sun can be in the picture without burning a hole in it.']];
const gd = R + '/docs/graphics', files = has(gd) ? fs.readdirSync(gd) : [], pairs = []; for (const [n, , name, say] of T) { const on = files.find(f => new RegExp(`^${n}[-_].*on\\.(jpe?g|png)$`, 'i').test(f)), off = files.find(f => new RegExp(`^${n}[-_].*off\\.(jpe?g|png)$`, 'i').test(f)); if (!on || !off) continue; for (const [f, k] of [[on, 'on'], [off, 'off']]) { const o = `${S}/img/graphics/${n}-${k}.webp`; if (newer(`${gd}/${f}`, o)) magick(`${gd}/${f}`, '-resize', '1600x1600>', '-strip', '-quality', 80, o); } pairs.push([n, name, say]); }
const first = pairs.find(p => p[0] === '06') ?? pairs[0];
put('graphics', !first ? '' : `<section class="light" id="light" aria-labelledby="h-light">
  <div class="col">
    <h2 id="h-light">Take the light away and see what it was doing</h2>
    <p class="big">Both sides are the real game, from the same spot, a moment apart. Drag the line. You can do the same in the game, under Graphics lab.</p>
    <div class="ba">
      <img class="on-img" src="img/graphics/${first[0]}-on.webp" width="1600" height="900" alt="The valley in the game, with every effect on." loading="lazy">
      <img class="off" src="img/graphics/${first[0]}-off.webp" width="1600" height="900" alt="" loading="lazy">
      <span class="tag on" aria-hidden="true">With</span><span class="tag no" aria-hidden="true">Without</span>
      <span class="knob" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="#2a1a10" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"><path d="M9 6 3 12l6 6M15 6l6 6-6 6"/></svg></span>
      <input type="range" min="0" max="100" value="50" step="1" aria-label="How much of the picture keeps ${esc(first[1])}">
    </div>
    <fieldset class="tricks"><legend>Which effect to take away</legend>
${pairs.map(p => `      <label><input type="radio" name="trick" value="${p[0]}" data-name="${esc(p[1])}" data-say="${esc(p[2])}"${p === first ? ' checked' : ''}>${p[1]}</label>`).join('\n')}
    </fieldset>
    <p class="tricksay" role="status">${first[2]}</p>
  </div>
  <p class="fromhere fh4"><img src="img/cut/barn.webp" width="${cuts.barn?.w ?? 900}" height="${cuts.barn?.h ?? 700}" alt="" loading="lazy"><span>The barn, from here.</span></p>
</section>`);

// ---- film
const film = [R + '/press/trailer.mp4', R + '/trailer/trailer.mp4', R + '/build/trailer/trailer.mp4'].find(has), loop = R + '/press/loop.mp4'; if (film && newer(film, S + '/media/trailer.mp4')) fs.copyFileSync(film, S + '/media/trailer.mp4'); if (has(loop) && newer(loop, S + '/media/loop.mp4')) fs.copyFileSync(loop, S + '/media/loop.mp4');
const shot = [1, 2, 3, 4].map(i => `${R}/press/shot-${i}.jpg`).find(has); if (shot && newer(shot, S + '/img/trailer.webp')) magick(shot, '-resize', '1600x900^', '-gravity', 'center', '-extent', '1600x900', '-strip', '-quality', 80, S + '/img/trailer.webp'); const poster = has(S + '/img/trailer.webp') ? 'img/trailer.webp' : has(S + '/img/hero-1920.webp') ? 'img/hero-1920.webp' : '';
put('trailer', has(S + '/media/trailer.mp4') ? `    <figure class="film"><video controls playsinline preload="none"${poster ? ` poster="${poster}"` : ''} width="1920" height="1080" aria-label="Trailer: a small dragon steals a spoon, then a hen, then larger things."><source src="media/trailer.mp4" type="video/mp4"></video><figcaption>All of it is the real game. No dragons were larger than shown.</figcaption></figure>` : poster && shot ? `    <figure class="film"><img src="${poster}" width="1600" height="900" alt="A scene from the game: the dragon over the valley." loading="lazy"></figure>` : '');
page = page.replace(/<div class="hero-art"[^>]*>/, `<div class="hero-art"${has(S + '/media/loop.mp4') ? ' data-film="media/loop.mp4"' : ''}>`);

// ---- downloads
const url = `https://github.com/nearbycoder/bigger-than-the-barn/releases/download/v${V}/`, old = has(S + '/downloads.json') ? JSON.parse(fs.readFileSync(S + '/downloads.json')) : { files: [] };
const L = [['windows', 'Windows', '-windows.zip', '64-bit, Windows 10 or later'], ['mac', 'Mac', '-mac.zip', 'Apple silicon, macOS 12 or later'], ['linux', 'Linux', '-linux.zip', '64-bit, Vulkan or OpenGL'], ['android', 'Android', '-android.apk', '64-bit, Android 8 or later']].map(([id, name, end, note]) => { const file = `bigger-than-the-barn-${V}${end}`, f = [D, R + '/dist', R + '/dist/release', R + '/release'].map(d => `${d}/${file}`).find(has); return { id, name, file, note, url: url + file, bytes: f ? fs.statSync(f).size : old.files.find(o => o.file === file)?.bytes ?? 0 }; }), mb = b => b ? Math.round(b / 1e6) + ' MB' : '';
fs.writeFileSync(S + '/downloads.json', JSON.stringify({ version: V, files: L }, null, 2) + '\n');
put('downloads', `    <ul class="gets">
${L.map(f => `      <li data-os="${f.id}"><a href="${f.url}"><b>${f.name}</b><i>${f.note}</i><span class="kb">${mb(f.bytes) || (f.id === 'android' ? '.apk' : '.zip')}</span></a></li>`).join('\n')}
    </ul>
    <p class="gets-ios" hidden>There is no iPhone or iPad version to download, but <a href="play/">the one in the browser</a> works there.</p>`);
const gj = R + '/press/game.json'; if (has(gj)) { const g = JSON.parse(fs.readFileSync(gj)); g.version = V; g.downloads = Object.fromEntries(L.map(f => [f.id, { url: f.url, bytes: f.bytes }])); fs.writeFileSync(gj, JSON.stringify(g, null, 2) + '\n'); }
fs.writeFileSync(S + '/index.html', page); console.log(`cut-outs ${Object.keys(cuts).length}, light ${pairs.length}/12, trailer ${has(S + '/media/trailer.mp4')}, loop ${has(S + '/media/loop.mp4')}, sizes ${L.map(f => f.name + ' ' + (mb(f.bytes) || '?')).join(', ')}`);
